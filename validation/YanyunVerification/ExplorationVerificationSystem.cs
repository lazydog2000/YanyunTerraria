using System;
using System.Linq;
using System.Reflection;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace YanyunVerification;

public sealed class ExplorationVerificationSystem : ModSystem
{
    private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private static readonly Type SkillType = typeof(ExplorationPlayer).Assembly.GetType("DrunkenTwinForms.Common.Growth.ExplorationSkill");
    private static readonly Type RequestKind = typeof(ExplorationPlayer).Assembly.GetType("DrunkenTwinForms.Common.Growth.ExplorationRequestKind");
    private static readonly Type RequestType = typeof(ExplorationPlayer).Assembly.GetType("DrunkenTwinForms.Common.Growth.ExplorationRequest");
    private static readonly Type SnapshotType = typeof(ExplorationPlayer).Assembly.GetType("DrunkenTwinForms.Common.Growth.ExplorationSnapshot");
    private static readonly Type ResultType = typeof(ExplorationPlayer).Assembly.GetType("DrunkenTwinForms.Common.Growth.ExplorationResult");

    public override void PostWorldLoad()
    {
        if (Environment.GetEnvironmentVariable("PHOB42_EXPLORATION_PROBE") != "1")
            return;

        Player previousPlayer = Main.player[0];
        Item previousItem = Main.item[0];
        NPC previousNpc = Main.npc[0];
        Projectile previousProjectile = Main.projectile[0];
        bool defeatedEvil = NPC.downedBoss2;
        bool defeatedSkeletron = NPC.downedBoss3;
        Point origin = new(Main.spawnTileX + 20, Main.spawnTileY - 30);
        var player = new Player { whoAmI = 0, active = true, direction = 1, Center = origin.ToWorldCoordinates() };
        Main.player[0] = player;
        try
        {
            VerifyRecipesAndProfile(player);
            VerifyPullAndWiring(player, origin);
            VerifyTaiji(player, origin);
            VerifyWheelAndWind(player);
            Mod.Logger.Info("EXPLORATION_CHECK ALL PASSED");
        }
        catch (Exception exception)
        {
            Mod.Logger.Error("EXPLORATION_CHECK FAIL", exception);
            throw;
        }
        finally
        {
            NPC.downedBoss2 = defeatedEvil;
            NPC.downedBoss3 = defeatedSkeletron;
            Main.player[0] = previousPlayer;
            Main.item[0] = previousItem;
            Main.npc[0] = previousNpc;
            Main.projectile[0] = previousProjectile;
        }
    }

