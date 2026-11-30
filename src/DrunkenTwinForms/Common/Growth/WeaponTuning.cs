using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Common.Growth;

internal enum Tuning : byte { None, Pressure, Recovery, Edge, Focus }
internal enum TuningResult : byte { Applied, Advanced, Unavailable, StageLimit, Changed, AlreadySet, NeedMaterials }

internal static class TuningRules
{
    internal const string Text = "Mods.DrunkenTwinForms.Tuning.";
    internal static string T(string key, params object[] args) => Language.GetTextValue(Text + key, args);
    internal static int Slots => DustProgression.Stage >= 6 ? 2 : DustProgression.Stage >= 3 ? 1 : 0;
    internal static bool IsStone(Tuning tuning) => tuning is >= Tuning.Pressure and <= Tuning.Focus;

    internal static bool CanManage(Player player) =>
        !player.noItems && !player.CCed && DustJournalSystem.CanManageInnerWays(player);

    internal static MaterialCost[] Cost(Tuning tuning) => new[] { new MaterialCost(1, StoneType(tuning)) };

    private static int StoneType(Tuning tuning) => tuning switch
    {
        Tuning.Pressure => ModContent.ItemType<PressureTuningStone>(),
        Tuning.Recovery => ModContent.ItemType<RecoveryTuningStone>(),
        Tuning.Edge => ModContent.ItemType<EdgeTuningStone>(),
        Tuning.Focus => ModContent.ItemType<FocusTuningStone>(),
        _ => 0
    };

    internal static int ChargeTicks(int ticks, bool tuned) => tuned ? (ticks * 9 + 9) / 10 : ticks;
    internal static int ParryPressure(Item item, int damage) =>
        damage > 0 && WeaponTuning.Has(item, Tuning.Pressure) ? damage + Math.Max(1, damage / 10) : damage;

    internal static TuningResult Imprint(Player player, ForgeSelection selection, int socket,
        Tuning previous, Tuning choice)
    {
        if (!MartialCombatMath.Authority || !CanManage(player))
            return TuningResult.Unavailable;
        if ((uint)socket >= Slots)
            return TuningResult.StageLimit;
        if (!IsStone(choice) || (uint)selection.Slot >= DustProgression.BackpackSlots || selection.InstanceId == Guid.Empty)
            return TuningResult.Changed;

        Item item = player.inventory[selection.Slot];
        if (item.IsAir || item.ModItem is not MartialWeapon)
            return TuningResult.Changed;

        var tempering = item.GetGlobalItem<DustTempering>();
        var tuning = item.GetGlobalItem<WeaponTuning>();
        if (item.type != selection.ItemType || item.prefix != selection.Prefix || tempering.Tier != selection.Tier
            || tempering.JournalInstanceId != selection.InstanceId || DustProgression.Stage != selection.Stage
            || tuning.At(socket) != previous)
            return TuningResult.Changed;
        if (tuning.At(0) == choice || tuning.At(1) == choice)
            return TuningResult.AlreadySet;
        if (!DustProgression.Pay(player, Cost(choice), sendGrowthReceipt: true))
            return TuningResult.NeedMaterials;

        tuning.Set(socket, choice);
        DustProgression.SyncSlot(player, selection.Slot);
        return TuningResult.Applied;
    }
}

public sealed class WeaponTuning : GlobalItem
{
    private Tuning first, second;

    public override bool InstancePerEntity => true;
    public override bool AppliesToEntity(Item entity, bool lateInstantiation) => entity.ModItem is MartialWeapon;

    internal Tuning At(int slot) => slot == 0 ? first : second;
    internal void Set(int slot, Tuning tuning)
    {
        if (slot == 0)
            first = tuning;
        else
            second = tuning;
    }

    internal static bool Has(Item item, Tuning tuning) => item?.ModItem is MartialWeapon
        && item.TryGetGlobalItem<WeaponTuning>(out var state)
        && (TuningRules.Slots >= 1 && state.first == tuning || TuningRules.Slots >= 2 && state.second == tuning);

    public override void SaveData(Item item, TagCompound tag)
    {
        if (first != Tuning.None || second != Tuning.None)
            tag["tuning"] = (byte)((int)first | (int)second << 4);
    }

