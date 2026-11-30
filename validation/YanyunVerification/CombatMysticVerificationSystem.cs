#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.NPCs.Bosses;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace YanyunVerification;

public sealed class CombatMysticVerificationSystem : ModSystem
{
    private const byte Profile = CombatMysticProtocol.Profile, Action = CombatMysticProtocol.Action;
    private const byte Learn = 0, Switch = 1, Equip = 3, Cast = 4;
    private const ushort TwoRanks = 0xAAA;
    private const BindingFlags InternalStatic = BindingFlags.NonPublic | BindingFlags.Static;
    private static readonly MethodInfo Read = typeof(CombatMysticProtocol).GetMethod("ReadRequest", InternalStatic)!;
    private static readonly MethodInfo ReadClient = typeof(CombatMysticProtocol).GetMethod("ReadSnapshot", InternalStatic)!;
    private static readonly Type JingyuanProtocol = typeof(JingyuanPlayer).Assembly.GetType(
        "DrunkenTwinForms.Common.Growth.JingyuanProtocol", throwOnError: true)!;

    public override void OnWorldLoad()
    {
        if (!Main.dedServ || Main.netMode != NetmodeID.Server)
            return;
        using var arena = new CombatArena();
        CheckLearning(arena);
        CheckLeapAndParry(arena);
        CheckBackStrike(arena);
        CheckFireCombo(arena);
        CheckDefense(arena);
        CheckWireAndSave(arena);
        Mod.Logger.Info("COMBAT_MYSTIC_CHECK ALL PASSED");
    }

    public override void PostAddRecipes()
    {
        var recipes = Main.recipe.Take(Recipe.numRecipes).ToArray();
        CheckRecipes<ToadLeapScroll>(recipes, 2, TileID.WorkBenches);
        CheckRecipes<VoidFingerScroll>(recipes, 2);
        CheckRecipes<WineFlameScroll>(recipes, 1);
        CheckRecipes<DrunkenMoonScroll>(recipes, 3);
        CheckRecipes<LionRoarScroll>(recipes, 2);
        CheckRecipes<GoldenBodyScroll>(recipes, 2);
        CheckRimeRecipes(recipes);
    }

    private static void CheckRecipes<T>(Recipe[] recipes, int count, int station = TileID.Bookcases) where T : ModItem
    {
        var matches = recipes.Where(recipe => recipe.createItem.type == ModContent.ItemType<T>()).ToArray();
        Require(matches.Length == count && matches.All(recipe => recipe.requiredTile.Contains(station)
            && recipe.requiredItem.Any(item => item.type == ItemID.Book)
            && recipe.Conditions.Count > 0), $"gated scroll recipes for {typeof(T).Name}");
    }

