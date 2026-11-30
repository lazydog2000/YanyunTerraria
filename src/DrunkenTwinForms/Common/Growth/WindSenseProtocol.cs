using System;
using System.IO;
using Terraria;

namespace DrunkenTwinForms.Common.Growth;

internal static class WindSenseProtocol
{
    internal const byte Request = 121, Snapshot = 122;

    internal static void SendRequest(WindSenseRequest request, byte argument)
    {
        using var packet = SharedEntryProtocol.BeginRequest(Request);
        if (packet == null)
            return;
        if (request == WindSenseRequest.Upgrade)
            Main.LocalPlayer.GetModPlayer<SharedEntryPlayer>().TrackPendingItem(argument);
        packet.Write((byte)request);
        packet.Write(argument);
        packet.Send();
    }

    internal static void SendSnapshot(Player player, WindSenseSnapshot snapshot)
    {
        using var packet = SharedEntryProtocol.BeginOwnerResponse(Snapshot, player);
        if (packet == null)
            return;
        packet.Write(snapshot.LearnedSecondRank);
        packet.Write(snapshot.PulseRank);
        packet.Write(snapshot.PulseTicks);
        packet.Write(snapshot.CooldownTicks);
        packet.Write(snapshot.Bearing);
        packet.Send(player.whoAmI);
    }

    internal static Action<Player> ReadRequest(BinaryReader reader)
    {
        if (!SharedEntryProtocol.ExactLength(reader, 2))
            return null;
        var request = (WindSenseRequest)reader.ReadByte();
        byte argument = reader.ReadByte();
        bool valid = request switch
        {
            WindSenseRequest.Join => argument is 1 or 2,
            WindSenseRequest.Pulse => argument == 0,
            WindSenseRequest.Upgrade => argument < DustProgression.BackpackSlots,
            _ => false
        };
        return valid ? player => player.GetModPlayer<WindSensePlayer>().ReceiveRequest(request, argument) : null;
    }

    internal static Action ReadSnapshot(BinaryReader reader)
    {
        if (!SharedEntryProtocol.ExactLength(reader, 7))
            return null;
        byte learned = reader.ReadByte();
        if (learned > 1)
            return null;
        var snapshot = new WindSenseSnapshot(learned == 1, reader.ReadByte(), reader.ReadUInt16(),
            reader.ReadUInt16(), reader.ReadSByte());
        return () => Main.LocalPlayer.GetModPlayer<WindSensePlayer>().ApplyServerSnapshot(snapshot);
    }
}
