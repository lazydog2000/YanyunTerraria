using System;
using System.IO;
using System.Linq;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.IO;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace BoundaryStoneVerification;

public sealed class BoundaryStoneVerificationSystem : ModSystem
{
    public override void PostWorldLoad()
    {
        string scenario = Environment.GetEnvironmentVariable("PHOB24_SCENARIO");
        try
        {
            switch (scenario)
            {
                case "old":
                    VerifyOldWorld();
                    SaveTestWorld();
                    break;
                case "reload":
                    VerifyReload();
                    if (Environment.GetEnvironmentVariable("PHOB24_SAVE") == "1")
                        SaveTestWorld();
                    break;
                case "generated":
                    VerifyGeneratedWorld();
                    break;
                default:
                    return;
            }
            Mod.Logger.Info($"BOUNDARY_STONE_CHECK PASS {scenario}");
        }
        catch (Exception exception)
        {
            Mod.Logger.Error($"BOUNDARY_STONE_CHECK FAIL {scenario}", exception);
            throw;
        }
    }

    private void SaveTestWorld()
    {
        WorldFile.SaveWorld();
        Mod.Logger.Info("BOUNDARY_STONE_CHECK world save completed");
    }

    private void VerifyOldWorld()
    {
        var system = ModContent.GetInstance<BoundaryStoneSystem>();
        Require(Language.Exists("Mods.DrunkenTwinForms.BoundaryStone.Discovered")
            && Language.Exists("Mods.DrunkenTwinForms.Items.BoundaryStoneBlank.Tooltip"), "boundary stone localization keys");
        Require(TileEntity.ByPosition.Values.OfType<BoundaryStoneEntity>().Count() == 0, "old world has no stones");
        Require(Enum.GetValues<BoundaryStoneBiome>().All(b => !system.TryGetFirstDiscovery(b, out _)),
            "old world has no discovery data");

        Point16 first = Site(0);
        Point16 second = Site(8);
        PrepareSite(first);
        PrepareSite(second);

        int originalPlayer = Main.myPlayer;
        Player originalSlot = Main.player[0];
        Item originalCursor = Main.mouseItem;
        var actor = new Player { whoAmI = 0, active = true, direction = 1 };
        Main.player[0] = actor;
        Main.myPlayer = 0;
        try
        {
            Item ironBlank = Craft(actor, ItemID.IronBar);
            Item leadBlank = Craft(actor, ItemID.LeadBar);
            Mod.Logger.Info("BOUNDARY_STONE_CHECK engine crafting consumed exact ingredients with iron and with lead; missing bench and bars hid recipe");

            PlaceBlank(first, ironBlank);
            PlaceBlank(second, leadBlank);
            VerifyFootprint(first, lit: false);
            VerifyFootprint(second, lit: false);

            int clickX = first.X + 2;
            int clickY = first.Y + 4;
            actor.Center = new Vector2(16 * (first.X + 200), 16 * first.Y);
            Require(BoundaryStoneSystem.TryActivate(actor, clickX, clickY) == BoundaryStoneActivation.Rejected, "out-of-reach activation");
            MoveTo(actor, first);
            actor.dead = true;
            Require(BoundaryStoneSystem.TryActivate(actor, clickX, clickY) == BoundaryStoneActivation.Rejected, "dead player activation");
            actor.dead = false;
            Require(BoundaryStoneSystem.TryActivate(actor, -1, clickY) == BoundaryStoneActivation.Rejected, "invalid tile coordinate");

            actor.inventory[0].SetDefaults(ItemID.FallenStar);
            actor.inventory[0].stack = 3;
            int initialDrops = CountDrops();
            Require(BoundaryStoneSystem.TryActivate(actor, clickX, clickY) == BoundaryStoneActivation.FirstBiomeDiscovery,
                "first valid activation from bottom-right");
            var other = new Player { whoAmI = 1, active = true, direction = 1 };
            MoveTo(other, first);
            Require(BoundaryStoneSystem.TryActivate(other, first.X, first.Y) == BoundaryStoneActivation.AlreadyLit,
                "second player sees lit stone from top-left");
            MoveTo(actor, second);
            Require(BoundaryStoneSystem.TryActivate(actor, second.X, second.Y) == BoundaryStoneActivation.Lit,
                "another stone in the same biome lights without a first discovery");
            Require(actor.inventory[0].type == ItemID.FallenStar && actor.inventory[0].stack == 3 && CountDrops() == initialDrops,
                "activation and duplicate requests consume no items and spawn no drops");
            Require(system.TryGetFirstDiscovery(BoundaryStoneBiome.Forest, out var recorded) && recorded == first,
                "first biome position survives subsequent activations");

            WorldGen.KillTile(first.X + 1, first.Y + 2);
            Require(!TileEntity.ByPosition.ContainsKey(first), "breaking any cell removes the entity");
            Require(system.TryGetFirstDiscovery(BoundaryStoneBiome.Forest, out recorded) && recorded == first,
                "breaking the stone preserves the first discovery");
            PlaceBlank(first, ironBlank);
            VerifyFootprint(first, lit: false);
            MoveTo(actor, first);
            Require(BoundaryStoneSystem.TryActivate(actor, first.X, first.Y) == BoundaryStoneActivation.Lit,
                "replacement can light but cannot rediscover");
            VerifyWireState(system, first);
            Mod.Logger.Info($"BOUNDARY_STONE_CHECK legacy placements at {first} and {second}; first discovery only once, even after replacement");
        }
        finally
        {
            Main.myPlayer = originalPlayer;
            Main.player[0] = originalSlot;
            Main.mouseItem = originalCursor;
        }
    }