    private void VerifyRecipesAndProfile(Player player)
    {
        var profile = player.GetModPlayer<ExplorationPlayer>();
        var jingyuan = player.GetModPlayer<JingyuanPlayer>();
        Call(jingyuan, "AcceptProfile", 0, 100);
        profile.LoadData(new TagCompound());
        NPC.downedBoss3 = NPC.downedBoss2 = false;
        Require(Selectable(profile, "WindSense") && !Selectable(profile, "StarGrasp") && !Selectable(profile, "Taiji"), "old save");
        Require(Language.GetTextValue("Mods.DrunkenTwinForms.Exploration.Result.Reflect") == "Projectile returned"
            && Language.Exists("Mods.DrunkenTwinForms.Keybinds.ExplorationCast.DisplayName")
            && Language.GetTextValue("Mods.DrunkenTwinForms.Items.StarGraspManual.Tooltip").Contains("Skeletron"),
            "English result, key and item localization");
        GameCulture previousLanguage = Language.ActiveCulture;
        try
        {
            LanguageManager.Instance.SetLanguage(GameCulture.FromName("zh-Hans"));
            Require(Language.GetTextValue("Mods.DrunkenTwinForms.Exploration.Result.Reflect") == "已弹回投掷物"
                && Language.GetTextValue("Mods.DrunkenTwinForms.Items.TaijiManual.Tooltip").Contains("世界邪恶首领"),
                "Simplified Chinese result and item localization");
        }
        finally
        {
            LanguageManager.Instance.SetLanguage(previousLanguage);
        }

        Recipe[] recipes = Main.recipe.Take(Recipe.numRecipes).Where(recipe =>
            recipe.HasResult<StarGraspManual>() || recipe.HasResult<TaijiManual>()).ToArray();
        Require(recipes.Length == 3, "two manuals and alternate hook/star recipe");
        foreach (Recipe recipe in recipes)
        {
            bool starGrasp = recipe.HasResult<StarGraspManual>();
            Require(recipe.requiredItem.Any(item => item.type == ItemID.Silk && item.stack == 5)
                && recipe.requiredItem.Any(item => item.type == (starGrasp ? ItemID.Bone : ItemID.Obsidian))
                && recipe.requiredTile.Contains(starGrasp ? TileID.Bookcases : TileID.Loom)
                && !recipe.Conditions.All(condition => condition.IsMet()), "recipe materials, station and progress gate");
        }
        Require(recipes.Any(recipe => recipe.HasResult<StarGraspManual>() && recipe.requiredItem.Any(item => item.type == ItemID.Hook))
            && recipes.Any(recipe => recipe.HasResult<StarGraspManual>() && recipe.requiredItem.Any(item => item.type == ItemID.FallenStar)),
            "both Star Grasp alternatives");

        PutManual<StarGraspManual>(player, 0);
        PutManual<TaijiManual>(player, 1);
        Request(profile, "Learn", "StarGrasp", 0);
        Require(player.inventory[0].stack == 2, "request before profile rejected");
        Request(profile, "Profile", "WindSense", 0);
        Require(Learn(profile, "StarGrasp", 0) == "Locked" && Learn(profile, "Taiji", 1) == "Locked", "authority gates both manuals");

        NPC.downedBoss3 = NPC.downedBoss2 = true;
        Require(recipes.All(recipe => recipe.Conditions.All(condition => condition.IsMet())), "recipes unlock");
        Require(Learn(profile, "Taiji", 0) == "NoTarget" && player.inventory[0].stack == 2, "wrong technique and slot rejected");
        Request(profile, "Learn", "StarGrasp", 0);
        Request(profile, "Learn", "Taiji", 1);
        Require(player.inventory[0].stack == 1 && player.inventory[1].stack == 2, "same-tick learn request throttled");
        Require(Learn(profile, "StarGrasp", 0) == "AlreadyLearned" && Learn(profile, "Taiji", 1) == "Learned"
            && player.inventory[0].stack == 1 && player.inventory[1].stack == 1, "decrement exactly once each");
        Request(profile, "Profile", "WindSense", 0);
        Require(Selectable(profile, "StarGrasp") && Selectable(profile, "Taiji"), "repeat profile cannot erase or replace progress");

        var tag = new TagCompound();
        profile.SaveData(tag);
        var other = new Player { whoAmI = 1, active = true }.GetModPlayer<ExplorationPlayer>();
        other.LoadData(tag);
        NPC.downedBoss3 = NPC.downedBoss2 = false;
        Require(!Selectable(other, "StarGrasp") && !Selectable(other, "Taiji"), "world progression clamps loaded skills");
        NPC.downedBoss3 = NPC.downedBoss2 = true;
        Require(Selectable(other, "StarGrasp") && Selectable(other, "Taiji"), "reloaded character regains access");
        other.PlayerDisconnect();
        Require(!Selectable(other, "StarGrasp") && Selectable(profile, "StarGrasp"), "server disconnect clears only that player's profile");
        Mod.Logger.Info("EXPLORATION_CHECK recipes, learning, old save, world clamp, duplicate input and owner isolation");
    }