    private void CheckRimeRecipes(Recipe[] recipes)
    {
        bool Has(Recipe recipe, int type, int stack) => recipe.requiredItem.Any(item => item.type == type && item.stack == stack);
        bool UsesGroup(Recipe recipe, string groupName, int material)
        {
            if (!RecipeGroup.recipeGroupIDs.TryGetValue(groupName, out int group))
                return false;
            return recipe.acceptedGroups.Contains(group) && RecipeGroup.recipeGroups[group].ValidItems.Contains(material);
        }

        int remnant = ModContent.ItemType<RimewovenRemnant>();
        int shadowThread = ModContent.ItemType<ShadowPuppetThread>();
        int gildedShale = ModContent.ItemType<GildedShale>();
        const string tuningGroupName = "DrunkenTwinForms:ShaleveilTuningMaterial";
        const string roarGroupName = "DrunkenTwinForms:ShaleveilRoarMaterial";
        const string bodyGroupName = "DrunkenTwinForms:ShaleveilBodyMaterial";
        Require(RecipeGroup.recipeGroups[RecipeGroup.recipeGroupIDs[tuningGroupName]].ValidItems
                .SetEquals(new[] { remnant, gildedShale }), "tuning material group preserves Rimewoven and adds Gilded Shale");
        Require(RecipeGroup.recipeGroups[RecipeGroup.recipeGroupIDs[roarGroupName]].ValidItems
                .SetEquals(new[] { ItemID.Ectoplasm, gildedShale }), "Lion Roar group preserves Ectoplasm and adds Gilded Shale");
        Require(RecipeGroup.recipeGroups[RecipeGroup.recipeGroupIDs[bodyGroupName]].ValidItems
                .SetEquals(new[] { ItemID.TurtleShell, gildedShale }), "Golden Body group preserves Turtle Shell and adds Gilded Shale");

        var stones = new (int Type, int Soul, string Name)[]
        {
            (ModContent.ItemType<PressureTuningStone>(), ItemID.SoulofNight, "pressure"),
            (ModContent.ItemType<RecoveryTuningStone>(), ItemID.SoulofLight, "recovery"),
            (ModContent.ItemType<EdgeTuningStone>(), ItemID.SoulofNight, "edge"),
            (ModContent.ItemType<FocusTuningStone>(), ItemID.SoulofLight, "focus")
        };
        foreach (var (type, soul, name) in stones)
        {
            var stoneRecipes = recipes.Where(recipe => recipe.createItem.type == type).ToArray();
            var originalRoutes = stoneRecipes.Where(recipe => Has(recipe, shadowThread, 1)).ToArray();
            var guardianRoutes = stoneRecipes.Where(recipe => recipe.acceptedGroups.Contains(RecipeGroup.recipeGroupIDs[tuningGroupName])).ToArray();
            Require(stoneRecipes.Length == 4 && originalRoutes.Length == 2 && guardianRoutes.Length == 2,
                $"{name} keeps both shadow-thread routes and two guardian-group routes");
            foreach (int bar in new[] { ItemID.CobaltBar, ItemID.PalladiumBar })
            {
                var original = originalRoutes.Where(recipe => Has(recipe, bar, 3)
                    && Has(recipe, soul, 2) && recipe.requiredTile.Contains(TileID.Anvils)
                    && recipe.Conditions.Count > 0).ToArray();
                var guardian = guardianRoutes.Where(recipe => Has(recipe, bar, 3) && Has(recipe, soul, 2)
                    && recipe.requiredTile.Contains(TileID.Anvils) && recipe.Conditions.Count > 0
                    && UsesGroup(recipe, tuningGroupName, remnant) && UsesGroup(recipe, tuningGroupName, gildedShale)).ToArray();
                Require(original.Length == 1 && guardian.Length == 1,
                    $"{name} retains the shadow-thread recipe and adds one Rimewoven/Gilded recipe for bar {bar}");
            }
        }

        var roarRecipes = recipes.Where(recipe => recipe.createItem.type == ModContent.ItemType<LionRoarScroll>()).ToArray();
        Require(roarRecipes.Length == 2 && roarRecipes.All(recipe => recipe.acceptedGroups.Contains(RecipeGroup.recipeGroupIDs[roarGroupName])
            && Has(recipe, ItemID.HallowedBar, 6) && new[] { ItemID.GoldBar, ItemID.PlatinumBar }.Any(bar => Has(recipe, bar, 4))
            && Has(recipe, ItemID.Book, 1) && recipe.requiredTile.Contains(TileID.Bookcases) && recipe.Conditions.Count > 0),
            "Lion Roar retains its gated Ectoplasm route and adds Gilded Shale");
        var bodyRecipes = recipes.Where(recipe => recipe.createItem.type == ModContent.ItemType<GoldenBodyScroll>()).ToArray();
        Require(bodyRecipes.Length == 2 && bodyRecipes.Count(recipe => recipe.acceptedGroups.Contains(RecipeGroup.recipeGroupIDs[bodyGroupName])
                && UsesGroup(recipe, bodyGroupName, ItemID.TurtleShell) && UsesGroup(recipe, bodyGroupName, gildedShale)) == 1
            && bodyRecipes.Count(recipe => Has(recipe, ItemID.BeetleHusk, 1)) == 1
            && bodyRecipes.All(recipe => Has(recipe, ItemID.ChlorophyteBar, 6) && Has(recipe, ItemID.Book, 1)
                && recipe.requiredTile.Contains(TileID.Bookcases) && recipe.Conditions.Count > 0),
            "Golden Body adds Gilded Shale while preserving Turtle Shell and Beetle Husk routes");

        var moonRecipes = recipes.Where(recipe => recipe.createItem.type == ModContent.ItemType<DrunkenMoonScroll>()).ToArray();
        foreach (int ingredient in new[] { ItemID.CursedFlame, ItemID.Ichor, remnant })
        {
            var matches = moonRecipes.Where(recipe => Has(recipe, ingredient, 5) && Has(recipe, ItemID.Ale, 2)
                && Has(recipe, ItemID.SoulofNight, 5) && Has(recipe, ItemID.Book, 1)
                && recipe.requiredTile.Contains(TileID.Bookcases) && recipe.Conditions.Count > 0).ToArray();
            Require(matches.Length == 1, "Drunken Moon retains each five-unit Crimson, Corruption, and Rimewoven recipe route");
        }

        Mod.Logger.Info("RIME_RECIPE_CHECK ALL PASSED: tuning, mystic scroll and Drunken Moon guardian recipe groups preserve original materials");
    }