    private static Item Craft(Player actor, int barType)
    {
        Main.mouseItem = new Item();
        Recipe recipe = Main.recipe.Take(Recipe.numRecipes).Single(r => r.HasResult<BoundaryStoneBlank>());
        actor.inventory[0].SetDefaults(ItemID.StoneBlock);
        actor.inventory[0].stack = 20;
        actor.inventory[1].SetDefaults(barType);
        actor.inventory[1].stack = 3;
        actor.inventory[2].SetDefaults(ItemID.FallenStar);
        actor.inventory[2].stack = 2;
        actor.adjTile[TileID.WorkBenches] = true;
        Require(!RecipeIsAvailable(recipe), "insufficient bars");
        actor.inventory[1].stack = 4;
        actor.adjTile[TileID.WorkBenches] = false;
        Require(!RecipeIsAvailable(recipe), "missing bench");
        actor.adjTile[TileID.WorkBenches] = true;
        Require(RecipeIsAvailable(recipe), $"Workbench recipe with bar item {barType}");
        // The crafting UI stages the selected result on the cursor before Recipe.Create consumes ingredients.
        Main.mouseItem = recipe.createItem.Clone();
        recipe.Create();
        Require(actor.inventory.Take(3).All(i => i.IsAir), "vanilla crafting deducted 20 stone, 4 bars and 2 stars");
        Require(Main.mouseItem.type == ModContent.ItemType<BoundaryStoneBlank>() && Main.mouseItem.stack == 1,
            "vanilla crafting produced a single placeable blank");
        return Main.mouseItem.Clone();
    }

    private static bool RecipeIsAvailable(Recipe recipe)
    {
        Recipe.ClearAvailableRecipes();
        Recipe.FindRecipes();
        return Main.availableRecipe.Take(Main.numAvailableRecipes).Contains(recipe.RecipeIndex);
    }

    private static Point16 Site(int offset) => new(Main.spawnTileX + 24 + offset, Main.spawnTileY - 24);

    private static void PrepareSite(Point16 topLeft)
    {
        for (int x = topLeft.X - 2; x < topLeft.X + BoundaryStoneTile.Width + 2; x++)
        for (int y = topLeft.Y - 2; y <= topLeft.Y + BoundaryStoneTile.Height; y++)
        {
            Tile tile = Main.tile[x, y];
            tile.ClearEverything();
            if (y == topLeft.Y + BoundaryStoneTile.Height)
            {
                tile.HasTile = true;
                tile.TileType = TileID.Stone;
            }
        }
    }

