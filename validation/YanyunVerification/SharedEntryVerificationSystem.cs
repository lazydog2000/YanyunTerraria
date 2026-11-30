using System;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace YanyunVerification;

public sealed class SharedEntryVerificationSystem : ModSystem
{
    public override void OnWorldLoad()
    {
        if (!Main.dedServ || Main.netMode != NetmodeID.Server)
            return;
        using var arena = new CombatArena();
        VerifyTravelAndRest(arena);
        VerifyPosture(arena);
        Mod.Logger.Info("SHARED_ENTRY_CHECK ALL PASSED");
    }

    private void VerifyTravelAndRest(CombatArena arena)
    {
        Player player = arena.Player;
        var discoverySystem = ModContent.GetInstance<BoundaryStoneSystem>();
        var savedDiscoveries = new TagCompound();
        discoverySystem.SaveWorldData(savedDiscoveries);
        var source = PlaceStone(new Point16(148, 77), player);
        var target = PlaceStone(new Point16(204, 77), player);
        player.Center = source.Tile.ToWorldCoordinates(24, 40);
        Vector2 start = player.position;
        int rests = 0;
        void OnRest(Player actor)
        {
            Require(actor == player, "the authority passes the resting player");
            rests++;
        }
        BoundaryStoneTravelSystem.RestCompleted += OnRest;
        try
        {
            var boss = arena.Enemy(0, Vector2.Zero, NPCID.EyeofCthulhu);
            Require(BoundaryStoneTravelSystem.TryTravel(player, source, target) == BoundaryStoneResult.BossActive
                && BoundaryStoneTravelSystem.TryRest(player, source) == BoundaryStoneResult.BossActive
                && player.position == start && rests == 0, "a live vanilla boss blocks travel and rest");
            boss.active = false;
            boss = arena.Enemy(1, Vector2.Zero);
            ulong encounter = BossPostureSystem.Register(boss, new BossPosture(Main.GameUpdateCount), p => p == player, _ => null);
            Require(encounter != 0 && BoundaryStoneTravelSystem.TryTravel(player, source, target) == BoundaryStoneResult.BossActive
                && BoundaryStoneTravelSystem.TryRest(player, source) == BoundaryStoneResult.BossActive
                && player.position == start && rests == 0, "a live registered encounter blocks both actions even without npc.boss");
            BossPostureSystem.Unregister(boss, encounter);
            boss.active = false;
            Require(BoundaryStoneTravelSystem.TryRest(player, source) == BoundaryStoneResult.Rested && rests == 1,
                "rest invokes its handler once when the last boss leaves");

            Require(BoundaryStoneTravelSystem.TryTravel(player, source, target with { Id = target.Id + 1 }) == BoundaryStoneResult.InvalidStone
                && BoundaryStoneTravelSystem.TryTravel(player, source, target with { Tile = new Point16(2, 2) }) == BoundaryStoneResult.InvalidStone,
                "stale entity ID and invalid destination are rejected");
            WorldGen.KillTile(target.Tile.X + 1, target.Tile.Y + 2);
            var replacement = PlaceStone(target.Tile, player);
            player.position = start;
            Require(BoundaryStoneTravelSystem.TryTravel(player, source, target) == BoundaryStoneResult.InvalidStone,
                "a replacement at the same coordinates invalidates the old map marker");
            target = replacement;
            Require(BoundaryStoneTravelSystem.TryRest(player, target) == BoundaryStoneResult.OutOfReach && rests == 1,
                "a remote source cannot be used for rest");
            SetGround(target.Tile, false);
            Require(BoundaryStoneTravelSystem.TryTravel(player, source, target) == BoundaryStoneResult.UnsafeArrival
                && player.position == start, "missing safe ground blocks travel");
            SetGround(target.Tile, true);
            player.velocity = Vector2.One;
            Require(BoundaryStoneTravelSystem.TryTravel(player, source, target) == BoundaryStoneResult.Travelled
                && Vector2.Distance(player.Center, target.Tile.ToWorldCoordinates(24, 40)) < 96
                && player.velocity == Vector2.Zero && !Collision.SolidCollision(player.position, player.width, player.height),
                "server moves the player to open ground near the selected stone");
        }
        finally
        {
            BoundaryStoneTravelSystem.RestCompleted -= OnRest;
            WorldGen.KillTile(source.Tile.X + 1, source.Tile.Y + 2);
            WorldGen.KillTile(target.Tile.X + 1, target.Tile.Y + 2);
            discoverySystem.LoadWorldData(savedDiscoveries);
        }
        Mod.Logger.Info("SHARED_ENTRY_CHECK PASS travel, safe arrival, stale stone, source reach, vanilla and registered boss gates, rest success callback");
    }

