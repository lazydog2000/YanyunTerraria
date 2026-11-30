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

public sealed class ShaleveilWardenEncounter : ModSystem
{
    internal const int RequiredStage = 6;
    internal const string Text = "Mods.DrunkenTwinForms.ShaleveilWarden.";
    private const string VictoryTag = "firstVictory";
    private static readonly Color MessageColor = new(232, 191, 116);
    private readonly ConditionalWeakTable<object, RetryStone> retries = new();

    private sealed record RetryStone(BoundaryStoneReference Source);

    public bool FirstVictory { get; private set; }

    public override void ClearWorld()
    {
        FirstVictory = false;
        retries.Clear();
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

        var encounter = ModContent.GetInstance<ShaleveilWardenEncounter>();
        BoundaryStoneReference? source;
        if (retry)
        {
            if (!encounter.retries.TryGetValue(player.GetModPlayer<SharedEntryPlayer>().ConnectionToken, out var previous))
            {
                Tell(player, "NoRetry");
                return;
            }
            source = ValidVenue(player, previous.Source) ? previous.Source : null;
        }
        else
            source = FindNearbyVenue(player);

        if (source is not { } stone)
        {
            Tell(player, retry ? "RetryVenue" : "Venue");
            return;
        }

        Vector2 arena = stone.Tile.ToWorldCoordinates(24, BoundaryStoneTile.Height * 16);
        if (!TrySpawnGround(arena, player.Center.X, out var ground))
        {
            Tell(player, "ClearSpace");
            return;
        }

        int slot = NPC.NewNPC(player.GetSource_FromThis(), (int)ground.X, (int)ground.Y,
            ModContent.NPCType<ShaleveilWardenBoss>(), Target: player.whoAmI, ai0: arena.X, ai1: arena.Y);
        if ((uint)slot >= Main.maxNPCs || Main.npc[slot].ModNPC is not ShaleveilWardenBoss boss)
        {
            Tell(player, "ClearSpace");
            return;
        }

        boss.SetChallengeSource(stone, player);
        if (trial)
            WardenTrials.Begin(TrialWarden.ShaleveilWarden, boss.NPC, player, boss.InArena, boss.Withdraw);
        foreach (var entry in encounter.retries)
        {
            if (entry.Value.Source == stone)
                encounter.retries.Remove(entry.Key);
        }
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, number: slot);
        Tell(player, "Started");
    }

    internal static BoundaryStoneReference? FindNearbyVenue(Player player)
    {
        BoundaryStoneReference? nearest = null;
        float best = float.MaxValue;
        foreach (var entity in TileEntity.ByPosition.Values)
        {
            if (entity is not BoundaryStoneEntity { IsLit: true } stone)
                continue;
            float distance = Vector2.DistanceSquared(player.Center, stone.Position.ToWorldCoordinates(24, 40));
            var candidate = new BoundaryStoneReference(stone.Position, stone.ID);
            if (distance >= best || !ValidVenue(player, candidate))
                continue;
            nearest = candidate;
            best = distance;
        }
        return nearest;
    }

    private static bool ValidVenue(Player player, BoundaryStoneReference source) =>
        BoundaryStoneTravelSystem.ValidStone(source) && BoundaryStoneTravelSystem.WithinReach(player, source.Tile)
        && IsVenue(source.Tile);

    private static bool IsVenue(Point16 tile)
    {
        int x = tile.X + 1, y = tile.Y + 2;
        if (!WorldGen.InWorld(x, y, 5))
            return false;

        // A stone inside the temple is ineligible even if sand was placed around it.
        for (int tx = tile.X; tx < tile.X + BoundaryStoneTile.Width; tx++)
        for (int ty = tile.Y; ty < tile.Y + BoundaryStoneTile.Height; ty++)
        {
            if (Main.tile[tx, ty].WallType == WallID.LihzahrdBrickUnsafe)
                return false;
        }

        if (BoundaryStoneSystem.ClassifyBiome(x, y) == BoundaryStoneBiome.Desert)
            return true;

        // Look for the temple's natural walls near the stone, independent of the player's biome flags.
        int templeSamples = 0;
        for (int tx = Math.Max(5, x - 28); tx <= Math.Min(Main.maxTilesX - 6, x + 28); tx += 2)
        for (int ty = Math.Max(5, y - 20); ty <= Math.Min(Main.maxTilesY - 6, y + 20); ty += 2)
        {
            if (Main.tile[tx, ty].WallType == WallID.LihzahrdBrickUnsafe && ++templeSamples >= 18)
                return true;
        }
        return false;
    }

    private static bool TrySpawnGround(Vector2 arena, float playerX, out Vector2 ground)
    {
        int facing = playerX <= arena.X ? 1 : -1;
        for (int offset = 112; offset <= 176; offset += 32)
        {
            if (TrySpawnAt(arena, facing * offset, out ground) || TrySpawnAt(arena, -facing * offset, out ground))
                return true;
        }
        ground = default;
        return false;
    }

    private static bool TrySpawnAt(Vector2 arena, int offset, out Vector2 ground) =>
        TryGround(arena + new Vector2(offset, -24), 120, 76, out ground)
        && Collision.CanHitLine(arena - new Vector2(0, 46), 1, 1, ground - new Vector2(0, 46), 1, 1)
        && Main.tile[(int)ground.X / 16, (int)(ground.Y - 26) / 16].WallType != WallID.LihzahrdBrickUnsafe;

    internal static bool TryGround(Vector2 start, int width, int height, out Vector2 ground)
    {
        ground = default;
        int x = (int)start.X;
        int halfWidth = width / 2;
        Point tile = new Vector2(x, start.Y).ToTileCoordinates();
        if (!WorldGen.InWorld((x - halfWidth) / 16, tile.Y - 6, 5)
            || !WorldGen.InWorld((x + halfWidth) / 16, tile.Y + 12, 5))
            return false;

        for (int y = tile.Y; y <= tile.Y + 12; y++)
        {
            Tile floor = Main.tile[tile.X, y];
            if (!floor.HasUnactuatedTile || !Main.tileSolid[floor.TileType]
                || Main.tileSolidTop[floor.TileType] || floor.Slope != SlopeType.Solid)
                continue;
            int top = y * 16 + (floor.IsHalfBlock ? 8 : 0);
            var open = new Vector2(x - halfWidth, top - height - 1);
            if (Collision.SolidCollision(open, width, height))
                return false;
            // A full-width attack needs continuous footing within one tile of the center.
            if (width > ShaleveilWardenBoss.BodyWidth && !HasFooting(x - halfWidth + 1, x + halfWidth - 1, y))
                return false;
            ground = new Vector2(x, top);
            return true;
        }
        return false;
    }

    private static bool HasFooting(int left, int right, int centerY)
    {
        for (int x = left / 16; x <= right / 16; x++)
        {
            bool supported = false;
            for (int y = centerY; y <= centerY + 1; y++)
            {
                Tile tile = Main.tile[x, y];
                supported |= tile.HasUnactuatedTile && Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType];
            }
            if (!supported)
                return false;
        }
        return true;
    }

    internal void RecordFailure(Player player, BoundaryStoneReference stone)
    {
        var token = player.GetModPlayer<SharedEntryPlayer>().ConnectionToken;
        retries.Remove(token);
        retries.Add(token, new RetryStone(stone));
        Tell(player, "RetryReady");
    }

    internal void RewardVictory(NPC boss)
    {
        if (!MartialCombatMath.Authority)
            return;
        var source = boss.GetSource_Loot();
        Item.NewItem(source, boss.Hitbox, ModContent.ItemType<GildedShale>(), Main.rand.Next(3, 6));
        if (FirstVictory)
            return;

        FirstVictory = true;
        Item.NewItem(source, boss.Hitbox, ModContent.ItemType<GuiyanJing>());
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
