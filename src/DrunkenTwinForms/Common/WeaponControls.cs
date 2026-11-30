using System.Collections.Generic;
using DrunkenTwinForms.Content.Items;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public sealed class WeaponControls : GlobalItem
{
    public override bool AppliesToEntity(Item entity, bool lateInstantiation) => entity.ModItem is MartialWeapon;

    public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
    {
        var line = Language.GetTextValue("Mods.DrunkenTwinForms.Hud.Controls",
            DrunkenHudSystem.Binding(global::DrunkenTwinForms.DrunkenTwinForms.MartialKey),
            DrunkenHudSystem.Binding(global::DrunkenTwinForms.DrunkenTwinForms.SpecialKey),
            DrunkenHudSystem.Binding(global::DrunkenTwinForms.DrunkenTwinForms.ParryKey));
        tooltips.Add(new TooltipLine(Mod, "Controls", line));
        if (item.ModItem is TingSpear)
        {
            string stance = Language.GetTextValue("Mods.DrunkenTwinForms.Hud.TingStanceControl",
                DrunkenHudSystem.AltUseBinding());
            tooltips.Add(new TooltipLine(Mod, "TingStance", stance));
        }
        else if (item.ModItem is YuFan)
        {
            string followUp = Language.GetTextValue("Mods.DrunkenTwinForms.Hud.FollowUpControl",
                DrunkenHudSystem.AltUseBinding());
            tooltips.Add(new TooltipLine(Mod, "YuFollowUp", followUp));
        }
        else if (item.ModItem is YiFan or YiDrum)
        {
            string followUp = Language.GetTextValue("Mods.DrunkenTwinForms.Hud.YiFollowUpControl",
                DrunkenHudSystem.AltUseBinding());
            tooltips.Add(new TooltipLine(Mod, "YiFollowUp", followUp));
        }
    }
}
