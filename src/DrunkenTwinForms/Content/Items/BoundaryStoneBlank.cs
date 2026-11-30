using DrunkenTwinForms.Content.Tiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public sealed class BoundaryStoneBlank : ModItem
{
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<BoundaryStoneTile>());
        Item.width = 28;
        Item.height = 32;
        Item.rare = ItemRarityID.White;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.StoneBlock, 20)
        .AddRecipeGroup(RecipeGroupID.IronBar, 4)
        .AddIngredient(ItemID.FallenStar, 2)
        .AddTile(TileID.WorkBenches)
        .Register();
}
