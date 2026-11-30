using System;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Buffs;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Common;

public sealed class MedicineBoxPlayer : ModPlayer
{
    private const string CooldownKey = "healingCooldownTicks";
    public const int CooldownSeconds = 30;
    internal const int FullCooldownTicks = CooldownSeconds * 60;
    private bool profileReady;
    private ulong nextProfile;

    public int CooldownTicks { get; private set; }
    internal bool IsReady => Main.netMode == NetmodeID.SinglePlayer || profileReady;

    internal static bool IsInWorld(Player player) => (Main.netMode == NetmodeID.Server || !Main.gameMenu)
        && player is { active: true, dead: false, ghost: false }
        && (uint)player.whoAmI < Main.maxPlayers && Main.player[player.whoAmI] == player;

    internal static MedicineBox ActiveBox(Player player) =>
        IsInWorld(player) && (uint)player.selectedItem < 10
        && player.inventory[player.selectedItem] is { IsAir: false, ModItem: MedicineBox box } ? box : null;

    internal void StartCooldown() => CooldownTicks = FullCooldownTicks;

    public override void PostUpdate()
    {
        if (CooldownTicks > 0)
            CooldownTicks--;
        if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI == Main.myPlayer
            && !profileReady && Main.GameUpdateCount >= nextProfile && MedicineBoxProtocol.SendProfile(this))
            nextProfile = Main.GameUpdateCount + 120;
    }

    public override void UpdateDead() => PostUpdate();

    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (Player.HasBuff<BiluoGuardBuff>())
            modifiers.FinalDamage *= BiluoGuardBuff.DamageMultiplier;
    }

    public override void OnEnterWorld()
    {
        profileReady = false;
        nextProfile = 0;
    }

    public override void PlayerDisconnect()
    {
        if (Main.netMode == NetmodeID.Server)
            CooldownTicks = 0;
        OnEnterWorld();
    }

    internal void AcceptProfile(int cooldown)
    {
        if (Main.netMode != NetmodeID.Server || Main.GameUpdateCount < nextProfile)
            return;
        nextProfile = Main.GameUpdateCount + 120;
        if (!profileReady)
        {
            CooldownTicks = cooldown;
            profileReady = true;
        }
        MedicineBoxProtocol.SendResult(this);
    }

    internal void TryUse(int slot, Guid instanceId)
    {
        if (Main.netMode != NetmodeID.Server || !profileReady || Player.selectedItem != slot
            || ActiveBox(Player) is not { } box || box.InstanceId != instanceId
            || !box.TryHeal(Player, out int healed))
            return;
        DustProgression.SyncSlot(Player, slot);
        NetMessage.SendData(MessageID.PlayerLifeMana, -1, Player.whoAmI, number: Player.whoAmI);
        NetMessage.SendData(MessageID.PlayerBuffs, number: Player.whoAmI);
        MedicineBoxProtocol.SendResult(this, instanceId, box.Charges, healed);
    }

    internal void ApplyUse(int cooldown, Guid instanceId, int charges, int healed)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient || Player.whoAmI != Main.myPlayer)
            return;
        CooldownTicks = cooldown;
        profileReady = true;
        if (instanceId == Guid.Empty)
            return;

        foreach (var item in Player.inventory)
        {
            if (item.ModItem is MedicineBox box && box.InstanceId == instanceId)
            {
                box.ApplyCharges(charges);
                break;
            }
        }
        if (Main.mouseItem.ModItem is MedicineBox cursorBox && cursorBox.InstanceId == instanceId)
            cursorBox.ApplyCharges(charges);
        int restored = Math.Min(healed, Player.statLifeMax2 - Player.statLife);
        if (MartialCombatMath.Available(Player) && restored > 0)
        {
            Player.statLife += restored;
            Player.HealEffect(restored, broadcast: false);
        }
    }

    public override void SaveData(TagCompound tag)
    {
        if (CooldownTicks > 0)
            tag[CooldownKey] = CooldownTicks;
    }

    public override void LoadData(TagCompound tag) =>
        CooldownTicks = Math.Clamp(tag.GetInt(CooldownKey), 0, FullCooldownTicks);

    internal static void SyncSlot(Player player, int slot)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient && player.whoAmI == Main.myPlayer)
            NetMessage.SendData(MessageID.SyncEquipment, number: player.whoAmI,
                number2: PlayerItemSlotID.Inventory0 + slot, number3: player.inventory[slot].prefix);
    }

    internal static void ApplyRestReceipt(Player player, Guid instanceId)
    {
        if (!IsInWorld(player) || player.whoAmI != Main.myPlayer || instanceId == Guid.Empty)
            return;

        // The request was validated with this box held. It may have moved while the reply was in flight.
        for (int slot = 0; slot < player.inventory.Length; slot++)
        {
            if (player.inventory[slot] is not { IsAir: false, ModItem: MedicineBox box } || box.InstanceId != instanceId)
                continue;
            if (!box.IsFull)
            {
                box.Refill();
                SyncSlot(player, slot);
            }
            return;
        }
    }
}

public sealed class MedicineBoxRestSystem : ModSystem
{
    public override void Load() => BoundaryStoneTravelSystem.RestCompleted += RefillActiveMedicineBox;
    public override void Unload() => BoundaryStoneTravelSystem.RestCompleted -= RefillActiveMedicineBox;

    private static void RefillActiveMedicineBox(Player player)
    {
        if (MedicineBoxPlayer.ActiveBox(player) is not { IsFull: false } box)
            return;

        if (Main.netMode == NetmodeID.SinglePlayer)
            box.Refill();
        else if (Main.netMode == NetmodeID.Server && box.InstanceId != Guid.Empty)
        {
            box.Refill();
            MedicineBoxRestCue.Send(player, box.InstanceId);
        }
    }
}
