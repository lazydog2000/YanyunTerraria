using DrunkenTwinForms.Content.Items;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using TestItemsMod = global::DrunkenTwinForms.DrunkenTwinForms;

namespace DrunkenTwinForms.Common;

public sealed class TestItemsPlayer : ModPlayer
{
    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (Main.netMode != NetmodeID.SinglePlayer
            || Player.whoAmI != Main.myPlayer
            || !Player.active
            || Player.dead
            || TestItemsMod.TestItemsKey?.JustPressed != true)
        {
            return;
        }

        var source = Player.GetSource_Misc("TestItems");
        foreach (ModItem modItem in Mod.GetContent<ModItem>())
        {
            if (modItem is MartialWeapon or DustCodex or ThousandJinCharm)
                Player.QuickSpawnItem(source, modItem.Type, 1);
        }
    }
}
