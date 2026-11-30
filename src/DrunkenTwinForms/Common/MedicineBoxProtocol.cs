using System;
using System.IO;
using Terraria;
using Terraria.ID;

namespace DrunkenTwinForms.Common;

internal static class MedicineBoxProtocol
{
    internal const byte Request = 123, Result = 124;

    internal static bool SendProfile(MedicineBoxPlayer state)
    {
        using var packet = SharedEntryProtocol.BeginRequest(Request);
        if (packet == null)
            return false;
        packet.Write((ushort)state.CooldownTicks);
        packet.Send();
        return true;
    }

    internal static void SendUse(Player player, Guid instanceId)
    {
        using var packet = SharedEntryProtocol.BeginRequest(Request);
        if (packet == null || instanceId == Guid.Empty)
            return;
        NetMessage.SendData(MessageID.PlayerControls, number: player.whoAmI);
        packet.Write((byte)player.selectedItem);
        packet.Write(instanceId.ToByteArray());
        packet.Send();
    }

    internal static Action<Player> ReadRequest(BinaryReader reader)
    {
        if (SharedEntryProtocol.ExactLength(reader, 2))
        {
            int cooldown = reader.ReadUInt16();
            return cooldown <= MedicineBoxPlayer.FullCooldownTicks
                ? player => player.GetModPlayer<MedicineBoxPlayer>().AcceptProfile(cooldown) : null;
        }
        if (!SharedEntryProtocol.ExactLength(reader, 17))
            return null;
        int slot = reader.ReadByte();
        var instanceId = new Guid(reader.ReadBytes(16));
        return slot < 10 && instanceId != Guid.Empty
            ? player => player.GetModPlayer<MedicineBoxPlayer>().TryUse(slot, instanceId) : null;
    }

    internal static void SendResult(MedicineBoxPlayer state, Guid instanceId = default, int charges = 0, int healed = 0)
    {
        using var packet = SharedEntryProtocol.BeginOwnerResponse(Result, state.Player);
        if (packet == null)
            return;
        packet.Write((ushort)state.CooldownTicks);
        if (instanceId != Guid.Empty)
        {
            packet.Write(instanceId.ToByteArray());
            packet.Write((byte)charges);
            packet.Write((ushort)healed);
        }
        packet.Send(state.Player.whoAmI);
    }

    internal static Action ReadResult(BinaryReader reader)
    {
        bool includesHeal = SharedEntryProtocol.ExactLength(reader, 21);
        if (!includesHeal && !SharedEntryProtocol.ExactLength(reader, 2))
            return null;
        int cooldown = reader.ReadUInt16();
        if (cooldown > MedicineBoxPlayer.FullCooldownTicks)
            return null;
        Guid instanceId = includesHeal ? new Guid(reader.ReadBytes(16)) : Guid.Empty;
        int charges = includesHeal ? reader.ReadByte() : 0;
        int healed = includesHeal ? reader.ReadUInt16() : 0;
        if (includesHeal && (instanceId == Guid.Empty || healed == 0))
            return null;
        return () => Main.LocalPlayer.GetModPlayer<MedicineBoxPlayer>().ApplyUse(cooldown, instanceId, charges, healed);
    }
}
