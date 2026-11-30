using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public sealed class TidefireCore : ModItem
{
    public override void SetDefaults()
    {
        Item.width = Item.height = 20;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = ItemRarityID.Red;
        Item.value = Item.sellPrice(gold: 1);
    }

    public override void AddRecipes()
    {
        Recipe.Create(ModContent.ItemType<TidefireTuningCache>())
            .AddIngredient(Type)
            .AddIngredient(ItemID.LunarBar)
            .AddIngredient(ItemID.FragmentSolar)
            .AddIngredient(ItemID.FragmentNebula)
            .AddIngredient(ItemID.FragmentVortex)
            .AddIngredient(ItemID.FragmentStardust)
            .AddTile(TileID.LunarCraftingStation)
            .AddCondition(Condition.DownedMoonLord)
            .Register();
    }
}

public sealed class TidefireTuningCache : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 24;
        Item.height = 20;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = ItemRarityID.Red;
    }

    public override bool CanRightClick() => true;

    public override void ModifyItemLoot(ItemLoot loot)
    {
        loot.Add(ItemDropRule.Common(ModContent.ItemType<PressureTuningStone>()));
        loot.Add(ItemDropRule.Common(ModContent.ItemType<RecoveryTuningStone>()));
        loot.Add(ItemDropRule.Common(ModContent.ItemType<EdgeTuningStone>()));
        loot.Add(ItemDropRule.Common(ModContent.ItemType<FocusTuningStone>()));
    }
}
