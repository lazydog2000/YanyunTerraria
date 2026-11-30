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
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace RampartWardenVerification;

public sealed class RampartWardenVerificationSystem : ModSystem
{
    private const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    private static readonly FieldInfo Clock = typeof(Main).GetField("_gameUpdateCount", StaticPrivate);
    private static readonly MethodInfo ReadAction = typeof(BoundaryStoneTravelSystem).GetMethod("ReadAction", StaticPrivate);
    private static Point16 Site => new(Main.spawnTileX + 22, Math.Min(Main.spawnTileY - 26, (int)Main.worldSurface - 10));

    public override void PostWorldLoad()
    {
        if (!Main.dedServ)
            return;
        string scenario = Environment.GetEnvironmentVariable("PHOB45_SCENARIO");
        if (scenario is not ("fight" or "reload"))
            return;

        uint tick = Main.GameUpdateCount;
        Player previousActor = Main.player[0], previousPeer = Main.player[1];
        var actor = TestPlayer(0);
        var peer = TestPlayer(1);
        Main.player[0] = actor;
        Main.player[1] = peer;
        try
        {
            var world = ModContent.GetInstance<RampartWardenEncounter>();
            if (scenario == "fight")
                Fight(actor, peer, world);
            else
                Reload(actor, world);
        }
        finally
        {
            Main.player[0] = previousActor;
            Main.player[1] = previousPeer;
            SetTick(tick);
        }
        if (scenario == "fight")
            WorldFile.SaveWorld();
        Mod.Logger.Info("RAMPART_WARDEN_CHECK PASS " + scenario);
    }

