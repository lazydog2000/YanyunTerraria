using System;
using System.IO;
using DrunkenTwinForms.Common.Systems;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common.Growth;

internal enum MysticAction : byte { Learn, Switch, Cycle, Equip, Cast }

/// <summary>Payloads for the shared world-scoped router. Enable together with Jingyuan.</summary>
public sealed class CombatMysticProtocol : ModSystem
{
    internal const byte Profile = 133, Action = 134, Snapshot = 135;
    internal static bool RoutingEnabled { get; set; }
    internal static ModKeybind CastKey { get; private set; }
    internal static ModKeybind SwitchKey { get; private set; }

    public override void Load()
    {
        if (Main.dedServ)
            return;
        CastKey = KeybindLoader.RegisterKeybind(Mod, "CombatMysticCast", "U");
        SwitchKey = KeybindLoader.RegisterKeybind(Mod, "CombatMysticSwitch", "I");
    }

    public override void Unload()
    {
        RoutingEnabled = false;
        CastKey = SwitchKey = null;
    }

    internal static bool SendProfile(CombatMysticPlayer state)
    {
        if (!RoutingEnabled || !JingyuanProtocol.RoutingEnabled)
            return false;
        using var packet = SharedEntryProtocol.BeginRequest(Profile);
        if (packet == null)
            return false;
        WriteLoadout(packet, state.Loadout);
        packet.Send();
        return true;
    }

    internal static bool SendAction(MysticAction action, int slot, CombatMystic art, Vector2 aim)
    {
        if (!RoutingEnabled || !JingyuanProtocol.RoutingEnabled)
            return false;
        using var packet = SharedEntryProtocol.BeginRequest(Action);
        if (packet == null)
            return false;

        var player = Main.LocalPlayer;
        if (action is MysticAction.Learn or MysticAction.Cast)
            NetMessage.SendData(MessageID.PlayerControls, number: player.whoAmI);
        packet.Write((byte)action);
        switch (action)
        {
            case MysticAction.Learn:
                if (player.inventory[slot].ModItem is not Content.Items.CombatMysticScroll scroll)
                    return false;
                player.GetModPlayer<SharedEntryPlayer>().TrackPendingItem(slot);
                packet.Write((byte)slot);
                packet.Write((byte)scroll.Art);
                break;
            case MysticAction.Equip:
                packet.Write((byte)slot);
                packet.Write((byte)art);
                break;
            case MysticAction.Cast:
                packet.Write(aim.X);
                packet.Write(aim.Y);
                break;
        }
        packet.Send();
        return true;
    }

    internal static bool SendSnapshot(CombatMysticPlayer state, MysticResult result, CombatMystic art)
    {
        int index = state.Player.whoAmI;
        if (!RoutingEnabled || !JingyuanProtocol.RoutingEnabled || BoundaryStoneTravelSystem.Instance.WorldSession == Guid.Empty
            || (uint)index >= Main.maxPlayers || Netplay.Clients[index] is not { State: >= 10 } client || !client.IsConnected())
            return false;
        using var packet = SharedEntryProtocol.Create(Snapshot);
        WriteLoadout(packet, state.Loadout);
        packet.Write((byte)result);
        packet.Write((byte)art);
        packet.Send(index);
        return true;
    }

    // The shared router checks frame bounds, socket, world token and replay sequence before applying.
    internal static Action<Player> ReadRequest(byte opcode, BinaryReader reader)
    {
        if (opcode == Profile && SharedEntryProtocol.ExactLength(reader, 5))
        {
            var loadout = ReadLoadout(reader);
            return loadout.IsValid() ? player => player.GetModPlayer<CombatMysticPlayer>().AcceptProfile(loadout) : null;
        }
        if (opcode != Action || !SharedEntryProtocol.Remaining(reader, 1))
            return null;
        var action = (MysticAction)reader.ReadByte();
        int slot = 0;
        CombatMystic art = CombatMystic.None;
        Vector2 aim = Vector2.Zero;
        switch (action)
        {
            case MysticAction.Switch or MysticAction.Cycle when SharedEntryProtocol.ExactLength(reader, 0):
                break;
            case MysticAction.Learn when SharedEntryProtocol.ExactLength(reader, 2):
                slot = reader.ReadByte();
                art = (CombatMystic)reader.ReadByte();
                if (slot >= 10 || !MysticRules.Known(art))
                    return null;
                break;
            case MysticAction.Equip when SharedEntryProtocol.ExactLength(reader, 2):
                slot = reader.ReadByte();
                art = (CombatMystic)reader.ReadByte();
                if (slot >= 2 || (art != CombatMystic.None && !MysticRules.Known(art)))
                    return null;
                break;
            case MysticAction.Cast when SharedEntryProtocol.ExactLength(reader, 8):
                aim = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                if (!MartialCombatMath.Finite(aim) || Math.Abs(aim.X) > 4096 || Math.Abs(aim.Y) > 4096)
                    return null;
                break;
            default:
                return null;
        }
        return player =>
        {
            if (action != MysticAction.Learn || player.inventory[slot].ModItem is Content.Items.CombatMysticScroll scroll
                && scroll.Art == art)
                player.GetModPlayer<CombatMysticPlayer>().ReceiveAction(action, slot, art, aim);
        };
    }

    internal static Action ReadSnapshot(BinaryReader reader)
    {
        if (!SharedEntryProtocol.ExactLength(reader, 7))
            return null;
        var loadout = ReadLoadout(reader);
        var result = (MysticResult)reader.ReadByte();
        var art = (CombatMystic)reader.ReadByte();
        return loadout.IsValid() && result <= MysticResult.Joining && (art == CombatMystic.None || MysticRules.Known(art))
            ? () => Main.LocalPlayer.GetModPlayer<CombatMysticPlayer>().ApplySnapshot(loadout, result, art) : null;
    }

    private static MysticLoadout ReadLoadout(BinaryReader reader) =>
        new(reader.ReadUInt16(), (CombatMystic)reader.ReadByte(), (CombatMystic)reader.ReadByte(), reader.ReadByte());

    private static void WriteLoadout(ModPacket packet, MysticLoadout loadout)
    {
        packet.Write(loadout.Ranks);
        packet.Write((byte)loadout.First);
        packet.Write((byte)loadout.Second);
        packet.Write(loadout.Selected);
    }
}
