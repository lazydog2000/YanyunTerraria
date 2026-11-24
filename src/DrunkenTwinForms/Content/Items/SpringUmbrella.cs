using Terraria;
using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class SpringUmbrella : MartialWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.DustUmbrella;

    protected override void SetWeaponDefaults()
    {
        Item.width = 44;
        Item.height = 44;
        Item.damage = 15;
        Item.knockBack = 2.2f;
        Item.value = Item.sellPrice(silver: 20);
        Item.useTime = Item.useAnimation = 1;
        Item.autoReuse = false;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddRecipeGroup(RecipeGroupID.IronBar, 6)
        .AddRecipeGroup(RecipeGroupID.Wood, 12)
        .AddIngredient(ItemID.Silk, 4)
        .AddTile(TileID.Anvils)
        .Register();
}
