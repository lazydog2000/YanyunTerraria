using System;
using System.Collections.Generic;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using GameMod = global::DrunkenTwinForms.DrunkenTwinForms;
using static DrunkenTwinForms.Common.DustProgression;

namespace DrunkenTwinForms.Common;

public sealed partial class DustJournalSystem : ModSystem
{
    private UserInterface ui;
    private JournalPage page;
    private GameTime lastTime = new();

    internal bool Visible => ui?.CurrentState != null;

    public override void Load()
    {
        if (Main.dedServ)
            return;

        ui = new UserInterface();
        page = new JournalPage(Mod);
    }

    public override void OnWorldUnload() => ui?.SetState(null);

    internal static void Open(Player player)
    {
        var system = ModContent.GetInstance<DustJournalSystem>();
        if (system.ui == null || system.Visible)
            return;

        system.ui.SetState(system.page);
        player.GetModPlayer<DustTraining>().Ask(JournalAction.Open);
        system.page.Start();
    }

    internal static void ShowResult(JournalResult result)
    {
        var system = ModContent.GetInstance<DustJournalSystem>();
        if (system.Visible)
            system.page.Feedback(result);
    }

    internal static bool CanManageInnerWays(Player player) =>
        MartialCombatMath.Available(player) && !BoundaryStoneTravelSystem.HasActiveBoss()
        && (player.HeldItem.ModItem is DustCodex && player.GetModPlayer<DustTraining>().Opened
            || BoundaryStoneTravelSystem.Instance.NearbyStone(player) is { } stone
                && BoundaryStoneTravelSystem.ValidStone(stone));

    internal static void ShowInnerWayResult(InnerWayResult result)
    {
        string message = Language.GetTextValue(InnerWayCatalog.Text + result);
        var system = ModContent.GetInstance<DustJournalSystem>();
        if (system.Visible && system.page.ShowingPreparation)
            system.page.PreparationFeedback(message);
        else
            Main.NewText(message, new Color(232, 207, 153));
    }

    public override void UpdateUI(GameTime gameTime)
    {
        lastTime = gameTime;
        if (!Visible)
            return;

        if (Main.LocalPlayer.dead || Main.mapFullscreen
            || !Main.LocalPlayer.HasItem(ModContent.ItemType<DustCodex>())
            || (!page.ShowingPreparation && Main.LocalPlayer.HeldItem.ModItem is not DustCodex
                && BoundaryStoneTravelSystem.Instance.NearbyStone(Main.LocalPlayer) == null) ||
            Main.keyState.IsKeyDown(Keys.Escape) && Main.oldKeyState.IsKeyUp(Keys.Escape))
        {
            ui.SetState(null);
            return;
        }

        ui.Update(gameTime);
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (Main.dedServ)
            return;

        int index = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
        layers.Insert(index < 0 ? layers.Count : index, new LegacyGameInterfaceLayer(
            "DrunkenTwinForms: Weapon journal", () =>
            {
                if (Visible)
                    ui.Draw(Main.spriteBatch, lastTime);
                return true;
            }, InterfaceScaleType.UI));
    }

    private sealed partial class JournalPage : UIState
    {
        private static readonly string[] WeaponNames = {
            "KilnKnuckles", "CrescentPair", "SpringUmbrella", "CloudRopeDart",
            "LinFan", "LinUmbrella", "YuFan", "YuUmbrella", "YiFan", "YiDrum",
            "HongSword", "HongSpear",
            "YingSword", "YingSpear", "TingSpear", "WeiGreatblade", "WeiSpear", "JunSabre",
            "JunGreatblade", "FengBlades", "FengDart", "YuanGauntlets", "YuanDart"
        };

        private static readonly Color Paper = new(31, 35, 46, 250);
        private static readonly Color Ink = new(56, 66, 81, 250);
        private static readonly Color Selected = new(105, 71, 62, 250);
        private static readonly Color Muted = new(43, 48, 60, 250);
        private static readonly Color Gold = new(247, 208, 150);
        private static readonly Color DimText = new(170, 184, 201);
        private static readonly Color Line = new(133, 118, 103, 220);

        private readonly Mod mod;
        private readonly int[] matchingSlots = new int[BackpackSlots];
        private ModItem[] weapons;
        private CenteredTextPanel[] choices;
        private UIPanel panel;
        private UIText world, name, copy, basic, martial, special, followUp, dungeon, hardmode, plantera, price, status;
        private UIList skills;
        private bool? showsFollowUp, showsHardmode;
        private CenteredTextPanel forge, previousCopy, nextCopy;
        private int selectedIndex, selectedSlot = -1, matchingCount;
        private bool canForge;
        private ForgeSelection selection;
        private JournalResult result;
        private (int Item, int Slot, int Copies, int Tier, int Prefix, Guid InstanceId, int Stage, int Pattern, int Level, string Culture, JournalResult Result, int LitStones, int Jingyuan, int Capacity)? signature;

