using DrunkenTwinForms.Common.Growth;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public abstract class JingyuanDraught : ModItem
{
    internal abstract int Tier { get; }

    public override void SetDefaults()
    {
        Item.width = 18;
        Item.height = 22;
        Item.maxStack = Item.CommonMaxStack;
        Item.useStyle = ItemUseStyleID.DrinkLiquid;
        Item.useTime = Item.useAnimation = 24;
        Item.UseSound = SoundID.Item3;
        Item.rare = Tier == 1 ? ItemRarityID.Blue : ItemRarityID.LightRed;
        Item.value = Item.sellPrice(silver: Tier == 1 ? 40 : 80);
        // The authority commits the upgrade and inventory decrement together.
        Item.consumable = false;
    }

    public override bool CanUseItem(Player player) => player.GetModPlayer<JingyuanPlayer>().CanDrink(Tier);

    public override void UseAnimation(Player player)
    {
        if (!ReferenceEquals(player.HeldItem, Item))
            return;
        var jingyuan = player.GetModPlayer<JingyuanPlayer>();
        if (Main.netMode == NetmodeID.SinglePlayer)
            jingyuan.TryDrink(player.selectedItem, Tier);
        else if (Main.netMode == NetmodeID.MultiplayerClient && player.whoAmI == Main.myPlayer && jingyuan.CanDrink(Tier))
            JingyuanProtocol.RequestDrink(player, Tier);
    }
}
