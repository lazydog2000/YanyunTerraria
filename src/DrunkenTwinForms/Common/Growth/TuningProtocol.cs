using System;
using System.IO;
using Terraria;
using Terraria.ID;

namespace DrunkenTwinForms.Common.Growth;

internal static class TuningProtocol
{
    internal const byte Profile = 142, Action = 143, Realm = 144, Result = 145, Identity = 146;
    private const byte Advance = 0, Imprint = 1, Inspect = 2;

    internal static bool SendProfile(int rank)
    {
        using var packet = SharedEntryProtocol.BeginRequest(Profile);
        if (packet == null)
            return false;
        packet.Write((byte)rank);
        packet.Send();
        return true;
    }

    internal static void RequestAdvance(Player player)
    {
        var state = player.GetModPlayer<RealmPlayer>();
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            DustJournalSystem.ShowTuningResult(state.Advance(state.Rank));
            return;
        }

        if (!state.IsReady || state.Rank >= RealmPlayer.MaxRank)
            return;
        using var packet = SharedEntryProtocol.BeginRequest(Action);
        if (packet == null)
            return;
        NetMessage.SendData(MessageID.PlayerControls, number: player.whoAmI);
        GrowthItemReceipt.TrackPayment(player, RealmPlayer.Cost(state.Rank + 1));
        packet.Write(Advance);
        packet.Write((byte)state.Rank);
        packet.Send();
    }

    internal static void RequestImprint(Player player, ForgeSelection selection, int slot, Tuning previous, Tuning choice)
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            DustJournalSystem.ShowTuningResult(TuningRules.Imprint(player, selection, slot, previous, choice));
            return;
        }
        using var packet = SharedEntryProtocol.BeginRequest(Action);
        if (packet == null)
            return;
        NetMessage.SendData(MessageID.PlayerControls, number: player.whoAmI);
        GrowthItemReceipt.TrackPayment(player, TuningRules.Cost(choice));
        packet.Write(Imprint);
        packet.Write((byte)selection.Slot);
        packet.Write(selection.ItemType);
        packet.Write(selection.Prefix);
        packet.Write((byte)selection.Tier);
        packet.Write((byte)selection.Stage);
        packet.Write(selection.InstanceId.ToByteArray());
        packet.Write((byte)slot);
        packet.Write((byte)previous);
        packet.Write((byte)choice);
        packet.Send();
    }

    internal static bool SendInspection(int slot, Item item)
    {
        using var packet = SharedEntryProtocol.BeginRequest(Action);
        if (packet == null)
            return false;
        packet.Write(Inspect);
        packet.Write((byte)slot);
        packet.Write(item.type);
        packet.Write((byte)item.prefix);
        packet.Write((byte)item.GetGlobalItem<DustTempering>().Tier);
        packet.Send();
        return true;
    }

    internal static Action<Player> ReadRequest(byte opcode, BinaryReader reader)
    {
        if (opcode == Profile)
        {
            if (!SharedEntryProtocol.ExactLength(reader, 1))
                return null;
            int rank = reader.ReadByte();
            return rank is >= 1 and <= RealmPlayer.MaxRank
                ? player => player.GetModPlayer<RealmPlayer>().AcceptProfile(rank) : null;
        }
        if (!SharedEntryProtocol.Remaining(reader, 1))
            return null;

        byte action = reader.ReadByte();
        if (action == Inspect && SharedEntryProtocol.ExactLength(reader, 7))
        {
            int at = reader.ReadByte();
            int type = reader.ReadInt32();
            int prefix = reader.ReadByte();
            int tier = reader.ReadByte();
            return at < DustProgression.BackpackSlots && type > 0 && tier <= DustProgression.MaxTier
                ? player => SendIdentity(player, at, type, prefix, tier) : null;
        }
        if (action == Advance && SharedEntryProtocol.ExactLength(reader, 1))
        {
            int rank = reader.ReadByte();
            return rank is >= 1 and < RealmPlayer.MaxRank
                ? player => SendResult(player, player.GetModPlayer<RealmPlayer>().Advance(rank)) : null;
        }
        if (action != Imprint || !SharedEntryProtocol.ExactLength(reader, 30))
            return null;

        var target = new ForgeSelection(reader.ReadByte(), reader.ReadInt32(), reader.ReadInt32(),
            reader.ReadByte(), reader.ReadByte(), new Guid(reader.ReadBytes(16)));
        int slot = reader.ReadByte();
        var previous = (Tuning)reader.ReadByte();
        var choice = (Tuning)reader.ReadByte();
        if (target.Slot >= DustProgression.BackpackSlots || target.Tier > DustProgression.MaxTier
            || target.Stage > DustProgression.MaxTier || target.InstanceId == Guid.Empty
            || target.ItemType <= 0 || target.Prefix is < 0 or > byte.MaxValue || slot >= 2
            || previous > Tuning.Focus || !TuningRules.IsStone(choice))
            return null;

        return player =>
        {
            TuningResult result = TuningRules.Imprint(player, target, slot, previous, choice);
            SendResult(player, result, target, slot, choice);
        };
    }

    internal static void SendRealm(Player player, int rank)
    {
        using var packet = SharedEntryProtocol.BeginOwnerResponse(Realm, player);
        if (packet == null)
            return;
        packet.Write((byte)rank);
        packet.Send(player.whoAmI);
    }

    private static void SendIdentity(Player player, int slot, int type, int prefix, int tier)
    {
        Item item = player.inventory[slot];
        if (!TuningRules.CanManage(player) || item.IsAir || item.type != type || item.prefix != prefix
            || !item.TryGetGlobalItem<DustTempering>(out var tempering) || tempering.Tier != tier)
            return;
        tempering.EnsureJournalInstanceId();
        using var packet = SharedEntryProtocol.BeginOwnerResponse(Identity, player);
        if (packet == null)
            return;
        packet.Write((byte)slot);
        packet.Write(type);
        packet.Write((byte)prefix);
        packet.Write((byte)tier);
        packet.Write(tempering.JournalInstanceId.ToByteArray());
        packet.Send(player.whoAmI);
    }

    private static void SendResult(Player player, TuningResult result, ForgeSelection selection = default,
        int slot = 0, Tuning tuning = Tuning.None)
    {
        using var packet = SharedEntryProtocol.BeginOwnerResponse(Result, player);
        if (packet == null)
            return;
        packet.Write((byte)result);
        if (result == TuningResult.Applied)
        {
            packet.Write(selection.InstanceId.ToByteArray());
            packet.Write((byte)slot);
            packet.Write((byte)tuning);
        }
        packet.Send(player.whoAmI);
    }

    internal static Action ReadResponse(byte opcode, BinaryReader reader)
    {
        if (opcode == Identity)
        {
            if (!SharedEntryProtocol.ExactLength(reader, 23))
                return null;
            int index = reader.ReadByte();
            int type = reader.ReadInt32();
            int prefix = reader.ReadByte();
            int tier = reader.ReadByte();
            var identity = new Guid(reader.ReadBytes(16));
            return index < DustProgression.BackpackSlots && type > 0 && tier <= DustProgression.MaxTier
                && identity != Guid.Empty
                ? () => Main.LocalPlayer.GetModPlayer<RealmPlayer>().ApplyIdentity(index, type, prefix, tier, identity)
                : null;
        }
        if (opcode == Realm)
        {
            if (!SharedEntryProtocol.ExactLength(reader, 1))
                return null;
            int rank = reader.ReadByte();
            return rank is >= 1 and <= RealmPlayer.MaxRank
                ? () => Main.LocalPlayer.GetModPlayer<RealmPlayer>().ApplySnapshot(rank) : null;
        }
        if (!SharedEntryProtocol.Remaining(reader, 1))
            return null;

        var result = (TuningResult)reader.ReadByte();
        if (result != TuningResult.Applied)
            return Enum.IsDefined(result) && SharedEntryProtocol.ExactLength(reader, 0)
                ? () => DustJournalSystem.ShowTuningResult(result) : null;
        if (!SharedEntryProtocol.ExactLength(reader, 18))
            return null;
        var instance = new Guid(reader.ReadBytes(16));
        int slot = reader.ReadByte();
        var tuning = (Tuning)reader.ReadByte();
        return instance != Guid.Empty && slot < 2 && TuningRules.IsStone(tuning)
            ? () => ApplyImprint(instance, slot, tuning) : null;
    }

    internal static void ApplyImprint(Guid instance, int slot, Tuning tuning)
    {
        // Vanilla SyncEquipment skips the receiving owner's inventory with local characters.
        if (!Main.ServerSideCharacter)
        {
            foreach (Item item in Main.LocalPlayer.inventory)
            {
                if (item.TryGetGlobalItem<DustTempering>(out var tempering) && tempering.JournalInstanceId == instance)
                {
                    item.GetGlobalItem<WeaponTuning>().Set(slot, tuning);
                    break;
                }
            }
        }
        DustJournalSystem.ShowTuningResult(TuningResult.Applied);
    }
}
