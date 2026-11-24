using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

public sealed class CrescentPair : DrunkenWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.ZunBlades;
    public override string Texture => $"Terraria/Images/Item_{ItemID.DyeTradersScimitar}";

    public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        Main.instance.LoadItem(ItemID.DyeTradersScimitar);
        Texture2D scimitar = TextureAssets.Item[ItemID.DyeTradersScimitar].Value;
        ZunCombatArt.DrawInventoryBladePair(spriteBatch, scimitar, position, drawColor, scale);
        return false;
    }

    protected override void SetWeaponDefaults()
    {
        Item.width = 40;
        Item.height = 40;
        Item.damage = 16;
        Item.knockBack = 2f;
        Item.value = Item.sellPrice(silver: 20);
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddRecipeGroup(RecipeGroupID.IronBar, 10)
            .AddRecipeGroup(RecipeGroupID.Wood, 6)
            .AddTile(TileID.Anvils)
            .Register();
    }
}
