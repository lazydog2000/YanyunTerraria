using System;
using System.IO;
using DrunkenTwinForms.Common.Systems;
using Terraria;
using Terraria.ID;

namespace DrunkenTwinForms.Common.Growth;

internal enum InnerWayAction : byte { Learn, SetSlot, Breakthrough }

// The shared router owns session tokens, sender identity, sequence checks and dispatch.
internal static class InnerWayProtocol
{
    internal const byte Profile = 130, Action = 131, Snapshot = 132;
    internal const byte Result = 138;
    internal static bool RoutingEnabled { get; set; }

    internal static bool SendProfile(InnerWayPlayer state)
    {
        if (!RoutingEnabled)
            return false;
        using var packet = SharedEntryProtocol.BeginRequest(Profile);
        if (packet == null)
            return false;
        state.WriteProfile(packet);
        packet.Send();
        return true;
    }

    internal static bool SendAction(InnerWayAction action, InnerWay way, int argument)
    {
        if (!RoutingEnabled)
            return false;
        using var packet = SharedEntryProtocol.BeginRequest(Action);
        if (packet == null)
            return false;
        var player = Main.LocalPlayer;
        NetMessage.SendData(MessageID.PlayerControls, number: player.whoAmI);
        if (action == InnerWayAction.Learn)
            player.GetModPlayer<SharedEntryPlayer>().TrackPendingItem(argument);
        else if (action == InnerWayAction.Breakthrough)
            GrowthItemReceipt.TrackPayment(player, InnerWayCatalog.BreakthroughCost(argument + 1));
        packet.Write((byte)action);
        packet.Write((byte)way);
        packet.Write((byte)argument);
        packet.Send();
        return true;
    }

    internal static bool SendSnapshot(InnerWayPlayer state)
    {
        int index = state.Player.whoAmI;
        if (!RoutingEnabled || BoundaryStoneTravelSystem.Instance.WorldSession == Guid.Empty
            || (uint)index >= Main.maxPlayers || Netplay.Clients[index] is not { State: >= 10 } client
            || !client.IsConnected())
            return false;
        using var packet = SharedEntryProtocol.Create(Snapshot);
        state.WriteProfile(packet);
        packet.Send(index);
        return true;
    }

    internal static Action<Player> ReadProfile(BinaryReader reader) =>
        TryReadProfile(reader, out byte[] ranks, out byte[] slots)
            ? player => player.GetModPlayer<InnerWayPlayer>().AcceptProfile(ranks, slots) : null;

    // Only learning can be dispatched without journal/stone authorization.
    internal static Action<Player> ReadAction(BinaryReader reader, Func<Player, bool> canManage,
        Action<Player, InnerWayResult> reply)
    {
        if (!SharedEntryProtocol.ExactLength(reader, 3))
            return null;
        var action = (InnerWayAction)reader.ReadByte();
        var way = (InnerWay)reader.ReadByte();
        int argument = reader.ReadByte();
        return action switch
        {
            InnerWayAction.Learn when InnerWayCatalog.IsBook(way) && argument < 10 =>
                player => reply(player, player.GetModPlayer<InnerWayPlayer>().TryLearn(argument, way)),
            InnerWayAction.SetSlot when (way == InnerWay.None || InnerWayCatalog.IsBook(way))
                && argument < InnerWayCatalog.MaxSlots => player => reply(player, canManage(player)
                    ? player.GetModPlayer<InnerWayPlayer>().TrySetSlot(argument, way) : InnerWayResult.Unavailable),
            InnerWayAction.Breakthrough when InnerWayCatalog.IsBook(way) && argument < InnerWayCatalog.MaxRank =>
                player => reply(player, canManage(player)
                    ? player.GetModPlayer<InnerWayPlayer>().TryBreakthrough(way, argument) : InnerWayResult.Unavailable),
            _ => null
        };
    }

    internal static Action ReadSnapshot(BinaryReader reader) =>
        TryReadProfile(reader, out byte[] ranks, out byte[] slots)
            ? () => Main.LocalPlayer.GetModPlayer<InnerWayPlayer>().ApplySnapshot(ranks, slots) : null;

    internal static void SendResult(Player player, InnerWayResult result)
    {
        using var packet = SharedEntryProtocol.BeginOwnerResponse(Result, player);
        if (packet == null)
            return;
        packet.Write((byte)result);
        packet.Send(player.whoAmI);
    }

    internal static Action ReadResult(BinaryReader reader)
    {
        if (!SharedEntryProtocol.ExactLength(reader, 1))
            return null;
        var result = (InnerWayResult)reader.ReadByte();
        return Enum.IsDefined(result) ? () => DustJournalSystem.ShowInnerWayResult(result) : null;
    }

    private static bool TryReadProfile(BinaryReader reader, out byte[] ranks, out byte[] slots)
    {
        ranks = slots = null;
        if (!SharedEntryProtocol.ExactLength(reader, InnerWayCatalog.BookCount + InnerWayCatalog.MaxSlots))
            return false;
        ranks = reader.ReadBytes(InnerWayCatalog.BookCount);
        slots = reader.ReadBytes(InnerWayCatalog.MaxSlots);
        foreach (byte rank in ranks)
        {
            if (rank > InnerWayCatalog.MaxRank + 1)
                return false;
        }
        int seen = 0;
        foreach (byte slot in slots)
        {
            if (slot == 0)
                continue;
            if (slot > ranks.Length || ranks[slot - 1] == 0 || (seen & (1 << slot)) != 0)
                return false;
            seen |= 1 << slot;
        }
        return true;
    }
}
