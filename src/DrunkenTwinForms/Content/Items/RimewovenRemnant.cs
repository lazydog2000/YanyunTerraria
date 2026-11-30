using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public sealed class RimewovenRemnant : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 24;
        Item.height = 24;
        Item.rare = ItemRarityID.LightRed;
        Item.maxStack = Item.CommonMaxStack;
        Item.material = true;
        Item.value = Item.sellPrice(silver: 80);
    }

    public override void AddRecipes() => TuningStone.RegisterGuardianMaterial(
        ModContent.ItemType<RimewovenRemnant>());
}