    private void Fight(Player actor, Player peer, RampartWardenEncounter world)
    {
        Require(!world.FirstVictory, "legacy world has no warden flag");
        var old = new TagCompound();
        ModContent.GetInstance<ShadowPuppetEncounter>().SaveWorldData(old);
        Require(!old.ContainsKey("firstVictory"), "legacy world has no puppet clear either");
        Require(Language.Exists("Mods.DrunkenTwinForms.NPCs.RampartWardenBoss.DisplayName")
            && Language.Exists("Mods.DrunkenTwinForms.RampartWarden.RetryReady"), "warden localization keys loaded");

        int recipeGroup = RecipeGroup.recipeGroupIDs["DrunkenTwinForms:WineFlameMetal"];
        Recipe flame = Main.recipe.Take(Recipe.numRecipes).Single(r => r.createItem.type == ModContent.ItemType<WineFlameScroll>());
        Require(flame.acceptedGroups.Contains(recipeGroup)
            && RecipeGroup.recipeGroups[recipeGroup].ValidItems.SetEquals(
                new[] { ItemID.HellstoneBar, ModContent.ItemType<RampartForgedIron>() }), "existing flame recipe accepts both metals");

        Point16 source = Site;
        Point16 other = new(source.X + 42, source.Y);
        PrepareArena(source, other);
        BoundaryStoneReference stone = PlaceStone(source);
        PlaceStone(other);
        Main.dungeonX = source.X;
        NPC.downedBoss3 = true;
        MoveTo(actor, source);
        MoveTo(peer, other);
        Send(actor, 3);
        Require(LiveBoss() == null, "unlit stone rejected at stage two");
        Require(BoundaryStoneSystem.TryActivate(actor, source.X, source.Y) != BoundaryStoneActivation.Rejected
            && BoundaryStoneSystem.TryActivate(peer, other.X, other.Y) != BoundaryStoneActivation.Rejected,
            "both old-world boundary stones lit via normal activation");
        NPC.downedBoss3 = false;
        Send(actor, 3);
        Require(LiveBoss() == null, "stage one rejected at lit qualifying stone");
        NPC.downedBoss3 = true;
        WithClientMode(() => Send(actor, 3));
        Require(LiveBoss() == null, "receiver role cannot spawn an encounter");

        Main.dungeonX = source.X + 240;
        Send(actor, 3);
        Require(LiveBoss() == null, "ordinary surface terrain rejected");
        SetSandBelow(source);
        SetWall(source, WallID.BlueDungeonUnsafe);
        Send(actor, 3);
        Require(LiveBoss() == null, "inside dungeon walls rejected even when the sand qualifies");
        SetWall(source, WallID.None);

        actor.Center -= new Vector2(0, 350);
        Send(actor, 3);
        Require(LiveBoss() == null, "valid region does not bypass stone reach");
        MoveTo(actor, source);
        actor.dead = true;
        Send(actor, 3);
        actor.dead = false;
        Send(actor, 4);
        Require(LiveBoss() == null, "dead challenges and retry without a challenge rejected");
        Require(Decode(3) != null && Decode(4) != null && Decode(5) != null && Decode(6) != null,
            "Rampart and Rime challenge/retry actions decode at their assigned values");
        Require(Decode(byte.MaxValue) == null && Decode(3, 0) == null,
            "unknown values and overlong action payloads rejected");
        Require(Decode(0) != null && Decode(1) != null && Decode(2) != null, "legacy boundary action values retained");

        var worldSession = typeof(BoundaryStoneTravelSystem).GetProperty("WorldSession", InstancePrivate)
            .GetValue(ModContent.GetInstance<BoundaryStoneTravelSystem>());
        Require((Guid)worldSession != Guid.Empty, "fixture received the shared world session");
        Require(Equals(stone, typeof(RampartWardenEncounter).GetMethod("FindNearbyStone", StaticPrivate)
            .Invoke(null, new object[] { actor })), "fixture sand and stone are eligible");
        Require((bool)typeof(RampartWardenEncounter).GetMethod("TryFindSpawn", StaticPrivate)
            .Invoke(null, new object[] { source.ToWorldCoordinates(24, BoundaryStoneTile.Height * 16), 1, Vector2.Zero }),
            "fixture provides reachable terrain for spawning");
        Send(actor, 3);
        RampartWardenBoss boss = LiveBoss() ?? throw Failure("valid sandy wasteland challenge did not spawn");
        boss.NPC.netUpdate = false;
        Send(actor, 3);
        Require(ReferenceEquals(LiveBoss(), boss) && BoundaryStoneTravelSystem.TryRest(actor, stone) == BoundaryStoneResult.BossActive,
            "duplicate challenge and stone rest rejected during a live fight");
        Mod.Logger.Info("RAMPART_WARDEN_CHECK stage, region, inside wall, lit source, reach, client role, legacy route and live lock verified");

        AdvanceToWarning(boss, actor, "Plain");
        AimForBlade(boss, actor);
        ResetHurt(actor);
        Advance(boss);
        Require(actor.statLife < actor.statLifeMax2 && State(boss) == "Impact", "plain blade geometry deals damage once");
        AdvanceToWarning(boss, actor, "RedChain");
        int initialFacing = Read<int>(boss, "facing");
        ulong previous = 0;
        int[] qiLeft = { 75, 45, 5 };
        for (int index = 0; index < qiLeft.Length; index++)
        {
            Player parrier = index == 1 ? peer : actor;
            Player bystander = parrier == actor ? peer : actor;
            PostureAttack red = Read<PostureAttack>(boss, "strike");
            Require(Read<int>(boss, "cutIndex") == index && red.Cue == PostureCue.Red && red.Id > previous,
                "each red beat has its own posture identity");
            CheckReplica(boss, "Warning");
            AimForBlade(boss, parrier);
            AimForBlade(boss, bystander);
            ResetHurt(actor);
            ResetHurt(peer);
            SetTick(red.ParryOpensAtTick.Value - 1);
            Require(Press(boss, parrier, red.Id) == PosturePressResult.OutsideWindow, "red window cannot open early");
            SetTick(red.ParryOpensAtTick.Value);
            Require(Press(boss, parrier, red.Id) == PosturePressResult.Parried
                && Press(boss, bystander, red.Id) == PosturePressResult.Stale, "another player cannot parry an already cancelled beat");
            boss.AI();
            Require(State(boss) == "Cancelled" && Read<BossPosture>(boss, "posture").Qi == qiLeft[index],
                "cancelled red spends Qi exactly once");
            CheckReplica(boss, "Cancelled");
            SetTick(red.ImpactTick);
            boss.AI();
            Require(actor.statLife == actor.statLifeMax2 && peer.statLife == peer.statLifeMax2,
                "cancelled red does not damage either near player");
            previous = red.Id;
            if (index < qiLeft.Length - 1)
            {
                actor.Center = peer.Center = Read<Vector2>(boss, "origin") + new Vector2(-initialFacing * 47, -22);
                Advance(boss);
                Require(Read<int>(boss, "facing") == -initialFacing, "next red beat mirrors toward a player on the other side");
            }
        }

        actor.Center = boss.NPC.Center + new Vector2(150, 0);
        peer.Center = actor.Center - new Vector2(0, 100);
        AdvanceToWarning(boss, actor, "Charge");
        Vector2 launch = Read<Vector2>(boss, "origin"), destination = Read<Vector2>(boss, "mark");
        Require(Math.Abs(destination.X - launch.X) >= 48 && destination.Y == launch.Y, "charge predicts a level and bounded lane");
        CheckReplica(boss, "Warning");
        actor.Center = Vector2.Lerp(launch, destination, .6f) - new Vector2(0, 21);
        peer.Center = actor.Center - new Vector2(0, 90);
        ResetHurt(actor);
        ResetHurt(peer);
        Advance(boss);
        Require(State(boss) == "Rush", "warning becomes a charge");
        CheckReplica(boss, "Rush");
        int remaining = Read<int>(boss, "visualTicks");
        for (int frame = 0; frame < remaining; frame++)
        {
            SetTick(Main.GameUpdateCount + 1);
            boss.AI();
        }
        Require(State(boss) == "Impact" && Math.Abs(boss.NPC.Bottom.X - destination.X) < .1f
            && actor.statLife < actor.statLifeMax2 && peer.statLife == peer.statLifeMax2,
            "charge stops at the committed end and only hurts the player in its lane");

        AdvanceToWarning(boss, actor, "Gold");
        Vector2 impact = Read<Vector2>(boss, "mark");
        PostureAttack gold = Read<PostureAttack>(boss, "strike");
        actor.Center = impact - new Vector2(0, 17);
        peer.Center = impact + new Vector2(126, -17);
        ResetHurt(actor);
        ResetHurt(peer);
        SetTick(gold.ImpactTick);
        Require(Press(boss, actor, gold.Id) == PosturePressResult.Stale, "gold cannot be parried");
        CheckReplica(boss, "Warning");
        boss.AI();
        Require(State(boss) == "Impact" && actor.statLife < actor.statLifeMax2 && peer.statLife == peer.statLifeMax2,
            "only the player inside the committed gold area was hit");
        Advance(boss);
        Require(State(boss) == "Recovery", "gold has a recovery beat");

        AdvanceToWarning(boss, actor, "RedChain");
        boss.NPC.life = boss.NPC.lifeMax * 55 / 100;
        boss.AI();
        Require(State(boss) == "Phase" && Read<bool>(boss, "secondAct") && Read<PostureAttack>(boss, "strike") == null,
            "phase transition clears the current strike");
        CheckReplica(boss, "Phase");
        AdvanceToWarning(boss, actor, "RedChain");
        Require(Read<PostureAttack>(boss, "strike").ImpactTick - Main.GameUpdateCount == 40, "phase two opens with the faster first red beat");

        var pressure = typeof(BossPostureSystem).GetMethod("TryApplyMysticPressure", StaticPrivate);
        Require((bool)pressure.Invoke(null, new object[] { actor, boss.NPC, 100 }), "shared posture pressure can exhaust the warden");
        boss.AI();
        Require(State(boss) == "Exhausted", "Qi break opens execution");
        int before = boss.NPC.life;
        actor.Center = boss.NPC.Center + new Vector2(160, 0);
        Send(actor, 3);
        Require(boss.NPC.life == before, "execution from far away is refused");
        actor.Center = boss.NPC.Center + new Vector2(54, 0);
        Send(actor, 3);
        Send(peer, 3);
        Require(before - boss.NPC.life == boss.NPC.lifeMax * 15 / 100, "nearest execution succeeds once");
        Mod.Logger.Info("RAMPART_WARDEN_CHECK dual-player red cancellation, charge, gold, phase, recovery, execution and cue receive snapshots verified");

        actor.dead = peer.dead = true;
        for (int frame = 0; frame < 150; frame++)
        {
            SetTick(Main.GameUpdateCount + 1);
            boss.AI();
        }
        Require(LiveBoss() == null && !world.FirstVictory && CountItems<MinghuiTongchen>() == 0,
            "party wipe withdraws without granting a clear or loot");
        actor.dead = peer.dead = false;
        Main.dungeonX = source.X;
        MoveTo(actor, other);
        Send(actor, 4);
        Require(LiveBoss() == null, "another valid stone does not redeem the retry");
        MoveTo(peer, source);
        Send(peer, 4);
        RampartWardenBoss retry = LiveBoss() ?? throw Failure("other participating player could not retry at the source");
        Require(Read<BossPosture>(retry, "posture").Qi == 100 && !Read<bool>(retry, "secondAct"),
            "retry starts a clean fight");
        Kill(retry, peer);
        Require(world.FirstVictory && CountItems<MinghuiTongchen>() == 1 && CountItems<RampartForgedIron>() is >= 4 and <= 6
            && CountItems<InnerWayNotes>() == 3, "first clear grants exactly one book, iron and notes");
        Require(!ModContent.GetInstance<ShadowPuppetEncounter>().FirstVictory, "warden clear independent of puppet save");
        TestWorldWire(world);

        MoveTo(actor, source);
        Send(actor, 4);
        Require(LiveBoss() == null, "retry consumed by a successful start");
        int iron = CountItems<RampartForgedIron>();
        Send(actor, 3);
        Kill(LiveBoss() ?? throw Failure("free same-world rematch did not spawn"), actor);
        Require(CountItems<MinghuiTongchen>() == 1 && CountItems<RampartForgedIron>() > iron
            && CountItems<InnerWayNotes>() == 4, "repeat rewards iron and notes with a single lifetime world book");
        Mod.Logger.Info("RAMPART_WARDEN_CHECK wipe, source-bound co-op retry, first clear, world snapshot and repeat loot verified");
    }

