using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Common.Systems;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using GameMod = global::DrunkenTwinForms.DrunkenTwinForms;

namespace DrunkenTwinForms.Common;

internal static class SharedEntryProtocol
{
    // Version 1. Every message carries the ephemeral world-session GUID. Client requests also
    // carry a strictly increasing sequence in their connection. All positions are tile coordinates,
    // except the aim vector passed through to the existing V action.
    private const byte Version = 1;
    internal const byte Activate = 110, CatalogRequest = 111, Travel = 112, Rest = 113, Parry = 114;
    internal const byte StoneCatalog = 115, StoneResult = 116, PostureState = 117;
    internal const byte BoundaryAction = 140, RestVitals = 141;
    internal const byte LastOpcode = WardenTrials.ResultOpcode;
    [ThreadStatic]
    private static int frameEnd;

    // tModLoader passes its entire connection buffer to HandlePacket and checks consumption
    // afterwards. Capture the engine's current frame end before reading any custom payload.
    internal static void WithPacketBounds(On_MessageBuffer.orig_GetData original, MessageBuffer buffer,
        int start, int length, out int messageType)
    {
        if (length <= 0 || buffer.readBuffer[start] != MessageID.ModPacket)
        {
            original(buffer, start, length, out messageType);
            return;
        }
        int previousEnd = frameEnd;
        frameEnd = start + length;
        try
        {
            original(buffer, start, length, out messageType);
        }
        finally
        {
            frameEnd = previousEnd;
        }
    }

    internal static ModPacket Create(byte opcode)
    {
        var packet = ModContent.GetInstance<GameMod>().GetPacket();
        packet.Write(opcode);
        packet.Write(Version);
        packet.Write(BoundaryStoneTravelSystem.Instance.WorldSession.ToByteArray());
        return packet;
    }

