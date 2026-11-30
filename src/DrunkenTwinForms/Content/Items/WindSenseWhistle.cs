using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using DrunkenTwinForms.Common.Growth;

namespace DrunkenTwinForms.Content.Items;

public class WindSenseWhistle : ModItem
{
    internal virtual byte GrantedRank => 2;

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

public sealed class WindSenseVeinWhistle : WindSenseWhistle
{
    internal override byte GrantedRank => 3;

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.rare = ItemRarityID.LightRed;
    }

    public override void AddRecipes()
    {
        var stage = new Condition(Language.GetText(WindSensePlayer.Text + "Locked3"),
            () => WindSensePlayer.RankAvailable(GrantedRank));
        VeinRecipe(stage).AddIngredient(ItemID.MetalDetector).Register();
        foreach (int bar in new[] { ItemID.MythrilBar, ItemID.OrichalcumBar })
            VeinRecipe(stage).AddIngredient(ItemID.SpelunkerPotion, 5).AddIngredient(bar, 6).Register();
    }

    private Recipe VeinRecipe(Condition stage) => CreateRecipe()
        .AddIngredient(ItemID.SoulofLight, 5)
        .AddIngredient(ItemID.CrystalShard, 8)
        .AddTile(TileID.MythrilAnvil)
        .AddCondition(stage);
}

public sealed class WindSenseClarityWhistle : WindSenseWhistle
{
    internal override byte GrantedRank => 4;

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.rare = ItemRarityID.Yellow;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.SpelunkerPotion, 8)
        .AddIngredient(ItemID.ChlorophyteBar, 6)
        .AddIngredient(ItemID.Ectoplasm, 8)
        .AddTile(TileID.MythrilAnvil)
        .AddCondition(new Condition(Language.GetText(WindSensePlayer.Text + "Locked4"),
            () => WindSensePlayer.RankAvailable(GrantedRank)))
        .Register();
}
