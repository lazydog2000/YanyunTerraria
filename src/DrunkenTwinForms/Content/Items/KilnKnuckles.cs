using Terraria;
using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class KilnKnuckles : DrunkenWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.ZunKnuckles;

    protected override void SetWeaponDefaults()
    {
        Item.width = 32;
        Item.height = 32;
        Item.damage = 14;
        Item.knockBack = 3f;
        Item.value = Item.sellPrice(silver: 18);
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddRecipeGroup(RecipeGroupID.IronBar, 8)
            .AddIngredient(ItemID.ClayBlock, 12)
            .AddRecipeGroup(RecipeGroupID.Wood, 6)
            .AddTile(TileID.Anvils)
            .Register();
    }
}
