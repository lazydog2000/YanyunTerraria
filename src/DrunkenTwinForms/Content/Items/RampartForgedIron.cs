using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public sealed class RampartForgedIron : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 22;
        Item.height = 20;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.sellPrice(silver: 12);
        Item.material = true;
    }
}

public sealed class RampartForgedIronRecipes : ModSystem
{
    internal const string FlameMetals = "DrunkenTwinForms:WineFlameMetal";

    public override void AddRecipeGroups() => RecipeGroup.RegisterGroup(FlameMetals, new RecipeGroup(
        () => Language.GetTextValue("Mods.DrunkenTwinForms.RampartWarden.FlameMetals"),
        ItemID.HellstoneBar, ModContent.ItemType<RampartForgedIron>()));
}
