using DrunkenTwinForms.Content.Buffs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public sealed class BiluoMedicineBox : MedicineBox
{
    protected override int HealAmount => 150;
    protected override int Capacity => 6;

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.rare = ItemRarityID.Lime;
    }

    protected override void OnDoseTaken(Player player, int lifeBefore) =>
        player.AddBuff(ModContent.BuffType<BiluoGuardBuff>(), BiluoGuardBuff.Duration, quiet: false);

    public override void AddRecipes() => InWorld(CreateRecipe())
        .AddIngredient<DanxiaMedicineBox>()
        .AddIngredient(ItemID.LifeFruit)
        .AddIngredient(ItemID.Ectoplasm, 8)
        .AddIngredient(ItemID.JungleSpores, 6)
        .AddTile(TileID.MythrilAnvil)
        .Register();
}
