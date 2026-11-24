using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class YuFan : MartialWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.YuFan;

    public override void AddRecipes() => CreateRecipe()
        .AddRecipeGroup(RecipeGroupID.Wood, 6)
        .AddIngredient(ItemID.Silk, 5)
        .AddIngredient(ItemID.Amethyst, 2)
        .AddTile(TileID.WorkBenches)
        .Register();
}