        internal JournalPage(Mod mod) => this.mod = mod;

        public override void OnInitialize()
        {
            weapons = Array.ConvertAll(WeaponNames, mod.Find<ModItem>);
            choices = new CenteredTextPanel[weapons.Length];

            panel = new UIPanel { BackgroundColor = Paper, BorderColor = Line, HAlign = .5f, VAlign = .5f };
            panel.Width.Set(784, 0);
            panel.Height.Set(528, 0);
            panel.MaxWidth.Set(-20, 1);
            panel.MaxHeight.Set(-20, 1);
            panel.SetPadding(14);
            Append(panel);

            Label(panel, T("Title"), 1.12f, 0, 0).TextColor = Gold;
            world = Label(panel, "", .76f, 0, 28);
            world.TextColor = DimText;
            var close = Button(panel, "×", .9f, 0, 0, 34, () => ModContent.GetInstance<DustJournalSystem>().ui.SetState(null));
            close.HAlign = 1;
            var weaponsTab = Button(panel, P("Weapons"), .78f, 0, 0, 110, () => SetPreparation(false));
            weaponsTab.HAlign = .54f;
            var preparationTab = Button(panel, P("Title"), .78f, 0, 0, 110, () => SetPreparation(true));
            preparationTab.HAlign = .74f;

            weaponPage = new UIElement();
            weaponPage.Width.Set(0, 1);
            weaponPage.Top.Set(58, 0);
            weaponPage.Height.Set(-58, 1);
            panel.Append(weaponPage);

            UIElement catalog = new();
            catalog.Width.Set(180, 0);
            catalog.Height.Set(0, 1);
            weaponPage.Append(catalog);
            UIList list = ScrollList(catalog, 0, 0, 3);
            for (int i = 0; i < choices.Length; i++)
            {
                int index = i;
                var button = new CenteredTextPanel(Lang.GetItemNameValue(weapons[i].Type), .79f)
                {
                    BackgroundColor = Ink,
                    BorderColor = Line
                };
                button.SetPadding(1);
                button.Height.Set(29, 0);
                button.Width.Set(0, 1);
                button.OnLeftClick += (_, _) => Select(index);
                choices[i] = button;
            }
            list.AddRange(choices);

            UIElement details = new();
            details.Left.Set(196, 0);
            details.Width.Set(-196, 1);
            details.Height.Set(0, 1);
            weaponPage.Append(details);
            name = Label(details, "", 1.02f, 0, 0);
            name.TextColor = Gold;

            previousCopy = Button(details, "‹", .85f, 0, 30, 30, () => ShiftCopy(-1));
            nextCopy = Button(details, "›", .85f, 35, 30, 30, () => ShiftCopy(1));
            copy = Label(details, "", .80f, 76, 34);
            copy.TextColor = DimText;

            skills = ScrollList(details, 66, -110, 5);
            basic = SkillRow(42);
            martial = SkillRow(41);
            special = SkillRow(49);
            followUp = SkillRow(46);
            dungeon = SkillRow(44);
            hardmode = SkillRow(44);
            plantera = SkillRow(50);
            InitializeTuning();

            price = Label(details, "", .78f, 0, -100, bottom: true, wrap: true);
            price.TextColor = Gold;
            forge = Button(details, T("Upgrade"), .87f, 0, 0, 188, () =>
            {
                if (canForge)
                    Main.LocalPlayer.GetModPlayer<DustTraining>().Ask(JournalAction.Forge, selection);
            });
            forge.Top.Set(-55, 1);
            status = Label(details, "", .73f, 0, -23, bottom: true, wrap: true);
            InitializePreparation();
        }

        internal void Start()
        {
            result = JournalResult.None;
            selectedSlot = -1;
            signature = null;
            preparationStatus.SetText("");
            tuningFeedback.SetText("");
            SetPreparation(false);
            int owned = -1;
            for (int slot = 0; slot < BackpackSlots && owned < 0; slot++)
                owned = Array.FindIndex(weapons, weapon => Main.LocalPlayer.inventory[slot].type == weapon.Type);
            if (owned >= 0)
                selectedIndex = owned;

            Refresh();
        }

        internal void Feedback(JournalResult value)
        {
            result = value;
            Refresh();
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (panel.IsMouseHovering)
                Main.LocalPlayer.mouseInterface = true;
            Refresh();
            if (ShowingPreparation)
                RefreshPreparation();
        }

