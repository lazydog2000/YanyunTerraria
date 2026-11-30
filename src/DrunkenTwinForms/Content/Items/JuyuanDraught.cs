using Terraria;
using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class JuyuanDraught : JingyuanDraught
{
    internal override int Tier => 1;

    public override void AddRecipes()
    {
        AddRecipe(ItemID.DemoniteBar);
        AddRecipe(ItemID.CrimtaneBar);
    }

    private void AddRecipe(int bar) => CreateRecipe()
        .AddIngredient(ItemID.GlowingMushroom, 10)
        .AddIngredient(ItemID.FallenStar, 5)
        .AddIngredient(ItemID.HellstoneBar, 4)
        .AddIngredient(bar, 4)
        .AddTile(TileID.Bottles)
        .AddCondition(Condition.DownedEowOrBoc)
        .Register();
}
