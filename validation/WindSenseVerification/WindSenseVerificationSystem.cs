using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace WindSenseVerification;

public sealed class WindSenseVerificationSystem : ModSystem
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;

    public override void PostWorldLoad()
    {
        if (Environment.GetEnvironmentVariable("PHOB33_WIND_PROBE") != "1")
            return;
        int formerLocal = Main.myPlayer;
        Player formerPlayer = Main.player[0];
        Item formerCursor = Main.mouseItem;
        NPC formerTarget = Main.npc[0];
        bool wasBoss2Down = NPC.downedBoss2;
        var player = new Player { whoAmI = 0, active = true, direction = 1 };
        var other = new Player { whoAmI = 1, active = true, direction = 1 };
        Main.myPlayer = 0;
        Main.player[0] = player;
        try
        {
            Require(Language.Exists("Mods.DrunkenTwinForms.WindSense.UnlockCondition")
                && Language.Exists("Mods.DrunkenTwinForms.Items.WindSenseWhistle.Tooltip"), "localization");
            NPC.downedBoss2 = false;
            var wind = player.GetModPlayer<WindSensePlayer>();
            wind.LoadData(new TagCompound());
            Require(Pulse(wind) && Rank(wind) == 1 && Remaining(wind, "pulseEnd") == 240
                && Remaining(wind, "cooldownEnd") == 1080 && !Pulse(wind), "old player and first-rank timers");
            VerifyDetectionFlags(wind, secondRank: false);
            VerifyStones(player);
            VerifyRecipe(player, ItemID.ShadowScale);
            VerifyRecipe(player, ItemID.TissueSample);
            VerifyUpgradeAndExposure(player, other, wind);
            Mod.Logger.Info("WIND_SENSE_CHECK ALL PASSED");
        }
        catch (Exception exception)
        {
            Mod.Logger.Error("WIND_SENSE_CHECK FAIL", exception);
            throw;
        }
        finally
        {
            NPC.downedBoss2 = wasBoss2Down;
            Main.npc[0] = formerTarget;
            Main.mouseItem = formerCursor;
            Main.player[0] = formerPlayer;
            Main.myPlayer = formerLocal;
        }
    }

    private void VerifyStones(Player player)
    {
        Point16 near = new(Main.spawnTileX + 24, Main.spawnTileY - 24);
        Point16 far = new(near.X + 9, near.Y);
        Require(Nearest(Vector2.Zero) == null, "old world with zero stones");
        Place(near);
        Place(far);
        player.Center = near.ToWorldCoordinates(24, 40);
        Require(Nearest(player.Center) == near, "nearest intact unlit stone");
        Require(BoundaryStoneSystem.TryActivate(player, near.X + 1, near.Y + 2) != BoundaryStoneActivation.Rejected
            && Nearest(player.Center) == far, "lit stone skipped");
        WorldGen.KillTile(far.X + 1, far.Y + 2);
        Require(Nearest(player.Center) == null, "removed stone skipped");
        Mod.Logger.Info("WIND_SENSE_CHECK old-world no-target, nearest, lit and removed stones");
    }

    private void VerifyRecipe(Player player, int material)
    {
        Recipe recipe = Main.recipe.Take(Recipe.numRecipes).Single(r => r.HasResult<WindSenseWhistle>()
            && r.requiredItem.Any(i => i.type == material));
        var ingredients = new[] { (ItemID.TrapsightPotion, 2), (ItemID.HunterPotion, 2), (material, 6), (ItemID.Silk, 5) };
        for (int slot = 0; slot < ingredients.Length; slot++)
        {
            player.inventory[slot].SetDefaults(ingredients[slot].Item1);
            player.inventory[slot].stack = ingredients[slot].Item2;
        }
        player.adjTile[TileID.Anvils] = true;
        NPC.downedBoss2 = false;
        Require(!RecipeAvailable(recipe), "recipe progression gate");
        NPC.downedBoss2 = true;
        player.adjTile[TileID.Anvils] = false;
        Require(!RecipeAvailable(recipe), "anvil needed");
        player.adjTile[TileID.Anvils] = true;
        Require(RecipeAvailable(recipe), "complete recipe with anvil and progression");
        Main.mouseItem = recipe.createItem.Clone();
        recipe.Create();
        Require(Main.mouseItem.ModItem is WindSenseWhistle && player.inventory.Take(4).All(item => item.IsAir),
            "crafting consumed exact ingredients");
        Mod.Logger.Info($"WIND_SENSE_CHECK recipe path {material} consumed both potions, evil material and silk");
    }

    private void VerifyUpgradeAndExposure(Player player, Player other, WindSensePlayer wind)
    {
        var whistle = player.inventory[0];
        whistle.SetDefaults(ModContent.ItemType<WindSenseWhistle>());
        whistle.stack = 2;
        Require(!whistle.ModItem.ConsumeItem(player), "no default right-click decrement");
        NPC.downedBoss2 = false;
        ClickWhistle(player, wind);
        Require(whistle.stack == 2, "ineligible whistle preserved");
        NPC.downedBoss2 = true;
        ClickWhistle(player, wind);
        ClickWhistle(player, wind);
        Require(whistle.stack == 1 && Rank(wind) == 1, "one upgrade; existing pulse keeps its start rank");

        var tag = new TagCompound();
        wind.SaveData(tag);
        var loaded = new Player { whoAmI = 2, active = true }.GetModPlayer<WindSensePlayer>();
        loaded.LoadData(tag);
        NPC.downedBoss2 = false;
        Require(Pulse(loaded) && Rank(loaded) == 1, "saved rank limited by current world");
        NPC.downedBoss2 = true;
        wind.OnEnterWorld();
        wind.LoadData(tag);
        Require(Pulse(wind) && Rank(wind) == 2 && Remaining(wind, "pulseEnd") == 300
            && Remaining(wind, "cooldownEnd") == 900 && !Pulse(wind), "second-rank timers after reload");
        VerifyDetectionFlags(wind, secondRank: true);

        var npc = new NPC { whoAmI = 0 };
        npc.SetDefaults(NPCID.Zombie);
        npc.active = true;
        npc.Center = player.Center + new Vector2(200, 0);
        Main.npc[0] = npc;
        wind.PostUpdate();
        Require(Scale(npc, player, 40) == 40, "no boost before wave reaches enemy");
        typeof(WindSensePlayer).GetField("pulseStart", Instance).SetValue(wind, unchecked((ulong)Main.GameUpdateCount - 11UL));
        wind.PostUpdate();
        Require(Scale(npc, player, 40) == 44 && Scale(npc, other, 40) == 40, "ten percent for the caster only");
        var exposure = npc.GetGlobalNPC<WindSenseExposure>();
        var marks = (IDictionary)typeof(WindSenseExposure).GetField("marks", Instance).GetValue(exposure);
        object mark = marks[player.whoAmI];
        Type markType = mark.GetType();
        var expires = markType.GetProperty("ExpiresAt");
        Require((ulong)expires.GetValue(mark) == Main.GameUpdateCount + 480UL, "mark lasts eight seconds from contact");
        marks[player.whoAmI] = Activator.CreateInstance(markType, markType.GetProperty("Owner").GetValue(mark),
            markType.GetProperty("PulseTick").GetValue(mark), (ulong)Main.GameUpdateCount);
        Require(Scale(npc, player, 40) == 40, "exact expiry boundary");

        player.dead = true;
        wind.UpdateDead();
        Require(Rank(wind) == 0 && Remaining(wind, "cooldownEnd") == 900, "death clears pulse and keeps cooldown");
        Mod.Logger.Info("WIND_SENSE_CHECK save, world clamp, 4/18 and 5/15 timing, one upgrade, death and private 8s Qi exposure");
    }

    private void VerifyDetectionFlags(WindSensePlayer wind, bool secondRank)
    {
        bool dedicated = Main.dedServ;
        int local = Main.myPlayer;
        int mode = Main.netMode;
        var player = wind.Player;
        try
        {
            player.dangerSense = player.detectCreature = player.findTreasure = false;
            wind.PostUpdateEquips();
            Require(!player.dangerSense && !player.detectCreature, "dedicated server leaves detection flags alone");

            Main.dedServ = false;
            Main.netMode = NetmodeID.MultiplayerClient;
            Main.myPlayer = 1;
            wind.PostUpdateEquips();
            Require(!player.dangerSense && !player.detectCreature, "remote player's flags untouched");

            Main.myPlayer = player.whoAmI;
            wind.PostUpdateEquips();
            Require(player.dangerSense == secondRank && player.detectCreature == secondRank && !player.findTreasure,
                "only second rank supplies the two native flags to its owning client");

            player.dangerSense = player.detectCreature = player.findTreasure = true;
            wind.PostUpdateEquips();
            Require(player.dangerSense && player.detectCreature && player.findTreasure, "existing native detection preserved");
            Mod.Logger.Info($"WIND_SENSE_CHECK rank {(secondRank ? 2 : 1)} detection hook ownership and native flag composition");
        }
        finally
        {
            player.dangerSense = player.detectCreature = player.findTreasure = false;
            Main.myPlayer = local;
            Main.netMode = mode;
            Main.dedServ = dedicated;
        }
    }

    private static void ClickWhistle(Player player, WindSensePlayer wind)
    {
        player.inventory[0].ModItem.RightClick(player);
        wind.PostUpdate();
    }

    private static bool RecipeAvailable(Recipe recipe)
    {
        Recipe.ClearAvailableRecipes();
        Recipe.FindRecipes();
        return Main.availableRecipe.Take(Main.numAvailableRecipes).Contains(recipe.RecipeIndex);
    }

    private static void Place(Point16 stone)
    {
        for (int x = stone.X; x < stone.X + BoundaryStoneTile.Width; x++)
        for (int y = stone.Y; y <= stone.Y + BoundaryStoneTile.Height; y++)
        {
            Tile tile = Main.tile[x, y];
            tile.ClearEverything();
            if (y == stone.Y + BoundaryStoneTile.Height)
            {
                tile.HasTile = true;
                tile.TileType = TileID.Stone;
            }
        }
        int type = ModContent.TileType<BoundaryStoneTile>();
        var origin = TileObjectData.GetTileData(type, 0).Origin;
        Require(WorldGen.PlaceObject(stone.X + origin.X, stone.Y + origin.Y, type, mute: true), "stone placement");
        Require(ModContent.GetInstance<BoundaryStoneEntity>().Place(stone.X, stone.Y) >= 0, "stone entity");
    }

    private static Point16? Nearest(Vector2 origin) => (Point16?)typeof(WindSensePlayer)
        .GetMethod("FindNearestUnlit", Static).Invoke(null, new object[] { origin });
    private static bool Pulse(WindSensePlayer wind) => (bool)typeof(WindSensePlayer)
        .GetMethod("TryPulse", Instance).Invoke(wind, null);
    private static byte Rank(WindSensePlayer wind) => (byte)typeof(WindSensePlayer)
        .GetProperty("ActiveRank", Instance).GetValue(wind);
    private static ulong Remaining(WindSensePlayer wind, string field) => (ulong)typeof(WindSensePlayer)
        .GetField(field, Instance).GetValue(wind) - Main.GameUpdateCount;
    private static int Scale(NPC npc, Player player, int damage) => (int)typeof(WindSenseExposure)
        .GetMethod("ScalePostureDamage", Static).Invoke(null, new object[] { npc, player, damage });

    private static void Require(bool ok, string check)
    {
        if (!ok)
            throw new InvalidOperationException(check);
    }
}
