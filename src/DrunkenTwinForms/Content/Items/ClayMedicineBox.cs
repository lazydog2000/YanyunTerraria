using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class ClayMedicineBox : MedicineBox
{
    protected override int HealAmount => 45;
    protected override int Capacity => 3;

    public override void AddRecipes() => InWorld(CreateRecipe())
        .AddIngredient(ItemID.ClayBlock, 15)
        .AddRecipeGroup(RecipeGroupID.Wood, 8)
        .AddIngredient(ItemID.LesserHealingPotion, 3)
        .AddTile(TileID.WorkBenches)
        .Register();
}
