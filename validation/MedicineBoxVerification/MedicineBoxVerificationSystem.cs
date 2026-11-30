using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Buffs;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using DrunkenTwinForms.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Graphics;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace MedicineBoxVerification;

public sealed class MedicineBoxVerificationSystem : ModSystem
{
    public override void OnWorldLoad()
    {
        if (!Main.dedServ || Main.netMode != NetmodeID.Server)
            return;

        int oldOwner = Main.myPlayer;
        bool oldMenu = Main.gameMenu;
        Player oldPlayer = Main.player[0];
        NPC oldNpc = Main.npc[0];
        Item oldCursor = Main.mouseItem;
        CombatText[] oldCombatText = Main.combatText;
        int oldOre = WorldGen.SavedOreTiers.Iron;
        var discoverySystem = ModContent.GetInstance<BoundaryStoneSystem>();
        var discoveries = new TagCompound();
        discoverySystem.SaveWorldData(discoveries);
        var actor = new Player { whoAmI = 0, active = true, statLifeMax = 400, statLifeMax2 = 400, statLife = 100 };
        Main.player[0] = actor;

        try
        {
            // Only the player owning the inventory executes vanilla crafting and item-use hooks.
            Main.myPlayer = actor.whoAmI;
            Main.gameMenu = false;
            Main.netMode = NetmodeID.SinglePlayer;
            // Saturate the combat text pool so headless healing never asks for a client font.
            Main.combatText = Enumerable.Range(0, Main.maxCombatText)
                .Select(_ => new CombatText { active = true }).ToArray();
            Item clayItem = CraftBoxes(actor);
            Item dewItem = CraftDewInWorld(actor, TileID.Iron, ItemID.IronAnvil, ItemID.BeeWax, clayItem.Clone(), 148);
            CraftDewInWorld(actor, TileID.Lead, ItemID.LeadAnvil, ItemID.Bone, clayItem.Clone(), 162);
            Mod.Logger.Info("MEDICINE_BOX_CHECK PASS native workbench and both anvil recipes; missing materials, station and dead actor rejected");

            var (danxia, biluo, golden) = CraftUpgrades(actor, dewItem);
            Mod.Logger.Info("MEDICINE_BOX_CHECK PASS both hardmode anvils and all four same-pillar Ancient Manipulator recipes");
            actor.inventory[0] = clayItem;
            actor.inventory[1] = dewItem;
            var clay = (MedicineBox)clayItem.ModItem;
            var dew = (MedicineBox)dewItem.ModItem;
            VerifyUseAndSave(actor, clay, dew);
            Mod.Logger.Info("MEDICINE_BOX_CHECK PASS native item input, 45/75 healing, 3/4 doses, shared cooldown, potion sickness independent, player save/reload");

            var source = PlaceStone(actor);
            VerifyRest(actor, source, clay, dew);
            Mod.Logger.Info("MEDICINE_BOX_CHECK PASS dedicated vanilla and registered boss gates, post-fight recovery, repeat rest, exact-item native sync and local rest");
            VerifyUpgrades(actor, source, danxia, biluo, golden);
            Mod.Logger.Info("MEDICINE_BOX_CHECK PASS single-player higher-tier healing, dispels, guard stacking, Jingyuan, rejection gates and reconnect readback");
            VerifyServerConfirmedEffects(actor, danxia, biluo, golden);
            Mod.Logger.Info("MEDICINE_BOX_CHECK PASS authoritative Danxia dispel, Biluo guard, Golden +8/+25, and repeated-request rejection");
            VerifyOwningClient(actor);
            Mod.Logger.Info("MEDICINE_BOX_CHECK PASS owner waits for server confirmation, applies the returned dose, and rejects remote-player input");
            Mod.Logger.Info("MEDICINE_BOX_CHECK ALL PASSED");
        }
        finally
        {
            Main.netMode = NetmodeID.Server;
            Main.myPlayer = oldOwner;
            Main.gameMenu = oldMenu;
            Main.player[0] = oldPlayer;
            Main.npc[0] = oldNpc;
            Main.mouseItem = oldCursor;
            Main.combatText = oldCombatText;
            WorldGen.SavedOreTiers.Iron = oldOre;
            discoverySystem.LoadWorldData(discoveries);
        }
    }

