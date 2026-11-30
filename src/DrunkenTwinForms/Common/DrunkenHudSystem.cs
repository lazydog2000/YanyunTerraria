using System;
using System.Collections.Generic;
using System.Linq;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace DrunkenTwinForms.Common;

public sealed class DrunkenHudSystem : ModSystem
{
    private static readonly Color Ready = new(251, 225, 181);
    private static readonly Color Cooling = new(182, 182, 185);
    private static readonly Color Empowered = new(255, 200, 106);
    private static readonly Color Blossom = new(252, 178, 227);

    private static string T(string key, params object[] args) =>
        Language.GetTextValue("Mods.DrunkenTwinForms.Hud." + key, args);

    public static string Binding(ModKeybind key)
    {
        var mode = PlayerInput.UsingGamepad ? InputMode.XBoxGamepad : InputMode.Keyboard;
        return key.GetAssignedKeys(mode).FirstOrDefault() ?? T("Unbound");
    }

    internal static string AltUseBinding() => T(PlayerInput.UsingGamepad ? "AlternateUse" : "RightClick");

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
        if (!player.active || player.dead || Main.playerInventory)
            return true;

        int lastBuff = Array.FindLastIndex(player.buffType, type => type > 0);
        int y = 75 + (lastBuff + 11) / 11 * 50;
        var jingyuan = player.GetModPlayer<JingyuanPlayer>();
        if (jingyuan.IsReady)
        {
            DrawLine(y, T("Jingyuan", jingyuan.Current, jingyuan.Capacity), Ready);
            y += 23;
        }
        var posture = Systems.BossPostureSystem.Instance.GetDisplay(player);
        if (posture.Encounter != 0)
        {
            DrawLine(y, Language.GetTextValue(Systems.BoundaryStoneTravelSystem.Text + "Qi", posture.Qi, Combat.BossPosture.MaxQi), Ready);
            y += 23;
            if (posture.CanExecute)
            {
                DrawLine(y, Language.GetTextValue(Combat.BossPosture.ExecutionPromptKey), Empowered);
                y += 23;
            }
            else if (posture.Cue is Combat.PostureCue.Red or Combat.PostureCue.Gold)
            {
                string cue = Language.GetTextValue("Mods.DrunkenTwinForms.Posture."
                    + (posture.Cue == Combat.PostureCue.Red ? "RedCue" : "GoldCue"));
                if (posture.Cue == Combat.PostureCue.Red && player.HeldItem.ModItem is MartialWeapon)
                    DrawLine(y, T("Skill", Binding(global::DrunkenTwinForms.DrunkenTwinForms.ParryKey), cue), Color.Salmon);
                else
                    DrawLine(y, cue, posture.Cue == Combat.PostureCue.Red ? Color.Salmon : Empowered);
                y += 23;
            }
        }
        var yu = player.GetModPlayer<YuUmbrellaPlayer>();
        bool showBlossom = yu.HasDeployedUmbrella || player.HeldItem.ModItem is YuUmbrella;
        if (yu.UsingBorrowedShortsword && player.HeldItem.ModItem is YuUmbrella)
        {
            DrawLine(y, T("BorrowedShortsword"), Ready);
            DrawBlossom(y + 23, yu);
            return true;
        }
        if (player.HeldItem.ModItem is not MartialWeapon weapon)
        {
            if (showBlossom)
                DrawBlossom(y, yu);
            return true;
        }