    public override void LoadData(Item item, TagCompound tag) => Read(tag.GetByte("tuning"));
    public override void NetSend(Item item, BinaryWriter writer) => writer.Write((byte)((int)first | (int)second << 4));
    public override void NetReceive(Item item, BinaryReader reader) => Read(reader.ReadByte());

    private void Read(byte packed)
    {
        first = (Tuning)(packed & 15);
        second = (Tuning)(packed >> 4);
        if (!TuningRules.IsStone(first))
            first = Tuning.None;
        if (!TuningRules.IsStone(second) || first == second)
            second = Tuning.None;
    }

    public override void ModifyWeaponDamage(Item item, Player player, ref StatModifier damage)
    {
        if (Has(item, Tuning.Focus))
            damage *= 1.05f;
    }

    public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
    {
        for (int slot = 0; slot < 2; slot++)
        {
            Tuning tuning = At(slot);
            if (tuning != Tuning.None)
                tooltips.Add(new TooltipLine(Mod, "Tuning" + slot,
                    TuningRules.T(slot < TuningRules.Slots ? "Active" : "Dormant", TuningRules.T(tuning.ToString())))
                    { OverrideColor = slot < TuningRules.Slots ? new Color(221, 191, 147) : Color.Gray });
        }
    }
}

public sealed class RealmPlayer : ModPlayer
{
    internal const int MaxRank = 9;
    private bool ready;
    private ulong nextProfileSend;
    private ulong nextIdentityRequest;
    private Item inspectedItem;
    private int inspectedSlot;

    public int Rank { get; private set; } = 1;
    public int EffectiveRank => Math.Min(Rank, DustProgression.Stage + 1);
    internal bool IsReady => Main.netMode == NetmodeID.SinglePlayer || ready;
    internal static MaterialCost[] Cost(int nextRank) => DustProgression.ForgePrice(nextRank - 1, 0);

    public override void SaveData(TagCompound tag) => tag["rank"] = Rank;
    public override void LoadData(TagCompound tag) => Rank = Math.Clamp(tag.GetInt("rank"), 1, MaxRank);
    public override void OnEnterWorld()
    {
        ready = false;
        nextProfileSend = 0;
        nextIdentityRequest = 0;
        inspectedItem = null;
    }

    public override void PlayerDisconnect()
    {
        if (Main.netMode == NetmodeID.Server || Player.whoAmI != Main.myPlayer)
            Rank = 1;
        ready = false;
        inspectedItem = null;
    }

    public override void PostUpdate()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI == Main.myPlayer && !ready
            && Main.GameUpdateCount >= nextProfileSend && TuningProtocol.SendProfile(Rank))
            nextProfileSend = Main.GameUpdateCount + 120;
    }

    internal void AcceptProfile(int rank)
    {
        if (!ready)
        {
            if (!Main.ServerSideCharacter)
                Rank = rank;
            ready = true;
        }
        TuningProtocol.SendRealm(Player, Rank);
    }

    internal void ApplySnapshot(int rank)
    {
        Rank = rank;
        ready = true;
    }

    internal void RequestIdentity(int slot, Item item)
    {
        if (Main.GameUpdateCount < nextIdentityRequest || !TuningProtocol.SendInspection(slot, item))
            return;
        nextIdentityRequest = Main.GameUpdateCount + 60;
        inspectedItem = item;
        inspectedSlot = slot;
    }

    internal void ApplyIdentity(int slot, int type, int prefix, int tier, Guid identity)
    {
        Item item = Player.inventory[slot];
        if (slot == inspectedSlot && ReferenceEquals(item, inspectedItem) && item.type == type
            && item.prefix == prefix && item.TryGetGlobalItem<DustTempering>(out var tempering)
            && tempering.Tier == tier)
            tempering.ApplyJournalInstanceId(identity);
    }

    internal TuningResult Advance(int observedRank)
    {
        if (!MartialCombatMath.Authority || !IsReady || !TuningRules.CanManage(Player))
            return TuningResult.Unavailable;
        if (observedRank != Rank)
            return TuningResult.Changed;
        if (Rank >= MaxRank || Rank > DustProgression.Stage)
            return TuningResult.StageLimit;
        if (!DustProgression.Pay(Player, Cost(Rank + 1), sendGrowthReceipt: true))
            return TuningResult.NeedMaterials;

        Rank++;
        TuningProtocol.SendRealm(Player, Rank);
        return TuningResult.Advanced;
    }
}
