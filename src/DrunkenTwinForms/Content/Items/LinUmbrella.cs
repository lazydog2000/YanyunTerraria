using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class LinUmbrella : MartialWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.LinUmbrella;

    protected override void SetWeaponDefaults()
    {
        base.SetWeaponDefaults();
        Item.width = Item.height = 44;
        Item.damage = 13;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddRecipeGroup(RecipeGroupID.IronBar, 5)
        .AddRecipeGroup(RecipeGroupID.Wood, 10)
        .AddIngredient(ItemID.Silk, 5)
        .AddIngredient(ItemID.Daybloom, 2)
        .AddTile(TileID.Anvils)
        .Register();
}