        var combat = player.GetModPlayer<MartialCombatPlayer>();
        string keys = "Skills." + weapon.Name + ".";
        string martial = T(keys + "Martial");
        int opportunity = weapon.Kind is MartialWeaponKind.ZunKnuckles or MartialWeaponKind.ZunBlades ? combat.ZunEmpowerTicks : 0;
        string special = opportunity > 0
            ? T("Empowerment", T(keys + "Empowered"), Seconds(opportunity))
            : T(keys + "Special");
        bool martialUnavailable = false;
        bool specialUnavailable = false;
        int martialCooldown = combat.MartialCooldownTicks;
        int specialCooldown = combat.SpecialCooldownTicks;
        bool swordFollowup = weapon.Kind == MartialWeaponKind.HongSword && combat.SwordFollowupTicks > 0;
        if (weapon.Kind == MartialWeaponKind.HongSword)
        {
            martialUnavailable = !combat.CanUseSwordMartial;
            if (swordFollowup)
            {
                martial = T("SwordFollowup", Seconds(combat.SwordFollowupTicks));
                martialCooldown = 0;
            }
        }
        if (weapon.Kind == MartialWeaponKind.YuUmbrella)
        {
            int martialMana = YuCasting.ManaCost(player, YuUmbrellaCombat.MartialMana);
            int specialMana = YuCasting.ManaCost(player, YuUmbrellaCombat.SpecialMana);
            martial = T("SkillRequirement", martial, T("ManaCost", martialMana));
            special = T("SkillRequirement", special, yu.HasDeployedUmbrella ? T("UmbrellaDeployed")
                : T("UmbrellaCost", specialMana, YuUmbrellaCombat.MinimumBlossom));
            martialUnavailable = player.statMana < martialMana;
            specialUnavailable = yu.HasDeployedUmbrella || player.statMana < specialMana
                || yu.Blossom < YuUmbrellaCombat.MinimumBlossom;
        }
        var yi = player.GetModPlayer<YiCombatPlayer>();
        if (weapon.Kind is MartialWeaponKind.YiFan or MartialWeaponKind.YiDrum)
        {
            int tier = DustTempering.EffectiveTier(player.HeldItem);
            bool drum = weapon.Kind == MartialWeaponKind.YiDrum;
            int martialMana = YuCasting.ManaCost(player, drum ? YiCombatPlayer.DrumMartialMana(tier)
                : YiCombatPlayer.FanMartialMana(tier));
            int specialMana = YuCasting.ManaCost(player, drum ? YiCombatPlayer.DrumFlightMana(tier)
                : YiCombatPlayer.FanSpecialMana);
            martial = drum && yi.HasMartialBinding ? T("YiDetonate")
                : T("SkillRequirement", martial, T("ManaCost", martialMana));
            if (drum && yi.FlightTicks > 0)
                special = T("YiFlight", Seconds(yi.FlightTicks), yi.FlightBeatsLeft);
            else if (drum)
                special = T("SkillRequirement", special, specialMana > 0
                    ? T("YiRhythmMana", specialMana) : T("YiFullRhythm"));
            else
                special = T("SkillRequirement", special, yi.WindCharges > 0 && tier >= DustTempering.HardmodeTier
                    ? T("YiWindCharges", yi.WindCharges) : T("ManaCost", specialMana));
            martialCooldown = yi.MartialDelay;
            specialCooldown = drum && yi.FlightTicks > 0 ? 0 : yi.SpecialDelay;
            martialUnavailable = !yi.CanRequest(YiInput.Martial);
            specialUnavailable = yi.FlightTicks == 0 && !yi.CanRequest(YiInput.Special);
        }

