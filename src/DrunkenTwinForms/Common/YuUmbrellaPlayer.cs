using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public sealed class YuUmbrellaPlayer : ModPlayer
{
    public const int MaxBlossom = 300;

    private const byte BlossomState = 0;
    private const byte WeaponSelection = 1;
    private const byte PrimaryAim = 2;

    private int blossom;
    private int blossomSyncTicks;
    private int hoverDrainTicks;
    private readonly Queue<uint> awardedCastOrder = new();
    private readonly HashSet<uint> awardedCasts = new();
    private MartialUmbrella deployedUmbrella;
    private Guid returnUmbrellaId;
    private bool borrowedShortsword;
    private bool freeWeaponSwitching;
    private int clientBlossom;
    private bool clientHasUmbrella;
    private bool clientBorrowedShortsword;
    private bool clientFreeWeaponSwitching;
    private YuUmbrellaAttack primary;
    private ulong lastAimTick;
    private Vector2 lastAim;

    internal YuUmbrellaAttack ActivePrimary => primary?.Projectile.active == true ? primary : null;

    public int Blossom => Main.netMode == NetmodeID.MultiplayerClient ? clientBlossom : blossom;
    public bool HasDeployedUmbrella => Main.netMode == NetmodeID.MultiplayerClient
        ? clientHasUmbrella
        : deployedUmbrella?.Projectile.active == true;
    public bool UsingBorrowedShortsword => HasDeployedUmbrella
        && (Main.netMode == NetmodeID.MultiplayerClient ? clientBorrowedShortsword : borrowedShortsword)
        && Player.HeldItem.ModItem is YuUmbrella;

    public override void PreUpdate()
    {
        if (!MartialCombatMath.Authority || deployedUmbrella?.Projectile.active != true)
            return;

        if (++hoverDrainTicks >= 2)
        {
            hoverDrainTicks = 0;
            if (!DrainHoverBlossom())
            {
                deployedUmbrella.CloseForBlossomExhaustion();
                return;
            }
        }

        blossomSyncTicks++;
        if (blossomSyncTicks >= 6)
        {
            blossomSyncTicks = 0;
            PublishBlossomState();
        }
    }

    public override void OnEnterWorld() => ResetState();

    public override void PlayerDisconnect() => ResetState();

    public override void UpdateDead()
    {
        if (MartialCombatMath.Authority)
            deployedUmbrella?.Projectile.Kill();
        ResetState();
    }

    public override bool CanUseItem(Item item) =>
        !(ActivePrimary != null && item.ModItem is YuUmbrella)
        && (item.damage <= 0 || AllowsCombatWithHeldItem(item));

    internal void ObservePrimary(YuUmbrellaAttack cast)
    {
        if (ReferenceEquals(primary, cast))
            return;
        primary = cast;
        lastAimTick = 0;
        lastAim = Vector2.Zero;
    }

    internal void EndPrimary(YuUmbrellaAttack cast)
    {
        if (!ReferenceEquals(primary, cast))
            return;
        primary = null;
        Player.GetModPlayer<MartialCombatPlayer>().EndHeldPrimaryAction();
    }

    public override bool PreItemCheck()
    {
        if (Player.whoAmI != Main.myPlayer || ActivePrimary is not { Channeling: true } cast
            || !Player.controlUseItem || Player.mouseInterface || Main.mapFullscreen)
            return true;

        Vector2 aim = Main.MouseWorld;
        if (!MartialCombatMath.Finite(aim))
            return true;

        if (MartialCombatMath.Authority)
        {
            cast.UpdatePrimaryAim(aim);
        }
        else if (Main.GameUpdateCount - lastAimTick >= 4 && Vector2.DistanceSquared(lastAim, aim) >= 4f)
        {
            lastAimTick = Main.GameUpdateCount;
            lastAim = aim;
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)98);
            packet.Write(PrimaryAim);
            packet.Write(cast.Projectile.identity);
            packet.WriteVector2(aim);
            packet.Send();
        }
        return true;
    }

    internal bool AllowsCombatWithHeldItem(Item item)
    {
        if (!HasDeployedUmbrella || freeWeaponSwitching || clientFreeWeaponSwitching || item == null)
            return true;

        return IsAllowedFan(item) || item.type == ItemID.CopperShortsword
            || UsingBorrowedShortsword && item.ModItem is YuUmbrella;
    }

    internal void AddBlossom(int amount)
    {
        if (!MartialCombatMath.Authority || amount <= 0)
            return;

        blossom = Math.Min(MaxBlossom, blossom + amount);
        PublishBlossomState();
    }

    internal bool DrainHoverBlossom()
    {
        if (!MartialCombatMath.Authority || deployedUmbrella?.Projectile.active != true || blossom <= 0)
            return false;

        blossom--;
        if (blossom == 0)
        {
            PublishBlossomState();
            return false;
        }

        return true;
    }

    internal bool AwardMartialBlossomOnce(uint castId)
    {
        if (!MartialCombatMath.Authority || !awardedCasts.Add(castId))
            return false;

        awardedCastOrder.Enqueue(castId);
        while (awardedCastOrder.Count > 32)
            awardedCasts.Remove(awardedCastOrder.Dequeue());
        AddBlossom(120);
        return true;
    }

    internal void OnUmbrellaDeployed(MartialUmbrella umbrella)
    {
        if (!MartialCombatMath.Authority || umbrella.Kind != MartialUmbrellaKind.Yu)
            return;

        deployedUmbrella = umbrella;
        borrowedShortsword = false;
        freeWeaponSwitching = umbrella.TemperingTier >= DustTempering.HardmodeTier;
        returnUmbrellaId = Guid.Empty;
        if (Player.HeldItem.ModItem is YuUmbrella)
        {
            int returnSlot = Player.selectedItem;
            Item returnItem = Player.inventory[returnSlot];
            DustTempering identity = returnItem.GetGlobalItem<DustTempering>();
            bool createdIdentity = identity.EnsureJournalInstanceId();
            returnUmbrellaId = identity.JournalInstanceId;
            if (createdIdentity && Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncEquipment, -1, -1, null, Player.whoAmI, returnSlot,
                    returnItem.prefix);
        }

        int equippedSlot = FindFanSlot();
        if (equippedSlot < 0)
            equippedSlot = FindCopperShortswordSlot();

        if (equippedSlot < 0)
        {
            borrowedShortsword = true;
        }
        else
        {
            Player.selectedItem = equippedSlot;
        }

        PublishWeaponSelection();
        PublishBlossomState();
    }

    internal void CompleteNaturalReturn(MartialUmbrella umbrella)
    {
        if (!MartialCombatMath.Authority || deployedUmbrella != umbrella)
            return;

        int returnSlot = FindReturnUmbrellaSlot();
        deployedUmbrella = null;
        borrowedShortsword = false;
        freeWeaponSwitching = false;
        returnUmbrellaId = Guid.Empty;
        if (returnSlot >= 0)
            Player.selectedItem = returnSlot;

        PublishWeaponSelection();
        PublishBlossomState();
    }

    internal void OnUmbrellaRemoved(MartialUmbrella umbrella)
    {
        if (deployedUmbrella != umbrella)
            return;

        deployedUmbrella = null;
        borrowedShortsword = false;
        freeWeaponSwitching = false;
        returnUmbrellaId = Guid.Empty;
        PublishBlossomState();
    }

    private int FindFanSlot()
    {
        for (int slot = 0; slot < Math.Min(Player.inventory.Length, MainInventorySlots); slot++)
        {
            if (IsAllowedFan(Player.inventory[slot]))
                return slot;
        }

        return -1;
    }

    private int FindCopperShortswordSlot()
    {
        for (int slot = 0; slot < Math.Min(Player.inventory.Length, MainInventorySlots); slot++)
        {
            if (Player.inventory[slot].type == ItemID.CopperShortsword)
                return slot;
        }

        return -1;
    }

    private int FindReturnUmbrellaSlot()
    {
        if (returnUmbrellaId == Guid.Empty)
            return -1;

        for (int slot = 0; slot < Math.Min(Player.inventory.Length, MainInventorySlots); slot++)
        {
            Item item = Player.inventory[slot];
            if (item.IsAir || item.ModItem is not YuUmbrella)
                continue;
            if (item.GetGlobalItem<DustTempering>().JournalInstanceId == returnUmbrellaId)
                return slot;
        }

        return -1;
    }

    private const int MainInventorySlots = 50;

    private static bool IsAllowedFan(Item item) => item?.ModItem is MartialWeapon
        { Kind: MartialWeaponKind.LinFan or MartialWeaponKind.YuFan or MartialWeaponKind.YiFan };

    private void PublishBlossomState()
    {
        if (Main.netMode != NetmodeID.Server
            || !Player.GetModPlayer<MartialCombatPlayer>().HasRemoteClient())
            return;

        ModPacket packet = Mod.GetPacket();
        packet.Write((byte)98);
        packet.Write((byte)BlossomState);
        packet.Write((byte)Player.whoAmI);
        packet.Write((ushort)blossom);
        packet.Write(deployedUmbrella?.Projectile.active == true);
        packet.Write(borrowedShortsword);
        packet.Write(freeWeaponSwitching);
        packet.Send(Player.whoAmI);
    }

    private void PublishWeaponSelection()
    {
        if (Main.netMode != NetmodeID.Server)
            return;

        ModPacket packet = Mod.GetPacket();
        packet.Write((byte)98);
        packet.Write((byte)WeaponSelection);
        packet.Write((byte)Player.whoAmI);
        packet.Write((byte)Player.selectedItem);
        packet.Write(deployedUmbrella?.Projectile.active == true);
        packet.Write(borrowedShortsword);
        packet.Write(freeWeaponSwitching);
        packet.Send();
    }

    public static void Receive(BinaryReader reader, int whoAmI)
    {
        if (Main.netMode == NetmodeID.Server)
        {
            if ((uint)whoAmI >= Main.maxPlayers || !SharedEntryProtocol.ExactLength(reader, 13)
                || reader.ReadByte() != PrimaryAim)
                return;
            int identity = reader.ReadInt32();
            Vector2 aim = reader.ReadVector2();
            Player sender = Main.player[whoAmI];
            YuUmbrellaPlayer state = sender.GetModPlayer<YuUmbrellaPlayer>();
            if (MartialCombatMath.Available(sender) && sender.controlUseItem && sender.HeldItem.ModItem is YuUmbrella
                && MartialCombatMath.Finite(aim) && Main.GameUpdateCount - state.lastAimTick >= 4
                && state.ActivePrimary is { Channeling: true } cast && cast.Projectile.identity == identity)
            {
                state.lastAimTick = Main.GameUpdateCount;
                cast.UpdatePrimaryAim(aim);
            }
            return;
        }

        if (Main.netMode != NetmodeID.MultiplayerClient)
            return;

        byte mode = reader.ReadByte();
        byte playerId = reader.ReadByte();
        if (mode == BlossomState)
        {
            ushort blossom = reader.ReadUInt16();
            bool hasUmbrella = reader.ReadBoolean();
            bool proxy = reader.ReadBoolean();
            bool freeWeaponSwitching = reader.ReadBoolean();
            if (playerId >= Main.maxPlayers)
                return;

            YuUmbrellaPlayer state = Main.player[playerId].GetModPlayer<YuUmbrellaPlayer>();
            state.clientBlossom = Math.Min(MaxBlossom, (int)blossom);
            state.clientHasUmbrella = hasUmbrella;
            state.clientBorrowedShortsword = proxy;
            state.clientFreeWeaponSwitching = freeWeaponSwitching;
        }
        else if (mode == WeaponSelection)
        {
            byte selectedSlot = reader.ReadByte();
            bool hasUmbrella = reader.ReadBoolean();
            bool proxy = reader.ReadBoolean();
            bool freeWeaponSwitching = reader.ReadBoolean();
            if (playerId >= Main.maxPlayers || selectedSlot >= MainInventorySlots)
                return;

            Player player = Main.player[playerId];
            YuUmbrellaPlayer state = player.GetModPlayer<YuUmbrellaPlayer>();
            state.clientHasUmbrella = hasUmbrella;
            state.clientBorrowedShortsword = proxy;
            state.clientFreeWeaponSwitching = freeWeaponSwitching;
            player.selectedItem = selectedSlot;
        }
    }

    private void ResetState()
    {
        primary = null;
        blossom = 0;
        blossomSyncTicks = 0;
        hoverDrainTicks = 0;
        deployedUmbrella = null;
        returnUmbrellaId = Guid.Empty;
        awardedCastOrder.Clear();
        awardedCasts.Clear();
        borrowedShortsword = false;
        freeWeaponSwitching = false;
        clientBlossom = 0;
        clientHasUmbrella = false;
        clientBorrowedShortsword = false;
        clientFreeWeaponSwitching = false;
    }
}
