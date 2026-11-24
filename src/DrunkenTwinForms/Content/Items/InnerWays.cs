using DrunkenTwinForms.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

// Retain old item IDs so existing characters and chests can still load these books.
public abstract class ZunManual : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 28;
        Item.height = 30;
        Item.maxStack = 1;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.sellPrice(silver: 20);
        Item.useTime = 20;
        Item.useAnimation = 20;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.UseSound = SoundID.MenuOpen;
    }

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI == Main.myPlayer)
            Main.NewText(DustProgression.T("LegacyBookHint"), new Microsoft.Xna.Framework.Color(221, 191, 147));
        return true;
    }
}

public sealed class Eonpour : ZunManual { }
public sealed class Skyspeak : ZunManual { }
public sealed class SkyspeakI : ZunManual { }
public sealed class SkyspeakIII : ZunManual { }
public sealed class SkyspeakIV : ZunManual { }
public sealed class SkyspeakVI : ZunManual { }