        private void Select(int index)
        {
            selectedIndex = index;
            selectedSlot = -1;
            result = JournalResult.None;
            Refresh();
        }

        private void ShiftCopy(int offset)
        {
            if (matchingCount < 2)
                return;

            int ordinal = Array.IndexOf(matchingSlots, selectedSlot, 0, matchingCount);
            selectedSlot = matchingSlots[(ordinal + offset + matchingCount) % matchingCount];
            result = JournalResult.None;
            Refresh();
        }

        private void Refresh()
        {
            if (name == null || Main.gameMenu)
                return;

            ModItem weapon = weapons[selectedIndex];
            Player player = Main.LocalPlayer;
            var training = player.GetModPlayer<DustTraining>();

            matchingCount = 0;
            for (int slot = 0; slot < BackpackSlots; slot++)
            {
                Item entry = player.inventory[slot];
                if (!entry.IsAir && entry.type == weapon.Type)
                    matchingSlots[matchingCount++] = slot;
            }

            int ordinal = Array.IndexOf(matchingSlots, selectedSlot, 0, matchingCount);
            if (ordinal < 0 && matchingCount > 0)
                ordinal = 0;
            selectedSlot = ordinal >= 0 ? matchingSlots[ordinal] : -1;

            Item item = selectedSlot >= 0 ? player.inventory[selectedSlot] : null;
            int tier = item?.GetGlobalItem<DustTempering>().Tier ?? 0;
            DustTempering temper = item?.GetGlobalItem<DustTempering>();
            if (temper != null && Main.netMode != NetmodeID.MultiplayerClient)
                temper.EnsureJournalInstanceId();
            Guid instanceId = temper?.JournalInstanceId ?? Guid.Empty;
            if (Main.netMode == NetmodeID.MultiplayerClient && !ShowingPreparation && item != null
                && instanceId == Guid.Empty && TuningRules.CanManage(player))
                player.GetModPlayer<RealmPlayer>().RequestIdentity(selectedSlot, item);
            RefreshTuning(player, item, instanceId);
            int stage = Stage;
            int prefix = item?.prefix ?? 0;
            string culture = Language.ActiveCulture.Name;
            int litStones = Systems.BoundaryStoneTravelSystem.Instance.LitCount;
            var jingyuan = player.GetModPlayer<JingyuanPlayer>();
            var next = (weapon.Type, selectedSlot, matchingCount, tier, prefix, instanceId, stage, training.Pattern,
                training.EffectiveLevel, culture, result, litStones, jingyuan.IsReady ? jingyuan.Current : -1, jingyuan.Capacity);
            if (signature == next)
                return;
            signature = next;

            for (int i = 0; i < choices.Length; i++)
            {
                choices[i].SetText(Lang.GetItemNameValue(weapons[i].Type));
                choices[i].BackgroundColor = i == selectedIndex ? Selected : Ink;
            }

            world.SetText(T("WorldStage", T("Stage" + stage), training.EffectiveLevel)
                + "  ·  " + Language.GetTextValue(Systems.BoundaryStoneTravelSystem.Text + "JournalCount", litStones)
                + (jingyuan.IsReady ? "  ·  " + Language.GetTextValue("Mods.DrunkenTwinForms.Hud.Jingyuan",
                    jingyuan.Current, jingyuan.Capacity) : ""));
            name.SetText(item == null ? Lang.GetItemNameValue(weapon.Type)
                : T("SelectedWeapon", item.AffixName(), T("Stage" + tier),
                    T("Stage" + DustTempering.EffectiveTier(item)), player.GetWeaponDamage(item)));
            copy.SetText(item == null ? T("Preview") : T("OwnedCopy", ordinal + 1, matchingCount, selectedSlot + 1));
            previousCopy.BackgroundColor = nextCopy.BackgroundColor = matchingCount > 1 ? Ink : Muted;

            string keyX = DrunkenHudSystem.Binding(GameMod.MartialKey);
            string keyC = DrunkenHudSystem.Binding(GameMod.SpecialKey);
            bool hasFollowUp = weapon is YuFan or YiFan or YiDrum or TingSpear;
            bool hasHardmode = weapon is YuFan or YuUmbrella or YiFan or YiDrum;
            UpdateSkillRows(hasFollowUp, hasHardmode);
            basic.SetText(T("Basic", Skill(weapon.Name, "Basic")));
            martial.SetText(T("Martial", keyX, Skill(weapon.Name, "Martial")));
            special.SetText(T("Special", keyC, Skill(weapon.Name, "Special")));
            if (hasFollowUp)
                followUp.SetText(T("FollowUp", DrunkenHudSystem.AltUseBinding(), Skill(weapon.Name, "FollowUp")));
            int effective = DustTempering.EffectiveTier(item);
            canForge = item != null && instanceId != Guid.Empty && tier < stage;
            int previewTier = canForge ? stage : 0;
            SetEffect(dungeon, weapon, "Dungeon", DustTempering.DungeonTier, effective, previewTier);
            if (hasHardmode)
                SetEffect(hardmode, weapon, "Hardmode", DustTempering.HardmodeTier, effective, previewTier);
            SetEffect(plantera, weapon, "Plantera", DustTempering.PlanteraTier, effective, previewTier);

            forge.BackgroundColor = canForge ? Selected : Muted;
            forge.SetText(T("Upgrade"));
            selection = new ForgeSelection(selectedSlot, weapon.Type, prefix, tier, stage, instanceId);
            price.SetText(canForge ? T(stage >= FirstHardAnvilTier ? "HardAnvilPrice" : "AnvilPrice",
                T("Stage" + stage), ListCost(ForgePrice(stage, training.Pattern))) :
                T(item == null ? "NeedOwnedWeapon" : instanceId == Guid.Empty ? "SyncingItem" : "ForgeAtCap"));
            status.SetText(result == JournalResult.None ? "" : T("Result" + result));
            status.TextColor = result is JournalResult.Forged or JournalResult.None ? Gold : new Color(255, 173, 140);
        }

