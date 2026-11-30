using DrunkenTwinForms.Common.Growth;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public abstract class InnerWayBook : ModItem
{
    public abstract InnerWay Way { get; }
    public override string Texture => $"DrunkenTwinForms/Content/Items/InnerWays/{Way}";

    public sealed override void SetDefaults()
    {
        Item.width = 20;
        Item.height = 24;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = Item.useAnimation = 20;
        Item.UseSound = SoundID.MenuOpen;
        Item.rare = Way <= InnerWay.ChangshengWuxiang ? ItemRarityID.Orange : ItemRarityID.Blue;
        Item.maxStack = 1;
    }

    public sealed override bool CanUseItem(Player player) => player.GetModPlayer<InnerWayPlayer>().CanRead(Way);

    public sealed override void UseAnimation(Player player)
    {
        if (ReferenceEquals(player.HeldItem, Item))
            player.GetModPlayer<InnerWayPlayer>().ReadHeldBook(Way);
    }

    public sealed override void AddRecipes()
    {
        var (stage, material) = InnerWayCatalog.StudyRecipe(Way);
        foreach (int type in material.Types)
        {
            var recipe = CreateRecipe().AddIngredient(ItemID.Book)
                .AddIngredient(type, material.Count).AddTile(TileID.Bookcases);
            if (stage > 0)
                recipe.AddCondition(InnerWayCatalog.RequiresStage(stage));
            recipe.Register();
        }
    }
}

public sealed class YizuiQianqiu : InnerWayBook { public override InnerWay Way => InnerWay.YizuiQianqiu; }
public sealed class WumingXinfa : InnerWayBook { public override InnerWay Way => InnerWay.WumingXinfa; }
public sealed class QianyingYihu : InnerWayBook { public override InnerWay Way => InnerWay.QianyingYihu; }
public sealed class HuashangYueling : InnerWayBook { public override InnerWay Way => InnerWay.HuashangYueling; }
public sealed class JunchenYao : InnerWayBook { public override InnerWay Way => InnerWay.JunchenYao; }
public sealed class XiangheGe : InnerWayBook { public override InnerWay Way => InnerWay.XiangheGe; }
public sealed class MinghuiTongchen : InnerWayBook { public override InnerWay Way => InnerWay.MinghuiTongchen; }
public sealed class YishuiGe : InnerWayBook { public override InnerWay Way => InnerWay.YishuiGe; }
public sealed class SishiWuchang : InnerWayBook { public override InnerWay Way => InnerWay.SishiWuchang; }
public sealed class GuiyanJing : InnerWayBook { public override InnerWay Way => InnerWay.GuiyanJing; }
public sealed class ZhengrenGui : InnerWayBook { public override InnerWay Way => InnerWay.ZhengrenGui; }
public sealed class NuzhanMa : InnerWayBook { public override InnerWay Way => InnerWay.NuzhanMa; }

public sealed class InnerWayNotes : ModItem
{
    public override string Texture => "DrunkenTwinForms/Content/Items/InnerWays/InnerWayNotes";

    public override void SetDefaults()
    {
        Item.width = 20;
        Item.height = 24;
        Item.rare = ItemRarityID.Blue;
        Item.maxStack = Item.CommonMaxStack;
        Item.material = true;
    }

    public override void AddRecipes()
    {
        // Whichever stage materials the world provides, the notes stay interchangeable.
        for (int rank = 1; rank <= InnerWayCatalog.MaxRank; rank++)
        {
            foreach (int type in InnerWayCatalog.BreakthroughMaterial(rank).Types)
                CreateRecipe(2).AddIngredient(ItemID.Book).AddIngredient(type, 2)
                    .AddTile(TileID.Bookcases).Register();
        }
    }
}