    internal static ModPacket BeginRequest(byte opcode)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient || BoundaryStoneTravelSystem.Instance.WorldSession == Guid.Empty)
            return null;
        var packet = Create(opcode);
        packet.Write(Main.LocalPlayer.GetModPlayer<SharedEntryPlayer>().NextSequence());
        return packet;
    }

    internal static ModPacket BeginOwnerResponse(byte opcode, Player player)
    {
        int index = player.whoAmI;
        return Main.netMode == NetmodeID.Server && BoundaryStoneTravelSystem.Instance.WorldSession != Guid.Empty
            && (uint)index < Main.maxPlayers && Netplay.Clients[index] is { State: >= 10 } client && client.IsConnected()
            ? Create(opcode) : null;
    }

    private static long End(BinaryReader reader) =>
        frameEnd == 0 ? reader.BaseStream.Length : Math.Min(frameEnd, reader.BaseStream.Length);

    internal static bool Remaining(BinaryReader reader, int count) => End(reader) - reader.BaseStream.Position >= count;
    internal static bool ExactLength(BinaryReader reader, int count) => End(reader) - reader.BaseStream.Position == count;

    internal static void Receive(byte opcode, BinaryReader reader, int sender)
    {
        try
        {
            ReadFrame(opcode, reader, sender);
        }
        finally
        {
            reader.BaseStream.Position = End(reader);
        }
    }

    private static void ReadFrame(byte opcode, BinaryReader reader, int sender)
    {
        int mode = Main.netMode;
        bool request = opcode is <= Parry or JingyuanProtocol.Profile or JingyuanProtocol.Drink
            or WindSenseProtocol.Request or MedicineBoxProtocol.Request or InnerWayProtocol.Profile or InnerWayProtocol.Action
            or CombatMysticProtocol.Profile or CombatMysticProtocol.Action or ExplorationProtocol.Request or BoundaryAction
            or TuningProtocol.Profile or TuningProtocol.Action or DustDartPlayer.SnapRequest;
        if ((request ? mode != NetmodeID.Server : mode != NetmodeID.MultiplayerClient) || !Remaining(reader, 17)
            || reader.ReadByte() != Version)
            return;
        var world = new Guid(reader.ReadBytes(16));
        if (world == Guid.Empty || world != BoundaryStoneTravelSystem.Instance.WorldSession)
            return;
        if (request)
            ReceiveRequest(opcode, reader, sender, world);
        else
            ReceiveResponse(opcode, reader, world);
    }

    private static void ReceiveRequest(byte opcode, BinaryReader reader, int sender, Guid world)
    {
        if ((uint)sender >= Main.maxPlayers || Netplay.Clients[sender] is not { IsActive: true } client
            || !client.IsConnected() || !Remaining(reader, sizeof(uint)))
            return;
        var socket = client.Socket;
        uint sequence = reader.ReadUInt32();
        Action<Player> apply = ReadRequest(opcode, reader);
        if (apply == null)
            return;
        Main.QueueMainThreadAction(() =>
        {
            if (Main.netMode != NetmodeID.Server || world != BoundaryStoneTravelSystem.Instance.WorldSession
                || !client.IsActive || client.State < 10 || client.Socket != socket || !client.IsConnected()
                || Main.player[sender] is not { active: true } player)
                return;
            var session = player.GetModPlayer<SharedEntryPlayer>();
            if (!session.Accept(sequence) || (opcode == CatalogRequest && !session.CanSendCatalog())
                || (opcode is not (CatalogRequest or JingyuanProtocol.Profile or MedicineBoxProtocol.Request
                    or InnerWayProtocol.Profile or CombatMysticProtocol.Profile or TuningProtocol.Profile)
                    && (player.dead || player.ghost)))
                return;
            apply(player);
        });
    }

    internal static Action<Player> ReadRequest(byte opcode, BinaryReader reader)
    {
        switch (opcode)
        {
            case CatalogRequest when ExactLength(reader, 0):
                return player => BoundaryStoneTravelSystem.Instance.SendCatalog(player);
            case Activate when ExactLength(reader, 4):
                var tile = new Point16(reader.ReadInt16(), reader.ReadInt16());
                return player => BoundaryStoneTravelSystem.Instance.Activate(player, tile);
            case Rest when ExactLength(reader, 8):
                var source = BoundaryStoneReference.Read(reader);
                return player => BoundaryStoneTravelSystem.SendResult(player, BoundaryStoneTravelSystem.TryRest(player, source));
            case Travel when ExactLength(reader, 16):
                var from = BoundaryStoneReference.Read(reader);
                var to = BoundaryStoneReference.Read(reader);
                return player => BoundaryStoneTravelSystem.SendResult(player, BoundaryStoneTravelSystem.TryTravel(player, from, to));
            case Parry when ExactLength(reader, 29):
                ulong encounter = reader.ReadUInt64();
                ulong attack = reader.ReadUInt64();
                int slot = reader.ReadByte();
                int item = reader.ReadInt32();
                var aim = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                if (encounter != 0 && attack != 0 && slot < 59 && MartialCombatMath.Finite(aim))
                    return player => player.GetModPlayer<MartialCombatPlayer>().ReceivePosturePress(encounter, attack, slot, item, aim);
                break;
            case JingyuanProtocol.Profile or JingyuanProtocol.Drink:
                return JingyuanProtocol.ReadRequest(opcode, reader);
            case WindSenseProtocol.Request:
                return WindSenseProtocol.ReadRequest(reader);
            case DustDartPlayer.SnapRequest:
                return DustDartPlayer.ReadSnap(reader);
            case MedicineBoxProtocol.Request:
                return MedicineBoxProtocol.ReadRequest(reader);
            case InnerWayProtocol.Profile:
                return InnerWayProtocol.ReadProfile(reader);
            case InnerWayProtocol.Action:
                return InnerWayProtocol.ReadAction(reader, DustJournalSystem.CanManageInnerWays, InnerWayProtocol.SendResult);
            case CombatMysticProtocol.Profile or CombatMysticProtocol.Action:
                return CombatMysticProtocol.ReadRequest(opcode, reader);
            case ExplorationProtocol.Request:
                return ExplorationProtocol.ReadRequest(reader);
            case BoundaryAction:
                return BoundaryStoneTravelSystem.ReadAction(reader);
            case TuningProtocol.Profile or TuningProtocol.Action:
                return TuningProtocol.ReadRequest(opcode, reader);
        }
        return null;
    }

    private static void ReceiveResponse(byte opcode, BinaryReader reader, Guid world)
    {
        Action apply = null;
        switch (opcode)
        {
            case StoneCatalog:
                apply = BoundaryStoneTravelSystem.Instance.ReadSnapshot(reader);
                break;
            case StoneResult when ExactLength(reader, 1):
                var result = (BoundaryStoneResult)reader.ReadByte();
                apply = () => BoundaryStoneTravelSystem.Show(result);
                break;
            case PostureState when ExactLength(reader, 19):
                var posture = new BossPostureDisplay(reader.ReadUInt64(), reader.ReadUInt64(), reader.ReadByte(),
                    (Combat.PostureCue)reader.ReadByte(), reader.ReadBoolean());
                if (posture.Qi <= Combat.BossPosture.MaxQi && (byte)posture.Cue <= (byte)Combat.PostureCue.Gold)
                    apply = () => BossPostureSystem.Instance.ApplyDisplay(posture);
                break;
            case JingyuanProtocol.Snapshot:
                apply = JingyuanProtocol.ReadSnapshot(reader);
                break;
            case WindSenseProtocol.Snapshot:
                apply = WindSenseProtocol.ReadSnapshot(reader);
                break;
            case MedicineBoxProtocol.Result:
                apply = MedicineBoxProtocol.ReadResult(reader);
                break;
            case GrowthItemReceipt.Opcode:
                apply = GrowthItemReceipt.Read(reader);
                break;
            case GrowthItemReceipt.Payment:
                apply = GrowthItemReceipt.Read(reader, payment: true);
                break;
            case InnerWayProtocol.Snapshot:
                apply = InnerWayProtocol.ReadSnapshot(reader);
                break;
            case InnerWayProtocol.Result:
                apply = InnerWayProtocol.ReadResult(reader);
                break;
            case CombatMysticProtocol.Snapshot:
                apply = CombatMysticProtocol.ReadSnapshot(reader);
                break;
            case ExplorationProtocol.Snapshot:
                apply = ExplorationProtocol.ReadSnapshot(reader);
                break;
            case RestVitals:
                apply = BoundaryStoneTravelSystem.ReadRestVitals(reader);
                break;
            case WardenTrials.ResultOpcode:
                apply = WardenTrials.ReadResult(reader);
                break;
            case TuningProtocol.Realm or TuningProtocol.Result or TuningProtocol.Identity:
                apply = TuningProtocol.ReadResponse(opcode, reader);
                break;
        }
        if (apply != null)
        {
            Player owner = Main.LocalPlayer;
            var socket = Netplay.Connection.Socket;
            Main.QueueMainThreadAction(() =>
            {
                if (Main.netMode == NetmodeID.MultiplayerClient && world == BoundaryStoneTravelSystem.Instance.WorldSession
                    && Main.LocalPlayer == owner && Netplay.Connection.Socket == socket)
                    apply();
            });
        }
    }
}

