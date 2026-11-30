using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public sealed class PairedTargetVisual : GlobalNPC
{
    public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (Main.LocalPlayer.HeldItem.ModItem is not PairedWeapon weapon
            || weapon.School is not (PairedSchool.Feng or PairedSchool.Yuan))
            return;

        var state = Main.LocalPlayer.GetModPlayer<PairedCombatPlayer>();
        if (state.ShowsMark(weapon.School, npc))
            PairedTechniqueArt.Spark(weapon.School, 1, npc.Top - new Vector2(0f, 12f), .24f,
                MathHelper.PiOver4, Color.White * .9f);
    }
}