    private void CheckLearning(CombatArena arena)
    {
        var player = arena.Player;
        var state = State(player);
        arena.Reset(0);
        state.LoadData(new TagCompound { ["legacyNotes"] = 8 });
        Require(CombatMysticPlayer.SlotCount == 1 && state.LearnedRank(CombatMystic.ToadLeap) == 0,
            "legacy character starts with one empty slot");
        SetProfile(player, 0, CombatMystic.None);
        SetJingyuan(player, 100);
        PutScroll<ToadLeapScroll>(player, 3);
        Send(player, new[] { Learn, (byte)0, (byte)CombatMystic.ToadLeap });
        Require(player.HeldItem.stack == 3, "gated first use preserves the stack");
        arena.Tick(6);
        CombatArena.SetStage(1);
        arena.UseItem();
        Require(player.HeldItem.stack == 2 && state.LearnedRank(CombatMystic.ToadLeap) == 1
            && state.Equipped(0) == CombatMystic.ToadLeap, "native item input learns and equips one scroll");
        arena.Tick(6);
        Send(player, new[] { Learn, (byte)0, (byte)CombatMystic.ToadLeap });
        Require(player.HeldItem.stack == 2, "refining early keeps the scroll");
        arena.Tick(6);
        CombatArena.SetStage(2);
        Send(player, new[] { Learn, (byte)0, (byte)CombatMystic.ToadLeap });
        Send(player, new[] { Learn, (byte)0, (byte)CombatMystic.ToadLeap });
        Require(state.EffectiveRank(CombatMystic.ToadLeap) == 2 && player.HeldItem.stack == 1,
            "one scroll for rank two, rapid repeat cannot consume another");
        arena.Tick(6);
        CombatArena.SetStage(3);
        PutScroll<WineFlameScroll>(player);
        Send(player, new[] { Learn, (byte)0, (byte)CombatMystic.WineFlame });
        arena.Tick(6);
        Send(player, new[] { Switch });
        Require(CombatMysticPlayer.SlotCount == 2 && state.SelectedSlot == 1 && state.Equipped(1) == CombatMystic.WineFlame,
            "Hardmode opens the second slot and switch selects it");
        arena.Tick(6);
        Send(player, new[] { Equip, (byte)1, (byte)CombatMystic.None });
        Require(state.Equipped(1) == CombatMystic.WineFlame, "remote rearrangement needs a lit stone");
        CombatArena.SetStage(1);
        Require(state.SelectedSlot == 0 && state.Equipped(1) == CombatMystic.None
            && state.EffectiveRank(CombatMystic.ToadLeap) == 1 && state.LearnedRank(CombatMystic.ToadLeap) == 2,
            "cross-world clamp preserves learned rank and locked slot");
        Mod.Logger.Info("COMBAT_MYSTIC_CHECK PASS recipes, old save, native reading, rank thresholds and one-to-two slots");
    }

