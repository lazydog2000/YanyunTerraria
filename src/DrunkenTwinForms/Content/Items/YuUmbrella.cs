using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class YuUmbrella : MartialWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.YuUmbrella;

    protected override void SetWeaponDefaults()
    {
        base.SetWeaponDefaults();
        Item.width = Item.height = 44;
        Item.damage = 15;
        Item.knockBack = 2.1f;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddRecipeGroup(RecipeGroupID.IronBar, 6)
        .AddRecipeGroup(RecipeGroupID.Wood, 10)
        .AddIngredient(ItemID.Silk, 5)
        .AddIngredient(ItemID.Amethyst, 2)
        .AddTile(TileID.Anvils)
        .Register();
}