    private static Item CraftBoxes(Player actor)
    {
        var recipe = Main.recipe.Take(Recipe.numRecipes).Single(r => r.HasResult<ClayMedicineBox>());
        actor.adjTile[TileID.WorkBenches] = true;
        actor.inventory[0] = new Item(ItemID.ClayBlock, 14);
        actor.inventory[1] = new Item(ItemID.BorealWood, 8);
        actor.inventory[2] = new Item(ItemID.LesserHealingPotion, 3);
        Require(!Available(recipe) && actor.inventory.Take(3).Select(i => i.stack).SequenceEqual(new[] { 14, 8, 3 }),
            "short clay must not allow any ingredient use");
        actor.inventory[0].stack++;
        actor.dead = true;
        Require(!Available(recipe), "dead player cannot craft");
        actor.dead = false;
        return Craft(actor, recipe, 3, 3);
    }

    private static Item CraftDewInWorld(Player actor, int ore, int anvilItem, int material, Item clay, int x)
    {
        WorldGen.SavedOreTiers.Iron = ore;
        PlaceStation(actor, anvilItem, TileID.Anvils, x);
        var recipe = Main.recipe.Take(Recipe.numRecipes).Single(r => r.HasResult<DewMedicineBox>() && r.HasIngredient(material));
        actor.inventory[0] = clay;
        actor.inventory[1] = new Item(ItemID.LifeCrystal);
        actor.inventory[2] = new Item(material, 9);
        actor.inventory[3] = new Item(ItemID.HealingPotion, 3);
        Require(!Available(recipe) && actor.inventory.Take(4).Select(i => i.stack).SequenceEqual(new[] { 1, 1, 9, 3 }),
            "a short upgrade cannot take ingredients or the original box");
        actor.inventory[2].stack++;
        actor.adjTile[TileID.Anvils] = false;
        Require(!Available(recipe), "upgrade requires an anvil");
        actor.adjTile[TileID.Anvils] = true;
        return Craft(actor, recipe, 4, 4);
    }

    private static void PlaceStation(Player actor, int stationItem, int tileType, int x)
    {
        Item station = new(stationItem);
        const int y = 80;
        var data = TileObjectData.GetTileData(tileType, station.placeStyle);
        int floor = y + data.Height - data.Origin.Y;
        for (int dx = -2; dx <= 3; dx++)
        {
            for (int row = y - 4; row <= floor; row++)
                Main.tile[x + dx, row].ClearEverything();
            Tile ground = Main.tile[x + dx, floor];
            ground.HasTile = true;
            ground.TileType = TileID.Stone;
        }
        Require(station.createTile == tileType
            && TileObject.CanPlace(x, y, tileType, station.placeStyle, 1, out var placement)
            && TileObject.Place(placement),
            $"engine places crafting station {stationItem}");
        actor.Center = new Vector2(x * 16, y * 16);
        actor.AdjTiles();
        Require(actor.adjTile[tileType], $"engine recognizes adjacency for {stationItem}");
    }

    private static (Item Danxia, Item Biluo, Item Golden) CraftUpgrades(Player actor, Item dew)
    {
        var recipes = Main.recipe.Take(Recipe.numRecipes).ToArray();
        var danxiaRecipe = recipes.Single(r => r.HasResult<DanxiaMedicineBox>());
        var biluoRecipe = recipes.Single(r => r.HasResult<BiluoMedicineBox>());
        Item danxia = null;
        Item biluo = null;
        int x = 108;
        foreach (int anvil in new[] { ItemID.MythrilAnvil, ItemID.OrichalcumAnvil })
        {
            PlaceStation(actor, anvil, TileID.MythrilAnvil, x);
            x += 16;
            actor.inventory[0] = dew.Clone();
            actor.inventory[1] = new Item(ItemID.SoulofLight, 5);
            actor.inventory[2] = new Item(ItemID.SoulofNight, 5);
            actor.inventory[3] = new Item(ItemID.GreaterHealingPotion, 3);
            actor.adjTile[TileID.MythrilAnvil] = false;
            Require(!Available(danxiaRecipe), "ordinary anvil cannot craft Danxia");
            actor.adjTile[TileID.MythrilAnvil] = true;
            danxia = Craft(actor, danxiaRecipe, 4, 5);
            actor.inventory[0] = danxia.Clone();
            actor.inventory[1] = new Item(ItemID.LifeFruit);
            actor.inventory[2] = new Item(ItemID.Ectoplasm, 8);
            actor.inventory[3] = new Item(ItemID.JungleSpores, 6);
            biluo = Craft(actor, biluoRecipe, 4, 6);
        }

        PlaceStation(actor, ItemID.LunarCraftingStation, TileID.LunarCraftingStation, 92);
        int[] fragments = { ItemID.FragmentSolar, ItemID.FragmentVortex, ItemID.FragmentNebula, ItemID.FragmentStardust };
        Item golden = null;
        foreach (int fragment in fragments)
        {
            var recipe = recipes.Single(r => r.HasResult<GoldenMedicineBox>() && r.HasIngredient(fragment));
            actor.inventory[0] = biluo.Clone();
            actor.inventory[1] = new Item(ItemID.LunarBar, 6);
            actor.inventory[2] = new Item(fragment, 7);
            actor.inventory[3] = new Item(fragment == ItemID.FragmentSolar ? ItemID.FragmentVortex : ItemID.FragmentSolar);
            Require(!Available(recipe), "different pillars do not combine toward one recipe");
            actor.inventory[2].stack++;
            actor.inventory[3].TurnToAir();
            actor.adjTile[TileID.LunarCraftingStation] = false;
            Require(!Available(recipe), "golden box requires the Ancient Manipulator");
            actor.adjTile[TileID.LunarCraftingStation] = true;
            golden = Craft(actor, recipe, 3, 7);
        }
        return (danxia, biluo, golden);
    }

