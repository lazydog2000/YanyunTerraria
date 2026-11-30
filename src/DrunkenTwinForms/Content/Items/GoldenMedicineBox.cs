using System;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Growth;
using Terraria;
using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class GoldenMedicineBox : MedicineBox
{
    private const int JingyuanBonus = 25;

    protected override int HealAmount => 200;
    protected override int Capacity => 7;

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.rare = ItemRarityID.Red;
    }

    protected override void OnDoseTaken(Player player, int lifeBefore)
    {
        bool credited = false;
        RewardConfirmedDose(player, lifeBefore, ref credited);
    }

    // Multiplayer integration must call this once an actual golden-box dose and heal have
    // been accepted by the authority. Keep the flag on that transaction, separate from the normal heal reward.
    internal static int RewardConfirmedDose(Player player, int lifeBefore, ref bool credited)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || credited || !MedicineBoxPlayer.IsInWorld(player)
            || lifeBefore <= 0 || Math.Min(player.statLife, player.statLifeMax2) <= lifeBefore)
            return 0;

        var jingyuan = player.GetModPlayer<JingyuanPlayer>();
        if (!jingyuan.IsReady)
            return 0;
        credited = true;
        return jingyuan.Restore(JingyuanBonus);
    }

    public override void AddRecipes()
    {
        foreach (int fragment in new[] { ItemID.FragmentSolar, ItemID.FragmentVortex, ItemID.FragmentNebula, ItemID.FragmentStardust })
        {
            InWorld(CreateRecipe())
                .AddIngredient<BiluoMedicineBox>()
                .AddIngredient(ItemID.LunarBar, 6)
                .AddIngredient(fragment, 8)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