    private void CheckLeapAndParry(CombatArena arena)
    {
        arena.Reset(2);
        var player = arena.Player;
        SetProfile(player, TwoRanks, CombatMystic.ToadLeap);
        SetJingyuan(player, 24);
        CastAt(player, 130);
        Require(Jingyuan(player).Current == 24, "insufficient Jingyuan leaves the pool untouched");
        CombatArena.Equip<HongSword>(player);
        arena.Aim(new Vector2(130, 0));
        arena.Press("Parry");
        Require(arena.Combat.ParryWindowTicks > 0, "ordinary V remains available after rejected mystic");
        arena.Tick(220);
        arena.Press("Martial");
        Require(arena.Combat.MartialCooldownTicks > 0, "ordinary X remains available");
        arena.Tick(220);
        arena.Press("Special");
        Require(arena.Combat.SpecialCooldownTicks > 0, "ordinary C remains available");
        arena.Tick(220);

        var enemy = arena.Enemy(0, new Vector2(53, 1));
        var posture = new BossPosture(Main.GameUpdateCount);
        ulong encounter = BossPostureSystem.Register(enemy, posture, p => p == player, _ => null!);
        try
        {
            Jingyuan(player).Restore(1);
            for (int x = 154; x <= 166; x++)
            {
                var tile = Main.tile[x, 82];
                tile.HasTile = true;
                tile.TileType = TileID.Stone;
            }
            CastAt(player, 130);
            CastAt(player, 130);
            Require(Jingyuan(player).Current == 0, "exact cost succeeds once");
            Advance(arena, 5);
            Require(player.velocity.X > 0 && player.velocity.Y < 0 && enemy.life == CombatArena.EnemyLife,
                "leap lifts before dealing damage");
            Advance(arena, 13);
            Require(enemy.life < CombatArena.EnemyLife && posture.Qi == 66,
                "rank two ground impact damages enemy and applies 34 posture loss");
        }
        finally
        {
            BossPostureSystem.Unregister(enemy, encounter);
        }
        Mod.Logger.Info("COMBAT_MYSTIC_CHECK PASS zero-spend rejection, ordinary V/X/C, leap start and landed posture damage");
    }

    private void CheckBackStrike(CombatArena arena)
    {
        arena.Reset(3);
        Player player = arena.Player;
        SetProfile(player, TwoRanks, CombatMystic.VoidFinger);
        SetJingyuan(player, 100);
        CastAt(player, 90);
        Require(Jingyuan(player).Current == 100, "no target keeps resources");
        arena.Tick(6);
        var enemy = arena.Enemy(0, new Vector2(82, 0));
        enemy.direction = 1;
        enemy.defense = 32;
        CastAt(player, 82);
        Advance(arena, 8);
        Require(player.Center.X < enemy.Center.X && player.Center.X > CombatArena.Origin.X
            && enemy.life < CombatArena.EnemyLife && Jingyuan(player).Current == 75, "valid rear landing and damage");

        arena.Reset(3);
        SetProfile(player, TwoRanks, CombatMystic.VoidFinger);
        SetJingyuan(player, 100);
        enemy = arena.Enemy(0, new Vector2(48, 0));
        enemy.direction = -1;
        CombatArena.Wall(165, true);
        CastAt(player, 48);
        Advance(arena, 8);
        Require(player.Center == CombatArena.Origin && enemy.life < CombatArena.EnemyLife,
            "blocked rear landing falls back to a close frontal strike");
        Mod.Logger.Info("COMBAT_MYSTIC_CHECK PASS targetless rejection, legal blink and wall-safe frontal fallback");
    }

