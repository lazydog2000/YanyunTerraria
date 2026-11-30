using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;

namespace DrunkenTwinForms.Common.Growth;

internal static class ExplorationProtocol
{
    internal const byte Request = 136, Snapshot = 137;
    private const int LearnedMask = (1 << (int)ExplorationSkill.StarGrasp) | (1 << (int)ExplorationSkill.Taiji);

    internal static void SendRequest(ExplorationRequest request)
    {
        using var packet = SharedEntryProtocol.BeginRequest(Request);
        if (packet == null)
            return;
        if (request.Kind == ExplorationRequestKind.Learn)
            Main.LocalPlayer.GetModPlayer<SharedEntryPlayer>().TrackPendingItem(request.Slot);
        packet.Write((byte)request.Kind);
        packet.Write((byte)request.Skill);
        packet.Write(request.Slot);
        packet.Write(request.Aim.X);
        packet.Write(request.Aim.Y);
        packet.Send();
    }

    internal static Action<Player> ReadRequest(BinaryReader reader)
    {
        if (!SharedEntryProtocol.ExactLength(reader, 11))
            return null;
        var kind = (ExplorationRequestKind)reader.ReadByte();
        var skill = (ExplorationSkill)reader.ReadByte();
        byte slot = reader.ReadByte();
        var aim = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        bool valid = kind switch
        {
            ExplorationRequestKind.Profile => skill == ExplorationSkill.WindSense && aim == default
                && (slot & ~LearnedMask) == 0,
            ExplorationRequestKind.Learn => IsManual(skill) && aim == default && slot < DustProgression.BackpackSlots,
            ExplorationRequestKind.Cast => IsManual(skill) && slot == 0 && MartialCombatMath.Finite(aim),
            _ => false
        };
        var request = new ExplorationRequest(kind, skill, slot, aim);
        return valid ? player => player.GetModPlayer<ExplorationPlayer>().ReceiveRequest(request) : null;
    }

    private static bool IsManual(ExplorationSkill skill) => skill is ExplorationSkill.StarGrasp or ExplorationSkill.Taiji;

    internal static void SendSnapshot(Player player, ExplorationSnapshot snapshot)
    {
        using var packet = SharedEntryProtocol.BeginOwnerResponse(Snapshot, player);
        if (packet == null)
            return;
        packet.Write(snapshot.Learned);
        packet.Write((byte)snapshot.Skill);
        packet.Write((byte)snapshot.Result);
        packet.Write(snapshot.Impact.X);
        packet.Write(snapshot.Impact.Y);
        packet.Send(player.whoAmI);
    }

    internal static Action ReadSnapshot(BinaryReader reader)
    {
        if (!SharedEntryProtocol.ExactLength(reader, 11))
            return null;
        var snapshot = new ExplorationSnapshot(reader.ReadByte(), (ExplorationSkill)reader.ReadByte(),
            (ExplorationResult)reader.ReadByte(), new Vector2(reader.ReadSingle(), reader.ReadSingle()));
        return (snapshot.Learned & ~LearnedMask) == 0 && ExplorationPlayer.IsSkill(snapshot.Skill)
            && snapshot.Result <= ExplorationResult.Reflect && MartialCombatMath.Finite(snapshot.Impact)
            ? () => Main.LocalPlayer.GetModPlayer<ExplorationPlayer>().ApplyServerSnapshot(snapshot) : null;
    }
}
