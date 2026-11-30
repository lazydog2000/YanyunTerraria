using System;
using System.IO;
using DrunkenTwinForms.Common.Systems;
using Terraria;
using Terraria.ID;

namespace DrunkenTwinForms.Common.Growth;

/// <summary>Payloads for the shared versioned, world-scoped request and response router.</summary>
internal static class JingyuanProtocol
{
    internal const byte Profile = 118;
    internal const byte Drink = 119;
    internal const byte Snapshot = 120;
    internal static bool RoutingEnabled { get; set; }

    internal static bool SendProfile(JingyuanPlayer state)
    {
        if (!RoutingEnabled)
            return false;
        using var packet = SharedEntryProtocol.BeginRequest(Profile);
        if (packet == null)
            return false;
        packet.Write((byte)state.Draughts);
        packet.Write((byte)state.Current);
        packet.Send();
        return true;
    }

    internal static void RequestDrink(Player player, int tier)
    {
        if (!RoutingEnabled)
            return;
        using var packet = SharedEntryProtocol.BeginRequest(Drink);
        if (packet == null)
            return;
        NetMessage.SendData(MessageID.PlayerControls, number: player.whoAmI);
        packet.Write((byte)player.selectedItem);
        packet.Write((byte)tier);
        packet.Send();
    }

    internal static bool SendSnapshot(JingyuanPlayer state)
    {
        int index = state.Player.whoAmI;
        if (!RoutingEnabled || BoundaryStoneTravelSystem.Instance.WorldSession == Guid.Empty
            || (uint)index >= Main.maxPlayers || Netplay.Clients[index] is not { State: >= 10 } client
            || !client.IsConnected())
            return false;
        using var packet = SharedEntryProtocol.Create(Snapshot);
        packet.Write((byte)state.Draughts);
        packet.Write((byte)state.Current);
        packet.Send(index);
        return true;
    }

    // The shared router checks sender, world token, socket, request sequence, and exact frame bounds.
    internal static Action<Player> ReadRequest(byte opcode, BinaryReader reader)
    {
        if (opcode is not (Profile or Drink) || !SharedEntryProtocol.ExactLength(reader, 2))
            return null;
        int first = reader.ReadByte();
        int second = reader.ReadByte();
        if (opcode == Profile && JingyuanPlayer.ValidProfile(first, second))
            return player => player.GetModPlayer<JingyuanPlayer>().AcceptProfile(first, second);
        if (opcode == Drink && first < 10 && second is 1 or 2)
            return player => player.GetModPlayer<JingyuanPlayer>().TryDrink(first, second);
        return null;
    }

    internal static Action ReadSnapshot(BinaryReader reader)
    {
        if (!SharedEntryProtocol.ExactLength(reader, 2))
            return null;
        int tier = reader.ReadByte();
        int current = reader.ReadByte();
        return JingyuanPlayer.ValidProfile(tier, current)
            ? () => Main.LocalPlayer.GetModPlayer<JingyuanPlayer>().ApplySnapshot(tier, current) : null;
    }
}
