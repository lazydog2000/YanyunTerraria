using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Systems;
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

            actor.inventory[0] = clayItem;
            actor.inventory[1] = dewItem;
            var clay = (MedicineBox)clayItem.ModItem;
            var dew = (MedicineBox)dewItem.ModItem;
            VerifyUseAndSave(actor, clay, dew);
            Mod.Logger.Info("MEDICINE_BOX_CHECK PASS native item input, 45/75 healing, 3/4 doses, shared cooldown, potion sickness independent, player save/reload");

            var source = PlaceStone(actor);
            VerifyRest(actor, source, clay, dew);
            Mod.Logger.Info("MEDICINE_BOX_CHECK PASS dedicated vanilla and registered boss gates, post-fight recovery, repeat rest, exact-item native sync and local rest");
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
        Item anvil = new(anvilItem);
        const int y = 80;
        for (int dx = -1; dx <= 2; dx++)
        {
            for (int dy = -2; dy <= 1; dy++)
                Main.tile[x + dx, y + dy].ClearEverything();
            Tile ground = Main.tile[x + dx, y + 1];
            ground.HasTile = true;
            ground.TileType = TileID.Stone;
        }
        Require(anvil.createTile == TileID.Anvils && WorldGen.PlaceTile(x, y, anvil.createTile, style: anvil.placeStyle),
            "engine places the correct metal anvil");
        actor.Center = new Vector2(x * 16, y * 16);
        actor.AdjTiles();
        Require(actor.adjTile[TileID.Anvils], "engine recognizes anvil adjacency");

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
