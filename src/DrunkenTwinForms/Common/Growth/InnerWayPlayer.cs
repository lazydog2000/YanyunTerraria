using System;
using DrunkenTwinForms.Content.Items;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Common.Growth;

public enum InnerWayResult : byte
{
    Success, Unavailable, InvalidSelection, AlreadyKnown, NotLearned, AlreadyEquipped, StageLimit,
    RankChanged, NeedMaterials
}

public sealed partial class InnerWayPlayer : ModPlayer
{
    // Zero is unknown/unoccupied. Learned ranks are encoded as rank + 1.
    private readonly byte[] ranks = new byte[InnerWayCatalog.BookCount];
    private readonly byte[] slots = new byte[InnerWayCatalog.MaxSlots];
    private bool ready;
    private bool dirty;
    private ulong nextProfileSend;

    public int SlotCount => InnerWayCatalog.SlotsAtStage(DustProgression.Stage);
    public int RankLimit => InnerWayCatalog.RankAtStage(DustProgression.Stage);
    public bool IsReady => Main.netMode == NetmodeID.SinglePlayer || ready;
    private bool CanChange => IsReady && MartialCombatMath.Authority && MartialCombatMath.Available(Player)
        && !Player.noItems && !Player.CCed;

    public int LearnedRank(InnerWay way) => InnerWayCatalog.IsBook(way) ? ranks[(int)way - 1] - 1 : -1;

    // Return the recorded slot even when the current world has it locked.
    public InnerWay SlottedWay(int slot) => (uint)slot < slots.Length ? (InnerWay)slots[slot] : InnerWay.None;

    public int ActiveRank(InnerWay way)
    {
        if (!IsReady || !InnerWayCatalog.IsBook(way))
            return -1;
        int slot = Array.IndexOf(slots, (byte)way);
        return (uint)slot < SlotCount ? Math.Min(RankLimit, LearnedRank(way)) : -1;
    }

    public override void SaveData(TagCompound tag)
    {
        tag["version"] = 1;
        tag["ranks"] = (byte[])ranks.Clone();
        tag["slots"] = (byte[])slots.Clone();
    }

    public override void LoadData(TagCompound tag)
    {
        if (tag.GetInt("version") != 1)
            return;
        byte[] savedRanks = tag.GetByteArray("ranks");
        byte[] savedSlots = tag.GetByteArray("slots");
        Array.Clear(ranks);
        Array.Clear(slots);
        int rankCount = Math.Min(ranks.Length, savedRanks.Length);
        for (int index = 0; index < rankCount; index++)
            ranks[index] = (byte)Math.Min((int)savedRanks[index], InnerWayCatalog.MaxRank + 1);
        int slotCount = Math.Min(slots.Length, savedSlots.Length);
        for (int slot = 0; slot < slotCount; slot++)
        {
            var way = (InnerWay)savedSlots[slot];
            if (LearnedRank(way) >= 0 && Array.IndexOf(slots, (byte)way) < 0)
                slots[slot] = (byte)way;
        }
    }

    public override void OnEnterWorld()
    {
        ready = dirty = false;
        nextProfileSend = 0;
        ResetCombatBenefits();
    }

    public override void PlayerDisconnect()
    {
        if (Main.netMode == NetmodeID.Server || Player.whoAmI != Main.myPlayer)
        {
            Array.Clear(ranks);
            Array.Clear(slots);
        }
        ready = dirty = false;
        ResetCombatBenefits();
    }

