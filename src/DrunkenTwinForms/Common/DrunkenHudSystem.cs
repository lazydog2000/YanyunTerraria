using System;
using System.Collections.Generic;
using System.Linq;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace DrunkenTwinForms.Common;

public sealed class DrunkenHudSystem : ModSystem
{
    private static readonly Color Ready = new(251, 225, 181);
    private static readonly Color Cooling = new(182, 182, 185);
    private static readonly Color Empowered = new(255, 200, 106);

    private static string T(string key, params object[] args) =>
        Language.GetTextValue("Mods.DrunkenTwinForms.Hud." + key, args);

    public static string Binding(ModKeybind key)
    {
        var mode = PlayerInput.UsingGamepad ? InputMode.XBoxGamepad : InputMode.Keyboard;
        return key.GetAssignedKeys(mode).FirstOrDefault() ?? T("Unbound");
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (Main.dedServ)
            return;

        int index = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
        layers.Insert(index < 0 ? layers.Count : index,
            new LegacyGameInterfaceLayer("DrunkenTwinForms: Weapon Skills", Render, InterfaceScaleType.UI));
    }

    private static bool Render()
    {
        Player player = Main.LocalPlayer;
        if (!player.active || player.dead || Main.playerInventory || player.HeldItem.ModItem is not MartialWeapon weapon)
            return true;

        var combat = player.GetModPlayer<MartialCombatPlayer>();
        int lastBuff = Array.FindLastIndex(player.buffType, type => type > 0);
        int y = 75 + (lastBuff + 11) / 11 * 50;
        string keys = "Skills." + weapon.Name + ".";
        DrawSkill(y, global::DrunkenTwinForms.DrunkenTwinForms.MartialKey, T(keys + "Martial"), combat.MartialCooldownTicks);

        int opportunity = weapon.Kind is MartialWeaponKind.ZunKnuckles or MartialWeaponKind.ZunBlades ? combat.ZunEmpowerTicks : 0;
        string special = opportunity > 0
            ? T("Empowerment", T(keys + "Empowered"), Seconds(opportunity))
            : T(keys + "Special");
        DrawSkill(y + 23, global::DrunkenTwinForms.DrunkenTwinForms.SpecialKey, special,
            combat.SpecialCooldownTicks, opportunity > 0);
        DrawSkill(y + 46, global::DrunkenTwinForms.DrunkenTwinForms.ParryKey, T("Parry"), combat.ParryCooldownTicks);
        if (weapon.Kind == MartialWeaponKind.DustUmbrella &&
            (combat.DustCatchReady || combat.DustQuickThrowTicks > 0))
        {
            string input = T(PlayerInput.UsingGamepad ? "UseWeapon" : "LeftClick");
            string action = T(combat.DustCatchReady ? "DustCatch" : "DustQuickThrow");
            DrawLine(y + 69, T("Skill", input, action), Empowered);
        }
        return true;
    }

    private static string Seconds(int ticks) => (ticks / 60d).ToString("0.0");

    private static void DrawSkill(int y, ModKeybind key, string skill, int cooldown, bool empowered = false)
    {
        string binding = Binding(key);
        string text = cooldown > 0 ? T("Cooldown", binding, skill, Seconds(cooldown)) : T("Skill", binding, skill);
        Color color = cooldown > 0 ? Cooling : empowered ? Empowered : Ready;
        DrawLine(y, text, color);
    }

    private static void DrawLine(int y, string text, Color color)
    {
        Utils.DrawBorderString(Main.spriteBatch, text, new Vector2(21, y), color, .76f);
    }
}
