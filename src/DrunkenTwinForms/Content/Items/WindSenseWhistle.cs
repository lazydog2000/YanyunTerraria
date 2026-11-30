using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using DrunkenTwinForms.Common.Growth;

namespace DrunkenTwinForms.Content.Items;

public sealed class WindSenseWhistle : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 24;
        Item.height = 24;
        Item.maxStack = Item.CommonMaxStack;
        Item.consumable = true;
        Item.rare = ItemRarityID.Blue;
    }

    public override bool CanRightClick() => true;

    // The upgrade and inventory transaction commit together on the authority.
    public override bool ConsumeItem(Player player) => false;

    public override void RightClick(Player player) => player.GetModPlayer<WindSensePlayer>().QueueWhistle(Item);

    public override void AddRecipes()
    {
        var stage = new Condition(Language.GetText(WindSensePlayer.Text + "UnlockCondition"),
            () => WindSensePlayer.SecondRankAvailable);
        foreach (int evilMaterial in new[] { ItemID.ShadowScale, ItemID.TissueSample })
        {
            CreateRecipe()
                .AddIngredient(ItemID.TrapsightPotion, 2)
                .AddIngredient(ItemID.HunterPotion, 2)
                .AddIngredient(evilMaterial, 6)
                .AddIngredient(ItemID.Silk, 5)
                .AddTile(TileID.Anvils)
                .AddCondition(stage)
                .Register();
        }
    }
}
