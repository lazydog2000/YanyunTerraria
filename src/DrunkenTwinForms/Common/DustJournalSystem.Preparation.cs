using System;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.NPCs.Bosses;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace DrunkenTwinForms.Common;

public sealed partial class DustJournalSystem
{
    private static string P(string key, params object[] args) =>
        Language.GetTextValue("Mods.DrunkenTwinForms.Preparation." + key, args);

    private sealed partial class JournalPage
    {
        private UIElement weaponPage, preparationPage;
        private UIText stoneStatus, medicine, wind, innerWay, breakthrough, mystic, preparationStatus;
        private CenteredTextPanel rest, challenge, upgradeWay;
        private readonly CenteredTextPanel[] innerSlots = new CenteredTextPanel[InnerWayCatalog.MaxSlots];
        private readonly CenteredTextPanel[] mysticSlots = new CenteredTextPanel[2];
        private readonly CenteredTextPanel[] explorationSkills = new CenteredTextPanel[3];
        private InnerWay selectedWay = InnerWay.YizuiQianqiu;
        private CombatMystic selectedMystic = CombatMystic.ToadLeap;

        internal bool ShowingPreparation { get; private set; }

        private void InitializePreparation()
        {
            preparationPage = new UIElement();
            preparationPage.Width.Set(0, 1);
            preparationPage.Top.Set(58, 0);
            preparationPage.Height.Set(-58, 1);
            var list = ScrollList(preparationPage, 0, -26, 8);

            var stoneRow = Section(list, "Stone", 148);
            stoneStatus = Label(stoneRow, "", .80f, 0, 25, wrap: true);
            medicine = Label(stoneRow, "", .80f, 0, 69, wrap: true);
            rest = Button(stoneRow, P("Rest"), .76f, 0, 114, 118, Rest);
            Button(stoneRow, P("Return"), .76f, 126, 114, 132, () => Request(BoundaryAction.Return));
            challenge = Button(stoneRow, P("Challenge"), .76f, 266, 114, 134, () => Request(BoundaryAction.Challenge));
            Button(stoneRow, P("Retry"), .76f, 408, 114, 120, () => Request(BoundaryAction.Retry));
            InitializeRampartPreparation(list);
            InitializeRimeArbiter(list);
            InitializeBreakwater(list);
            InitializeShaleveilWarden(list);

            var innerRow = Section(list, "InnerWays", 139);
            Button(innerRow, "‹", .85f, 0, 24, 30, () => MoveWay(-1));
            Button(innerRow, "›", .85f, 35, 24, 30, () => MoveWay(1));
            innerWay = Label(innerRow, "", .82f, 74, 30);
            for (int i = 0; i < innerSlots.Length; i++)
            {
                int slot = i;
                innerSlots[i] = Button(innerRow, "", .73f, 148 * i, 60, 140, () =>
                {
                    var state = Main.LocalPlayer.GetModPlayer<InnerWayPlayer>();
                    if (slot < state.SlotCount)
                        SetWay(state, slot);
                });
            }
            upgradeWay = Button(innerRow, P("Breakthrough"), .76f, 0, 96, 118, Breakthrough);
            breakthrough = Label(innerRow, "", .74f, 126, 100, wrap: true);

            var combatRow = Section(list, "Combat", 124);
            Button(combatRow, "‹", .85f, 0, 24, 30, () => MoveMystic(-1));
            Button(combatRow, "›", .85f, 35, 24, 30, () => MoveMystic(1));
            mystic = Label(combatRow, "", .80f, 74, 28, wrap: true);
            for (int i = 0; i < mysticSlots.Length; i++)
            {
                int slot = i;
                mysticSlots[i] = Button(combatRow, "", .78f, 180 * i, 86, 172, () =>
                {
                    var state = Main.LocalPlayer.GetModPlayer<CombatMysticPlayer>();
                    state.RequestEquip(slot, state.Equipped(slot) == selectedMystic ? CombatMystic.None : selectedMystic);
                });
            }

            var exploreRow = Section(list, "Exploration", 100);
            wind = Label(exploreRow, "", .80f, 0, 24, wrap: true);
            for (int i = 0; i < explorationSkills.Length; i++)
            {
                var skill = (ExplorationSkill)i;
                explorationSkills[i] = Button(exploreRow, "", .77f, 156 * i, 66, 148,
                    () => Main.LocalPlayer.GetModPlayer<ExplorationPlayer>().SelectForJournal(skill));
            }
            InitializeRealm(list);
            preparationStatus = Label(preparationPage, "", .75f, 0, -22, bottom: true, wrap: true);
            preparationStatus.TextColor = Gold;
        }