    private void Reload(Player actor, RampartWardenEncounter world)
    {
        Require(world.FirstVictory && !ModContent.GetInstance<ShadowPuppetEncounter>().FirstVictory,
            "first victory survived reloading its own world flag");
        Require(BoundaryStoneEntity.TryGetAt(Site.X, Site.Y, out var stone) && stone.IsLit, "source survived save and reload");
        MoveTo(actor, Site);
        Send(actor, 4);
        Require(LiveBoss() == null, "failed challenge state is session-only");
        Send(actor, 3);
        Kill(LiveBoss() ?? throw Failure("post-reload rematch unavailable"), actor);
        Require(CountItems<MinghuiTongchen>() == 0 && CountItems<RampartForgedIron>() is >= 4 and <= 6,
            "post-reload kill still drops iron once and no first-clear book");
    }

    private static void CheckReplica(RampartWardenBoss source, string state)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        using var reader = new BinaryReader(stream);
        source.SendExtraAI(writer);
        stream.Position = 0;
        var replica = new RampartWardenBoss();
        WithClientMode(() => replica.ReceiveExtraAI(reader));
        Require(stream.Position == stream.Length && State(replica) == state, "receiver consumed complete " + state + " snapshot");
        foreach (string field in new[] { "move", "facing", "cutIndex", "secondAct", "visualTicks", "origin", "mark" })
            Require(Equals(Read<object>(source, field), Read<object>(replica, field)), state + " receiver field " + field);
    }

    private static void TestWorldWire(RampartWardenEncounter world)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        using var reader = new BinaryReader(stream);
        world.NetSend(writer);
        stream.Position = 0;
        var view = new RampartWardenEncounter();
        WithClientMode(() => view.NetReceive(reader));
        Require(view.FirstVictory && stream.Position == stream.Length, "client receives completed first victory flag");
    }

    private static void WithClientMode(Action action)
    {
        int previous = Main.netMode;
        try
        {
            Main.netMode = NetmodeID.MultiplayerClient;
            action();
        }
        finally
        {
            Main.netMode = previous;
        }
    }

    private static void PrepareArena(Point16 first, Point16 last)
    {
        int floor = first.Y + BoundaryStoneTile.Height;
        for (int x = first.X - 35; x <= last.X + 28; x++)
        for (int y = first.Y - 20; y <= floor + 14; y++)
        {
            Tile tile = Main.tile[x, y];
            tile.ClearEverything();
            if (y >= floor)
            {
                tile.HasTile = true;
                tile.TileType = TileID.Stone;
            }
        }
    }

    private static void SetSandBelow(Point16 site)
    {
        for (int x = site.X - 22; x <= site.X + 22; x++)
        for (int y = site.Y + 7; y <= site.Y + 14; y++)
            Main.tile[x, y].TileType = TileID.Sandstone;
    }

    private static void SetWall(Point16 site, ushort wall) => Main.tile[site.X + 1, site.Y + 2].WallType = wall;

    private static BoundaryStoneReference PlaceStone(Point16 site)
    {
        int type = ModContent.TileType<BoundaryStoneTile>();
        Point16 origin = TileObjectData.GetTileData(type, 0).Origin;
        int x = site.X + origin.X, y = site.Y + origin.Y;
        Require(TileObject.CanPlace(x, y, type, 0, 1, out TileObject placement) && TileObject.Place(placement), "fixture stone placed");
        TileObjectData.CallPostPlacementPlayerHook(x, y, type, 0, 1, placement.alternate, placement);
        Require(BoundaryStoneEntity.TryGetAt(x, y, out var stone), "fixture stone entity");
        return new BoundaryStoneReference(site, stone.ID);
    }

    private static Player TestPlayer(int slot) => new() { whoAmI = slot, active = true, direction = 1, statLife = 500, statLifeMax2 = 500 };
    private static void MoveTo(Player player, Point16 site) => player.Bottom = site.ToWorldCoordinates(24, BoundaryStoneTile.Height * 16);
    private static void AimForBlade(RampartWardenBoss boss, Player player) =>
        player.Center = Read<Vector2>(boss, "origin") + new Vector2(Read<int>(boss, "facing") * 26, -21);

    private static void ResetHurt(Player player)
    {
        player.statLife = player.statLifeMax2;
        player.immune = false;
        player.immuneTime = 0;
        Array.Clear(player.hurtCooldowns);
    }

    private static void Kill(RampartWardenBoss boss, Player player)
    {
        boss.NPC.PlayerInteraction(player.whoAmI);
        boss.NPC.StrikeNPC(new NPC.HitInfo { Damage = 10_000, SourceDamage = 10_000, HitDirection = 1 },
            noPlayerInteraction: true);
        Require(LiveBoss() == null, "boss defeated through engine loot path");
    }

    private static void AdvanceToWarning(RampartWardenBoss boss, Player actor, string move)
    {
        for (int count = 0; count < 40; count++)
        {
            if (State(boss) == "Warning" && Read<object>(boss, "move").ToString() == move)
                return;
            if (State(boss) == "Wait" && move != "Charge")
                actor.Center = boss.NPC.Center + new Vector2(49, 0);
            Advance(boss);
        }
        throw Failure("did not reach warning " + move);
    }

    private static void Advance(RampartWardenBoss boss)
    {
        SetTick(Math.Max(Main.GameUpdateCount + 1, Read<ulong>(boss, "until")));
        boss.AI();
    }

    private static Action<Player> Decode(params byte[] bytes)
    {
        using var reader = new BinaryReader(new MemoryStream(bytes));
        return (Action<Player>)ReadAction.Invoke(null, new object[] { reader });
    }

    private static void Send(Player player, byte value) => Decode(value).Invoke(player);
    private static PosturePressResult Press(RampartWardenBoss boss, Player player, ulong attack) =>
        BossPostureSystem.ResolvePress(player, Read<ulong>(boss, "encounter"), attack);
    private static void SetTick(ulong tick) => Clock.SetValue(null, (uint)tick);
    private static RampartWardenBoss LiveBoss() => Main.npc.Where(n => n.active).Select(n => n.ModNPC)
        .OfType<RampartWardenBoss>().SingleOrDefault();
    private static int CountItems<T>() where T : ModItem => Main.item.Where(item => item.active && item.type == ModContent.ItemType<T>())
        .Sum(item => item.stack);
    private static T Read<T>(RampartWardenBoss boss, string field) =>
        (T)typeof(RampartWardenBoss).GetField(field, InstancePrivate).GetValue(boss);
    private static string State(RampartWardenBoss boss) => Read<object>(boss, "beat").ToString();
    private static Exception Failure(string message) => new InvalidOperationException("RAMPART_WARDEN_CHECK FAIL " + message);

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw Failure(message);
    }
}
