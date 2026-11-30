using Terraria;
using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class DanxiaMedicineBox : MedicineBox
{
    protected override int HealAmount => 110;
    protected override int Capacity => 5;

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.rare = ItemRarityID.LightRed;
    }

    protected override void OnDoseTaken(Player player, int lifeBefore)
    {
        player.ClearBuff(BuffID.Bleeding);
        player.ClearBuff(BuffID.OnFire);
    }

    public override void AddRecipes() => InWorld(CreateRecipe())
        .AddIngredient<DewMedicineBox>()
        .AddIngredient(ItemID.SoulofLight, 5)
        .AddIngredient(ItemID.SoulofNight, 5)
        .AddIngredient(ItemID.GreaterHealingPotion, 3)
        .AddTile(TileID.MythrilAnvil)
        .Register();
}