    private static bool Available(Recipe recipe)
    {
        Recipe.ClearAvailableRecipes();
        Recipe.FindRecipes();
        return Main.availableRecipe.Take(Main.numAvailableRecipes).Contains(recipe.RecipeIndex);
    }

    private static Item Craft(Player actor, Recipe recipe, int ingredients, int capacity)
    {
        Require(Available(recipe), "complete recipe is available");
        Main.mouseItem = recipe.createItem.Clone();
        recipe.Create();
        Require(actor.inventory.Take(ingredients).All(i => i.IsAir) && Main.mouseItem.stack == 1
            && Main.mouseItem.ModItem is MedicineBox box && box.Charges == capacity, "native craft consumes the exact costs");
        Item result = Main.mouseItem;
        Main.mouseItem = new Item();
        return result;
    }

    private static void VerifyUseAndSave(Player actor, MedicineBox clay, MedicineBox dew)
    {
        var state = actor.GetModPlayer<MedicineBoxPlayer>();
        string sandbox = Environment.GetEnvironmentVariable("PHOB28_PLAYERS")
            ?? throw new InvalidOperationException("PHOB28_PLAYERS is required.");
        string oldPlayerPath = Path.Combine(sandbox, "Legacy.plr");
        var oldActor = new Player { name = "Legacy" };
        oldActor.inventory[0] = new Item(ItemID.Torch, 7);
        SavePlayerFile(oldPlayerPath, oldActor);
        var legacy = Player.LoadPlayer(oldPlayerPath, false).Player;
        Require(legacy.inventory[0].stack == 7 && legacy.inventory.All(i => i.ModItem is not MedicineBox)
            && legacy.GetModPlayer<MedicineBoxPlayer>().CooldownTicks == 0, "legacy-format player preserves old items and gains no box");

        var missing = (MedicineBox)new Item(ModContent.ItemType<DewMedicineBox>()).ModItem;
        missing.LoadData(new TagCompound());
        Require(missing.Charges == 4, "item without charge data starts full");
        missing.LoadData(new TagCompound { ["charges"] = 900 });
        Require(missing.Charges == 4, "excess charge data clamps to capacity");
        missing.LoadData(new TagCompound { ["charges"] = -1 });
        Require(missing.Charges == 0, "negative charge data clamps to zero");
        Require(((MedicineBox)ItemIO.Load(ItemIO.Save(missing.Item)).ModItem).Charges == 0, "zero charges round-trip");

        actor.AddBuff(BuffID.PotionSickness, 2100);
        actor.potionDelay = 2100;
        int sickness = actor.FindBuffIndex(BuffID.PotionSickness);
        Press(actor, 0);
        Require(actor.statLife == 145 && clay.Charges == 2 && actor.potionDelay == 2100 && actor.buffTime[sickness] == 2100,
            $"clay box heals through existing potion sickness without changing it (life {actor.statLife}, doses {clay.Charges}, delay {actor.potionDelay}, buff {actor.buffTime[sickness]})");
        Press(actor, 1);
        Require(actor.statLife == 145 && dew.Charges == 4, "switching boxes does not bypass cooldown");
        int cooldown = state.CooldownTicks;
        for (int tick = 0; tick < cooldown; tick++)
            state.PostUpdate();
        actor.ClearBuff(BuffID.PotionSickness);
        actor.potionDelay = 0;
        Press(actor, 1);
        Require(actor.statLife == 220 && dew.Charges == 3 && actor.potionDelay == 0 && !actor.HasBuff(BuffID.PotionSickness),
            "dew box heals 75 through native item input without causing potion sickness");

        actor.name = "Medicine";
        string newPlayerPath = Path.Combine(sandbox, "Medicine.plr");
        SavePlayerFile(newPlayerPath, actor);
        var reloaded = Player.LoadPlayer(newPlayerPath, false).Player;
        Require(reloaded.inventory[0].ModItem is MedicineBox clayReloaded && clayReloaded.Charges == 2
            && reloaded.inventory[1].ModItem is MedicineBox dewReloaded && dewReloaded.Charges == 3
            && reloaded.GetModPlayer<MedicineBoxPlayer>().CooldownTicks == cooldown, "both instances and the cooldown survive a player-file reload");
    }

