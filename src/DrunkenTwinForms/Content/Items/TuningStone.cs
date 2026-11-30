using System;
using DrunkenTwinForms.Content.NPCs.Bosses;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public abstract class TuningStone : ModItem
{
    protected abstract int Soul { get; }

    public override void SetDefaults()
    {
        Item.width = Item.height = 18;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = ItemRarityID.Orange;
        Item.value = Item.sellPrice(silver: 40);
    }

    public override void AddRecipes()
    {
        foreach (int bar in new[] { ItemID.CobaltBar, ItemID.PalladiumBar })
            RegisterRecipe(bar, ModContent.ItemType<ShadowPuppetThread>());
    }

    private void RegisterRecipe(int bar, int thread)
    {
        Recipe recipe = CreateRecipe().AddIngredient(bar, 3).AddIngredient(Soul, 2);
        if (thread == ModContent.ItemType<RimewovenRemnant>())
            recipe.AddRecipeGroup(ShaleveilRecipeGroups.Tuning);
        else
            recipe.AddIngredient(thread);
        recipe.AddTile(TileID.Anvils).AddCondition(Condition.Hardmode).Register();
    }

    // Adds guardian drops as alternatives without replacing the original thread recipes.
    public static void RegisterGuardianMaterial(int materialType)
    {
        if (materialType <= ItemID.None)
            throw new ArgumentOutOfRangeException(nameof(materialType));
        foreach (var stone in new TuningStone[] { ModContent.GetInstance<PressureTuningStone>(),
            ModContent.GetInstance<RecoveryTuningStone>(), ModContent.GetInstance<EdgeTuningStone>(),
            ModContent.GetInstance<FocusTuningStone>() })
        {
            stone.RegisterRecipe(ItemID.CobaltBar, materialType);
            stone.RegisterRecipe(ItemID.PalladiumBar, materialType);
        }
    }
}

public sealed class PressureTuningStone : TuningStone { protected override int Soul => ItemID.SoulofNight; }
public sealed class RecoveryTuningStone : TuningStone { protected override int Soul => ItemID.SoulofLight; }
public sealed class EdgeTuningStone : TuningStone { protected override int Soul => ItemID.SoulofNight; }
public sealed class FocusTuningStone : TuningStone { protected override int Soul => ItemID.SoulofLight; }