    private void VerifyPullAndWiring(Player player, Point origin)
    {
        var state = player.GetModPlayer<ExplorationPlayer>();
        var jingyuan = player.GetModPlayer<JingyuanPlayer>();
        var item = new Item();
        item.SetDefaults(ItemID.Silk);
        item.stack = 3;
        item.active = true;
        item.Center = (origin + new Point(12, 0)).ToWorldCoordinates();
        Main.item[0] = item;
        item.playerIndexTheItemIsReservedFor = 1;
        Require(Cast(state, "StarGrasp", item.Center) == "NoTarget", "another player's reserved item");
        item.playerIndexTheItemIsReservedFor = Main.maxPlayers;
        item.instanced = true;
        Require(Cast(state, "StarGrasp", item.Center) == "NoTarget", "instanced loot excluded");
        item.instanced = false;
        Require(Cast(state, "StarGrasp", new(float.NaN, item.Center.Y)) == "NoTarget"
            && Cast(state, "StarGrasp", player.Center + new Vector2(400, 0)) == "NoTarget", "malformed and out-of-range aims");
        Point wall = origin + new Point(5, 0);
        for (int dy = -2; dy <= 2; dy++)
            Main.tile[wall.X, wall.Y + dy].ResetToType(TileID.Stone);
        Require(Cast(state, "StarGrasp", item.Center) == "NoTarget" && jingyuan.Current == 100, "wall blocks pull without spending");
        for (int dy = -2; dy <= 2; dy++)
            Main.tile[wall.X, wall.Y + dy].ClearEverything();
        Require(Cast(state, "StarGrasp", item.Center) == "Pull" && item.Center == player.Center && item.stack == 3
            && item.playerIndexTheItemIsReservedFor == 0 && jingyuan.Current == 90, "same item, relocated and reserved");
        Require(Cast(state, "StarGrasp", item.Center) == "Cooldown" && jingyuan.Current == 90, "duplicate pull costs nothing");
        item.active = false;

        Ready(state, "starGraspReady");
        Point switchTile = origin + new Point(10, 0);
        Tile source = Main.tile[switchTile.X, switchTile.Y];
        source.ResetToType(TileID.Switches);
        Tile gate = Main.tile[switchTile.X, switchTile.Y + 1];
        gate.ResetToType(TileID.ActiveStoneBlock);
        source.RedWire = gate.RedWire = true;
        Require(Cast(state, "StarGrasp", switchTile.ToWorldCoordinates()) == "Switch"
            && gate.TileType == TileID.InactiveStoneBlock && jingyuan.Current == 80, "native wire trip from at range");
        Require(Cast(state, "StarGrasp", switchTile.ToWorldCoordinates()) == "Cooldown"
            && gate.TileType == TileID.InactiveStoneBlock && jingyuan.Current == 80, "switch cannot trip twice");
        source.ClearEverything();
        gate.ClearEverything();

        Ready(state, "starGraspReady");
        NPC golem = TestNpc(NPCID.GraniteGolem, (origin + new Point(8, 0)).ToWorldCoordinates());
        Require(Cast(state, "StarGrasp", golem.Center) == "NoTarget", "unguarded golem is ineligible");
        golem.ai[2] = -75;
        golem.dontTakeDamage = true;
        Require(Cast(state, "StarGrasp", golem.Center) == "BreakGuard"
            && golem.ai[2] == 0 && !golem.dontTakeDamage && golem.netUpdate, "granite guard ends via vanilla AI state");
        golem.active = false;
        Mod.Logger.Info("EXPLORATION_CHECK pull ownership, range, solid wall, cooldown, native wiring and Granite Golem guard");
    }