public sealed class SharedEntryPlayer : ModPlayer
{
    private readonly Dictionary<(int Slot, int Type), Item> pendingItems = new();
    private uint sequence;
    private uint lastAccepted;
    private ulong nextCatalogTick;
    private int catalogRetry;
    internal BoundaryStoneReference? LastRest { get; set; }
    internal BoundaryStoneReference? FailedChallenge { get; set; }
    internal object ConnectionToken { get; private set; } = new();

    internal uint NextSequence() => ++sequence;

    internal void TrackPendingItem(int slot) => pendingItems[(slot, Player.inventory[slot].type)] = Player.inventory[slot];

    internal Item TakePendingItem(int slot, int type) =>
        pendingItems.Remove((slot, type), out var item) ? item : null;

    internal Item PendingItem(int slot, int type) => pendingItems.GetValueOrDefault((slot, type));

    internal bool Accept(uint value)
    {
        if (value <= lastAccepted)
            return false;
        lastAccepted = value;
        return true;
    }

    internal bool CanSendCatalog()
    {
        if (Main.GameUpdateCount < nextCatalogTick)
            return false;
        nextCatalogTick = Main.GameUpdateCount + 60;
        return true;
    }

    public override void OnEnterWorld()
    {
        sequence = lastAccepted = 0;
        catalogRetry = 0;
        pendingItems.Clear();
        LastRest = FailedChallenge = null;
        ConnectionToken = new();
    }

    public override void PostUpdate()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient || Player.whoAmI != Main.myPlayer
            || BoundaryStoneTravelSystem.Instance.HasSnapshot || catalogRetry-- > 0)
            return;
        catalogRetry = 120;
        using var packet = SharedEntryProtocol.BeginRequest(SharedEntryProtocol.CatalogRequest);
        packet?.Send();
    }

    public override void PlayerDisconnect()
    {
        lastAccepted = 0;
        nextCatalogTick = 0;
        pendingItems.Clear();
        LastRest = FailedChallenge = null;
        ConnectionToken = new();
        BossPostureSystem.Instance.ForgetPlayer(Player.whoAmI);
    }
}
