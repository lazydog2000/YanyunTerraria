using System;
using System.IO;
using System.Runtime.CompilerServices;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Content.NPCs.Bosses;

public sealed class RimeArbiterEncounter : ModSystem
{
    internal const int RequiredStage = 4;
    internal const string Text = "Mods.DrunkenTwinForms.RimeArbiter.";
    private const string VictoryTag = "firstVictory";
    private static readonly Color MessageColor = new(139, 207, 232);
    private readonly ConditionalWeakTable<object, RetryStone> failedStones = new();
    private sealed record RetryStone(BoundaryStoneReference Source);

    public bool FirstVictory { get; private set; }

    public override void ClearWorld()
    {
        FirstVictory = false;
        failedStones.Clear();
    }

    public override void SaveWorldData(TagCompound tag)
    {
        if (FirstVictory)
            tag[VictoryTag] = true;
    }

    public override void LoadWorldData(TagCompound tag) => FirstVictory = tag.GetBool(VictoryTag);
    public override void NetSend(BinaryWriter writer) => writer.Write(FirstVictory);
    public override void NetReceive(BinaryReader reader) => FirstVictory = reader.ReadBoolean();

    internal static void RequestChallenge(Player player, bool retry, bool trial = false)
    {
        if (!MartialCombatMath.Authority || (uint)player.whoAmI >= Main.maxPlayers
            || !ReferenceEquals(Main.player[player.whoAmI], player) || !MartialCombatMath.Available(player)
            || player.CCed || player.noItems || BoundaryStoneTravelSystem.Instance.WorldSession == Guid.Empty)
            return;

        if (DustProgression.Stage < RequiredStage)
        {
            Tell(player, "StageRequired");
            return;
        }
        if (BoundaryStoneTravelSystem.HasActiveBoss())
        {
            Tell(player, "BossActive");
            return;
        }
        if (!TryFindVenue(player, retry, out var source, out string error))
        {
            Tell(player, error);
            return;
        }
        if (!TryFindSpawn(source.Tile, player.Center.X, out var anchor, out var spawn))
        {
            Tell(player, "ClearSpace");
            return;
        }

        int slot = NPC.NewNPC(player.GetSource_FromThis(), (int)spawn.X, (int)spawn.Y,
            ModContent.NPCType<RimeArbiterBoss>(), Target: player.whoAmI, ai0: anchor.X, ai1: anchor.Y);
        if ((uint)slot >= Main.maxNPCs || Main.npc[slot].ModNPC is not RimeArbiterBoss boss)
        {
            Tell(player, "ClearSpace");
            return;
        }
        boss.SetChallengeSource(source, player);
        if (trial)
            WardenTrials.Begin(TrialWarden.RimeArbiter, boss.NPC, player, boss.InArena, boss.Withdraw);
        ModContent.GetInstance<RimeArbiterEncounter>().ClearRetries(source);
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, number: slot);
        Tell(player, "Started");
    }

    private static bool TryFindVenue(Player player, bool retry, out BoundaryStoneReference source, out string error)
    {
        var world = ModContent.GetInstance<RimeArbiterEncounter>();
        var session = player.GetModPlayer<SharedEntryPlayer>();
        source = default;
        error = retry ? "NoRetry" : "Venue";
        if (retry)
        {
            if (!world.failedStones.TryGetValue(session.ConnectionToken, out var retryStone))
                return false;
            source = retryStone.Source;
            if (BoundaryStoneTravelSystem.ValidStone(source)
                && BoundaryStoneTravelSystem.WithinReach(player, source.Tile) && IsVenue(source.Tile))
                return true;
            error = "RetryVenue";
            return false;
        }

        float nearest = float.MaxValue;
        foreach (var entity in TileEntity.ByPosition.Values)
        {
            if (entity is not BoundaryStoneEntity { IsLit: true } stone)
                continue;
            Point16 tile = stone.Position;
            float distance = Vector2.DistanceSquared(player.Center, tile.ToWorldCoordinates(24, 40));
            if (distance >= nearest || !BoundaryStoneTravelSystem.WithinReach(player, tile)
                || !stone.IsTileValidForEntity(tile.X, tile.Y) || !IsVenue(tile))
                continue;
            source = new BoundaryStoneReference(tile, stone.ID);
            nearest = distance;
        }
        return nearest < float.MaxValue;
    }

    private static bool IsVenue(Point16 tile)
    {
        var biome = BoundaryStoneSystem.ClassifyBiome(tile.X + 1, tile.Y + 2);
        return biome == BoundaryStoneBiome.Snow || (!Main.dayTime && biome == BoundaryStoneBiome.Forest);
    }

    private static bool TryFindSpawn(Point16 tile, float playerX, out Vector2 anchor, out Vector2 spawn)
    {
        anchor = tile.ToWorldCoordinates(24, BoundaryStoneTile.Height * 16);
        int facing = playerX <= anchor.X ? 1 : -1;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            int side = attempt == 0 ? facing : -facing;
            Vector2 start = anchor + new Vector2(side * 104, -48);
            if (!TryGround(start, out var ground) || !WorldGen.InWorld((int)ground.X / 16, (int)ground.Y / 16, 5)
                || Collision.SolidCollision(ground - new Vector2(28, 54), 56, 52)
                || !Collision.CanHitLine(anchor - new Vector2(0, 48), 1, 1, ground - new Vector2(0, 35), 1, 1))
                continue;
            spawn = ground - new Vector2(0, 2);
            return true;
        }
        spawn = default;
        return false;
    }

    internal static bool TryGround(Vector2 start, out Vector2 ground)
    {
        Point tile = start.ToTileCoordinates();
        for (int y = tile.Y; y <= tile.Y + 12 && WorldGen.InWorld(tile.X, y, 5); y++)
        {
            Tile floor = Main.tile[tile.X, y];
            if (floor.HasUnactuatedTile && Main.tileSolid[floor.TileType])
            {
                ground = new Vector2((int)start.X, y * 16 + (floor.IsHalfBlock ? 8 : 0));
                return true;
            }
        }
        ground = default;
        return false;
    }

    private void ClearRetries(BoundaryStoneReference source)
    {
        foreach (var entry in failedStones)
        {
            if (entry.Value.Source == source)
                failedStones.Remove(entry.Key);
        }
    }

    internal void RecordFailure(Player player, BoundaryStoneReference source)
    {
        var token = player.GetModPlayer<SharedEntryPlayer>().ConnectionToken;
        failedStones.Remove(token);
        failedStones.Add(token, new RetryStone(source));
        Tell(player, "RetryReady");
    }

    internal void RewardFirstVictory(NPC boss)
    {
        if (!MartialCombatMath.Authority || FirstVictory)
            return;

        FirstVictory = true;
        Item.NewItem(boss.GetSource_Loot(), boss.Hitbox, ModContent.ItemType<YishuiGe>());
        Item.NewItem(boss.GetSource_Loot(), boss.Hitbox, ModContent.ItemType<SishiWuchang>());
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.WorldData);
    }

    internal static void Tell(Player player, string key)
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
            Main.NewText(Language.GetTextValue(Text + key), MessageColor);
        else if (Netplay.Clients[player.whoAmI] is { IsActive: true } client && client.IsConnected())
            ChatHelper.SendChatMessageToClient(NetworkText.FromKey(Text + key), MessageColor, player.whoAmI);
    }
}