        private static UIElement Section(UIList list, string title, int height)
        {
            var section = new UIElement();
            section.Width.Set(0, 1);
            section.Height.Set(height, 0);
            Label(section, P(title), .90f, 0, 0).TextColor = Gold;
            list.Add(section);
            return section;
        }

        private void SetPreparation(bool show)
        {
            if (ShowingPreparation == show)
                return;
            ShowingPreparation = show;
            if (show)
            {
                weaponPage.Remove();
                panel.Append(preparationPage);
                RefreshPreparation();
            }
            else
            {
                preparationPage.Remove();
                panel.Append(weaponPage);
            }
        }

        internal void PreparationFeedback(string message) => preparationStatus.SetText(message);

        private static void UpdateText(UIText label, string value)
        {
            if (label.Text != value)
                label.SetText(value);
        }

        private void RefreshPreparation()
        {
            Player player = Main.LocalPlayer;
            RefreshRealm(player);
            bool near = BoundaryStoneTravelSystem.Instance.NearbyStone(player).HasValue;
            bool boss = BoundaryStoneTravelSystem.HasActiveBoss();
            bool firstVictory = ModContent.GetInstance<ShadowPuppetEncounter>().FirstVictory;
            UpdateText(stoneStatus, P(boss ? "BossActive" : near ? "AtStone" : "AwayFromStone")
                + "  " + P(firstVictory ? "RematchReady" : "FirstChallenge"));
            rest.BackgroundColor = near && !boss ? Ink : Muted;
            challenge.BackgroundColor = near && !boss && firstVictory ? Ink : Muted;
            RefreshRampartPreparation(player, boss);
            RefreshRimeArbiter(player, boss);
            RefreshBreakwater(player, boss);
            RefreshShaleveilWarden(player, boss);

            var box = MedicineBoxPlayer.ActiveBox(player);
            var medicinePlayer = player.GetModPlayer<MedicineBoxPlayer>();
            int seconds = (medicinePlayer.CooldownTicks + 59) / 60;
            UpdateText(medicine, box == null ? P("SelectBox") : P("Box", box.Item.Name, box.Charges, box.MaxCharges, seconds));

            var inner = player.GetModPlayer<InnerWayPlayer>();
            int rank = inner.LearnedRank(selectedWay);
            UpdateText(innerWay, !inner.IsReady ? P("Syncing") : P("Choice", WayName(selectedWay), RankText(rank, rank >= 0)));
            for (int slot = 0; slot < innerSlots.Length; slot++)
            {
                var way = inner.SlottedWay(slot);
                bool unlocked = slot < inner.SlotCount;
                innerSlots[slot].SetText(P("Slot", slot + 1, unlocked ? WayName(way) : P("Locked")));
                innerSlots[slot].BackgroundColor = !unlocked ? Muted : way == selectedWay ? Selected : Ink;
            }
            bool canBreak = inner.IsReady && rank >= 0 && rank < inner.RankLimit;
            UpdateBreakthrough(canBreak, rank);

            var combat = player.GetModPlayer<CombatMysticPlayer>();
            UpdateText(mystic, P("MysticChoice", MysticRules.Name(selectedMystic),
                RankText(combat.LearnedRank(selectedMystic), combat.LearnedRank(selectedMystic) > 0),
                DrunkenHudSystem.Binding(CombatMysticProtocol.CastKey), DrunkenHudSystem.Binding(CombatMysticProtocol.SwitchKey)));
            for (int slot = 0; slot < mysticSlots.Length; slot++)
            {
                bool unlocked = slot < CombatMysticPlayer.SlotCount;
                mysticSlots[slot].SetText(P("Slot", slot + 1,
                    unlocked ? MysticRules.Name(combat.Equipped(slot)) : P("Locked")));
                mysticSlots[slot].BackgroundColor = !unlocked ? Muted : slot == combat.SelectedSlot ? Selected : Ink;
            }

            var exploration = player.GetModPlayer<ExplorationPlayer>();
            UpdateText(wind, P("Wind", player.GetModPlayer<WindSensePlayer>().AvailableRank,
                DrunkenHudSystem.Binding(WindSenseEffects.PulseKey), DrunkenHudSystem.Binding(ExplorationWheel.WheelKey),
                DrunkenHudSystem.Binding(ExplorationWheel.CastKey)));
            for (int i = 0; i < explorationSkills.Length; i++)
            {
                var skill = (ExplorationSkill)i;
                bool available = exploration.CanSelect(skill);
                string name = Language.GetTextValue(ExplorationPlayer.Text + "Skill." + skill);
                explorationSkills[i].SetText(available ? name : name + " · " + P("Locked"));
                explorationSkills[i].BackgroundColor = !available ? Muted : exploration.Selected == skill ? Selected : Ink;
            }
        }

