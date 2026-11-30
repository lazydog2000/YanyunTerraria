using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Content.NPCs.Bosses;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public abstract class CombatMysticScroll : ModItem
{
    internal abstract CombatMystic Art { get; }
    public override string Texture => Mod.Name + "/Assets/CombatMysticScroll";

    public override void SetDefaults()
    {
        Item.width = 22;
        Item.height = 22;
        Item.maxStack = Item.CommonMaxStack;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = Item.useAnimation = 24;
        Item.UseSound = SoundID.Item4;
        Item.rare = MysticRules.For(Art).LearnStage >= 4 ? ItemRarityID.LightRed : ItemRarityID.Blue;
        Item.value = Item.sellPrice(silver: 30);
    }

    public override void UseAnimation(Player player)
    {
        if (ReferenceEquals(player.HeldItem, Item) && player.whoAmI == Main.myPlayer)
            player.GetModPlayer<CombatMysticPlayer>().ReadScroll(player.selectedItem);
    }

    protected Recipe ScrollRecipe(int station)
    {
        var gate = new Condition("Mods.DrunkenTwinForms.CombatMystics.RecipeGate." + Art,
            () => DustProgression.Stage >= MysticRules.For(Art).LearnStage);
        return CreateRecipe().AddIngredient(ItemID.Book).AddTile(station).AddCondition(gate);
    }
}

public sealed class ToadLeapScroll : CombatMysticScroll
{
    internal override CombatMystic Art => CombatMystic.ToadLeap;

    public override void AddRecipes()
    {
        ScrollRecipe(TileID.WorkBenches).AddIngredient<ShadowPuppetThread>(2).AddIngredient(ItemID.Silk, 4).Register();
        ScrollRecipe(TileID.WorkBenches).AddIngredient(ItemID.Gel, 20).AddIngredient(ItemID.Silk, 4).Register();
    }
}

public sealed class VoidFingerScroll : CombatMysticScroll
{
    internal override CombatMystic Art => CombatMystic.VoidFinger;

    public override void AddRecipes()
    {
        foreach (int ingredient in new[] { ItemID.ShadowScale, ItemID.TissueSample })
            ScrollRecipe(TileID.Bookcases).AddIngredient(ItemID.Bone, 10).AddIngredient(ingredient, 4)
                .AddIngredient(ItemID.Amethyst, 3).Register();
    }
}

public sealed class WineFlameScroll : CombatMysticScroll
{
    internal override CombatMystic Art => CombatMystic.WineFlame;

    public override void AddRecipes() => ScrollRecipe(TileID.Bookcases).AddRecipeGroup(RampartForgedIronRecipes.FlameMetals, 4)
        .AddIngredient(ItemID.Fireblossom, 3).AddIngredient(ItemID.Ale, 2).Register();
}

public sealed class DrunkenMoonScroll : CombatMysticScroll
{
    internal override CombatMystic Art => CombatMystic.DrunkenMoon;

    public override void AddRecipes()
    {
        foreach (int ingredient in new[] { ItemID.CursedFlame, ItemID.Ichor, ModContent.ItemType<RimewovenRemnant>() })
            ScrollRecipe(TileID.Bookcases).AddIngredient(ItemID.Ale, 2).AddIngredient(ingredient, 5)
                .AddIngredient(ItemID.SoulofNight, 5).Register();
    }
}

public sealed class LionRoarScroll : CombatMysticScroll
{
    internal override CombatMystic Art => CombatMystic.LionRoar;

    public override void AddRecipes()
    {
        foreach (int ingredient in new[] { ItemID.GoldBar, ItemID.PlatinumBar })
            ScrollRecipe(TileID.Bookcases).AddIngredient(ItemID.HallowedBar, 6).AddIngredient(ingredient, 4)
                .AddRecipeGroup(ShaleveilRecipeGroups.Roar, 4).Register();
    }
}

public sealed class GoldenBodyScroll : CombatMysticScroll
{
    internal override CombatMystic Art => CombatMystic.GoldenBody;

    public override void AddRecipes()
    {
        ScrollRecipe(TileID.Bookcases).AddRecipeGroup(ShaleveilRecipeGroups.Body)
            .AddIngredient(ItemID.ChlorophyteBar, 6).Register();
        ScrollRecipe(TileID.Bookcases).AddIngredient(ItemID.BeetleHusk)
            .AddIngredient(ItemID.ChlorophyteBar, 6).Register();
    }
}
