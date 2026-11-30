using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.NPCs.Bosses;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.Localization;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public sealed partial class DustJournalSystem
{
    private sealed partial class JournalPage
    {
        private UIText shaleveilStatus;
        private CenteredTextPanel shaleveilChallenge, shaleveilRetry;
        private bool shaleveilVenueNearby;

        private static string ShaleveilText(string key) => Language.GetTextValue(ShaleveilWardenEncounter.Text + key);

        private void InitializeShaleveilWarden(UIList list)
        {
            var row = Section(list, "ShaleveilWarden", 105);
            shaleveilStatus = Label(row, "", .80f, 0, 25, wrap: true);
            shaleveilChallenge = Button(row, ShaleveilText("ChallengeButton"), .76f, 0, 64, 162,
                () => Request(BoundaryAction.ShaleveilChallenge));
            shaleveilRetry = Button(row, ShaleveilText("RetryButton"), .76f, 170, 64, 162,
                () => Request(BoundaryAction.ShaleveilRetry));
        }

        private void RefreshShaleveilWarden(Player player, bool bossActive)
        {
            if (Main.GameUpdateCount % 15 == 0)
                shaleveilVenueNearby = ShaleveilWardenEncounter.FindNearbyVenue(player).HasValue;
            bool stageReady = DustProgression.Stage >= ShaleveilWardenEncounter.RequiredStage;
            bool ready = stageReady && shaleveilVenueNearby && !bossActive;
            string status = bossActive ? "BossActive" : !stageReady ? "StageRequired" : !shaleveilVenueNearby ? "Venue"
                : ModContent.GetInstance<ShaleveilWardenEncounter>().FirstVictory ? "Rematch" : "Ready";
            UpdateText(shaleveilStatus, ShaleveilText(status));
            shaleveilChallenge.BackgroundColor = shaleveilRetry.BackgroundColor = ready ? Ink : Muted;
        }
    }
}
