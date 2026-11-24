using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class HongSword : MartialWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.HongSword;

    protected override void SetWeaponDefaults()
    {
        base.SetWeaponDefaults();
        Item.damage = 18;
        Item.knockBack = 3.1f;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddRecipeGroup(RecipeGroupID.IronBar, 10)
        .AddRecipeGroup(RecipeGroupID.Wood, 4)
        .AddIngredient(ItemID.Ruby, 2)
        .AddTile(TileID.Anvils)
        .Register();
}