    private void VerifyPosture(CombatArena arena)
    {
        var actor = arena.Player;
        CombatArena.Equip<KilnKnuckles>(actor);
        var boss = arena.Enemy(2, Vector2.Zero);
        var posture = new BossPosture(Main.GameUpdateCount);
        var strike = posture.BeginAttack(1, PostureCue.Red, Main.GameUpdateCount + 11, BossPosture.MaxQi);
        ulong encounter = BossPostureSystem.Register(boss, posture, p => p == actor, _ => strike);
        try
        {
            Require(encounter != 0 && strike != null, "registered red encounter");
            Require(BossPostureSystem.ResolvePress(arena.Ally, encounter, 1) == PosturePressResult.Stale
                && BossPostureSystem.ResolvePress(actor, encounter + 1, 1) == PosturePressResult.Stale
                && BossPostureSystem.ResolvePress(actor, encounter, 2) == PosturePressResult.Stale && posture.Qi == 100,
                "player participation, encounter ID and attack ID gate parry");
            arena.Aim(Vector2.UnitX);
            arena.Press("Parry");
            Require(posture.Qi == 0 && posture.ExecutionWindow.HasValue && strike.IsParriedFor(actor.whoAmI)
                && arena.Combat.ParryWindowTicks == 0, "one V press commits the perfect route only");
            Require(BossPostureSystem.ResolvePress(actor, encounter, 1) == PosturePressResult.Stale,
                "a completed red strike cannot be consumed again");

            var gold = new BossPosture(Main.GameUpdateCount);
            strike = gold.BeginAttack(1, PostureCue.Gold, Main.GameUpdateCount + 1, 0);
            encounter = BossPostureSystem.Register(boss, gold, p => p == actor, _ => strike);
            Require(BossPostureSystem.ResolvePress(actor, encounter, 1) == PosturePressResult.Stale,
                "shared route rejects gold perfect parry");
            arena.Press("Parry");
            Require(arena.Combat.ParryWindowTicks == 18 && gold.Qi == 100 && !strike.IsParriedFor(actor.whoAmI),
                "V still starts the existing guard when no red strike is eligible");
        }
        finally
        {
            BossPostureSystem.Unregister(boss, encounter);
            boss.active = false;
        }
        Mod.Logger.Info("SHARED_ENTRY_CHECK PASS actual V trigger, red hit mark, Qi break, stale or ineligible intent, gold and ordinary guard");
    }

    private static BoundaryStoneReference PlaceStone(Point16 tile, Player player)
    {
        SetGround(tile, true);
        int type = ModContent.TileType<BoundaryStoneTile>();
        var origin = TileObjectData.GetTileData(type, 0).Origin;
        int x = tile.X + origin.X;
        int y = tile.Y + origin.Y;
        Require(TileObject.CanPlace(x, y, type, 0, 1, out var placement) && TileObject.Place(placement),
            "engine places the boundary stone");
        TileObjectData.CallPostPlacementPlayerHook(x, y, type, 0, 1, placement.alternate, placement);
        player.Center = tile.ToWorldCoordinates(24, 40);
        Require(BoundaryStoneSystem.TryActivate(player, x, y) is BoundaryStoneActivation.Lit or BoundaryStoneActivation.FirstBiomeDiscovery
            && BoundaryStoneEntity.TryGetAt(tile.X, tile.Y, out var stone) && stone.IsLit, "authority lights the boundary stone");
        return new BoundaryStoneReference(tile, TileEntity.ByPosition[tile].ID);
    }

    private static void SetGround(Point16 tile, bool safe)
    {
        int ground = tile.Y + BoundaryStoneTile.Height;
        for (int x = tile.X - 12; x < tile.X + BoundaryStoneTile.Width + 12; x++)
        {
            if (safe || x < tile.X || x >= tile.X + BoundaryStoneTile.Width)
            {
                Tile cell = Main.tile[x, ground];
                cell.ClearEverything();
                cell.HasTile = safe;
                cell.TileType = TileID.Stone;
            }
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("SHARED_ENTRY_CHECK FAIL " + message);
    }
}