    private static void SavePlayerFile(string path, Player player)
    {
        // The outer client save method also saves UI achievements, which are absent in a dedicated process.
        var save = typeof(Player).GetMethod("InternalSavePlayerFile", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new MissingMethodException(typeof(Player).FullName, "InternalSavePlayerFile");
        save.Invoke(null, new object[] { new PlayerFileData(path, false)
        {
            Metadata = FileMetadata.FromCurrentSettings(FileType.Player),
            Player = player
        } });
    }

    private static void VerifyUpgrades(Player actor, BoundaryStoneReference source, Item danxiaItem, Item biluoItem, Item goldenItem)
    {
        var danxia = (MedicineBox)danxiaItem.ModItem;
        var biluo = (MedicineBox)biluoItem.ModItem;
        var golden = (MedicineBox)goldenItem.ModItem;
        var state = actor.GetModPlayer<MedicineBoxPlayer>();
        var jingyuan = actor.GetModPlayer<JingyuanPlayer>();
        actor.inventory[2] = danxiaItem;
        actor.inventory[3] = biluoItem;
        actor.inventory[4] = goldenItem;
        actor.inventory[12] = goldenItem.Clone();
        FinishCooldown(state);

        actor.statLife = actor.statLifeMax2;
        actor.AddBuff(BuffID.Bleeding, 300);
        actor.AddBuff(BuffID.OnFire, 300);
        actor.AddBuff(BuffID.Poisoned, 300);
        Press(actor, 2);
        Require(danxia.Charges == 5 && state.CooldownTicks == 0 && actor.HasBuff(BuffID.Bleeding),
            "full health does not consume a dose or trigger a dispel");
        actor.statLife = 100;
        Require(golden.UseItem(actor) == false && ((MedicineBox)actor.inventory[12].ModItem).UseItem(actor) == false,
            "unselected and backpack-only boxes cannot heal");

        var boss = new NPC { whoAmI = 0, active = true, boss = true, type = NPCID.EyeofCthulhu, life = 1000 };
        Main.npc[0] = boss;
        Press(actor, 2);
        Require(actor.statLife == 210 && danxia.Charges == 4 && !actor.HasBuff(BuffID.Bleeding)
            && !actor.HasBuff(BuffID.OnFire) && actor.HasBuff(BuffID.Poisoned), "Danxia heals and dispels only the specified ailments during a boss");
        Require(BoundaryStoneTravelSystem.TryRest(actor, source) == BoundaryStoneResult.BossActive && danxia.Charges == 4,
            "the boss blocks rest while a dose can still be used in combat");
        Press(actor, 3);
        Require(biluo.Charges == 6 && actor.statLife == 210 && !actor.HasBuff<BiluoGuardBuff>(), "shared cooldown blocks the next tier");
        FinishCooldown(state);
        Press(actor, 3);
        int guard = ModContent.BuffType<BiluoGuardBuff>();
        int guardIndex = actor.FindBuffIndex(guard);
        Require(actor.statLife == 360 && biluo.Charges == 5 && guardIndex >= 0 && actor.buffTime[guardIndex] == 180,
            "Biluo heals and grants exactly 180 ticks of guard");
        Require(DamageAfterModifiers(actor, 1f) == 85 && DamageAfterModifiers(actor, 0.8f) == 68,
            "Biluo applies 15 percent after a pre-existing damage reduction");
        actor.ClearBuff(guard);
        Require(DamageAfterModifiers(actor, 0.8f) == 80, "removing the guard restores the original mitigation");

        FinishCooldown(state);
        Require(jingyuan.TrySpend(60), "prepare Jingyuan recovery");
        actor.statLife = 101;
        Press(actor, 4);
        Require(actor.statLife == 301 && golden.Charges == 6 && jingyuan.Current == 73,
            "Golden Casket adds 25 Jingyuan to the existing effective-heal reward of 8");
        Press(actor, 4);
        Require(actor.statLife == 301 && golden.Charges == 6 && jingyuan.Current == 73, "repeat input cannot spend or restore again");
        FinishCooldown(state);
        actor.statLife = 399;
        Press(actor, 4);
        Require(actor.statLife == 400 && golden.Charges == 5 && jingyuan.Current == jingyuan.Capacity,
            "partial healing and the Jingyuan bonus cap at their respective maxima");

        actor.name = "Upgraded Boxes";
        string path = Path.Combine(Environment.GetEnvironmentVariable("PHOB28_PLAYERS")!, "Upgrades.plr");
        SavePlayerFile(path, actor);
        Player restored = Player.LoadPlayer(path, false).Player;
        Require(restored.inventory[2].ModItem is DanxiaMedicineBox red && red.Charges == 4
            && restored.inventory[3].ModItem is BiluoMedicineBox jade && jade.Charges == 5
            && restored.inventory[4].ModItem is GoldenMedicineBox gold && gold.Charges == 5
            && restored.inventory[12].ModItem is GoldenMedicineBox spare && spare.Charges == 7
            && restored.GetModPlayer<MedicineBoxPlayer>().CooldownTicks == state.CooldownTicks
            && restored.GetModPlayer<JingyuanPlayer>().Current == jingyuan.Current, "character file preserves all doses, Jingyuan and cooldown");

        boss.active = false;
        int cooldown = state.CooldownTicks;
        for (int rest = 0; rest < 2; rest++)
            Require(BoundaryStoneTravelSystem.TryRest(actor, source) == BoundaryStoneResult.Rested && golden.Charges == 7
                && danxia.Charges == 4 && biluo.Charges == 5 && state.CooldownTicks == cooldown,
                "repeated rest fills only the held Golden Casket and leaves the cooldown and the other boxes alone");
        Require(golden.UseItem(actor) == false, "full life after rest does not spend a dose");
        VerifyServerReward(actor, jingyuan);
    }

    private static void VerifyServerReward(Player actor, JingyuanPlayer jingyuan)
    {
        const BindingFlags method = BindingFlags.NonPublic | BindingFlags.Static;
        var bonus = typeof(GoldenMedicineBox).GetMethod("RewardConfirmedDose", method)!;
        object[] transaction = { actor, 101, false };
        Main.netMode = NetmodeID.MultiplayerClient;
        Require((int)bonus.Invoke(null, transaction)! == 0 && !(bool)transaction[2], "an owning client cannot award Jingyuan");
        Main.netMode = NetmodeID.Server;
        Require((int)bonus.Invoke(null, transaction)! == 0 && !(bool)transaction[2], "uninitialized server profile cannot award Jingyuan");
        typeof(JingyuanPlayer).GetMethod("AcceptProfile", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(jingyuan, new object[] { 0, 40 });
        object[] ineffective = { actor, actor.statLife, false };
        Require((int)bonus.Invoke(null, ineffective)! == 0 && !(bool)ineffective[2], "no effective server heal yields no bonus");
        Require((int)bonus.Invoke(null, transaction)! == 25 && (bool)transaction[2] && jingyuan.Current == 65
            && (int)bonus.Invoke(null, transaction)! == 0, "initialized authority credits each effective dose once");
        jingyuan.PlayerDisconnect();
        Main.netMode = NetmodeID.SinglePlayer;
    }

    private static void VerifyOwningClient(Player actor)
    {
        var state = actor.GetModPlayer<MedicineBoxPlayer>();
        var danxia = (MedicineBox)actor.inventory[2].ModItem;
        var biluo = (MedicineBox)actor.inventory[3].ModItem;
        Main.netMode = NetmodeID.MultiplayerClient;
        actor.statLife = 100;
        ApplyCharges(danxia, 5);
        ApplyCharges(biluo, 6);
        actor.AddBuff(BuffID.Bleeding, 60, quiet: true);
        actor.AddBuff(BuffID.OnFire, 60, quiet: true);
        FinishCooldown(state);
        Press(actor, 2);
        Require(actor.statLife == 100 && danxia.Charges == 5 && actor.HasBuff(BuffID.Bleeding)
            && actor.HasBuff(BuffID.OnFire) && state.CooldownTicks == 0,
            "owner input waits for the server without predicting healing, charges, cooldown or dispels");
        ApplyServerUseReceipt(state, danxia, 4, 110);
        Require(actor.statLife == 210 && danxia.Charges == 4 && state.CooldownTicks == FullCooldownTicks
            && actor.HasBuff(BuffID.Bleeding) && actor.HasBuff(BuffID.OnFire),
            "server confirmation applies one heal and dose while buff state awaits Terraria synchronization");
        FinishCooldown(state);
        Press(actor, 3);
        Require(actor.statLife == 210 && biluo.Charges == 6 && !actor.HasBuff<BiluoGuardBuff>(),
            "owner does not predict Biluo's healing, dose or guard before server confirmation");
        ApplyServerUseReceipt(state, biluo, 5, 150);
        Require(actor.statLife == 360 && biluo.Charges == 5 && state.CooldownTicks == FullCooldownTicks
            && !actor.HasBuff<BiluoGuardBuff>(),
            "server confirmation applies Biluo's heal while the authoritative buff packet carries its guard");
        FinishCooldown(state);
        int life = actor.statLife;
        int doses = biluo.Charges;
        Main.myPlayer = 1;
        Require(biluo.UseItem(actor) == null && actor.statLife == life && biluo.Charges == doses,
            "a remote client cannot run another owner's dose");
        Main.myPlayer = actor.whoAmI;
        Main.netMode = NetmodeID.SinglePlayer;
    }

    private static void VerifyServerConfirmedEffects(Player actor, Item danxiaItem, Item biluoItem, Item goldenItem)
    {
        var state = actor.GetModPlayer<MedicineBoxPlayer>();
        var jingyuan = actor.GetModPlayer<JingyuanPlayer>();
        var danxia = (MedicineBox)danxiaItem.ModItem;
        var biluo = (MedicineBox)biluoItem.ModItem;
        var golden = (MedicineBox)goldenItem.ModItem;
        int oldOwner = Main.myPlayer;
        Main.netMode = NetmodeID.Server;
        Main.myPlayer = Main.maxPlayers;
        InvokeInternal(state, "AcceptProfile", 0);
        InvokeInternal(jingyuan, "AcceptProfile", 0, 40);

        actor.inventory[2] = danxiaItem;
        actor.inventory[3] = biluoItem;
        actor.inventory[4] = goldenItem;
        actor.selectedItem = 2;
        actor.statLife = 100;
        ApplyCharges(danxia, 5);
        actor.AddBuff(BuffID.Bleeding, 300, quiet: true);
        actor.AddBuff(BuffID.OnFire, 300, quiet: true);
        actor.AddBuff(BuffID.Poisoned, 300, quiet: true);
        UseOnServer(state, 2, danxia);
        Require(actor.statLife == 210 && danxia.Charges == 4 && !actor.HasBuff(BuffID.Bleeding)
            && !actor.HasBuff(BuffID.OnFire) && actor.HasBuff(BuffID.Poisoned) && jingyuan.Current == 48,
            "authority confirms Danxia heal, exact dispels, and one 8-point recovery");
        UseOnServer(state, 2, danxia);
        Require(actor.statLife == 210 && danxia.Charges == 4 && jingyuan.Current == 48,
            "replayed Danxia request cannot heal, spend or recover twice during cooldown");

        FinishCooldown(state);
        actor.selectedItem = 3;
        actor.statLife = 100;
        ApplyCharges(biluo, 6);
        UseOnServer(state, 3, biluo);
        Require(actor.statLife == 250 && biluo.Charges == 5 && actor.HasBuff<BiluoGuardBuff>()
            && jingyuan.Current == 56 && DamageAfterModifiers(actor, 1f) == 85,
            "authority confirms Biluo guard and one 8-point recovery");

        FinishCooldown(state);
        actor.selectedItem = 4;
        actor.statLife = 100;
        ApplyCharges(golden, 7);
        UseOnServer(state, 4, golden);
        Require(actor.statLife == 300 && golden.Charges == 6 && jingyuan.Current == 89,
            "authority confirms Golden base 8 and separate 25-point recovery once");
        UseOnServer(state, 4, golden);
        Require(actor.statLife == 300 && golden.Charges == 6 && jingyuan.Current == 89,
            "replayed Golden request cannot duplicate its dose or either Jingyuan award");

        actor.ClearBuff(ModContent.BuffType<BiluoGuardBuff>());
        Main.myPlayer = oldOwner;
        Main.netMode = NetmodeID.SinglePlayer;
    }

    private static int FullCooldownTicks => (int)typeof(MedicineBoxPlayer)
        .GetField("FullCooldownTicks", BindingFlags.Static | BindingFlags.NonPublic)!.GetRawConstantValue()!;

    private static Guid InstanceId(MedicineBox box) => (Guid)typeof(MedicineBox)
        .GetProperty("InstanceId", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(box)!;

    private static void ApplyCharges(MedicineBox box, int charges) => InvokeInternal(box, "ApplyCharges", charges);

    private static void ApplyServerUseReceipt(MedicineBoxPlayer state, MedicineBox box, int charges, int healed) =>
        InvokeInternal(state, "ApplyUse", FullCooldownTicks, InstanceId(box), charges, healed);

    private static void UseOnServer(MedicineBoxPlayer state, int slot, MedicineBox box) =>
        InvokeInternal(state, "TryUse", slot, InstanceId(box));

    private static object InvokeInternal(object instance, string method, params object[] arguments) =>
        instance.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(instance, arguments);

    private static int DamageAfterModifiers(Player player, float existingMultiplier)
    {
        var modifiers = new Player.HurtModifiers
        {
            DamageSource = PlayerDeathReason.ByOther(0),
            FinalDamage = StatModifier.Default * existingMultiplier,
            Knockback = StatModifier.Default
        };
        PlayerLoader.ModifyHurt(player, ref modifiers);
        return (int)MathF.Round(modifiers.FinalDamage.ApplyTo(100f));
    }

    private static void FinishCooldown(MedicineBoxPlayer state)
    {
        int ticks = state.CooldownTicks;
        for (int tick = 0; tick < ticks; tick++)
            state.PostUpdate();
    }

    private static void Press(Player actor, int slot)
    {
        actor.selectedItem = slot;
        actor.itemTime = actor.itemAnimation = 0;
        actor.releaseUseItem = actor.controlUseItem = true;
        bool mouse = Main.mouseLeft;
        bool release = Main.mouseLeftRelease;
        var view = Main.GameViewMatrix;
        // ItemCheck reads the view zoom even for non-instruments. No graphics device is needed for that read.
        Main.GameViewMatrix ??= new SpriteViewMatrix(null);
        Main.mouseLeft = Main.mouseLeftRelease = true;
        try
        {
            actor.ItemCheck();
        }
        finally
        {
            actor.controlUseItem = false;
            Main.GameViewMatrix = view;
            Main.mouseLeft = mouse;
            Main.mouseLeftRelease = release;
        }
    }

    private static BoundaryStoneReference PlaceStone(Player actor)
    {
        var tile = new Point16(182, 75);
        for (int dx = 0; dx < BoundaryStoneTile.Width; dx++)
        {
            for (int dy = 0; dy <= BoundaryStoneTile.Height; dy++)
                Main.tile[tile.X + dx, tile.Y + dy].ClearEverything();
            Tile ground = Main.tile[tile.X + dx, tile.Y + BoundaryStoneTile.Height];
            ground.TileType = TileID.Stone;
            ground.HasTile = true;
        }
        int type = ModContent.TileType<BoundaryStoneTile>();
        var origin = TileObjectData.GetTileData(type, 0).Origin;
        int x = tile.X + origin.X;
        int y = tile.Y + origin.Y;
        Require(TileObject.CanPlace(x, y, type, 0, 1, out var placement) && TileObject.Place(placement), "old world can place a stone");
        TileObjectData.CallPostPlacementPlayerHook(x, y, type, 0, 1, placement.alternate, placement);
        actor.Center = tile.ToWorldCoordinates(24, 40);
        Require(BoundaryStoneSystem.TryActivate(actor, x, y) is BoundaryStoneActivation.Lit or BoundaryStoneActivation.FirstBiomeDiscovery,
            "player lights the source stone");
        return new BoundaryStoneReference(tile, TileEntity.ByPosition[tile].ID);
    }

    private static void VerifyRest(Player actor, BoundaryStoneReference source, MedicineBox clay, MedicineBox dew)
    {
        actor.selectedItem = 1;
        int cooldown = actor.GetModPlayer<MedicineBoxPlayer>().CooldownTicks;
        Main.netMode = NetmodeID.Server;
        Main.myPlayer = Main.maxPlayers;
        var boss = new NPC { whoAmI = 0, type = NPCID.EyeofCthulhu, active = true, boss = true, life = 1000 };
        Main.npc[0] = boss;
        Require(BoundaryStoneTravelSystem.TryRest(actor, source) == BoundaryStoneResult.BossActive && !RestCues().Any(),
            "vanilla boss blocks server acknowledgement");
        boss.type = NPCID.BlueSlime;
        boss.boss = false;
        ulong encounter = BossPostureSystem.Register(boss, new BossPosture(Main.GameUpdateCount), p => p == actor, _ => null);
        Require(encounter != 0, "test boss registers through Yanyun encounter contract");
        try
        {
            Require(BoundaryStoneTravelSystem.TryRest(actor, source) == BoundaryStoneResult.BossActive && !RestCues().Any()
                && dew.Charges == 3 && actor.GetModPlayer<MedicineBoxPlayer>().CooldownTicks == cooldown,
                "registered boss blocks refill and preserves cooldown");
        }
        finally
        {
            BossPostureSystem.Unregister(boss, encounter);
            boss.active = false;
        }
        var clientBox = new Item(dew.Type);
        var clientDew = (MedicineBox)clientBox.ModItem;
        var beforeRest = new TagCompound();
        dew.SaveData(beforeRest);
        clientDew.LoadData(beforeRest);
        Require(BoundaryStoneTravelSystem.TryRest(actor, source) == BoundaryStoneResult.Rested && dew.Charges == 4
            && clientDew.Charges == 3, "server refills its own box after the last boss leaves");
        var server = RestCues().Single();
        Require(server.owner == Main.maxPlayers, "rest cue is owned by the server");
        byte[] output = NetMessage.buffer[256].writeBuffer;
        int packetLength = BitConverter.ToUInt16(output);
        Require(output[2] == MessageID.SyncProjectile && packetLength > 3, "server emits a Terraria projectile sync message");
        var incoming = new MessageBuffer { whoAmI = 256 };
        Array.Copy(output, incoming.readBuffer, packetLength);
        incoming.ResetReader();
        server.active = false;

        Main.netMode = NetmodeID.MultiplayerClient;
        Main.myPlayer = actor.whoAmI;
        actor.selectedItem = 0;
        actor.inventory[1] = new Item();
        actor.inventory[12] = clientBox;
        incoming.GetData(2, packetLength - 2, out int packetType);
        Require(packetType == MessageID.SyncProjectile, "Terraria decodes the rest cue on the owner");
        var received = RestCues().Single();
        received.ModProjectile.AI();
        Require(clientDew.Charges == 4 && clay.Charges == 2, "receipt refills the rested instance after moving it, leaving other selected box alone");
        received.ModProjectile.AI();
        Require(actor.GetModPlayer<MedicineBoxPlayer>().CooldownTicks == cooldown, "receipt preserves remaining cooldown");
        received.active = false;

        Main.netMode = NetmodeID.SinglePlayer;
        for (int attempt = 0; attempt < 2; attempt++)
            Require(BoundaryStoneTravelSystem.TryRest(actor, source) == BoundaryStoneResult.Rested && clay.Charges == 3
                && actor.GetModPlayer<MedicineBoxPlayer>().CooldownTicks == cooldown, "repeated rest stays full without resetting cooldown");
    }

    private static System.Collections.Generic.IEnumerable<Projectile> RestCues() =>
        Main.projectile.Where(p => p.active && p.ModProjectile is MedicineBoxRestCue);

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("MEDICINE_BOX_CHECK FAIL " + message);
    }
}