    public override void PostUpdate()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI == Main.myPlayer && !ready
            && Main.GameUpdateCount >= nextProfileSend && InnerWayProtocol.SendProfile(this))
            nextProfileSend = Main.GameUpdateCount + 120;

        if (Main.netMode == NetmodeID.Server && dirty && InnerWayProtocol.SendSnapshot(this))
            dirty = false;
        UpdateCombatBenefits();
    }

    internal bool CanRead(InnerWay way) => IsReady && MartialCombatMath.Available(Player) && LearnedRank(way) < 0;

    internal void ReadHeldBook(InnerWay way)
    {
        if (Main.netMode == NetmodeID.SinglePlayer && TryLearn(Player.selectedItem, way) == InnerWayResult.Success)
            Main.NewText(Language.GetTextValue(InnerWayCatalog.Text + "Learned",
                Lang.GetItemNameValue(InnerWayCatalog.BookItemType(way))));
        else if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI == Main.myPlayer)
            InnerWayProtocol.SendAction(InnerWayAction.Learn, way, Player.selectedItem);
    }

    /// <summary>Consumes the selected book after the server confirms its inventory slot and identity.</summary>
    public InnerWayResult TryLearn(int inventorySlot, InnerWay way)
    {
        if (!CanChange)
            return InnerWayResult.Unavailable;
        if (!InnerWayCatalog.IsBook(way) || (uint)inventorySlot >= 10 || Player.selectedItem != inventorySlot
            || Player.inventory[inventorySlot] is not { IsAir: false, ModItem: InnerWayBook book } item
            || book.Way != way)
            return InnerWayResult.InvalidSelection;
        if (LearnedRank(way) >= 0)
            return InnerWayResult.AlreadyKnown;

        ranks[(int)way - 1] = 1;
        int freeSlot = Array.IndexOf(slots, (byte)InnerWay.None, 0, SlotCount);
        if (freeSlot >= 0)
            slots[freeSlot] = (byte)way;
        if (--item.stack == 0)
            item.TurnToAir();
        DustProgression.SyncSlot(Player, inventorySlot);
        Changed();
        return InnerWayResult.Success;
    }

    /// <summary>Call from an authorized journal/stone interaction. None clears the named slot.</summary>
    public InnerWayResult TrySetSlot(int slot, InnerWay way)
    {
        if (!CanChange)
            return InnerWayResult.Unavailable;
        if ((uint)slot >= InnerWayCatalog.MaxSlots || (way != InnerWay.None && !InnerWayCatalog.IsBook(way)))
            return InnerWayResult.InvalidSelection;
        if (slot >= SlotCount)
            return InnerWayResult.StageLimit;
        if (slots[slot] == (byte)way)
            return InnerWayResult.Success;
        if (way != InnerWay.None)
        {
            if (LearnedRank(way) < 0)
                return InnerWayResult.NotLearned;
            if (Array.IndexOf(slots, (byte)way) >= 0)
                return InnerWayResult.AlreadyEquipped;
        }

        ClearSlottedBenefit((InnerWay)slots[slot]);
        slots[slot] = (byte)way;
        Changed();
        return InnerWayResult.Success;
    }

    /// <summary>Commits a single rank against the rank observed when the journal action was issued.</summary>
    public InnerWayResult TryBreakthrough(InnerWay way, int expectedRank)
    {
        if (!CanChange)
            return InnerWayResult.Unavailable;
        int rank = LearnedRank(way);
        if (rank < 0)
            return InnerWayResult.NotLearned;
        if (rank != expectedRank)
            return InnerWayResult.RankChanged;
        if (rank >= RankLimit)
            return InnerWayResult.StageLimit;
        if (!DustProgression.Pay(Player, InnerWayCatalog.BreakthroughCost(rank + 1)))
            return InnerWayResult.NeedMaterials;

        ranks[(int)way - 1]++;
        Changed();
        return InnerWayResult.Success;
    }

    private void Changed() => dirty = Main.netMode == NetmodeID.Server;

    internal void WriteProfile(System.IO.BinaryWriter writer)
    {
        writer.Write(ranks);
        writer.Write(slots);
    }

    internal void AcceptProfile(byte[] profileRanks, byte[] profileSlots)
    {
        if (Main.netMode != NetmodeID.Server)
            return;
        if (!ready)
        {
            profileRanks.CopyTo(ranks, 0);
            profileSlots.CopyTo(slots, 0);
            ready = true;
        }
        dirty = true;
    }

    internal void ApplySnapshot(byte[] profileRanks, byte[] profileSlots)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient)
            return;
        profileRanks.CopyTo(ranks, 0);
        profileSlots.CopyTo(slots, 0);
        ready = true;
    }
}
