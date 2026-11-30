using System;
using System.IO;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Growth;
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

public sealed partial class SharedEntryVerificationSystem : ModSystem
{
    public override void OnWorldLoad()
    {
        if (!Main.dedServ || Main.netMode != NetmodeID.Server)
            return;
        using var arena = new CombatArena();
        VerifyTravelAndRest(arena);
        VerifyPosture(arena);
        VerifyParryCooldownReduction(arena);
        VerifyWindAndRecovery(arena);
        VerifyMedicineBox(arena);
        Mod.Logger.Info("SHARED_ENTRY_CHECK ALL PASSED");
        VerifyPreparationAndReturn(arena);
        VerifyGrowthRoutes(arena);
        VerifyChallengeRoutes(arena);
        VerifyTuning(arena);
        Mod.Logger.Info("PREPARATION_CHECK ALL PASSED");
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

    private void VerifyParryCooldownReduction(CombatArena arena)
    {
        Player actor = arena.Player;

        arena.Reset();
        CombatArena.Equip<KilnKnuckles>(actor);
        arena.Aim(Vector2.UnitX);
        arena.Press("Parry");
        Require(arena.Combat.ParryCooldownTicks == 165 && arena.Combat.ParryWindowTicks == 18,
            "existing shared V keeps its 165-tick cooldown and 18-tick guard");

        arena.Reset();
        CombatArena.Equip<KilnKnuckles>(actor);
        actor.GetModPlayer<SwallowStepPlayer>().ResetEffects();
        ModContent.GetInstance<CloudstepCharm>().UpdateAccessory(actor, hideVisual: false);
        arena.Aim(Vector2.UnitX);
        arena.Press("Parry");
        Require(arena.Combat.ParryCooldownTicks == 165 && arena.Combat.ParryWindowTicks == 18,
            "lower-tier accessory leaves the shared V cooldown unchanged");

        arena.Reset();
        CombatArena.Equip<KilnKnuckles>(actor);
        actor.GetModPlayer<SwallowStepPlayer>().ResetEffects();
        ModContent.GetInstance<MoondragonCharm>().UpdateAccessory(actor, hideVisual: false);
        arena.Aim(Vector2.UnitX);
        arena.Press("Parry");
        Require(arena.Combat.ParryCooldownTicks == 150 && arena.Combat.ParryWindowTicks == 18,
            "Moon tier routes its 15-tick reduction through shared V and preserves the guard");

        Mod.Logger.Info("SHARED_ENTRY_CHECK PASS V cooldown 165 without Moon tier, 150 with Moon tier, unchanged 18-tick guard");
    }

    private void VerifyWindAndRecovery(CombatArena arena)
    {
        arena.Reset(1);
        Player actor = arena.Player;
        var jingyuan = actor.GetModPlayer<JingyuanPlayer>();
        var wind = actor.GetModPlayer<WindSensePlayer>();
        Require(Decode(WindSenseProtocol.ReadRequest, (byte)WindSenseRequest.Pulse) == null
            && Decode(WindSenseProtocol.ReadRequest, (byte)WindSenseRequest.Pulse, 0, 0) == null
            && Decode(WindSenseProtocol.ReadRequest, (byte)WindSenseRequest.Pulse, 1) == null,
            "wind rejects truncated, extended and invalid request payloads");
        Decode(WindSenseProtocol.ReadRequest, (byte)WindSenseRequest.Join, 1).Invoke(actor);
        actor.inventory[0].SetDefaults(ModContent.ItemType<WindSenseWhistle>());
        actor.inventory[0].stack = 2;
        var upgrade = Decode(WindSenseProtocol.ReadRequest, (byte)WindSenseRequest.Upgrade, 0);
        upgrade(actor);
        upgrade(actor);
        Require(actor.inventory[0].stack == 1, "server consumes one whistle for a permanent upgrade");

        var pulse = Decode(WindSenseProtocol.ReadRequest, (byte)WindSenseRequest.Pulse, 0);
        pulse(actor);
        pulse(actor);
        var target = arena.Enemy(3, new Vector2(48, 0));
        for (int tick = 0; tick < 5; tick++)
        {
            arena.Tick();
            wind.PostUpdate();
        }
        Require(wind.ActiveRank == 2 && wind.PulseAge == 5
            && arena.Ally.GetModPlayer<WindSensePlayer>().ActiveRank == 0, "one pulse starts for the sender only");

        var posture = new BossPosture(Main.GameUpdateCount);
        PostureAttack strike = posture.BeginAttack(1, PostureCue.Red, Main.GameUpdateCount + 11, 40);
        ulong encounter = BossPostureSystem.Register(target, posture, player => player == actor, _ => strike);
        jingyuan.AcceptProfile(2, 20);
        try
        {
            Require(BossPostureSystem.ResolvePress(actor, encounter, 1) == PosturePressResult.Parried
                && posture.Qi == 56 && jingyuan.Current == 45, "actual V removes 44 Qi and restores 25 Jingyuan");
            Require(BossPostureSystem.ResolvePress(actor, encounter, 1) == PosturePressResult.Stale
                && jingyuan.Current == 45 && WindSenseExposure.ScalePostureDamage(target, arena.Ally, 40) == 40,
                "red strike rewards once and exposure is specific to the caster");
        }
        finally
        {
            BossPostureSystem.Unregister(target, encounter);
        }

        CombatArena.Equip<CrescentPair>(actor);
        arena.Enemy(4, new Vector2(32, 0));
        Require(arena.Combat.TryUsePrimary(Vector2.UnitX), "martial primary accepted");
        arena.Tick(25);
        Require(jingyuan.Current == 49, "multi-hit primary grants exactly four Jingyuan");

        wind.PlayerDisconnect();
        jingyuan.PlayerDisconnect();
        Require(wind.ActiveRank == 0 && wind.Bearing == WindSensePlayer.NoBearing
            && WindSenseExposure.ScalePostureDamage(target, actor, 40) == 40 && !jingyuan.IsReady,
            "disconnect clears pulse, bearing, mark ownership and profile readiness");
        Decode(WindSenseProtocol.ReadRequest, (byte)WindSenseRequest.Join, 2).Invoke(actor);
        pulse(actor);
        Require(wind.ActiveRank == 2 && wind.PulseAge == 0, "rejoined saved rank starts a new pulse");
        Mod.Logger.Info("SHARED_ENTRY_CHECK PASS wind payload bounds, permanent upgrade, private pulse and Qi reduction, parry and martial primary credit, reconnect reset");
    }

    private void VerifyMedicineBox(CombatArena arena)
    {
        Player actor = arena.Player;
        var jingyuan = actor.GetModPlayer<JingyuanPlayer>();
        jingyuan.AcceptProfile(0, 20);
        var medicine = actor.GetModPlayer<MedicineBoxPlayer>();
        Require(Decode(MedicineBoxProtocol.ReadRequest, 0) == null
            && Decode(MedicineBoxProtocol.ReadRequest, 255, 255) == null, "medicine profile frame bounds");
        Decode(MedicineBoxProtocol.ReadRequest, 0, 0).Invoke(actor);
        actor.selectedItem = 0;
        actor.inventory[0].SetDefaults(ModContent.ItemType<ClayMedicineBox>());
        var box = (MedicineBox)actor.inventory[0].ModItem;
        box.LoadData(new TagCompound());
        actor.statLife = actor.statLifeMax2;
        medicine.TryUse(0, box.InstanceId);
        Require(box.Charges == 3 && jingyuan.Current == 20, "full-health use has no effect");
        actor.statLife -= 30;
        medicine.TryUse(0, Guid.NewGuid());
        Require(box.Charges == 3 && jingyuan.Current == 20, "stale box ID has no effect");
        medicine.TryUse(0, box.InstanceId);
        actor.statLife -= 30;
        medicine.TryUse(0, box.InstanceId);
        Require(box.Charges == 2 && jingyuan.Current == 28 && actor.statLife == actor.statLifeMax2 - 30
            && medicine.CooldownTicks == MedicineBoxPlayer.FullCooldownTicks,
            "server heals once up to missing life, consumes a dose and rejects cooldown replay");
        Mod.Logger.Info("SHARED_ENTRY_CHECK PASS server medicine box actual heal, bounded profile, exact instance and once-only credit");
    }

    private static Action<Player> Decode(Func<BinaryReader, Action<Player>> read, params byte[] payload)
    {
        using var reader = new BinaryReader(new MemoryStream(payload));
        return read(reader);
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