        private void UpdateBreakthrough(bool available, int rank)
        {
            upgradeWay.BackgroundColor = available ? Ink : Muted;
            UpdateText(breakthrough, available ? InnerWayCatalog.BreakthroughCostText(rank + 1)
                : rank >= 0 ? P("RankLimit") : P("ReadWay"));
        }

        private static string WayName(InnerWay way) => way == InnerWay.None ? P("Empty")
            : Lang.GetItemNameValue(InnerWayCatalog.BookItemType(way));

        private static string RankText(int rank, bool known) => known ? P("Rank", rank) : P("Unlearned");

        private void MoveWay(int step) =>
            selectedWay = (InnerWay)(((int)selectedWay - 1 + step + InnerWayCatalog.BookCount) % InnerWayCatalog.BookCount + 1);

        private void MoveMystic(int step) =>
            selectedMystic = (CombatMystic)(((int)selectedMystic - 1 + step + (int)CombatMystic.GoldenBody) % (int)CombatMystic.GoldenBody + 1);

        private void SetWay(InnerWayPlayer state, int slot)
        {
            InnerWay way = state.SlottedWay(slot) == selectedWay ? InnerWay.None : selectedWay;
            var player = state.Player;
            if (Main.netMode == NetmodeID.MultiplayerClient)
                InnerWayProtocol.SendAction(InnerWayAction.SetSlot, way, slot);
            else
                ShowInnerWayResult(CanManageInnerWays(player) ? state.TrySetSlot(slot, way) : InnerWayResult.Unavailable);
        }

        private void Breakthrough()
        {
            Player player = Main.LocalPlayer;
            var state = player.GetModPlayer<InnerWayPlayer>();
            int rank = state.LearnedRank(selectedWay);
            if (rank < 0 || rank >= state.RankLimit)
                return;
            if (Main.netMode == NetmodeID.MultiplayerClient)
                InnerWayProtocol.SendAction(InnerWayAction.Breakthrough, selectedWay, rank);
            else
                ShowInnerWayResult(CanManageInnerWays(player) ? state.TryBreakthrough(selectedWay, rank) : InnerWayResult.Unavailable);
        }

        private void Rest()
        {
            var system = BoundaryStoneTravelSystem.Instance;
            if (system.NearbyStone(Main.LocalPlayer) is { } stone)
                system.Request(Main.LocalPlayer, stone, null);
            else
                PreparationFeedback(P("AwayFromStone"));
        }

        private static void Request(BoundaryAction action) =>
            BoundaryStoneTravelSystem.RequestAction(Main.LocalPlayer, action);
    }
}
