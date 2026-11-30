using DrunkenTwinForms.Common;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public abstract class AdvancedSwallowStepCharm : ModItem
{
    internal abstract SwallowStepTier Tier { get; }
    protected abstract int Rarity { get; }

    public override void SetDefaults()
    {
        Item.width = 28;
        Item.height = 32;
        Item.accessory = true;
        Item.rare = Rarity;
        Item.value = Item.sellPrice(gold: (int)Tier);
    }

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        player.GetModPlayer<HeavyLandingPlayer>().Enable();
        player.GetModPlayer<SwallowStepPlayer>().Enable(Tier);
        player.GetJumpState<SwallowTripleJump>().Enable();
    }
}

public sealed class CloudstepCharm : AdvancedSwallowStepCharm
{
    internal override SwallowStepTier Tier => SwallowStepTier.Cloud;
    protected override int Rarity => ItemRarityID.Orange;

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<SwallowStepCharm>()
        .AddIngredient(ItemID.Bone, 15)
        .AddIngredient(ItemID.HellstoneBar, 8)
        .AddRecipeGroup(SwallowStepRecipes.JumpComponent)
        .AddTile(TileID.TinkerersWorkbench)
        .Register();
}

public sealed class WindridingCharm : AdvancedSwallowStepCharm
{
    internal override SwallowStepTier Tier => SwallowStepTier.Wind;
    protected override int Rarity => ItemRarityID.LightRed;

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<CloudstepCharm>()
        .AddIngredient(ItemID.SoulofFlight, 12)
        .AddIngredient(ItemID.SoulofLight, 6)
        .AddIngredient(ItemID.SoulofNight, 6)
        .AddTile(TileID.MythrilAnvil)
        .Register();
}

public sealed class MoondragonCharm : AdvancedSwallowStepCharm
{
    internal override SwallowStepTier Tier => SwallowStepTier.Moon;
    protected override int Rarity => ItemRarityID.Yellow;

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<WindridingCharm>()
        .AddIngredient(ItemID.ChlorophyteBar, 8)
        .AddIngredient(ItemID.Ectoplasm, 8)
        .AddRecipeGroup(SwallowStepRecipes.MoonComponent)
        .AddTile(TileID.MythrilAnvil)
        .Register();
}

public sealed class SwallowStepRecipes : ModSystem
{
    internal const string JumpComponent = "DrunkenTwinForms:SwallowStepJumpComponent";
    internal const string MoonComponent = "DrunkenTwinForms:SwallowStepMoonComponent";

    public override void AddRecipeGroups()
    {
        RecipeGroup.RegisterGroup(JumpComponent, new RecipeGroup(
            () => Language.GetTextValue("Mods.DrunkenTwinForms.SwallowStepRecipes.JumpComponent"),
            ItemID.CloudinaBottle, ItemID.BlizzardinaBottle, ItemID.SandstorminaBottle,
            ItemID.TsunamiInABottle, ItemID.FartinaJar, ItemID.LuckyHorseshoe));
        RecipeGroup.RegisterGroup(MoonComponent, new RecipeGroup(
            () => Language.GetTextValue("Mods.DrunkenTwinForms.SwallowStepRecipes.MoonComponent"),
            ItemID.UnicornHorn, ItemID.TurtleShell));
    }
}
