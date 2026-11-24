using DrunkenTwinForms.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public sealed class DustCodex : ModItem
{
    public override string Texture => "DrunkenTwinForms/Content/Items/Skyspeak";
    public override void SetDefaults()
    {
        Item.width=28; Item.height=30; Item.maxStack=1; Item.rare=ItemRarityID.Blue;
        Item.useTime=18; Item.useAnimation=18; Item.useStyle=ItemUseStyleID.HoldUp;
        Item.UseSound=SoundID.MenuOpen; Item.value=Item.sellPrice(silver:5);
    }
    public override bool? UseItem(Player player)
    {
        if(!Main.dedServ && player.whoAmI==Main.myPlayer) DustJournalSystem.Open(player);
        return true;
    }
    public override void AddRecipes() => CreateRecipe().AddRecipeGroup(RecipeGroupID.Wood,8)
        .AddIngredient(ItemID.Cobweb,2).AddTile(TileID.WorkBenches).Register();
}