    private void CheckFireCombo(CombatArena arena)
    {
        arena.Reset(5);
        Player player = arena.Player;
        Player ally = arena.Ally;
        ally.Center = player.Center;
        SetProfile(player, TwoRanks, CombatMystic.WineFlame, CombatMystic.DrunkenMoon);
        SetProfile(ally, TwoRanks, CombatMystic.DrunkenMoon);
        SetJingyuan(player, 100);
        SetJingyuan(ally, 100);
        var enemy = arena.Enemy(0, new Vector2(54, 0));
        var behindWall = arena.Enemy(1, new Vector2(130, 0));
        CombatArena.Wall(166, true);
        CastAt(player, 100);
        Advance(arena, 10);
        Require(enemy.life < CombatArena.EnemyLife && behindWall.life == CombatArena.EnemyLife
            && Jingyuan(player).Current == 70 && enemy.HasBuff(BuffID.OnFire), "wine fire applies only on visible hits");
        int beforeAllyBeat = enemy.life;
        CastAt(ally, 54);
        Advance(arena, 7);
        Require(beforeAllyBeat - enemy.life is > 0 and < 60,
            "another player cannot detonate the owner's mark");
        // Finish the ally's entire chain before counting the owner's contact ticks.
        Advance(arena, 32);
        Send(player, new[] { Switch });
        arena.Tick(6);
        CastAt(player, 54);
        int lastHit = enemy.life, contacts = 0, explosiveContacts = 0;
        for (int i = 0; i < 39; i++)
        {
            Advance(arena, 1);
            if (enemy.life < lastHit)
            {
                contacts++;
                // A raw 31-point beat cannot reach 60 damage, even with damage variation.
                if (lastHit - enemy.life >= 60)
                    explosiveContacts++;
            }
            lastHit = enemy.life;
        }
        Require(explosiveContacts == 1 && contacts == 4 && Jingyuan(player).Current == 45 && Jingyuan(ally).Current == 75,
            $"owned mark is consumed once during the four-hit refinement (bursts {explosiveContacts}, contact ticks {contacts})");
        Mod.Logger.Info("COMBAT_MYSTIC_CHECK PASS visible wine fire, per-player mark, four-hit refinement and one flare");
    }

    private void CheckDefense(CombatArena arena)
    {
        arena.Reset(7);
        var player = arena.Player;
        SetProfile(player, TwoRanks, CombatMystic.LionRoar, CombatMystic.GoldenBody);
        SetJingyuan(player, 100);
        var enemy = arena.Enemy(0, new Vector2(70, 0));
        CastAt(player, 100);
        Advance(arena, 12);
        int guarded = Hurt(player).Damage, pvp = Hurt(player, true).Damage, ally = Hurt(arena.Ally).Damage;
        Require(enemy.life < CombatArena.EnemyLife && enemy.velocity.X > 0 && guarded == 50 && pvp == 100 && ally == 100,
            $"rank two roar damage, push and self-only PvE guard ({enemy.life}, {enemy.velocity.X}, {guarded}, {pvp}, {ally})");
        Advance(arena, 150);
        Send(player, new[] { Switch });
        arena.Tick(6);
        CastAt(player, 100);
        Advance(arena, 6);
        var first = Hurt(player);
        var second = Hurt(player);
        Require(first.Damage == 1 && first.Knockback == 0 && second.Damage == 79
            && second.Knockback == 0 && Hurt(player, true).Knockback > 0 && Jingyuan(player).Current == 25,
            $"120-point shield, chip damage and tenacity ({first.Damage}, {second.Damage})");
        Advance(arena, 180);
        Require(Hurt(player).Damage == 100 && Hurt(player).Knockback > 0, "guard and tenacity expire");
        Mod.Logger.Info("COMBAT_MYSTIC_CHECK PASS roar and shield thresholds, first and overflow hits, expiry and PvP isolation");
    }

