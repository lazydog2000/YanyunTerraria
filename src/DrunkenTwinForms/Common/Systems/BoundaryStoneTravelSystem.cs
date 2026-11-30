using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Content.NPCs.Bosses;
using DrunkenTwinForms.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common.Systems;

/// <summary>A lit stone's top-left tile and its entity ID in the current world session.</summary>
public readonly record struct BoundaryStoneReference(Point16 Tile, int Id)
{
    internal void Write(BinaryWriter writer)
    {
        writer.Write(Tile.X);
        writer.Write(Tile.Y);
        writer.Write(Id);
    }

    internal static BoundaryStoneReference Read(BinaryReader reader) =>
        new(new Point16(reader.ReadInt16(), reader.ReadInt16()), reader.ReadInt32());
}

public enum BoundaryStoneResult : byte
{
    InvalidStone,
    OutOfReach,
    BossActive,
    UnsafeArrival,
    SameStone,
    Lit,
    Travelled,
    Rested,
    NoReturnStone
}

internal enum BoundaryAction : byte
{
    Return = 0, Challenge = 1, Retry = 2,
    RampartChallenge = 3, RampartRetry = 4,
    RimeChallenge = 5, RimeRetry = 6,
    ShaleveilChallenge = 7, ShaleveilRetry = 8,
    BreakwaterChallenge = 9, BreakwaterRetry = 10,
    ShadowPuppetTrial = 11, RampartTrial = 12, RimeTrial = 13, ShaleveilTrial = 14, BreakwaterTrial = 15
}

public sealed class BoundaryStoneTravelSystem : ModSystem
{
    internal const string Text = "Mods.DrunkenTwinForms.BoundaryTravel.";
    private const int SnapshotBatchSize = 512;
    private Dictionary<Point16, int> litStones = new();
    private Dictionary<Point16, int> pendingSnapshot;

    internal static BoundaryStoneTravelSystem Instance => ModContent.GetInstance<BoundaryStoneTravelSystem>();
    internal Guid WorldSession { get; private set; }
    internal int LitCount => litStones.Count;
    internal bool HasSnapshot { get; private set; }

    /// <summary>Runs on the authority after validating the player, lit source and current boss state.</summary>
    public static event Action<Player> RestCompleted;

    public override void Load() => BoundaryStoneSystem.ActivationRequested += SendActivation;

    public override void Unload()
    {
        BoundaryStoneSystem.ActivationRequested -= SendActivation;
        RestCompleted = null;
    }

    public override void ClearWorld()
    {
        WorldSession = Main.netMode == NetmodeID.MultiplayerClient ? Guid.Empty : Guid.NewGuid();
        litStones = new();
        pendingSnapshot = null;
        HasSnapshot = false;
    }

    public override void NetSend(BinaryWriter writer) => writer.Write(WorldSession.ToByteArray());

    public override void NetReceive(BinaryReader reader)
    {
        var world = new Guid(reader.ReadBytes(16));
        if (WorldSession == world)
            return;
        litStones = new();
        pendingSnapshot = null;
        HasSnapshot = false;
        WorldSession = world;
    }