        private static void SetEffect(UIText label, ModItem weapon, string effect, int minimum, int effective, int previewTier)
        {
            bool active = effective >= minimum;
            label.SetText(T("Effect", T("Stage" + minimum), T(active ? "ActiveEffect" : previewTier >= minimum ? "UpgradeEffect" : "LockedEffect"), Skill(weapon.Name, effect)));
            label.TextColor = active ? Gold : DimText;
        }

        private void UpdateSkillRows(bool hasFollowUp, bool hasHardmode)
        {
            if (showsFollowUp == hasFollowUp && showsHardmode == hasHardmode)
                return;

            showsFollowUp = hasFollowUp;
            showsHardmode = hasHardmode;
            skills.Clear();
            skills.AddRange(new[] { basic.Parent, martial.Parent, special.Parent });
            if (hasFollowUp)
                skills.Add(followUp.Parent);
            skills.Add(dungeon.Parent);
            if (hasHardmode)
                skills.Add(hardmode.Parent);
            skills.Add(plantera.Parent);
            skills.Add(tuningRow);
        }

        private static UIList ScrollList(UIElement parent, int y, int bottom, int spacing)
        {
            var list = new UIList { ListPadding = spacing, ManualSortMethod = _ => { } };
            list.Top.Set(y, 0);
            list.Width.Set(-18, 1);
            list.Height.Set(bottom - y, 1);
            parent.Append(list);
            var scrollbar = new UIScrollbar { HAlign = 1 };
            scrollbar.Top.Set(y, 0);
            scrollbar.Height.Set(bottom - y, 1);
            parent.Append(scrollbar);
            list.SetScrollbar(scrollbar);
            return list;
        }

        private static UIText SkillRow(int height)
        {
            UIElement row = new();
            row.Width.Set(0, 1);
            row.Height.Set(height, 0);
            return Label(row, "", .82f, 0, 0, wrap: true);
        }

        private static UIText Label(UIElement parent, string text, float scale, int x, int y,
            bool bottom = false, bool wrap = false)
        {
            var label = new UIText(text, scale) { IsWrapped = wrap, TextOriginX = 0f };
            label.Left.Set(x, 0);
            label.Top.Set(y, bottom ? 1 : 0);
            label.Width.Set(-x, 1);
            parent.Append(label);
            return label;
        }

        private static CenteredTextPanel Button(UIElement parent, string text, float scale,
            int x, int y, int width, Action action)
        {
            var button = new CenteredTextPanel(text, scale) { BackgroundColor = Ink, BorderColor = Line };
            button.SetPadding(2);
            button.Left.Set(x, 0);
            button.Top.Set(y, 0);
            button.Width.Set(width, 0);
            button.Height.Set(30, 0);
            button.OnLeftClick += (_, _) => action();
            parent.Append(button);
            return button;
        }

        private sealed class CenteredTextPanel : UIPanel
        {
            private readonly UIText label;

            internal CenteredTextPanel(string text, float scale)
            {
                label = new UIText(text, scale)
                {
                    TextOriginX = .5f,
                    TextOriginY = .5f,
                    IgnoresMouseInteraction = true
                };
                label.Left.Set(0, 0);
                label.Top.Set(0, 0);
                label.Width.Set(0, 1);
                label.Height.Set(0, 1);
                Append(label);
            }

            internal void SetText(string text)
            {
                if (label.Text != text)
                    label.SetText(text);
            }
        }
    }
}
