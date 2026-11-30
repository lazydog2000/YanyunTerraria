using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.NPCs.Bosses;
using DrunkenTwinForms.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.IO;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace RimeArbiterVerification;

public sealed class RimeArbiterVerificationSystem : ModSystem
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly FieldInfo Clock = typeof(Main).GetField("_gameUpdateCount",
        BindingFlags.Static | BindingFlags.NonPublic);
    private static RimeArbiterBoss Live => Main.npc.Where(npc => npc.active).Select(npc => npc.ModNPC)
        .OfType<RimeArbiterBoss>().SingleOrDefault();

    public override void PostWorldLoad()
    {
        if (!Main.dedServ)
            return;
        string scenario = Environment.GetEnvironmentVariable("PHOB46_SCENARIO");
        var encounter = ModContent.GetInstance<RimeArbiterEncounter>();
        if (scenario == "reload")
        {
            Require(encounter.FirstVictory && Live == null, "victory persists without encounter state");
            Require(Decode(5) != null && Decode(6) != null, "new action values survive reload");
            Pass("reload");
            return;
        }
        if (scenario != "fight")
            return;

        uint startingTick = Main.GameUpdateCount;
        Player[] oldPlayers = Main.player.Take(2).ToArray();
        try
        {
            var actor = new Player { whoAmI = 0, active = true, direction = 1, statLifeMax2 = 500, statLife = 500 };
            var partner = new Player { whoAmI = 1, active = true, direction = -1, statLifeMax2 = 500, statLife = 500 };
            Main.player[0] = actor;
            Main.player[1] = partner;
            VerifyArena(actor, partner, encounter);
        }
        finally
        {
            Array.Copy(oldPlayers, Main.player, 2);
            Clock.SetValue(null, startingTick);
        }
        WorldFile.SaveWorld();
        Pass("fight");
    }

    private void VerifyArena(Player actor, Player partner, RimeArbiterEncounter encounter)
    {
        Require(!encounter.FirstVictory, "legacy fixture starts clean");
        Require(Language.Exists("Mods.DrunkenTwinForms.RimeArbiter.ChallengeButton")
            && Language.Exists("Mods.DrunkenTwinForms.Items.RimewovenRemnant.DisplayName")
            && Language.Exists("Mods.DrunkenTwinForms.Preparation.RimeArbiter"), "strings are registered");
        Require(Decode(0) != null && Decode(1) != null && Decode(2) != null && Decode(byte.MaxValue) == null
            && Decode(5, 0) == null, "existing action IDs and exact request length are preserved");
        Action<Player> challenge = Decode(5);
        Action<Player> retry = Decode(6);
        Point16 snow = new(Main.spawnTileX + 14, Main.spawnTileY - 35);
        Point16 forest = new(snow.X + 62, snow.Y);
        PrepareSite(snow, true);
        PrepareSite(forest, false);
        MoveTo(actor, snow);
        MoveTo(partner, forest);
        Main.hardMode = true;
        Main.dayTime = true;
        NPC.downedMechBoss1 = NPC.downedMechBoss2 = NPC.downedMechBoss3 = false;
        BoundaryStoneReference source = Place(snow);
        Place(forest);
        challenge(actor);
        Require(Live == null, "stage three is rejected");
        NPC.downedMechBoss1 = true;
        challenge(actor);
        Require(Live == null, "unlit stone is rejected");
        Require(BoundaryStoneSystem.TryActivate(actor, snow.X, snow.Y) == BoundaryStoneActivation.FirstBiomeDiscovery,
            "snow stone was lit");
        MoveTo(actor, forest);
        Require(BoundaryStoneSystem.TryActivate(actor, forest.X, forest.Y) == BoundaryStoneActivation.FirstBiomeDiscovery,
            "forest stone was lit");
        challenge(actor);
        Require(Live == null, "daytime forest site is rejected");
        MoveTo(actor, snow);
        actor.Center += new Vector2(0, -400);
        challenge(actor);
        Require(Live == null, "out-of-reach snow site is rejected");
        MoveTo(actor, snow);
        int npc = NPC.NewNPC(actor.GetSource_FromThis(), (int)actor.Center.X, (int)actor.Bottom.Y, NPCID.EyeofCthulhu);
        challenge(actor);
        Require(Live == null, "vanilla boss prevents overlapping encounter");
        Main.npc[npc].active = false;
        retry(actor);
        Require(Live == null, "retry requires a failure");
        challenge(actor);
        RimeArbiterBoss boss = Live ?? throw new InvalidOperationException("snow venue did not summon");
        challenge(actor);
        Require(Live == boss && BoundaryStoneTravelSystem.TryRest(actor, source) == BoundaryStoneResult.BossActive,
            "duplicate challenge and rest are blocked");
        Pass("entry");

        Expect(boss, "Plain", "Warning");
        PlaceIn(ReadProperty<Rectangle>(boss, "HookBounds"), actor);
        StepUntil(boss, () => State(boss, "beat") == "Impact");
        Require(actor.statLife < 500, "plain hook hurts inside committed bounds");
        Expect(boss, "LowHook", "Warning");
        Rectangle lowBounds = ReadProperty<Rectangle>(boss, "HookBounds");
        var low = Read<PostureAttack>(boss, "strike");
        PlaceIn(lowBounds, actor);
        PlaceIn(lowBounds, partner);
        Require(Press(boss, actor, low.Id) == PosturePressResult.OutsideWindow, "early red press is rejected");
        StepUntil(boss, () => Main.GameUpdateCount == low.ParryOpensAtTick);
        Require(Press(boss, actor, low.Id + 1) == PosturePressResult.Stale, "uncommitted strike rejected");
        ResetHurt(actor);
        ResetHurt(partner);
        Require(Press(boss, actor, low.Id) == PosturePressResult.Parried
            && Press(boss, partner, low.Id) == PosturePressResult.Stale, "red is consumed once across players");
        Step(boss);
        Require(State(boss, "beat") == "Cancelled" && Read<BossPosture>(boss, "posture").Qi == 73,
            "low hook globally cancels and spends Qi once");
        MoveNear(boss, actor);
        Expect(boss, "HighHook", "Warning");
        Rectangle highBounds = ReadProperty<Rectangle>(boss, "HookBounds");
        Require(highBounds.Y < lowBounds.Y && actor.statLife == 500 && partner.statLife == 500,
            "high hook uses a new vertical band and cancelled low hook hurt neither player");
        Parry(boss, actor);
        Require(Read<BossPosture>(boss, "posture").Qi == 44, "two independently timed red segments");
        MoveNear(boss, actor);
        MoveTo(partner, forest);
        Expect(boss, "Gold", "Warning");
        var gold = Read<PostureAttack>(boss, "strike");
        Rectangle goldBounds = ReadProperty<Rectangle>(boss, "GoldBounds");
        PlaceIn(goldBounds, actor);
        Require(Press(boss, actor, gold.Id) == PosturePressResult.Stale, "gold cannot be parried");
        PlaceIn(goldBounds, partner);
        actor.Center = new Vector2(goldBounds.Right + actor.width + 2, actor.Center.Y);
        StepUntil(boss, () => State(boss, "beat") == "Impact");
        Require(actor.statLife == 500 && partner.statLife < 500, "walking out of gold works for one player independently");
        Pass("veil-and-gold");

        boss.NPC.life = boss.NPC.lifeMax / 2;
        Step(boss);
        Require(State(boss, "beat") == "Shift" && boss.NPC.dontTakeDamage
            && Read<PostureAttack>(boss, "strike") == null, "half health clears the committed strike");
        MoveNear(boss, actor);
        MoveTo(partner, forest);
        Expect(boss, "Frost", "Warning");
        Require(!boss.NPC.dontTakeDamage && Read<bool>(boss, "rimeAspect"), "rime stage resumes after shift");
        Rectangle frost = ReadProperty<Rectangle>(boss, "FrostBounds");
        PlaceIn(frost, actor);
        PlaceIn(frost, partner);
        ResetHurt(actor);
        ResetHurt(partner);
        partner.Center = new Vector2(frost.Right + partner.width + 2, partner.Center.Y);
        StepUntil(boss, () => State(boss, "beat") == "Impact");
        Require(actor.statLife < 500 && actor.HasBuff(BuffID.Chilled) && partner.statLife == 500,
            "frost pulse and chill only hit the actor in the fixed zone");
        Vector2 mark = Read<Vector2>(boss, "frostGround");
        Vector2 bossPosition = boss.NPC.Center;
        boss.NPC.Center += new Vector2(150, -50);
        VerifySnapshot(boss);
        Require(Read<Vector2>(boss, "frostGround") == mark && boss.NPC.Center != bossPosition,
            "fixed zone remains independent of the NPC");
        boss.NPC.Center = bossPosition;
        actor.ClearBuff(BuffID.Chilled);
        MoveNear(boss, actor);
        Expect(boss, "LowHook", "Warning");
        Parry(boss, actor);
        MoveNear(boss, actor);
        Expect(boss, "HighHook", "Warning");
        Parry(boss, actor);
        Require(State(boss, "beat") == "Exhausted", "continued red parries break Qi and stagger the boss");
        StepUntil(boss, () => Read<int>(boss, "frostTicks") == 0);
        MoveNear(boss, actor);
        Expect(boss, "Frost", "Warning");
        actor.Center = boss.NPC.Center + new Vector2(-72, 8);
        Expect(boss, "LowHook", "Warning");
        Require(Read<int>(boss, "facing") == -1
            && ReadProperty<Rectangle>(boss, "HookBounds").Right < Read<Vector2>(boss, "hookOrigin").X,
            "left-facing low hook mirrors its actual bounds");
        var rimeLow = Read<PostureAttack>(boss, "strike");
        Parry(boss, actor);
        Expect(boss, "HighHook", "Warning");
        Parry(boss, actor);
        Expect(boss, "LowHook", "Warning");
        Require(Read<PostureAttack>(boss, "strike").Id > rimeLow.Id, "rime adds a third independently timed segment");
        Parry(boss, actor);
        Require(Read<BossPosture>(boss, "posture").Qi == 17, "rime three-beat parry chain");
        MoveNear(boss, actor);
        Expect(boss, "Frost", "Warning");
        Pass("phase-and-frost");

        actor.dead = partner.dead = true;
        Step(boss);
        Require(Read<int>(boss, "frostTicks") == 0, "wipe retires the pending zone");
        StepUntil(boss, () => !boss.NPC.active);
        Require(!encounter.FirstVictory && CountItems<RimewovenRemnant>() == 0, "withdrawal grants no loot");
        actor.dead = partner.dead = false;
        MoveTo(actor, forest);
        Main.dayTime = false;
        retry(actor);
        Require(Live == null, "a second eligible stone cannot spend this retry");
        MoveTo(actor, snow);
        retry(actor);
        boss = Live ?? throw new InvalidOperationException("same-stone retry failed");
        Require(!Read<bool>(boss, "rimeAspect") && Read<int>(boss, "frostTicks") == 0, "retry starts a clean encounter");
        Defeat(boss);
        int remnant = CountItems<RimewovenRemnant>();
        Require(encounter.FirstVictory && remnant is >= 2 and <= 4
            && CountItems<YishuiGe>() == 1 && CountItems<SishiWuchang>() == 1, "first victory drops one of each book");
        retry(actor);
        Require(Live == null, "successful retry is consumed");
        MoveTo(actor, forest);
        challenge(actor);
        Defeat(Live ?? throw new InvalidOperationException("night forest rematch failed"));
        Require(CountItems<RimewovenRemnant>() - remnant is >= 2 and <= 4
            && CountItems<YishuiGe>() == 1 && CountItems<SishiWuchang>() == 1, "repeat kill drops material without books");
        Pass("retry-and-loot");
    }

    private static void PrepareSite(Point16 site, bool snowy)
    {
        for (int x = site.X - 28; x <= site.X + 28; x++)
        for (int y = site.Y - 20; y <= site.Y + 19; y++)
        {
            Tile tile = Main.tile[x, y];
            tile.ClearEverything();
            if (y < site.Y + BoundaryStoneTile.Height || y > site.Y + 10)
                continue;
            tile.HasTile = true;
            tile.TileType = snowy ? TileID.SnowBlock : TileID.Stone;
        }
    }

    private static BoundaryStoneReference Place(Point16 site)
    {
        int type = ModContent.TileType<BoundaryStoneTile>();
        Point16 origin = TileObjectData.GetTileData(type, 0).Origin;
        int x = site.X + origin.X, y = site.Y + origin.Y;
        Require(TileObject.CanPlace(x, y, type, 0, 1, out TileObject placement) && TileObject.Place(placement),
            "arranged fixture can hold a boundary stone");
        TileObjectData.CallPostPlacementPlayerHook(x, y, type, 0, 1, placement.alternate, placement);
        Require(BoundaryStoneEntity.TryGetAt(x, y, out var stone), "boundary stone entity placed");
        return new(site, stone.ID);
    }

    private static void MoveTo(Player actor, Point16 tile) => actor.Center = tile.ToWorldCoordinates(18, 44);
    private static void MoveNear(RimeArbiterBoss boss, Player actor) => actor.Center = boss.NPC.Center + new Vector2(72, 8);
    private static void PlaceIn(Rectangle area, Player player) => player.Center = area.Center.ToVector2();

    private static void ResetHurt(Player actor)
    {
        actor.statLife = actor.statLifeMax2;
        actor.immune = false;
        actor.immuneTime = 0;
        Array.Clear(actor.hurtCooldowns);
    }

    private static void Step(RimeArbiterBoss boss)
    {
        Clock.SetValue(null, Main.GameUpdateCount + 1u);
        boss.AI();
        boss.NPC.position += boss.NPC.velocity;
    }

    private static void StepUntil(RimeArbiterBoss boss, Func<bool> arrived)
    {
        for (int i = 0; i < 1500 && !arrived(); i++)
            Step(boss);
        Require(arrived(), $"timed out at {State(boss, "move")}/{State(boss, "beat")}");
    }

    private static void Expect(RimeArbiterBoss boss, string move, string beat) => StepUntil(boss,
        () => State(boss, "move") == move && State(boss, "beat") == beat);

    private static PosturePressResult Press(RimeArbiterBoss boss, Player player, ulong id) =>
        BossPostureSystem.ResolvePress(player, Read<ulong>(boss, "postureId"), id);

    private static void Parry(RimeArbiterBoss boss, Player actor)
    {
        PlaceIn(ReadProperty<Rectangle>(boss, "HookBounds"), actor);
        var strike = Read<PostureAttack>(boss, "strike");
        StepUntil(boss, () => Main.GameUpdateCount == strike.ParryOpensAtTick);
        Require(Press(boss, actor, strike.Id) == PosturePressResult.Parried, "eligible red parry");
        Step(boss);
    }

    private static void VerifySnapshot(RimeArbiterBoss boss)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        using var reader = new BinaryReader(stream);
        boss.SendExtraAI(writer);
        stream.Position = 0;
        var client = new RimeArbiterBoss();
        client.ReceiveExtraAI(reader);
        Require(stream.Position == stream.Length && Read<int>(client, "facing") == Read<int>(boss, "facing")
            && Read<int>(client, "ticks") == Read<int>(boss, "ticks")
            && Read<int>(client, "frostTicks") == Read<int>(boss, "frostTicks")
            && Read<Vector2>(client, "frostGround") == Read<Vector2>(boss, "frostGround")
            && Read<Vector2>(client, "goldGround") == Read<Vector2>(boss, "goldGround")
            && State(client, "beat") == State(boss, "beat") && Read<bool>(client, "rimeAspect"), "extra AI can reconstruct both marks");
    }

    private static Action<Player> Decode(params byte[] bytes)
    {
        using var reader = new BinaryReader(new MemoryStream(bytes));
        var read = typeof(BoundaryStoneTravelSystem).GetMethod("ReadAction", BindingFlags.NonPublic | BindingFlags.Static);
        return (Action<Player>)read.Invoke(null, new object[] { reader });
    }

    private static T Read<T>(RimeArbiterBoss boss, string field) =>
        (T)typeof(RimeArbiterBoss).GetField(field, Private).GetValue(boss);
    private static T ReadProperty<T>(RimeArbiterBoss boss, string property) =>
        (T)typeof(RimeArbiterBoss).GetProperty(property, Private).GetValue(boss);
    private static string State(RimeArbiterBoss boss, string field) => Read<object>(boss, field).ToString();

    private static void Defeat(RimeArbiterBoss boss) =>
        boss.NPC.StrikeNPC(new NPC.HitInfo { Damage = boss.NPC.life }, noPlayerInteraction: true);
    private static int CountItems<T>() where T : ModItem =>
        Main.item.Where(item => item.active && item.type == ModContent.ItemType<T>()).Sum(item => item.stack);
    private void Pass(string scenario) => Mod.Logger.Info("RIME_ARBITER_CHECK PASS " + scenario);
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("RIME_ARBITER_CHECK FAIL " + message);
    }
}
