using DrunkenTwinForms.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public sealed class ThousandJinCharm : ModItem
{
    internal const int LandingDamage = 30;
    internal const float LandingKnockback = 6f;

    public override void SetDefaults()
    {
        Item.width = 28;
        Item.height = 32;
        Item.accessory = true;
        Item.damage = LandingDamage;
        Item.DamageType = DamageClass.Melee;
        Item.knockBack = LandingKnockback;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.sellPrice(silver: 40);
    }

    public override void UpdateAccessory(Player player, bool hideVisual) =>
        player.GetModPlayer<HeavyLandingPlayer>().Enable();

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.Chain, 3)
        .AddIngredient(ItemID.Rope, 10)
        .AddIngredient(ItemID.StoneBlock, 12)
        .AddTile(TileID.Anvils)
        .Register();
}
