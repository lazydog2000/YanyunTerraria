using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class LinFan : MartialWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.LinFan;

    protected override void SetWeaponDefaults()
    {
        base.SetWeaponDefaults();
        Item.damage = 12;
        Item.knockBack = 2f;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddRecipeGroup(RecipeGroupID.Wood, 8)
        .AddIngredient(ItemID.Silk, 5)
        .AddIngredient(ItemID.Daybloom, 2)
        .AddTile(TileID.WorkBenches)
        .Register();
}
