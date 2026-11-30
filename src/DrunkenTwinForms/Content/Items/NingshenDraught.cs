using Terraria;
using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class NingshenDraught : JingyuanDraught
{
    internal override int Tier => 2;

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.CrystalShard, 10)
        .AddIngredient(ItemID.SoulofLight, 6)
        .AddIngredient(ItemID.SoulofNight, 6)
        .AddIngredient(ItemID.SoulofFlight, 6)
        .AddTile(TileID.Bottles)
        .AddCondition(Condition.Hardmode)
        .Register();
}
