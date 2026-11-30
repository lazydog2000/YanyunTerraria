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
    private const int FullCooldownTicks = CooldownSeconds * 60;

    public int CooldownTicks { get; private set; }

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
    }

    public override void UpdateDead() => PostUpdate();

    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (Player.HasBuff<BiluoGuardBuff>())
            modifiers.FinalDamage *= BiluoGuardBuff.DamageMultiplier;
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
            MedicineBoxRestCue.Send(player, box.InstanceId);
    }
}