    private void VerifyTaiji(Player player, Point origin)
    {
        var state = player.GetModPlayer<ExplorationPlayer>();
        var jingyuan = player.GetModPlayer<JingyuanPlayer>();
        Point treeTile = origin + new Point(7, 0);
        // Place a supported vanilla tree in the air above the fixture, with a target on its trunk.
        for (int dx = -3; dx <= 3; dx++)
            Main.tile[treeTile.X + dx, treeTile.Y + 4].ResetToType(TileID.Grass);
        Require(WorldGen.GrowTree(treeTile.X, treeTile.Y + 4), "grow a real vanilla tree");
        Tile tree = Main.tile[treeTile.X, treeTile.Y];
        Require(tree.HasTile && tree.TileType == TileID.Trees, "tree trunk in targeting lane");
        NPC enemy = TestNpc(NPCID.BlueSlime, (origin + new Point(3, 0)).ToWorldCoordinates());
        Require(Cast(state, "Taiji", treeTile.ToWorldCoordinates()) == "NoTarget", "nearby threat suppresses tree action");
        int life = enemy.life;
        Require(Cast(state, "Taiji", enemy.Center) == "Push" && enemy.velocity.X > 0 && enemy.life == life
            && enemy.netUpdate && jingyuan.Current == 58, "light enemy pushed without damage");
        enemy.active = false;

        Ready(state, "taijiReady");
        string shake = Cast(state, "Taiji", treeTile.ToWorldCoordinates());
        Require(shake == "Tree" && tree.HasTile && tree.TileType == TileID.Trees,
            $"failed chop shakes without destroying the tree (result={shake}, tile={tree.HasTile}:{tree.TileType}, shakeable={TileID.Sets.IsShakeable[TileID.Trees]})");
        Ready(state, "taijiReady");
        NPC fish = TestNpc(NPCID.Goldfish, (origin + new Point(-5, 0)).ToWorldCoordinates());
        Require(Cast(state, "Taiji", fish.Center) == "NoTarget", "dry fish excluded");
        fish.wet = true;
        Require(Cast(state, "Taiji", fish.Center) == "Fish" && fish.active && fish.velocity.X < 0, "wet fish startled");
        fish.active = false;

        Ready(state, "taijiReady");
        Vector2 intercept = (origin + new Point(4, 0)).ToWorldCoordinates();
        Projectile incoming = TestProjectile(ProjectileID.SkeletonBone, intercept);
        incoming.velocity = Vector2.UnitX * 8;
        Require(Cast(state, "Taiji", incoming.Center) == "NoTarget", "outgoing projectile excluded");
        incoming.velocity *= -1;
        incoming.owner = 1;
        Require(Cast(state, "Taiji", incoming.Center) == "NoTarget", "player-owned projectile excluded");
        incoming.owner = Main.myPlayer;
        Require(Cast(state, "Taiji", incoming.Center) == "Reflect", "approaching hostile bone intercepted");
        Projectile returned = Main.projectile.Single(proj => proj.active && proj.ModProjectile is TaijiReturn);
        Require(returned.friendly && !returned.hostile && returned.owner == 0 && returned.penetrate == 1
            && returned.damage == 45 && returned.velocity.X > 0 && !returned.ModProjectile.CanHitPvp(player),
            "one visible reversed return with damage cap and no PvP");
        returned.active = false;

        Ready(state, "taijiReady");
        Projectile javelin = TestProjectile(ProjectileID.JavelinHostile, intercept);
        string reflected = Cast(state, "Taiji", intercept);
        Require(reflected == "Reflect" && (!javelin.active || javelin.type != ProjectileID.JavelinHostile),
            $"native hostile javelin intercepted (result={reflected}, hostile={javelin.hostile}, tile collision={javelin.tileCollide})");
        returned = Main.projectile.Single(proj => proj.active && proj.ModProjectile is TaijiReturn);
        Require(returned.ai[0] == 1 && returned.velocity.X > 0,
            $"returned javelin keeps its distinct art (variant={returned.ai[0]}, velocity={returned.velocity})");
        returned.active = false;

        Ready(state, "taijiReady");
        Require(jingyuan.TrySpend(jingyuan.Current), "drain for resource boundary");
        enemy = TestNpc(NPCID.BlueSlime, (origin + new Point(3, 0)).ToWorldCoordinates());
        Require(Cast(state, "Taiji", enemy.Center) == "LowJingyuan" && enemy.velocity == Vector2.Zero,
            "insufficient resource leaves target unchanged");
        enemy.active = false;
        Mod.Logger.Info("EXPLORATION_CHECK Taiji tree preservation, wet fish, light enemy, hostile return, PvP and resource boundary");
    }

