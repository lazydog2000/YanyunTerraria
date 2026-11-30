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
        private UIText rimeStatus;
        private CenteredTextPanel rimeChallenge, rimeRetry;

        private static string RimeText(string key) => Language.GetTextValue(RimeArbiterEncounter.Text + key);

        private void InitializeRimeArbiter(UIList list)
        {
            var row = Section(list, "RimeArbiter", 105);
            rimeStatus = Label(row, "", .80f, 0, 25, wrap: true);
            rimeChallenge = Button(row, RimeText("ChallengeButton"), .76f, 0, 64, 162,
                () => Request(BoundaryAction.RimeChallenge));
            rimeRetry = Button(row, RimeText("RetryButton"), .76f, 170, 64, 162,
                () => Request(BoundaryAction.RimeRetry));
        }

        private void RefreshRimeArbiter(Player player, bool bossActive)
        {
            // The server checks terrain and the retry record when the player chooses an action.
            bool near = BoundaryStoneTravelSystem.Instance.NearbyStone(player).HasValue;
            bool ready = near && !bossActive && DustProgression.Stage >= RimeArbiterEncounter.RequiredStage;
            string status = bossActive ? "BossActive" : DustProgression.Stage < RimeArbiterEncounter.RequiredStage
                ? "StageRequired" : ModContent.GetInstance<RimeArbiterEncounter>().FirstVictory ? "Rematch" : "Venue";
            UpdateText(rimeStatus, RimeText(status));
            rimeChallenge.BackgroundColor = rimeRetry.BackgroundColor = ready ? Ink : Muted;
        }
    }
}
