using DrunkenTwinForms.Common.Growth;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public abstract class ExplorationManual : ModItem
{
    internal abstract ExplorationSkill Skill { get; }

    public override void SetDefaults()
    {
        Item.width = Item.height = 24;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.sellPrice(silver: 20);
    }

    public override bool CanRightClick() => true;

    public override bool ConsumeItem(Player player) => false;

    public override void RightClick(Player player) => player.GetModPlayer<ExplorationPlayer>().QueueManual(this);
}

public sealed class StarGraspManual : ExplorationManual
{
    internal override ExplorationSkill Skill => ExplorationSkill.StarGrasp;

    public override void AddRecipes()
    {
        Register(ItemID.Hook, 1);
        Register(ItemID.FallenStar, 3);
    }

    private void Register(int alternative, int count) => CreateRecipe()
        .AddIngredient(ItemID.Bone, 20).AddIngredient(ItemID.Silk, 5)
        .AddIngredient(alternative, count).AddTile(TileID.Bookcases)
        .AddCondition(Condition.DownedSkeletron).Register();
}

public sealed class TaijiManual : ExplorationManual
{
    internal override ExplorationSkill Skill => ExplorationSkill.Taiji;

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.Obsidian, 12).AddIngredient(ItemID.Silk, 5)
        .AddIngredient(ItemID.FallenStar, 3).AddTile(TileID.Loom)
        .AddCondition(Condition.DownedEowOrBoc).Register();
}