    public override void PostUpdateWorld()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient && Main.GameUpdateCount % 15 == 0)
            RefreshStones();
    }

    private void RefreshStones()
    {
        var current = new Dictionary<Point16, int>();
        foreach (var (tile, entity) in TileEntity.ByPosition)
        {
            if (entity is BoundaryStoneEntity { IsLit: true } stone && stone.IsTileValidForEntity(tile.X, tile.Y))
                current.Add(tile, stone.ID);
        }

        bool changed = current.Count != litStones.Count;
        if (!changed)
        {
            foreach (var (tile, id) in current)
            {
                if (!litStones.TryGetValue(tile, out int previous) || previous != id)
                {
                    changed = true;
                    break;
                }
            }
        }
        if (!changed)
            return;
        litStones = current;
        if (Main.netMode == NetmodeID.Server)
            SendSnapshot(-1);
    }

    internal IEnumerable<BoundaryStoneReference> LitStones()
    {
        foreach (var (tile, id) in litStones)
            yield return new BoundaryStoneReference(tile, id);
    }

    internal BoundaryStoneReference? NearbyStone(Player player)
    {
        BoundaryStoneReference? nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (var stone in LitStones())
        {
            if (!WithinReach(player, stone.Tile))
                continue;
            float distance = Vector2.DistanceSquared(player.Center, stone.Tile.ToWorldCoordinates(24, 40));
            if (distance < nearestDistance)
            {
                nearest = stone;
                nearestDistance = distance;
            }
        }
        return nearest;
    }

    internal static bool WithinReach(Player player, Point16 tile)
    {
        for (int x = tile.X; x < tile.X + BoundaryStoneTile.Width; x++)
        for (int y = tile.Y; y < tile.Y + BoundaryStoneTile.Height; y++)
        {
            if (player.IsInTileInteractionRange(x, y, TileReachCheckSettings.Simple))
                return true;
        }
        return false;
    }

    internal static bool ValidStone(BoundaryStoneReference reference) =>
        BoundaryStoneEntity.TryGetAt(reference.Tile.X, reference.Tile.Y, out var stone)
        && stone.Position == reference.Tile && stone.ID == reference.Id && stone.IsLit
        && stone.IsTileValidForEntity(reference.Tile.X, reference.Tile.Y);

    public static bool HasActiveBoss()
    {
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.life > 0 && (npc.boss || NPCID.Sets.ShouldBeCountedAsBoss[npc.type]
                || BossPostureSystem.IsRegistered(npc)))
                return true;
        }
        return false;
    }

    private static BoundaryStoneResult? RestOrTravelDenied(Player player, BoundaryStoneReference source)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || player is not { active: true, dead: false, ghost: false }
            || !ValidStone(source))
            return BoundaryStoneResult.InvalidStone;
        if (!WithinReach(player, source.Tile))
            return BoundaryStoneResult.OutOfReach;
        return HasActiveBoss() ? BoundaryStoneResult.BossActive : null;
    }

    public static BoundaryStoneResult TryRest(Player player, BoundaryStoneReference source)
    {
        if (RestOrTravelDenied(player, source) is { } rejected)
            return rejected;
        player.GetModPlayer<SharedEntryPlayer>().LastRest = source;
        ApplyRestVitals(player, player.statLifeMax2, player.statManaMax2);
        if (Main.netMode == NetmodeID.Server)
        {
            NetMessage.SendData(MessageID.PlayerLifeMana, -1, player.whoAmI, number: player.whoAmI);
            NetMessage.SendData(MessageID.PlayerMana, -1, player.whoAmI, number: player.whoAmI);
            NetMessage.SendData(MessageID.PlayerBuffs, -1, player.whoAmI, number: player.whoAmI);
            using var packet = SharedEntryProtocol.BeginOwnerResponse(SharedEntryProtocol.RestVitals, player);
            if (packet != null)
            {
                packet.Write(player.statLife);
                packet.Write(player.statMana);
                packet.Send(player.whoAmI);
            }
        }
        RestCompleted?.Invoke(player);
        return BoundaryStoneResult.Rested;
    }

    private static readonly int[] RestDebuffs =
    {
        BuffID.Poisoned, BuffID.Venom, BuffID.OnFire, BuffID.OnFire3, BuffID.Frostburn, BuffID.Frostburn2,
        BuffID.Bleeding, BuffID.Darkness, BuffID.Blackout, BuffID.Confused, BuffID.Slow, BuffID.Weak,
        BuffID.BrokenArmor, BuffID.CursedInferno, BuffID.Ichor, BuffID.Chilled, BuffID.Burning
    };

    private static void ApplyRestVitals(Player player, int life, int mana)
    {
        if (!MartialCombatMath.Available(player))
            return;
        player.statLife = Math.Max(player.statLife, life);
        player.statMana = Math.Max(player.statMana, mana);
        foreach (int debuff in RestDebuffs)
            player.ClearBuff(debuff);
    }

    internal static Action ReadRestVitals(BinaryReader reader)
    {
        if (!SharedEntryProtocol.ExactLength(reader, 8))
            return null;
        int life = reader.ReadInt32(), mana = reader.ReadInt32();
        return life > 0 && mana >= 0 ? () => ApplyRestVitals(Main.LocalPlayer, life, mana) : null;
    }

    public static BoundaryStoneResult TryTravel(Player player, BoundaryStoneReference source, BoundaryStoneReference target)
    {
        if (RestOrTravelDenied(player, source) is { } rejected)
            return rejected;
        if (!ValidStone(target))
            return BoundaryStoneResult.InvalidStone;
        if (target == source)
            return BoundaryStoneResult.SameStone;
        return Arrive(player, target);
    }

    internal static BoundaryStoneResult TryReturn(Player player)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || player is not { active: true, dead: false, ghost: false })
            return BoundaryStoneResult.InvalidStone;
        if (HasActiveBoss())
            return BoundaryStoneResult.BossActive;
        if (player.GetModPlayer<SharedEntryPlayer>().LastRest is not { } target || !ValidStone(target))
            return BoundaryStoneResult.NoReturnStone;
        return WithinReach(player, target.Tile) ? BoundaryStoneResult.SameStone : Arrive(player, target);
    }

    private static BoundaryStoneResult Arrive(Player player, BoundaryStoneReference target)
    {
        if (!TryFindArrival(player, target.Tile, out Vector2 arrival))
            return BoundaryStoneResult.UnsafeArrival;
        if (Main.netMode == NetmodeID.Server && Netplay.Clients[player.whoAmI] is { IsActive: true })
            RemoteClient.CheckSection(player.whoAmI, arrival);
        player.RemoveAllGrapplingHooks();
        player.velocity = Vector2.Zero;
        player.Teleport(arrival, TeleportationStyleID.TeleportationPylon);
        player.fallStart = (int)(player.position.Y / 16f);
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.TeleportEntity, number: 0, number2: player.whoAmI,
                number3: arrival.X, number4: arrival.Y, number5: TeleportationStyleID.TeleportationPylon);
        return BoundaryStoneResult.Travelled;
    }

    private static bool TryFindArrival(Player player, Point16 tile, out Vector2 arrival)
    {
        int baseY = tile.Y + BoundaryStoneTile.Height;
        for (int offset = 2; offset <= 8; offset++)
        for (int side = -1; side <= 1; side += 2)
        for (int groundY = baseY - 2; groundY <= baseY + 3; groundY++)
        {
            int x = side < 0 ? tile.X - offset : tile.X + BoundaryStoneTile.Width - 1 + offset;
            Vector2 candidate = new(x * 16 + 8 - player.width / 2f, groundY * 16 - player.height);
            int left = (int)Math.Floor(candidate.X / 16);
            int right = (int)Math.Floor((candidate.X + player.width - 1) / 16);
            int top = (int)Math.Floor(candidate.Y / 16);
            if (!WorldGen.InWorld(left, top, 5) || !WorldGen.InWorld(right, groundY, 5)
                || Collision.SolidCollision(candidate, player.width, player.height)
                || !SafeFootprint(left, right, top, groundY))
                continue;
            arrival = candidate;
            return true;
        }
        arrival = default;
        return false;
    }

    private static bool SafeFootprint(int left, int right, int top, int ground)
    {
        for (int x = left; x <= right; x++)
        {
            if (!WorldGen.SolidTile(x, ground))
                return false;
            for (int y = top; y <= ground; y++)
            {
                Tile tile = Main.tile[x, y];
                if (tile.LiquidAmount > 0 || tile.HasUnactuatedTile && (TileID.Sets.TouchDamageHot[tile.TileType]
                    || TileID.Sets.TouchDamageImmediate[tile.TileType] > 0))
                    return false;
            }
        }
        return true;
    }

    internal void Request(Player player, BoundaryStoneReference source, BoundaryStoneReference? target)
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            Show(target is { } stone ? TryTravel(player, source, stone) : TryRest(player, source));
            return;
        }
        using var packet = SharedEntryProtocol.BeginRequest(target.HasValue ? SharedEntryProtocol.Travel : SharedEntryProtocol.Rest);
        if (packet == null)
            return;
        if (!target.HasValue)
            NetMessage.SendData(MessageID.PlayerControls, number: player.whoAmI);
        source.Write(packet);
        if (target is { } destination)
            destination.Write(packet);
        packet.Send();
    }

    internal static void RequestAction(Player player, BoundaryAction action)
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            ExecuteAction(player, action);
            return;
        }
        using var packet = SharedEntryProtocol.BeginRequest(SharedEntryProtocol.BoundaryAction);
        if (packet == null)
            return;
        packet.Write((byte)action);
        packet.Send();
    }

    internal static Action<Player> ReadAction(BinaryReader reader)
    {
        if (!SharedEntryProtocol.ExactLength(reader, 1))
            return null;
        var action = (BoundaryAction)reader.ReadByte();
        return Enum.IsDefined(action) ? player => ExecuteAction(player, action) : null;
    }

    private static void ExecuteAction(Player player, BoundaryAction action)
    {
        if (action == BoundaryAction.Return)
        {
            BoundaryStoneResult result = TryReturn(player);
            if (Main.netMode == NetmodeID.Server)
                SendResult(player, result);
            else
                Show(result);
        }
        else if (action is BoundaryAction.RampartChallenge or BoundaryAction.RampartRetry)
            RampartWardenEncounter.RequestChallenge(player, retry: action == BoundaryAction.RampartRetry);
        else if (action is BoundaryAction.RimeChallenge or BoundaryAction.RimeRetry)
            RimeArbiterEncounter.RequestChallenge(player, retry: action == BoundaryAction.RimeRetry);
        else if (action is BoundaryAction.ShaleveilChallenge or BoundaryAction.ShaleveilRetry)
            ShaleveilWardenEncounter.RequestChallenge(player, retry: action == BoundaryAction.ShaleveilRetry);
        else if (action is BoundaryAction.Challenge or BoundaryAction.Retry)
            ShadowPuppetEncounter.RequestChallenge(player, retry: action == BoundaryAction.Retry);
        else if (action is BoundaryAction.BreakwaterChallenge or BoundaryAction.BreakwaterRetry)
            BreakwaterHelmsmithEncounter.RequestChallenge(player, retry: action == BoundaryAction.BreakwaterRetry);
        else if (action is >= BoundaryAction.ShadowPuppetTrial and <= BoundaryAction.BreakwaterTrial)
            WardenTrials.Request(player, (TrialWarden)(action - BoundaryAction.ShadowPuppetTrial));
    }

    private static void SendActivation(Point16 tile)
    {
        using var packet = SharedEntryProtocol.BeginRequest(SharedEntryProtocol.Activate);
        if (packet == null)
            return;
        packet.Write(tile.X);
        packet.Write(tile.Y);
        packet.Send();
    }

    internal void Activate(Player player, Point16 tile)
    {
        BoundaryStoneActivation activation = BoundaryStoneSystem.TryActivate(player, tile.X, tile.Y);
        if (activation is BoundaryStoneActivation.Lit or BoundaryStoneActivation.FirstBiomeDiscovery)
            RefreshStones();
        else
            SendResult(player, activation == BoundaryStoneActivation.AlreadyLit
                ? BoundaryStoneResult.Lit : BoundaryStoneResult.InvalidStone);
    }

    internal void SendCatalog(Player player)
    {
        RefreshStones();
        SendSnapshot(player.whoAmI);
    }

    internal static void SendResult(Player player, BoundaryStoneResult result)
    {
        using var packet = SharedEntryProtocol.BeginOwnerResponse(SharedEntryProtocol.StoneResult, player);
        if (packet == null)
            return;
        packet.Write((byte)result);
        packet.Send(player.whoAmI);
    }

    private void SendSnapshot(int client)
    {
        using var entries = litStones.GetEnumerator();
        int sent = 0;
        do
        {
            int count = Math.Min(litStones.Count - sent, SnapshotBatchSize);
            using var packet = SharedEntryProtocol.Create(SharedEntryProtocol.StoneCatalog);
            packet.Write(sent == 0);
            packet.Write(sent + count == litStones.Count);
            packet.Write((ushort)count);
            for (int i = 0; i < count && entries.MoveNext(); i++)
                new BoundaryStoneReference(entries.Current.Key, entries.Current.Value).Write(packet);
            packet.Send(client);
            sent += count;
        } while (sent < litStones.Count);
    }

    internal Action ReadSnapshot(BinaryReader reader)
    {
        if (!SharedEntryProtocol.Remaining(reader, 4))
            return null;
        bool first = reader.ReadBoolean();
        bool last = reader.ReadBoolean();
        int count = reader.ReadUInt16();
        if (count > SnapshotBatchSize || !SharedEntryProtocol.ExactLength(reader, count * 8))
            return null;
        var entries = new BoundaryStoneReference[count];
        for (int i = 0; i < count; i++)
            entries[i] = BoundaryStoneReference.Read(reader);
        return () => ApplySnapshot(first, last, entries);
    }

    private void ApplySnapshot(bool first, bool last, BoundaryStoneReference[] entries)
    {
        if (first)
            pendingSnapshot = new();
        if (pendingSnapshot == null)
            return;
        foreach (var stone in entries)
            pendingSnapshot[stone.Tile] = stone.Id;
        if (last)
        {
            litStones = pendingSnapshot;
            pendingSnapshot = null;
            HasSnapshot = true;
        }
    }

    internal static void Show(BoundaryStoneResult result)
    {
        if (result == BoundaryStoneResult.Travelled && Main.netMode == NetmodeID.MultiplayerClient)
        {
            Main.LocalPlayer.velocity = Vector2.Zero;
            Main.LocalPlayer.fallStart = (int)(Main.LocalPlayer.position.Y / 16f);
        }
        if (Enum.IsDefined(result))
            Main.NewText(Terraria.Localization.Language.GetTextValue(Text + result), new Color(146, 228, 197));
    }
}
