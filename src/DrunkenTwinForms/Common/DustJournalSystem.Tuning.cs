using DrunkenTwinForms.Common.Growth;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using Terraria.UI;
using static DrunkenTwinForms.Common.Growth.TuningRules;

namespace DrunkenTwinForms.Common;

public sealed partial class DustJournalSystem
{
    internal static void ShowTuningResult(TuningResult result)
    {
        string message = TuningRules.T("Result" + result);
        var system = ModContent.GetInstance<DustJournalSystem>();
        if (system.Visible)
            system.page.ShowTuningFeedback(message);
        else if (!Main.dedServ)
            Main.NewText(message, new Color(232, 207, 153));
    }

    private sealed partial class JournalPage
    {
        private UIElement tuningRow;
        private UIText tuningChoice, tuningFeedback, realmStatus, realmCost;
        private CenteredTextPanel advanceRealm;
        private readonly CenteredTextPanel[] tuningSlots = new CenteredTextPanel[2];
        private readonly string[] tuningSlotLabels = new string[2];
        private Tuning choice = Tuning.Pressure;

        private void InitializeTuning()
        {
            tuningRow = new UIElement();
            tuningRow.Width.Set(0, 1);
            tuningRow.Height.Set(141, 0);
            Label(tuningRow, TuningRules.T("Title"), .89f, 0, 0).TextColor = Gold;
            Button(tuningRow, "‹", .85f, 0, 25, 30, () => MoveTuning(-1));
            Button(tuningRow, "›", .85f, 35, 25, 30, () => MoveTuning(1));
            tuningChoice = Label(tuningRow, "", .78f, 74, 27, wrap: true);
            for (int index = 0; index < tuningSlots.Length; index++)
            {
                int slot = index;
                tuningSlots[index] = Button(tuningRow, "", .78f, index * 210, 79, 202, () => ImprintTuning(slot));
            }
            tuningFeedback = Label(tuningRow, "", .75f, 0, 114, wrap: true);
            tuningFeedback.TextColor = Gold;
        }

        private void InitializeRealm(UIList list)
        {
            var row = new UIElement();
            row.Width.Set(0, 1);
            row.Height.Set(121, 0);
            Label(row, TuningRules.T("Realm"), .90f, 0, 0).TextColor = Gold;
            realmStatus = Label(row, "", .80f, 0, 24, wrap: true);
            advanceRealm = Button(row, TuningRules.T("Advance"), .76f, 0, 70, 118,
                () => TuningProtocol.RequestAdvance(Main.LocalPlayer));
            realmCost = Label(row, "", .75f, 126, 73, wrap: true);
            list.Add(row);
        }

        private void RefreshTuning(Player player, Item item, System.Guid instance)
        {
            UpdateText(tuningChoice, TuningRules.T("Choice", TuningRules.T(choice.ToString()),
                TuningRules.T(choice + "Effect")));
            bool available = item != null && instance != System.Guid.Empty && CanManage(player);
            var tuning = item?.GetGlobalItem<WeaponTuning>();
            for (int slot = 0; slot < tuningSlots.Length; slot++)
            {
                var current = tuning?.At(slot) ?? Tuning.None;
                string status = TuningRules.T(current.ToString());
                if (slot >= Slots)
                    status = TuningRules.T("Locked", status);
                string text = TuningRules.T("Slot", slot + 1, status);
                if (tuningSlotLabels[slot] != text)
                {
                    tuningSlots[slot].SetText(text);
                    tuningSlotLabels[slot] = text;
                }
                tuningSlots[slot].BackgroundColor = available && slot < Slots ? Ink : Muted;
            }
        }

        private void RefreshRealm(Player player)
        {
            var state = player.GetModPlayer<RealmPlayer>();
            bool hasNext = state.IsReady && state.Rank < RealmPlayer.MaxRank;
            UpdateText(realmStatus, !state.IsReady ? P("Syncing")
                : TuningRules.T("RealmRank", state.Rank, state.EffectiveRank));
            UpdateText(realmCost, hasNext ? TuningRules.T("RealmCost", state.Rank + 1,
                DustProgression.ListCost(RealmPlayer.Cost(state.Rank + 1))) : "");
            advanceRealm.BackgroundColor = hasNext && state.Rank <= DustProgression.Stage && CanManage(player) ? Ink : Muted;
        }

        internal void ShowTuningFeedback(string message)
        {
            if (ShowingPreparation)
                PreparationFeedback(message);
            else
                tuningFeedback.SetText(message);
        }

        private void MoveTuning(int direction) => choice = (Tuning)(1 + ((int)choice - 1 + direction + 4) % 4);

        private void ImprintTuning(int slot)
        {
            var player = Main.LocalPlayer;
            if (slot >= Slots || !CanManage(player))
            {
                ShowTuningFeedback(TuningRules.T(slot >= Slots ? "ResultStageLimit" : "ResultUnavailable"));
                return;
            }
            if (selection.Slot < 0 || selection.InstanceId == System.Guid.Empty)
            {
                ShowTuningFeedback(TuningRules.T("ResultChanged"));
                return;
            }
            Item item = player.inventory[selection.Slot];
            if (item.TryGetGlobalItem<WeaponTuning>(out var tuning))
                TuningProtocol.RequestImprint(player, selection, slot, tuning.At(slot), choice);
        }
    }
}
