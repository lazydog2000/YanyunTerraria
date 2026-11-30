using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.NPCs.Bosses;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public sealed partial class DustJournalSystem
{
    private sealed partial class JournalPage
    {
        private UIText rampartStatus;
        private CenteredTextPanel rampartChallenge, rampartRetry;
        private ulong rampartStoneCheck;
        private bool rampartStoneNearby, rampartExecutable;

        private static string RampartText(string key) => Language.GetTextValue(RampartWardenEncounter.Text + key);

        private void InitializeRampartPreparation(UIList list)
        {
            var row = Section(list, "RampartWarden", 101);
            rampartStatus = Label(row, "", .80f, 0, 25, wrap: true);
            rampartChallenge = Button(row, RampartText("Challenge"), .76f, 0, 65, 166,
                () => Request(BoundaryAction.RampartChallenge));
            rampartRetry = Button(row, RampartText("Retry"), .76f, 174, 65, 160,
                () => Request(BoundaryAction.RampartRetry));
        }

        private void RefreshRampartPreparation(Player player, bool bossActive)
        {
            ulong now = Main.GameUpdateCount;
            if (rampartStoneCheck == 0 || now >= rampartStoneCheck)
            {
                rampartStoneCheck = now + 12;
                rampartStoneNearby = RampartWardenEncounter.FindNearbyStone(player).HasValue;
            }

            bool execute = RampartWardenEncounter.ActiveWarden() is { } warden
                && warden.InExecutionReach(player) && BossPostureSystem.Instance.GetDisplay(player).CanExecute;
            bool ready = RampartWardenEncounter.StageReady && rampartStoneNearby && !bossActive;
            bool canRetry = ready && (Main.netMode == NetmodeID.MultiplayerClient
                || player.GetModPlayer<RampartChallengePlayer>().RetryStone.HasValue);
            if (rampartExecutable != execute)
            {
                rampartExecutable = execute;
                rampartChallenge.SetText(RampartText(execute ? "Execute" : "Challenge"));
            }
            UpdateText(rampartStatus, RampartText(execute ? "ExecutionReady" : bossActive ? "BossActive"
                : !RampartWardenEncounter.StageReady ? "StageRequired" : !rampartStoneNearby ? "StoneRequired"
                : ModContent.GetInstance<RampartWardenEncounter>().FirstVictory ? "RematchReady" : "FirstChallenge"));
            rampartChallenge.BackgroundColor = ready || execute ? Ink : Muted;
            rampartRetry.BackgroundColor = canRetry ? Ink : Muted;
        }
    }
}
