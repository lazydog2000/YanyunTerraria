using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class YiFan : MartialWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.YiFan;

    protected override void SetWeaponDefaults()
    {
        base.SetWeaponDefaults();
        Item.damage = 13;
        Item.knockBack = 2f;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddRecipeGroup(RecipeGroupID.Wood, 8)
        .AddIngredient(ItemID.Silk, 4)
        .AddIngredient(ItemID.Feather, 2)
        .AddTile(TileID.WorkBenches)
        .Register();
}
