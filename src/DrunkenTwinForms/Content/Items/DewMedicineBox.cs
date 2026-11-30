using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class DewMedicineBox : MedicineBox
{
    protected override int HealAmount => 75;
    protected override int Capacity => 4;

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.rare = ItemRarityID.Blue;
    }

    public override void AddRecipes()
    {
        foreach (int material in new[] { ItemID.BeeWax, ItemID.Bone })
        {
            InWorld(CreateRecipe())
                .AddIngredient<ClayMedicineBox>()
                .AddIngredient(ItemID.LifeCrystal)
                .AddIngredient(material, 10)
                .AddIngredient(ItemID.HealingPotion, 3)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}