    private void VerifyWheelAndWind(Player player)
    {
        MethodInfo sector = typeof(ExplorationWheel).GetMethod("SkillAt", Hidden);
        Require(sector.Invoke(null, new object[] { Vector2.Zero }) == null
            && sector.Invoke(null, new object[] { new Vector2(0, -60) }).ToString() == "WindSense"
            && sector.Invoke(null, new object[] { new Vector2(53, 30) }).ToString() == "StarGrasp"
            && sector.Invoke(null, new object[] { new Vector2(-53, 30) }).ToString() == "Taiji", "client radial sectors");
        var wind = player.GetModPlayer<WindSensePlayer>();
        Call(wind, "RequestPulse");
        Require(!(bool)Call(wind, "TryPulse"), "wheel and G share the Wind Sense pulse and cooldown");

        int previousMode = Main.netMode;
        int previousLocal = Main.myPlayer;
        var profile = player.GetModPlayer<ExplorationPlayer>();
        profile.OnEnterWorld();
        profile.LoadData(new TagCompound());
        object snapshot = Activator.CreateInstance(SnapshotType, (byte)4, Enum.Parse(SkillType, "Taiji"),
            Enum.Parse(ResultType, "Reflect"), player.Center);
        try
        {
            Main.netMode = NetmodeID.MultiplayerClient;
            Main.myPlayer = 1;
            Call(profile, "ApplyServerSnapshot", snapshot);
            Require(!Selectable(profile, "Taiji"), "snapshot ignored for non-owner");
            Main.myPlayer = 0;
            Call(profile, "ApplyServerSnapshot", snapshot);
            Require(Selectable(profile, "Taiji") && Cast(profile, "Taiji", player.Center) == "NoTarget",
                "owner receives progress while client cannot execute mutations");
        }
        finally
        {
            Main.netMode = previousMode;
            Main.myPlayer = previousLocal;
        }
        Mod.Logger.Info("EXPLORATION_CHECK client radial sectors, owner snapshot and shared Wind Sense cooldown");
    }

    private static NPC TestNpc(int type, Vector2 position)
    {
        var npc = new NPC { whoAmI = 0 };
        npc.SetDefaults(type);
        npc.active = true;
        npc.Center = position;
        Main.npc[0] = npc;
        return npc;
    }

    private static Projectile TestProjectile(int type, Vector2 position)
    {
        var projectile = new Projectile { whoAmI = 0 };
        projectile.SetDefaults(type);
        projectile.active = true;
        projectile.owner = Main.myPlayer;
        projectile.damage = 60;
        projectile.Center = position;
        projectile.velocity = -Vector2.UnitX * 8;
        Main.projectile[0] = projectile;
        return projectile;
    }

    private static void PutManual<T>(Player player, int slot) where T : ExplorationManual
    {
        Item item = player.inventory[slot];
        item.SetDefaults(ModContent.ItemType<T>());
        item.stack = 2;
        Require(!item.ModItem.ConsumeItem(player), "manual uses verified consumption");
    }

    private static void Request(ExplorationPlayer state, string kind, string skill, byte slot) =>
        Call(state, "ReceiveRequest", Activator.CreateInstance(RequestType, Enum.Parse(RequestKind, kind),
            Enum.Parse(SkillType, skill), slot, Vector2.Zero));

    private static bool Selectable(ExplorationPlayer state, string skill) => (bool)Call(state, "CanSelect", Enum.Parse(SkillType, skill));
    private static string Learn(ExplorationPlayer state, string skill, byte slot) => Call(state, "TryLearn", Enum.Parse(SkillType, skill), slot).ToString();
    private static string Cast(ExplorationPlayer state, string skill, Vector2 aim) => Call(state, "ExecuteCast", Enum.Parse(SkillType, skill), aim, Vector2.Zero).ToString();
    private static void Ready(ExplorationPlayer state, string field) => typeof(ExplorationPlayer).GetField(field, Hidden).SetValue(state, 0UL);
    private static object Call(object instance, string method, params object[] args) => instance.GetType().GetMethod(method, Hidden).Invoke(instance, args);

    private static void Require(bool pass, string check)
    {
        if (!pass)
            throw new InvalidOperationException(check);
    }
}
