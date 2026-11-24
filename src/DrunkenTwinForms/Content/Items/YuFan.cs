using Terraria.ID;
using Terraria;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public sealed class YuFan : MartialWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.YuFan;

    protected override void SetWeaponDefaults()
    {
        base.SetWeaponDefaults();
        Item.DamageType = DamageClass.Magic;
        Item.mana = 0;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddRecipeGroup(RecipeGroupID.Wood, 6)
        .AddIngredient(ItemID.Silk, 5)
        .AddIngredient(ItemID.Amethyst, 2)
        .AddTile(TileID.WorkBenches)
        .Register();
}
