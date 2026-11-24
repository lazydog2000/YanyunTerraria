using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class YiDrum : MartialWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.YiDrum;

    protected override void SetWeaponDefaults()
    {
        base.SetWeaponDefaults();
        Item.width = 34;
        Item.height = 32;
        Item.damage = 14;
        Item.knockBack = 3.3f;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddRecipeGroup(RecipeGroupID.Wood, 14)
        .AddRecipeGroup(RecipeGroupID.IronBar, 3)
        .AddIngredient(ItemID.Cobweb, 15)
        .AddTile(TileID.WorkBenches)
        .Register();
}