    private void CheckWireAndSave(CombatArena arena)
    {
        var player = arena.Player;
        var state = State(player);
        Require(Decode(Profile, new byte[] { 3, 0, 0, 0, 0 }) == null
            && Decode(Profile, new byte[] { 0, 0, 5, 0, 0 }) == null
            && Decode(Action, new byte[] { Learn, 10 }) == null
            && Decode(Action, new byte[] { Equip, 0, 200 }) == null
            && Decode(Action, new byte[] { Switch, 0 }) == null
            && Decode(Action, new byte[] { Cast }.Concat(BitConverter.GetBytes(float.NaN)).Concat(new byte[4]).ToArray()) == null,
            "reject invalid ranks, unknown gear and malformed requests");
        var save = new TagCompound();
        state.SaveData(save);
        State(arena.Outsider).LoadData(save);
        Require(State(arena.Outsider).Equipped(1) == CombatMystic.GoldenBody
            && State(arena.Outsider).LearnedRank(CombatMystic.LionRoar) == 2, "character save round trip");
        Send(player, ProfileBytes(0, CombatMystic.None), Profile);
        Require(state.Equipped(0) == CombatMystic.LionRoar, "profile stays authoritative after initial join");
        state.PlayerDisconnect();
        Send(player, ProfileBytes(0, CombatMystic.None), Profile);
        Require(state.Equipped(0) == CombatMystic.None, "a new session resets the old occupant's profile");

        using var body = new BinaryReader(new MemoryStream(ProfileBytes(TwoRanks, CombatMystic.ToadLeap)
            .Concat(new byte[] { 0, 0 }).ToArray()));
        Main.netMode = NetmodeID.MultiplayerClient;
        Main.myPlayer = arena.Outsider.whoAmI;
        ((Action)ReadClient.Invoke(null, new object[] { body })!)();
        var clientState = State(arena.Outsider);
        Require(clientState.Equipped(0) == CombatMystic.ToadLeap
            && !Jingyuan(arena.Outsider).TrySpend(1), "read-only client receives approved loadout");
        Main.netMode = NetmodeID.Server;
        Main.myPlayer = Main.maxPlayers;
        string name = Language.GetTextValue("Mods.DrunkenTwinForms.CombatMystics.Names.ToadLeap");
        Require(name != "Mods.DrunkenTwinForms.CombatMystics.Names.ToadLeap", "localized mystic name loads");
        Mod.Logger.Info("COMBAT_MYSTIC_CHECK PASS malformed frames, one-time profile, slot reuse and client snapshot in process");
    }

    private static Player.HurtInfo Hurt(Player player, bool pvp = false)
    {
        var modifiers = new Player.HurtModifiers { DamageSource = PlayerDeathReason.ByOther(0), PvP = pvp,
            SourceDamage = StatModifier.Default, FinalDamage = StatModifier.Default, Knockback = StatModifier.Default };
        PlayerLoader.ModifyHurt(player, ref modifiers);
        return modifiers.ToHurtInfo(100, 0, 0f, 4f, false);
    }

    private static void Advance(CombatArena arena, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            arena.Tick();
            State(arena.Player).PreUpdate();
            State(arena.Ally).PreUpdate();
        }
    }

    private static void PutScroll<T>(Player player, int stack = 1) where T : ModItem
    {
        player.inventory[0].SetDefaults(ModContent.ItemType<T>());
        player.inventory[0].stack = stack;
        player.selectedItem = 0;
    }

    private static CombatMysticPlayer State(Player player) => player.GetModPlayer<CombatMysticPlayer>();
    private static JingyuanPlayer Jingyuan(Player player) => player.GetModPlayer<JingyuanPlayer>();

    private static void SetProfile(Player player, ushort ranks, CombatMystic first, CombatMystic second = CombatMystic.None)
    {
        State(player).PlayerDisconnect();
        Send(player, ProfileBytes(ranks, first, second), Profile);
    }

    private static byte[] ProfileBytes(ushort ranks, CombatMystic first, CombatMystic second = CombatMystic.None) =>
        new[] { (byte)ranks, (byte)(ranks >> 8), (byte)first, (byte)second, (byte)0 };

    private static void SetJingyuan(Player player, byte amount)
    {
        Jingyuan(player).PlayerDisconnect();
        using var reader = new BinaryReader(new MemoryStream(new byte[] { 0, amount }));
        var decode = JingyuanProtocol.GetMethod("ReadRequest", InternalStatic)!;
        ((Action<Player>)decode.Invoke(null, new object[] { (byte)118, reader })!)(player);
    }

    private static void CastAt(Player player, float x) =>
        Send(player, new[] { Cast }.Concat(BitConverter.GetBytes(x)).Concat(new byte[4]).ToArray());

    private static void Send(Player player, byte[] bytes, byte opcode = Action) => Decode(opcode, bytes)!(player);

    private static Action<Player>? Decode(byte opcode, byte[] bytes)
    {
        using var reader = new BinaryReader(new MemoryStream(bytes));
        return (Action<Player>?)Read.Invoke(null, new object[] { opcode, reader });
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("COMBAT_MYSTIC_CHECK FAIL " + message);
    }
}
