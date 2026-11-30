using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.NPCs.Bosses;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.Localization;

namespace DrunkenTwinForms.Common;

public sealed partial class DustJournalSystem
{
    private sealed partial class JournalPage
    {
        private UIText breakwaterStatus;
        private CenteredTextPanel breakwaterChallenge, breakwaterRetry;

        private static string BreakwaterText(string key) =>
            Language.GetTextValue(BreakwaterHelmsmithEncounter.Text + key);

        private void InitializeBreakwater(UIList list)
        {
            var row = Section(list, "BreakwaterHelmsmith", 105);
            breakwaterStatus = Label(row, "", .80f, 0, 25, wrap: true);
            breakwaterChallenge = Button(row, BreakwaterText("ChallengeButton"), .76f, 0, 64, 200,
                () => Request(BoundaryAction.BreakwaterChallenge));
            breakwaterRetry = Button(row, BreakwaterText("RetryButton"), .76f, 208, 64, 200,
                () => Request(BoundaryAction.BreakwaterRetry));
        }

        private void RefreshBreakwater(Player player, bool bossActive)
        {
            var stone = BoundaryStoneTravelSystem.Instance.NearbyStone(player);
            bool beach = stone.HasValue && BreakwaterHelmsmithEncounter.IsBeach(stone.Value.Tile);
            bool stage = DustProgression.Stage >= BreakwaterHelmsmithEncounter.RequiredStage;
            string status = bossActive ? "BossActive" : !stage ? "StageRequired"
                : BreakwaterHelmsmithEncounter.Instance.FirstVictory ? "Rematch" : "Venue";
            UpdateText(breakwaterStatus, BreakwaterText(status));
            breakwaterChallenge.BackgroundColor = breakwaterRetry.BackgroundColor = beach && stage && !bossActive ? Ink : Muted;
        }
    }
}
