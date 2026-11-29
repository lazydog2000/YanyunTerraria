using Terraria;
using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class CrescentPair : DrunkenWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.ZunBlades;
    protected override void SetWeaponDefaults()
    {
        Item.width = 40;
        Item.height = 40;
        Item.damage = 16;
        Item.knockBack = 2f;
        Item.value = Item.sellPrice(silver: 20);
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddRecipeGroup(RecipeGroupID.IronBar, 10)
            .AddRecipeGroup(RecipeGroupID.Wood, 6)
            .AddTile(TileID.Anvils)
            .Register();
    }
}