    private static void PlaceBlank(Point16 topLeft, Item blank)
    {
        int type = blank.createTile;
        int style = blank.placeStyle;
        var origin = TileObjectData.GetTileData(type, style).Origin;
        int x = topLeft.X + origin.X;
        int y = topLeft.Y + origin.Y;
        Require(TileObject.CanPlace(x, y, type, style, 1, out var placement), "engine permits 3x5 placement");
        Require(TileObject.Place(placement), "engine places the object");
        TileObjectData.CallPostPlacementPlayerHook(x, y, type, style, 1, placement.alternate, placement);
    }

    private static void VerifyFootprint(Point16 topLeft, bool lit)
    {
        Require(BoundaryStoneEntity.TryGetAt(topLeft.X, topLeft.Y, out var stone) && stone.IsLit == lit,
            $"tile entity at {topLeft} has expected lit state {lit}");
        for (int dx = 0; dx < BoundaryStoneTile.Width; dx++)
        for (int dy = 0; dy < BoundaryStoneTile.Height; dy++)
        {
            Require(BoundaryStoneEntity.TryGetAt(topLeft.X + dx, topLeft.Y + dy, out var cell) && cell == stone,
                $"cell ({dx},{dy}) resolves to the top-left entity");
        }
    }

    private static void MoveTo(Player player, Point16 stone) =>
        player.Center = new Vector2((stone.X + 1.5f) * 16, (stone.Y + 2.5f) * 16);

    private static int CountDrops() => Main.item.Count(item => item is { active: true });

    private static void VerifyWireState(BoundaryStoneSystem system, Point16 first)
    {
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer);
        using var reader = new BinaryReader(buffer);
        system.NetSend(writer);
        buffer.Position = 0;
        system.ClearWorld();
        system.NetReceive(reader);
        Require(system.TryGetFirstDiscovery(BoundaryStoneBiome.Forest, out var recorded) && recorded == first,
            "world discovery survives network serialization");

        BoundaryStoneEntity.TryGetAt(first.X, first.Y, out var original);
        buffer.SetLength(0);
        original.NetSend(writer);
        buffer.Position = 0;
        var replica = new BoundaryStoneEntity();
        replica.NetReceive(reader);
        Require(replica.IsLit, "lit flag survives tile entity network serialization");
    }

    private static void VerifyReload()
    {
        Point16 first = Site(0);
        VerifyFootprint(first, lit: true);
        VerifyFootprint(Site(8), lit: true);
        var system = ModContent.GetInstance<BoundaryStoneSystem>();
        Require(system.TryGetFirstDiscovery(BoundaryStoneBiome.Forest, out var saved) && saved == first,
            "saved first discovery loaded at the original position");
        var player = new Player { whoAmI = 0, active = true };
        MoveTo(player, first);
        Require(BoundaryStoneSystem.TryActivate(player, first.X, first.Y) == BoundaryStoneActivation.AlreadyLit,
            "reloaded stone cannot be relit");
    }

    private void VerifyGeneratedWorld()
    {
        var stones = TileEntity.ByPosition.Values.OfType<BoundaryStoneEntity>().ToArray();
        Require(stones.Length >= 4, "seed has surface stones across multiple biomes");
        int nearest = stones.Min(s => Math.Abs(s.Position.X + 1 - Main.spawnTileX));
        foreach (var stone in stones)
            VerifyFootprint(stone.Position, lit: false);
        var system = ModContent.GetInstance<BoundaryStoneSystem>();
        Require(Enum.GetValues<BoundaryStoneBiome>().All(b => !system.TryGetFirstDiscovery(b, out _)),
            "generation never marks a biome discovered");
        Mod.Logger.Info($"BOUNDARY_STONE_CHECK generated world reloaded with {stones.Length} intact unlit footprints; closest is {nearest} tiles horizontally from spawn");
    }

    private static void Require(bool success, string step)
    {
        if (!success)
            throw new InvalidOperationException(step);
    }
}
