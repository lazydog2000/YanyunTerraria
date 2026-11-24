using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class HongSpear : MartialWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.HongSpear;

    protected override void SetWeaponDefaults()
    {
        base.SetWeaponDefaults();
        Item.width = Item.height = 48;
        Item.damage = 17;
        Item.knockBack = 3.8f;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddRecipeGroup(RecipeGroupID.IronBar, 7)
        .AddRecipeGroup(RecipeGroupID.Wood, 12)
        .AddIngredient(ItemID.Ruby, 2)
        .AddTile(TileID.Anvils)
        .Register();
}
