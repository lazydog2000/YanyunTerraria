using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Growth;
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

namespace ShaleveilWardenVerification;

public sealed class ShaleveilWardenVerificationSystem : ModSystem
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    private const BindingFlags Static = BindingFlags.NonPublic | BindingFlags.Static;
    private static readonly FieldInfo Clock = typeof(Main).GetField("_gameUpdateCount", Static);
    private static ShaleveilWardenBoss Live => Main.npc.Where(npc => npc.active).Select(npc => npc.ModNPC)
        .OfType<ShaleveilWardenBoss>().SingleOrDefault();

    public override void PostWorldLoad()
    {
        if (!Main.dedServ)
            return;
        var encounter = ModContent.GetInstance<ShaleveilWardenEncounter>();
        switch (Environment.GetEnvironmentVariable("PHOB49_SCENARIO"))
        {
            case "reload":
                Require(encounter.FirstVictory && Live == null, "world reload preserved victory and ended the encounter");
                Require(Decode(7) != null && Decode(8) != null, "action IDs stay registered after reload");
                Pass("reload");
                return;
            case "fight":
                break;
            default:
                return;
        }

        uint start = Main.GameUpdateCount;
        var oldPlayers = Main.player.Take(3).ToArray();
        var players = Enumerable.Range(0, 3).Select(index =>
            new Player { whoAmI = index, active = true, direction = 1, statLifeMax2 = 500, statLife = 500 }).ToArray();
        try
        {
            Array.Copy(players, Main.player, players.Length);
            VerifyFight(encounter, players);
        }
        finally
        {
            Array.Copy(oldPlayers, Main.player, oldPlayers.Length);
            Clock.SetValue(null, start);
        }
        WorldFile.SaveWorld();
        Pass("fight");
    }

    private void VerifyFight(ShaleveilWardenEncounter encounter, Player[] players)
    {
        var (actor, partner, observer) = (players[0], players[1], players[2]);
        var desert = new Point16(Main.spawnTileX + 14, Main.spawnTileY - 35);
        var temple = new Point16(desert.X + 74, desert.Y);
        var stoneInTemple = new Point16(temple.X + 15, temple.Y);
        var forest = new Point16(temple.X + 76, temple.Y);
        Require(!encounter.FirstVictory, "legacy world starts without this victory");
        Require(Enumerable.Range(0, 11).All(id => Decode((byte)id) != null) && Decode(7, 0) == null
            && Decode(8, 0) == null && Decode(byte.MaxValue) == null, "action IDs and exact request lengths");
        Require(Language.Exists("Mods.DrunkenTwinForms.Preparation.ShaleveilWarden")
            && Language.Exists("Mods.DrunkenTwinForms.NPCs.ShaleveilWardenBoss.DisplayName")
            && Language.Exists("Mods.DrunkenTwinForms.Items.GildedShale.DisplayName"), "journal, NPC and item keys");
        Require(HasRecipe<LionRoarScroll>() && HasRecipe<GoldenBodyScroll>() && HasRecipe<PressureTuningStone>()
            && HasRecipe<RecoveryTuningStone>() && HasRecipe<EdgeTuningStone>() && HasRecipe<FocusTuningStone>(),
            "gilded shale connects to both scrolls and all four existing tuning outputs");

        PrepareSite(desert, TileID.Sandstone);
        PrepareSite(temple, TileID.Stone);
        PrepareSite(forest, TileID.Stone);
        for (int x = temple.X + 13; x < temple.X + 26; x++)
        for (int y = temple.Y - 13; y < temple.Y + 9; y++)
            Main.tile[x, y].WallType = WallID.LihzahrdBrickUnsafe;
        var desertStone = Place(desert);
        Place(temple);
        Place(stoneInTemple);
        Place(forest);
        MoveTo(partner, forest);
        MoveTo(observer, forest);
        var challenge = Decode(7);
        var retry = Decode(8);

        Main.hardMode = true;
        NPC.downedMechBoss1 = true;
        NPC.downedPlantBoss = NPC.downedGolemBoss = NPC.downedMoonlord = false;
        MoveTo(actor, desert);
        challenge(actor);
        Require(Live == null, "stage five and unlit venue rejected");
        Light(actor, desert);
        challenge(actor);
        Require(Live == null, "lit venue remains locked until stage six");
        NPC.downedPlantBoss = true;
        MoveTo(actor, temple);
        challenge(actor);
        Require(Live == null, "stage six still requires a lit venue");
        Light(actor, temple);
        Light(actor, stoneInTemple);
        MoveTo(actor, forest);
        Light(actor, forest);
        challenge(actor);
        Require(Live == null, "ordinary forest venue rejected");
        MoveTo(actor, stoneInTemple);
        challenge(actor);
        Require(Live == null, "stone inside Lihzahrd walls rejected");

        MoveTo(actor, desert);
        actor.Center -= new Vector2(0, 400);
        challenge(actor);
        Require(Live == null, "out-of-reach stone rejected");
        MoveTo(actor, desert);
        retry(actor);
        Require(Live == null, "retry requires this connection's failed attempt");
        int eye = NPC.NewNPC(actor.GetSource_FromThis(), (int)actor.Center.X, (int)actor.Bottom.Y, NPCID.EyeofCthulhu);
        challenge(actor);
        Require(Live == null, "vanilla boss prevents duplicate arena");
        Main.npc[eye].active = false;

        BlockSpawn(desert, true);
        challenge(actor);
        Require(Live == null && BoundaryStoneEntity.TryGetAt(desert.X, desert.Y, out var blockedStone) && blockedStone.IsLit,
            "inadequate clearance denies the request and preserves the lit stone");
        BlockSpawn(desert, false);

        challenge(actor);
        var boss = Live ?? throw new InvalidOperationException("desert challenge failed");
        challenge(actor);
        Require(Live == boss && boss.ChallengeSource == desertStone && boss.IsParticipant(actor)
            && !boss.IsParticipant(partner), "server accepts one challenge and records the starter");
        Pass("entry-and-recipes");

        Near(boss, actor, 1);
        Expect(boss, players, "Cut", "Warning");
        Rectangle blade = Get<Rectangle>(boss, "BladeBounds");
        PlaceIn(actor, blade);
        partner.Center = new Vector2(blade.Right + partner.width + 1, blade.Center.Y);
        Expect(boss, players, "Cut", "Impact");
        Require(actor.statLife < 500 && partner.statLife == 500, "only a player inside the committed blade band is hit");
        ResetHurt(actor);
        MoveTo(partner, forest);
        Near(boss, actor, -1);
        Expect(boss, players, "Red", "Warning");
        blade = Get<Rectangle>(boss, "BladeBounds");
        Require(Get<int>(boss, "facing") == -1 && blade.Right < Get<Vector2>(boss, "bladeOrigin").X,
            "left-facing red mirrors the hitbox");
        PlaceIn(actor, blade);
        PlaceIn(partner, blade);
        var strike = Get<PostureAttack>(boss, "strike");
        Require(Press(boss, actor, strike.Id) == PosturePressResult.OutsideWindow, "early V press rejected");
        Until(boss, players, () => Main.GameUpdateCount == strike.ParryOpensAtTick);
        Require(Press(boss, actor, strike.Id) == PosturePressResult.Parried
            && Press(boss, partner, strike.Id) == PosturePressResult.Stale, "red segment is consumed once");
        Step(boss, players);
        Require(State(boss, "beat") == "Cancelled", "red uses the broken needle state");
        Until(boss, players, () => State(boss, "beat") == "Recover");
        Require(actor.statLife == 500 && partner.statLife == 500, "the cancelled cut never resolves damage");
        boss.NPC.PlayerInteraction(partner.whoAmI);
        Step(boss, players);
        Require(boss.IsParticipant(partner), "in-range engine hit participation is recorded");
        var substitute = new Player { whoAmI = partner.whoAmI, active = true, Center = partner.Center };
        try
        {
            Main.player[substitute.whoAmI] = substitute;
            Step(boss, players);
            Require(!boss.IsParticipant(substitute), "reused player slot does not inherit hit participation");
            boss.NPC.PlayerInteraction(substitute.whoAmI);
            Step(boss, players);
            Require(boss.IsParticipant(substitute), "the new connection can earn participation by hitting");
        }
        finally
        {
            Main.player[partner.whoAmI] = partner;
        }
        Pass("blade-and-deflect");

        boss.NPC.life = boss.NPC.lifeMax * 72 / 100;
        Step(boss, players);
        Require(State(boss, "beat") == "Shift" && boss.NPC.dontTakeDamage, "phase shift has a protected pause");
        Expect(boss, players, "Ambush", "Hidden");
        var revealTarget = (IWindSenseRevealTarget)boss;
        Require(revealTarget.CanRevealWithWindSense(actor) && !revealTarget.CanRevealWithWindSense(observer),
            "only players in the arena can reveal the concealed target");
        Require(!boss.NPC.chaseable && boss.NPC.dontTakeDamage && !Get<bool>(boss, "revealed"),
            "unrevealed concealment disables targeting and damage");
        Snapshot(boss);
        Near(boss, observer, 1);
        Pulse(observer, 2);
        for (int i = 0; i < 24; i++)
            Step(boss, players);
        Require(!Get<bool>(boss, "revealed") && MarkTicks(boss) == 0, "rank two crossing the hidden body cannot reveal");
        MoveTo(observer, forest);
        Near(boss, actor, 1);
        Pulse(actor, 3);
        Until(boss, players, () => Get<bool>(boss, "revealed"));
        Require(State(boss, "beat") == "Hidden" && boss.NPC.chaseable && !boss.NPC.dontTakeDamage,
            "rank three opens the true body during concealment");
        int qiAfterThird = Get<BossPosture>(boss, "posture").Qi;
        Snapshot(boss);
        int thirdMarkEnd = checked((int)Main.GameUpdateCount) + MarkTicks(boss);
        Near(boss, partner, -1);
        Pulse(partner, 4);
        Until(boss, players, () => Main.GameUpdateCount + MarkTicks(boss) > thirdMarkEnd);
        Require(Get<BossPosture>(boss, "posture").Qi < qiAfterThird, "rank four refreshes the reveal and applies pressure");
        Snapshot(boss);
        Expect(boss, players, "Ambush", "Warning");
        Require(!Get<bool>(boss, "revealed") && !revealTarget.CanRevealWithWindSense(actor)
            && Get<int>(boss, "ticks") >= 30, "emergence clears the special reveal and gives a dodge or V window");
        PlaceIn(actor, Get<Rectangle>(boss, "BladeBounds"));
        Expect(boss, players, "Ambush", "Impact");
        Require(actor.statLife < 500, "emergence hits only after its committed warning");
        Pass("concealment-wind-and-snapshots");

        ResetHurt(actor);
        ResetHurt(partner);
        MoveTo(actor, desert);
        MoveTo(partner, forest);
        boss.NPC.life = boss.NPC.lifeMax * 35 / 100;
        Step(boss, players);
        Require(State(boss, "phase") == "Effigy" && State(boss, "beat") == "Shift", "final shift waits before attacking");
        Expect(boss, players, "Effigy", "Warning");
        object field = Get<object>(boss, "effigy");
        Rectangle bounds = Get<Rectangle>(field, "Bounds");
        Require(bounds.Width == 104 && bounds.Height == 64, "gold ring's fixed footprint");
        Snapshot(boss);
        PlaceIn(partner, bounds);
        actor.Center = new Vector2(bounds.Right + actor.width + 1, bounds.Center.Y);
        Vector2 caster = boss.NPC.Center;
        boss.NPC.Center += new Vector2(148, 0);
        Require(Get<Rectangle>(Get<object>(boss, "effigy"), "Bounds") == bounds, "projection is anchored independently of caster");
        boss.NPC.Center = caster;
        Require(Press(boss, partner, Get<PostureAttack>(boss, "strike").Id) == PosturePressResult.Stale, "gold cannot be parried");
        Expect(boss, players, "Effigy", "Impact");
        Require(actor.statLife == 500 && partner.statLife < 500 && boss.IsParticipant(partner),
            "gold hurts inside the ring and records the affected participant");
        Near(boss, actor, 1);
        MoveTo(partner, forest);
        Expect(boss, players, "Red", "Warning");
        Require(Get<object>(boss, "effigy") == null && Get<PostureAttack>(boss, "strike").Cue == PostureCue.Red,
            "the next red cut has its own blade warning and no retained field");
        Pass("effigy-and-red");

        actor.dead = partner.dead = observer.dead = true;
        Until(boss, players, () => !boss.NPC.active);
        Require(!encounter.FirstVictory && CountItems<GildedShale>() == 0 && CountItems<GuiyanJing>() == 0,
            "withdrawal retires the arena without loot or victory");
        actor.dead = partner.dead = observer.dead = false;
        MoveTo(actor, temple);
        retry(actor);
        Require(Live == null, "second valid venue cannot spend the first stone's retry");
        MoveTo(observer, desert);
        retry(observer);
        Require(Live == null, "spectator has no retry record");
        MoveTo(observer, forest);
        MoveTo(partner, desert);
        retry(partner);
        boss = Live ?? throw new InvalidOperationException("participating partner could not retry from the original stone");
        Require(State(boss, "phase") == "Blade" && boss.ChallengeSource == desertStone, "retry resets local state");
        Defeat(boss);
        int firstShale = CountItems<GildedShale>();
        Require(encounter.FirstVictory && firstShale is >= 3 and <= 5 && CountItems<GuiyanJing>() == 1,
            "first clear grants shale and the existing book once");
        MoveTo(actor, desert);
        retry(actor);
        Require(Live == null, "successful retry clears old attempts for the stone");
        MoveTo(actor, temple);
        challenge(actor);
        Defeat(Live ?? throw new InvalidOperationException("temple exterior rematch failed"));
        Require((CountItems<GildedShale>() - firstShale) is >= 3 and <= 5 && CountItems<GuiyanJing>() == 1,
            "rematch adds shale without duplicating the book");
        Pass("retry-and-loot");
    }

    private static void PrepareSite(Point16 site, ushort floor)
    {
        for (int x = site.X - 30; x <= site.X + 30; x++)
        for (int y = site.Y - 19; y <= site.Y + 18; y++)
        {
            Tile tile = Main.tile[x, y];
            tile.ClearEverything();
            if (y >= site.Y + BoundaryStoneTile.Height && y <= site.Y + 12)
            {
                tile.HasTile = true;
                tile.TileType = floor;
            }
        }
    }

    private static void BlockSpawn(Point16 site, bool blocked)
    {
        for (int x = site.X - 16; x <= site.X + 18; x++)
        for (int y = site.Y - 10; y < site.Y + BoundaryStoneTile.Height; y++)
        {
            if (x >= site.X - 3 && x <= site.X + 5)
                continue;
            Tile tile = Main.tile[x, y];
            tile.HasTile = blocked;
            if (blocked)
                tile.TileType = TileID.Stone;
        }
    }

    private static BoundaryStoneReference Place(Point16 site)
    {
        int type = ModContent.TileType<BoundaryStoneTile>();
        Point16 origin = TileObjectData.GetTileData(type, 0).Origin;
        int x = site.X + origin.X, y = site.Y + origin.Y;
        Require(TileObject.CanPlace(x, y, type, 0, 1, out TileObject placement) && TileObject.Place(placement), "place fixture stone");
        TileObjectData.CallPostPlacementPlayerHook(x, y, type, 0, 1, placement.alternate, placement);
        Require(BoundaryStoneEntity.TryGetAt(x, y, out var stone), "fixture stone has a tile entity");
        return new(site, stone.ID);
    }

    private static void Light(Player player, Point16 site)
    {
        MoveTo(player, site);
        BoundaryStoneSystem.TryActivate(player, site.X, site.Y);
        Require(BoundaryStoneEntity.TryGetAt(site.X, site.Y, out var stone) && stone.IsLit, "light fixture stone");
    }

    private static void Step(ShaleveilWardenBoss boss, Player[] players)
    {
        Clock.SetValue(null, Main.GameUpdateCount + 1u);
        boss.AI();
        boss.NPC.position += boss.NPC.velocity;
        foreach (Player player in players)
            player.GetModPlayer<WindSensePlayer>().PostUpdate();
    }

    private static void Until(ShaleveilWardenBoss boss, Player[] players, Func<bool> reached)
    {
        for (int i = 0; i < 1000 && !reached(); i++)
            Step(boss, players);
        Require(reached(), $"timed out at {State(boss, "phase")}/{State(boss, "move")}/{State(boss, "beat")}");
    }

    private static void Expect(ShaleveilWardenBoss boss, Player[] players, string move, string beat) =>
        Until(boss, players, () => State(boss, "move") == move && State(boss, "beat") == beat);

    private static void Snapshot(ShaleveilWardenBoss boss)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        using var reader = new BinaryReader(stream);
        var mirrorNPC = new NPC();
        mirrorNPC.SetDefaults(boss.Type);
        var mirror = (ShaleveilWardenBoss)mirrorNPC.ModNPC;
        boss.SendExtraAI(writer);
        stream.Position = 0;
        mirror.ReceiveExtraAI(reader);
        foreach (string key in new[] { "phase", "beat", "move", "facing", "ticks", "revealed", "diveOrigin", "bladeOrigin", "effigy" })
            Require(Equals(Get<object>(boss, key), Get<object>(mirror, key)), "extra AI preserves " + key);
        Require(stream.Position == stream.Length && mirrorNPC.dontTakeDamage == boss.NPC.dontTakeDamage
            && mirrorNPC.chaseable == boss.NPC.chaseable, "replica reconstructs visibility and consumes the exact packet");
    }

    private static Action<Player> Decode(params byte[] bytes)
    {
        using var reader = new BinaryReader(new MemoryStream(bytes));
        return (Action<Player>)typeof(BoundaryStoneTravelSystem).GetMethod("ReadAction", Static)
            .Invoke(null, new object[] { reader });
    }

    private static bool HasRecipe<T>() where T : ModItem => Main.recipe.Take(Recipe.numRecipes)
        .Any(recipe => recipe.createItem.type == ModContent.ItemType<T>()
            && recipe.acceptedGroups.Any(group =>
                RecipeGroup.recipeGroups[group].ValidItems.Contains(ModContent.ItemType<GildedShale>())));

    private static PosturePressResult Press(ShaleveilWardenBoss boss, Player player, ulong attackId) =>
        BossPostureSystem.ResolvePress(player, Get<ulong>(boss, "postureId"), attackId);
    private static int MarkTicks(ShaleveilWardenBoss boss) => Get<int>(boss.NPC.GetGlobalNPC<WindSenseExposure>(), "RevealVisualTicks");
    private static string State(ShaleveilWardenBoss boss, string key) => Get<object>(boss, key).ToString();
    private static T Get<T>(object obj, string member)
    {
        Type type = obj.GetType();
        return (T)(type.GetField(member, Private) is { } field ? field.GetValue(obj)
            : type.GetProperty(member, Private).GetValue(obj));
    }

    private static void Pulse(Player player, int rank)
    {
        var wind = player.GetModPlayer<WindSensePlayer>();
        wind.LoadData(new TagCompound { ["windSenseRank"] = rank, ["learnedSecondRank"] = true });
        Require((bool)typeof(WindSensePlayer).GetMethod("TryPulse", Private).Invoke(wind, null), "start real wind sense pulse");
    }

    private static void MoveTo(Player player, Point16 tile) => player.Center = tile.ToWorldCoordinates(18, 44);
    private static void Near(ShaleveilWardenBoss boss, Player player, int facing) =>
        player.Center = boss.NPC.Center + new Vector2(facing * 70, 4);
    private static void PlaceIn(Player player, Rectangle area) => player.Center = area.Center.ToVector2();
    private static void ResetHurt(Player player)
    {
        player.statLife = player.statLifeMax2;
        player.immune = false;
        player.immuneTime = 0;
        Array.Clear(player.hurtCooldowns);
    }

    private static void Defeat(ShaleveilWardenBoss boss) =>
        boss.NPC.StrikeNPC(new NPC.HitInfo { Damage = boss.NPC.life }, noPlayerInteraction: true);
    private static int CountItems<T>() where T : ModItem =>
        Main.item.Where(item => item.active && item.type == ModContent.ItemType<T>()).Sum(item => item.stack);
    private void Pass(string scenario) => Mod.Logger.Info("SHALEVEIL_CHECK PASS " + scenario);
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("SHALEVEIL_CHECK FAIL " + message);
    }
}
