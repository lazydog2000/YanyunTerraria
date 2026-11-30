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
        packet.Write(snapshot.LearnedRank);
        packet.Write(snapshot.PulseRank);
        packet.Write(snapshot.PulseTicks);
        packet.Write(snapshot.CooldownTicks);
        packet.Write(snapshot.Bearing);
        WriteTreasure(packet, snapshot.First);
        WriteTreasure(packet, snapshot.Second);
        packet.Send(player.whoAmI);
    }

    private static void WriteTreasure(BinaryWriter writer, WindSenseTreasure treasure)
    {
        writer.Write(treasure.X);
        writer.Write(treasure.Y);
        writer.Write((byte)treasure.Kind);
    }

    internal static Action<Player> ReadRequest(BinaryReader reader)
    {
        if (!SharedEntryProtocol.ExactLength(reader, 2))
            return null;
        var request = (WindSenseRequest)reader.ReadByte();
        byte argument = reader.ReadByte();
        bool valid = request switch
        {
            WindSenseRequest.Join => argument is >= 1 and <= 4,
            WindSenseRequest.Pulse => argument == 0,
            WindSenseRequest.Upgrade => argument < DustProgression.BackpackSlots,
            _ => false
        };
        return valid ? player => player.GetModPlayer<WindSensePlayer>().ReceiveRequest(request, argument) : null;
    }

    internal static Action ReadSnapshot(BinaryReader reader)
    {
        if (!SharedEntryProtocol.ExactLength(reader, 17))
            return null;
        byte learned = reader.ReadByte();
        if (learned is < 1 or > 4)
            return null;
        var snapshot = new WindSenseSnapshot(learned, reader.ReadByte(), reader.ReadUInt16(),
            reader.ReadUInt16(), reader.ReadSByte(), ReadTreasure(reader), ReadTreasure(reader));
        if (!snapshot.First.IsValid || !snapshot.Second.IsValid
            || snapshot.Second != default && (snapshot.First == default || snapshot.First == snapshot.Second)
            || snapshot.PulseRank != 3 && (snapshot.First != default || snapshot.Second != default))
            return null;
        return () => Main.LocalPlayer.GetModPlayer<WindSensePlayer>().ApplyServerSnapshot(snapshot);
    }

    private static WindSenseTreasure ReadTreasure(BinaryReader reader) =>
        new(reader.ReadInt16(), reader.ReadInt16(), (WindSenseTreasureKind)reader.ReadByte());
}