        var paired = player.GetModPlayer<PairedCombatPlayer>();
        if (weapon is TingSpear && paired.HeavyStance)
        {
            martial = T("TingHeavyX");
            special = T("TingHeavyC");
        }
        DrawSkill(y, global::DrunkenTwinForms.DrunkenTwinForms.MartialKey, martial, martialCooldown,
            empowered: swordFollowup || weapon is TingSpear && paired.EdgeTicks > 0, unavailable: martialUnavailable);
        DrawSkill(y + 23, global::DrunkenTwinForms.DrunkenTwinForms.SpecialKey, special,
            specialCooldown, empowered: opportunity > 0 || weapon is TingSpear && paired.EdgeTicks > 0,
            unavailable: specialUnavailable);
        DrawSkill(y + 46, global::DrunkenTwinForms.DrunkenTwinForms.ParryKey, T("Parry"), combat.ParryCooldownTicks);
        int nextLine = y + 69;
        if (weapon.Kind == MartialWeaponKind.YuFan && combat.CanUseYuFollowUpAt(Main.MouseWorld))
        {
            DrawLine(nextLine, T("Skill", AltUseBinding(), T("YuFollowUp")), Empowered);
            nextLine += 23;
        }
        if (weapon.Kind == MartialWeaponKind.DustUmbrella &&
            (combat.DustCatchReady || combat.DustQuickThrowTicks > 0))
        {
            string input = T(PlayerInput.UsingGamepad ? "UseWeapon" : "LeftClick");
            string action = T(combat.DustCatchReady ? "DustCatch" : "DustQuickThrow");
            DrawLine(nextLine, T("Skill", input, action), Empowered);
            nextLine += 23;
        }
        if (weapon.Kind is MartialWeaponKind.HongSword or MartialWeaponKind.HongSpear)
        {
            if (combat.NamelessShield > 0)
            {
                DrawLine(nextLine, T("NamelessShield", combat.NamelessShield, Seconds(combat.NamelessShieldTicks)), Empowered);
                nextLine += 23;
            }
            if (combat.NamelessFlowTicks > 0)
            {
                DrawLine(nextLine, T("NamelessFlow", Seconds(combat.NamelessFlowTicks)), Empowered);
                nextLine += 23;
            }
        }
        if (weapon.Kind is MartialWeaponKind.YiFan or MartialWeaponKind.YiDrum)
            nextLine = DrawYi(nextLine, yi, weapon.Kind == MartialWeaponKind.YiDrum);
        if (weapon is PairedWeapon pairedWeapon)
            nextLine = DrawPaired(nextLine, player, pairedWeapon, paired);
        if (showBlossom)
            DrawBlossom(nextLine, yu);
        return true;
    }

    private static int DrawPaired(int y, Player player, PairedWeapon weapon, PairedCombatPlayer state)
    {
        int count = state.Count(weapon.School);
        int maximum = PairedCombatPlayer.Capacity(weapon.School, DustTempering.EffectiveTier(player.HeldItem));
        DrawLine(y, T("PairedResource", T(weapon.School + "Resource"), count, maximum), count >= maximum ? Empowered : Ready);
        y += 23;
        if (weapon is TingSpear)
        {
            DrawLine(y, T("Skill", AltUseBinding(), T(state.HeavyStance ? "TingHeavy" : "TingLight")), Ready);
            y += 23;
            if (state.EdgeTicks > 0)
            {
                DrawLine(y, T("TingEdge", Seconds(state.EdgeTicks)), Empowered);
                y += 23;
            }
        }

        if (state.GuardApplies)
        {
            DrawLine(y, T("WeiGuardStatus", Seconds(state.GuardTicks)), Empowered);
            y += 23;
        }
        if (weapon.School == PairedSchool.Wei && state.ChallengeTicks > 0)
        {
            DrawLine(y, T("WeiChallengeStatus", Seconds(state.ChallengeTicks)), Ready);
            y += 23;
        }
        if (weapon.School == PairedSchool.Feng && state.FervorTicks > 0)
        {
            DrawLine(y, T("FengFervor", Seconds(state.FervorTicks)), Empowered);
            y += 23;
        }
        int marked = weapon.School == PairedSchool.Feng ? state.WindMarkTicks
            : weapon.School == PairedSchool.Yuan ? state.HawkMarkTicks : 0;
        if (marked > 0)
        {
            DrawLine(y, T(weapon.School == PairedSchool.Feng ? "PairedMarked" : "HawkMarked", Seconds(marked)), Ready);
            y += 23;
        }

        return y;
    }

    private static int DrawYi(int y, YiCombatPlayer yi, bool drum)
    {
        if (drum)
        {
            DrawLine(y, T("YiRhythm", yi.Rhythm, YiCombatPlayer.MaximumRhythm), Empowered);
            var pixel = TextureAssets.MagicPixel.Value;
            Main.spriteBatch.Draw(pixel, new Rectangle(21, y + 19, 116, 5), new Rectangle(0, 0, 1, 1), new Color(65, 46, 38));
            Main.spriteBatch.Draw(pixel, new Rectangle(21, y + 19, 116 * yi.Rhythm / YiCombatPlayer.MaximumRhythm, 5),
                new Rectangle(0, 0, 1, 1), YiArt.Gold);
            y += 30;
            if (yi.FlightTicks > 0)
            {
                string input = T(PlayerInput.UsingGamepad ? "UseWeapon" : "LeftClick");
                DrawLine(y, T("Skill", input, T("YiBeat")), yi.CanPlayFlightBeat ? Empowered : Cooling);
                y += 23;
            }
        }
        else if (yi.FlowStacks > 0)
        {
            DrawLine(y, T("YiFlow", yi.FlowStacks), Ready);
            y += 23;
        }

        if (drum || yi.FlowStacks == 5)
        {
            string followUp = !drum ? "YiPursuit" : yi.FlightTicks > 0 ? "YiEndFlight" : yi.HasOrdinaryBeat
                ? "YiBeat" : yi.HasFollowUpBinding ? "YiDetonate" : "YiBindMarked";
            DrawLine(y, T("Skill", AltUseBinding(), T(followUp)), yi.CanRequest(YiInput.FollowUp) ? Empowered : Cooling);
            y += 23;
        }
        if (yi.HasFlowShield || yi.YiShield > 0)
        {
            DrawLine(y, yi.HasFlowShield ? T("YiFlowShield") : T("YiDrumShield", yi.YiShield), Empowered);
            y += 23;
        }
        return y;
    }

    private static void DrawBlossom(int y, YuUmbrellaPlayer yu) =>
        DrawLine(y, T("Blossom", yu.Blossom, YuUmbrellaPlayer.MaxBlossom), Blossom);

    private static string Seconds(int ticks) => (ticks / 60d).ToString("0.0");

    private static void DrawSkill(int y, ModKeybind key, string skill, int cooldown,
        bool empowered = false, bool unavailable = false)
    {
        string binding = Binding(key);
        string text = cooldown > 0 ? T("Cooldown", binding, skill, Seconds(cooldown)) : T("Skill", binding, skill);
        Color color = cooldown > 0 || unavailable ? Cooling : empowered ? Empowered : Ready;
        DrawLine(y, text, color);
    }

    private static void DrawLine(int y, string text, Color color)
    {
        Utils.DrawBorderString(Main.spriteBatch, text, new Vector2(21, y), color, .76f);
    }
}
