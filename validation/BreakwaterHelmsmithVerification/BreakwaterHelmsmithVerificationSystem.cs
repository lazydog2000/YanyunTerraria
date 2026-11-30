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

namespace BreakwaterHelmsmithVerification;

public sealed class BreakwaterHelmsmithVerificationSystem : ModSystem
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo Clock = typeof(Main).GetField("_gameUpdateCount", BindingFlags.Static | BindingFlags.NonPublic);
    private static BreakwaterHelmsmithBoss Live => Main.npc.Where(n => n.active).Select(n => n.ModNPC)
        .OfType<BreakwaterHelmsmithBoss>().SingleOrDefault();

    public override void PostWorldLoad()
    {
        if (!Main.dedServ)
            return;
        var encounter = ModContent.GetInstance<BreakwaterHelmsmithEncounter>();
        switch (Environment.GetEnvironmentVariable("PHOB50_SCENARIO"))
        {
            case "fight":
                uint before = Main.GameUpdateCount;
                Player[] initial = Main.player.Take(2).ToArray();
                try
                {
                    Main.player[0] = MakePlayer(0);
                    Main.player[1] = MakePlayer(1);
                    VerifyFight(encounter, Main.player[0], Main.player[1]);
                }
                finally
                {
                    Array.Copy(initial, Main.player, 2);
                    Clock.SetValue(null, before);
                }
                WorldFile.SaveWorld();
                Pass("fight");
                break;
            case "reload":
                Require(encounter.FirstVictory && Live == null, "first victory reloads without an encounter");
                Pass("reload");
                break;
        }
    }

    private void VerifyFight(BreakwaterHelmsmithEncounter encounter, Player actor, Player partner)
    {
        Action<Player> challenge = Decode(9), retry = Decode(10);
        Require(Enumerable.Range(0, 7).All(n => Decode((byte)n) != null)
            && challenge != null && retry != null && Decode(9, 0) == null && Decode(byte.MaxValue) == null, "action mapping");
        Require(!encounter.FirstVictory && CountCores() == 0, "old world starts clear");
        Require(Language.Exists("Mods.DrunkenTwinForms.BreakwaterHelmsmith.Started")
            && Language.Exists("Mods.DrunkenTwinForms.Preparation.BreakwaterHelmsmith")
            && Language.Exists("Mods.DrunkenTwinForms.Items.TidefireTuningCache.Tooltip"), "localization loaded");
        VerifyRecipe();

        int starts = 0, losses = 0, wins = 0, hurts = 0;
        encounter.Started += Started;
        encounter.Ended += Ended;
        encounter.PlayerDamaged += Damaged;
        try
        {
            int y = (int)Main.worldSurface - 20;
            Point16 site = new(140, y);
            Point16 other = new(215, y);
            Point16 inland = new(Main.spawnTileX, y);
            foreach (Point16 tile in new[] { site, other, inland })
                PlaceStone(tile);
            MoveTo(actor, site);
            NPC.downedMoonlord = false;
            challenge(actor);
            Require(Live == null, "pre-Moon Lord rejection");
            NPC.downedMoonlord = true;
            challenge(actor);
            Require(Live == null, "unlit beach rejection");
            foreach (Point16 tile in new[] { site, other, inland })
            {
                MoveTo(actor, tile);
                Require(BoundaryStoneSystem.TryActivate(actor, tile.X, tile.Y) is
                    BoundaryStoneActivation.Lit or BoundaryStoneActivation.FirstBiomeDiscovery, "boundary stone lit");
            }
            challenge(actor);
            Require(Live == null, "inland lit stone rejection");
            MoveTo(actor, site);
            int floor = site.Y + BoundaryStoneTile.Height;
            Tile blocked = Main.tile[site.X + 7, floor - 1];
            blocked.LiquidAmount = 255;
            int health = actor.statLife;
            Vector2 position = actor.position;
            challenge(actor);
            Require(Live == null && actor.position == position && actor.statLife == health
                && blocked.LiquidAmount == 255 && !encounter.FirstVictory, "wet center lane rejected without mutation");
            blocked.LiquidAmount = 0;

            retry(actor);
            Require(Live == null, "retry requires a loss");
            challenge(actor);
            var boss = Live ?? throw new InvalidOperationException("beach summons the boss");
            challenge(actor);
            Require(Live == boss && starts == 1 && boss.HasParticipated(actor) && !boss.HasParticipated(partner),
                "single challenge and scoped participants");
            VerifyVanillaParticipant(boss, actor, partner);
            Pass("entry-and-beach");

            VerifySealed(boss, actor, partner);
            Require(hurts >= 2, "only actual wounds use the damage callback");
            VerifyOpen(boss, actor, partner);
            Pass("vehicle-fire-parry-and-client-snapshot");

            Point16 changed = new(site.X + 5, floor);
            Tile disturbed = Main.tile[changed.X, changed.Y];
            disturbed.HasTile = false;
            StepTo(boss, () => !boss.NPC.active);
            Require(losses == 1 && !encounter.FirstVictory && CountCores() == 0, "terrain edits withdraw without loot");
            disturbed.HasTile = true;
            MoveTo(actor, other);
            retry(actor);
            Require(Live == null, "retry cannot move to another beach stone");
            MoveTo(actor, site);
            retry(actor);
            boss = Live ?? throw new InvalidOperationException("same-stone retry missing");
            Require(!Get<bool>(boss, "boilerOpen") && Get<int>(boss, "fireTicks") == 0, "retry starts sealed");

            actor.dead = partner.dead = true;
            StepTo(boss, () => !boss.NPC.active);
            Require(losses == 2 && CountCores() == 0, "wipe withdraws and grants no materials");
            actor.dead = partner.dead = false;
            Heal(actor);
            MoveTo(actor, site);
            retry(actor);
            Defeat(Live ?? throw new InvalidOperationException("retry after wipe missing"));
            int first = CountCores();
            Require(wins == 1 && encounter.FirstVictory && first is >= 7 and <= 9, "first victory pays extra cores");
            retry(actor);
            Require(Live == null, "consumed retry does not resurrect the boss");
            MoveTo(actor, other);
            challenge(actor);
            Defeat(Live ?? throw new InvalidOperationException("rematch missing"));
            Require(wins == 2 && starts == 4 && CountCores() - first is >= 3 and <= 5, "rematch pays base cores");
            Pass("retry-loot-and-settlement");
        }
        finally
        {
            encounter.Started -= Started;
            encounter.Ended -= Ended;
            encounter.PlayerDamaged -= Damaged;
        }

        void Started(BreakwaterHelmsmithBoss boss)
        {
            Require(boss.StartedAtTick == Main.GameUpdateCount, "start tick is authoritative");
            starts++;
        }
        void Ended(BreakwaterHelmsmithBoss boss, bool won)
        {
            if (won)
            {
                Require(encounter.FirstVictory, "victory visible at settlement");
                wins++;
            }
            else
                losses++;
        }
        void Damaged(BreakwaterHelmsmithBoss boss, Player player, int damage)
        {
            Require(damage > 0 && boss.HasParticipated(player), "scored damage is positive and belongs to player");
            hurts++;
        }
    }

    private static void VerifyVanillaParticipant(BreakwaterHelmsmithBoss boss, Player actor, Player partner)
    {
        partner.Center = actor.Center;
        boss.NPC.PlayerInteraction(partner.whoAmI);
        Step(boss);
        Require(boss.HasParticipated(partner), "server credits an attacker whose hit callback ran on the client");
        partner.GetModPlayer<BreakwaterParticipantPlayer>().PlayerDisconnect();
        var newcomer = MakePlayer(partner.whoAmI);
        newcomer.Center = actor.Center;
        Main.player[partner.whoAmI] = newcomer;
        Step(boss);
        Require(!boss.HasParticipated(newcomer) && !boss.NPC.playerInteraction[newcomer.whoAmI],
            "a reused slot cannot inherit vanilla participation");
        Main.player[partner.whoAmI] = partner;
    }

    private static void VerifySealed(BreakwaterHelmsmithBoss boss, Player actor, Player partner)
    {
        float initial = boss.NPC.Bottom.X;
        actor.Center = new Vector2(boss.NPC.ai[0] + (initial < boss.NPC.ai[0] ? 84 : -84), boss.NPC.ai[1] - 30);
        Expect(boss, "Ram", "Warning");
        Require(Math.Abs(boss.NPC.Bottom.X - initial) > 8, "vehicle rolled along the venue");
        Rectangle ram = Prop<Rectangle>(boss, "RamBounds");
        actor.Center = ram.Center.ToVector2();
        Heal(actor);
        Expect(boss, "Ram", "Impact");
        Require(actor.statLife < actor.statLifeMax2, "neutral ram hits in range");

        Expect(boss, "LowRam", "Warning");
        Rectangle low = Prop<Rectangle>(boss, "RamBounds");
        ulong first = Parry(boss, actor, partner);
        Expect(boss, "HighRam", "Warning");
        Require(Prop<Rectangle>(boss, "RamBounds").Top < low.Top, "upper ram uses a higher damage band");
        Require(Parry(boss, actor, partner) > first, "separate fresh strike ids");

        Expect(boss, "Rush", "Warning");
        float start = Get<float>(boss, "rushStart"), end = Get<float>(boss, "rushEnd");
        Require(Math.Abs(start - end) >= 60, "gold sweep commits to a usable distance");
        float middle = (start + end) / 2f;
        actor.Center = new(middle, boss.NPC.ai[1] - 25);
        partner.Center = new(middle, boss.NPC.ai[1] - 103);
        Heal(actor);
        Heal(partner);
        Require(Press(boss, actor, Get<PostureAttack>(boss, "strike").Id) == PosturePressResult.Stale, "gold cannot be parried");
        Expect(boss, "Rush", "Recover");
        Require(actor.statLife < actor.statLifeMax2 && partner.statLife == partner.statLifeMax2
            && Math.Abs(boss.NPC.Bottom.X - end) < 1 && Get<int>(boss, "ticks") == 44,
            "gold sweep hits lower player, airborne player avoids it and the cart brakes");
        float stopped = boss.NPC.Bottom.X;
        for (int i = 0; i < 12; i++)
            Step(boss);
        Require(boss.NPC.Bottom.X == stopped, "braking leaves a stationary punish window");
    }

    private static void VerifyOpen(BreakwaterHelmsmithBoss boss, Player actor, Player partner)
    {
        boss.NPC.life = boss.NPC.lifeMax / 2;
        Step(boss);
        Require(State(boss, "beat") == "Opening" && boss.NPC.dontTakeDamage, "half-health phase gate");
        Expect(boss, "Stoke", "Warning");
        int mask = Get<int>(boss, "fireMask");
        int sector = Math.Clamp((int)(boss.NPC.Bottom.X - boss.NPC.ai[0] + 240) / 96, 0, 4);
        Require((mask & (1 << sector)) == 0 && mask is 0b01010 or 0b10101, "boiler parks in the cold sector");
        float left = boss.NPC.ai[0] - 240;
        int hotSector = (mask & 2) != 0 ? 1 : 2;
        actor.Center = new(left + hotSector * 96 + 48, boss.NPC.ai[1] - 22);
        partner.Center = new(left + sector * 96 + 48, boss.NPC.ai[1] - 22);
        Heal(actor);
        Heal(partner);
        for (int i = 0; i < 16; i++)
            Step(boss);
        Require(actor.statLife == actor.statLifeMax2 && partner.statLife == partner.statLifeMax2, "striped warning is harmless");
        Expect(boss, "Stoke", "Impact");
        Require(actor.statLife < actor.statLifeMax2 && partner.statLife == partner.statLifeMax2, "only lit floor takes fire damage");
        VerifySnapshot(boss, actor, partner);
        actor.Center += new Vector2(0, -82);
        Heal(actor);
        for (int i = 0; i < 24; i++)
            Step(boss);
        Require(actor.statLife == actor.statLifeMax2, "a jump avoids the next fire pulse");

        Expect(boss, "LowRam", "Warning");
        ulong low = Parry(boss, actor, partner);
        Expect(boss, "HighRam", "Warning");
        Parry(boss, actor, partner, exhausts: true);
        StepTo(boss, () => State(boss, "beat") == "Exhausted");
        Require(Get<int>(boss, "fireTicks") <= 18 && Get<BossPosture>(boss, "posture").Qi == 0,
            "pressure break stops active fire");
        Expect(boss, "Stoke", "Warning");
        Expect(boss, "LowRam", "Warning");
        Require(Parry(boss, actor, partner) > low, "open boiler independently commits its red sequence");
        Expect(boss, "HighRam", "Warning");
        Parry(boss, actor, partner);
        Expect(boss, "LowRam", "Warning");
        Parry(boss, actor, partner);
    }

    private static ulong Parry(BreakwaterHelmsmithBoss boss, Player actor, Player partner, bool exhausts = false)
    {
        var strike = Get<PostureAttack>(boss, "strike");
        Rectangle area = Prop<Rectangle>(boss, "RamBounds");
        actor.Center = partner.Center = area.Center.ToVector2();
        Heal(actor);
        Heal(partner);
        Require(Press(boss, actor, strike.Id) == PosturePressResult.OutsideWindow, "early red rejected");
        StepTo(boss, () => Main.GameUpdateCount == strike.ParryOpensAtTick);
        Require(Press(boss, actor, strike.Id + 1) == PosturePressResult.Stale, "wrong strike id rejected");
        Require(Press(boss, actor, strike.Id) == PosturePressResult.Parried
            && Press(boss, partner, strike.Id) == PosturePressResult.Stale, "one parry uses the shared strike");
        Step(boss);
        Require(State(boss, "beat") == (exhausts ? "Exhausted" : "Cancelled"), "parry stops the ram");
        return strike.Id;
    }

    private static void VerifySnapshot(BreakwaterHelmsmithBoss boss, Player hot, Player cold)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        using var reader = new BinaryReader(stream);
        boss.SendExtraAI(writer);
        stream.Position = 0;
        NPC npc = new();
        npc.SetDefaults(ModContent.NPCType<BreakwaterHelmsmithBoss>());
        npc.ai[0] = boss.NPC.ai[0];
        npc.ai[1] = boss.NPC.ai[1];
        var copy = (BreakwaterHelmsmithBoss)npc.ModNPC;
        copy.ReceiveExtraAI(reader);
        var fireDamage = typeof(BreakwaterHelmsmithBoss).GetMethod("FireDamage", Private);
        Require(stream.Position == stream.Length && State(copy, "beat") == State(boss, "beat")
            && Get<bool>(copy, "boilerOpen") && Get<int>(copy, "fireTicks") == Get<int>(boss, "fireTicks")
            && (bool)fireDamage.Invoke(copy, new object[] { hot }) && !(bool)fireDamage.Invoke(copy, new object[] { cold }),
            "fresh snapshot has the correct fire timer and actual marked floor");
        int life = hot.statLife, time = Get<int>(copy, "fireTicks");
        int mode = Main.netMode;
        try
        {
            Main.netMode = NetmodeID.MultiplayerClient;
            for (int i = 0; i < 24; i++)
                copy.AI();
            Require(hot.statLife == life && Get<int>(copy, "fireTicks") == time - 24,
                "client advances fire visuals without applying a damage pulse");
        }
        finally
        {
            Main.netMode = mode;
        }
    }

    private static void VerifyRecipe()
    {
        int cache = ModContent.ItemType<TidefireTuningCache>();
        var recipe = Main.recipe.Take(Recipe.numRecipes).Single(x => x.createItem.type == cache);
        Require(recipe.requiredItem.Select(x => x.type).ToHashSet().SetEquals(new[]
        {
            ModContent.ItemType<TidefireCore>(), ItemID.LunarBar, ItemID.FragmentSolar, ItemID.FragmentNebula,
            ItemID.FragmentVortex, ItemID.FragmentStardust
        }) && recipe.requiredTile.Contains(TileID.LunarCraftingStation) && recipe.Conditions.Contains(Condition.DownedMoonLord),
            "Moon Lord tuning cache recipe");
        Require(ItemDropDatabase(cache).SetEquals(new[]
        {
            ModContent.ItemType<PressureTuningStone>(), ModContent.ItemType<RecoveryTuningStone>(),
            ModContent.ItemType<EdgeTuningStone>(), ModContent.ItemType<FocusTuningStone>()
        }), "tuning cache yields the four directed stones");
    }

    private static System.Collections.Generic.HashSet<int> ItemDropDatabase(int item) =>
        Main.ItemDropsDB.GetRulesForItemID(item).OfType<Terraria.GameContent.ItemDropRules.CommonDrop>()
            .Select(rule => rule.itemId).ToHashSet();

    private static void PlaceStone(Point16 tile)
    {
        int floor = tile.Y + BoundaryStoneTile.Height;
        for (int x = tile.X - 19; x <= tile.X + 20; x++)
        for (int y = floor - 10; y <= floor + 7; y++)
        {
            Tile block = Main.tile[x, y];
            block.ClearEverything();
            int ground = x >= tile.X + 9 ? floor + 1 : floor;
            if (x == tile.X - 13 || y < ground)
                continue;
            block.HasTile = true;
            block.TileType = TileID.Sand;
            if (y == ground && x == tile.X - 8)
                block.IsHalfBlock = true;
            if (y == ground && x == tile.X + 8)
                block.Slope = SlopeType.SlopeDownLeft;
        }
        int type = ModContent.TileType<BoundaryStoneTile>();
        Point16 origin = TileObjectData.GetTileData(type, 0).Origin;
        int placeX = tile.X + origin.X, placeY = tile.Y + origin.Y;
        Require(TileObject.CanPlace(placeX, placeY, type, 0, 1, out TileObject placement) && TileObject.Place(placement),
            "boundary stone fits the test beach");
        TileObjectData.CallPostPlacementPlayerHook(placeX, placeY, type, 0, 1, placement.alternate, placement);
    }

    private static void Defeat(BreakwaterHelmsmithBoss boss)
    {
        boss.NPC.StrikeNPC(new NPC.HitInfo { Damage = boss.NPC.life }, noPlayerInteraction: true);
        Require(boss.NPC.active && boss.NPC.life == boss.NPC.lifeMax / 2, "burst does not skip opening");
        StepTo(boss, () => Get<bool>(boss, "boilerOpen") && !boss.NPC.dontTakeDamage);
        boss.NPC.StrikeNPC(new NPC.HitInfo { Damage = boss.NPC.life }, noPlayerInteraction: true);
        Require(!boss.NPC.active, "boss defeated");
    }

    private static Action<Player> Decode(params byte[] data)
    {
        using var reader = new BinaryReader(new MemoryStream(data));
        var method = typeof(BoundaryStoneTravelSystem).GetMethod("ReadAction", BindingFlags.NonPublic | BindingFlags.Static);
        return (Action<Player>)method.Invoke(null, new object[] { reader });
    }

    private static Player MakePlayer(int slot) => new() { whoAmI = slot, active = true, statLifeMax2 = 500, statLife = 500 };
    private static void MoveTo(Player actor, Point16 tile) => actor.Center = tile.ToWorldCoordinates(18, 44);
    private static int CountCores() => Main.item.Where(i => i.active && i.type == ModContent.ItemType<TidefireCore>()).Sum(i => i.stack);
    private static T Get<T>(BreakwaterHelmsmithBoss boss, string field) => (T)typeof(BreakwaterHelmsmithBoss).GetField(field, Private).GetValue(boss);
    private static T Prop<T>(BreakwaterHelmsmithBoss boss, string name) => (T)typeof(BreakwaterHelmsmithBoss).GetProperty(name, Private).GetValue(boss);
    private static string State(BreakwaterHelmsmithBoss boss, string field) => Get<object>(boss, field).ToString();
    private static PosturePressResult Press(BreakwaterHelmsmithBoss boss, Player actor, ulong id) =>
        BossPostureSystem.ResolvePress(actor, Get<ulong>(boss, "encounterId"), id);

    private static void Heal(Player player)
    {
        player.statLife = player.statLifeMax2;
        player.immune = false;
        player.immuneTime = 0;
        Array.Clear(player.hurtCooldowns);
    }

    private static void Step(BreakwaterHelmsmithBoss boss)
    {
        Clock.SetValue(null, Main.GameUpdateCount + 1u);
        boss.AI();
    }

    private static void StepTo(BreakwaterHelmsmithBoss boss, Func<bool> reached)
    {
        for (int i = 0; i < 1500 && boss.NPC.active && !reached(); i++)
            Step(boss);
        Require(reached(), $"timed out at {State(boss, "move")}/{State(boss, "beat")}");
    }

    private static void Expect(BreakwaterHelmsmithBoss boss, string move, string beat) =>
        StepTo(boss, () => State(boss, "move") == move && State(boss, "beat") == beat);
    private void Pass(string scenario) => Mod.Logger.Info("BREAKWATER_CHECK PASS " + scenario);
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("BREAKWATER_CHECK FAIL " + message);
    }
}
