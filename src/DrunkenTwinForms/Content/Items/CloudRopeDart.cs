using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class CloudRopeDart : MartialWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.DustDart;

    protected override void SetWeaponDefaults()
    {
        base.SetWeaponDefaults();
        Item.useTime = Item.useAnimation = 1;
        Item.damage = 16;
        Item.knockBack = 2.7f;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddRecipeGroup(RecipeGroupID.IronBar, 8)
        .AddIngredient(ItemID.Chain, 8)
        .AddIngredient(ItemID.Rope, 12)
        .AddTile(TileID.Anvils)
        .Register();
}
