using DrunkenTwinForms.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public sealed class SwallowStepCharm : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 28;
        Item.height = 32;
        Item.accessory = true;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.sellPrice(gold: 1);
    }

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        player.GetModPlayer<HeavyLandingPlayer>().Enable();
        player.GetModPlayer<SwallowStepPlayer>().Enable();
    }

    public override void AddRecipes()
    {
        foreach (int evilMaterial in new[] { ItemID.ShadowScale, ItemID.TissueSample })
        {
            CreateRecipe()
                .AddIngredient<ThousandJinCharm>()
                .AddIngredient(ItemID.Feather, 6)
                .AddIngredient(ItemID.Silk, 6)
                .AddIngredient(evilMaterial, 6)
                .AddTile(TileID.TinkerersWorkbench)
                .Register();
        }
    }
}
