using DrunkenTwinForms.Content.NPCs.Bosses;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

public sealed class GildedShale : ModItem
{
    public override void SetDefaults()
    {
        Item.width = Item.height = 22;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = ItemRarityID.Yellow;
        Item.material = true;
        Item.value = Item.sellPrice(gold: 1);
    }
}

public sealed class ShaleveilRecipeGroups : ModSystem
{
    internal const string Roar = "DrunkenTwinForms:ShaleveilRoarMaterial";
    internal const string Body = "DrunkenTwinForms:ShaleveilBodyMaterial";
    internal const string Tuning = "DrunkenTwinForms:ShaleveilTuningMaterial";

    public override void AddRecipeGroups()
    {
        Register(Roar, "RoarMaterials", ItemID.Ectoplasm);
        Register(Body, "BodyMaterials", ItemID.TurtleShell);
        Register(Tuning, "TuningMaterials", ModContent.ItemType<RimewovenRemnant>());
    }

    private static void Register(string id, string key, int legacyMaterial) =>
        RecipeGroup.RegisterGroup(id, new RecipeGroup(
            () => Language.GetTextValue(ShaleveilWardenEncounter.Text + key),
            legacyMaterial, ModContent.ItemType<GildedShale>()));
}
