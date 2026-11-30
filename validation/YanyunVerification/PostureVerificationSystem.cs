using System;
using DrunkenTwinForms.Common.Combat;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace YanyunVerification;

public sealed class PostureVerificationSystem : ModSystem
{
    public override void OnWorldLoad()
    {
        if (!Main.dedServ || Main.netMode != NetmodeID.Server)
            return;

        RedWindow();
        Mod.Logger.Info("POSTURE_CHECK PASS red parry samples, per-target mark and multi-hit deduplication");
        GoldAndInvalidInputs();
        Mod.Logger.Info("POSTURE_CHECK PASS gold cue, invalid inputs, attack identity and cancellation");
        QiBreakAndRecovery();
        Mod.Logger.Info("POSTURE_CHECK PASS Qi drains to zero, cues clear, timeout restores Qi and expired window ID stays invalid");
        ExecutionBoundaries();
        Mod.Logger.Info("POSTURE_CHECK PASS execution time boundaries and one victory per encounter");
        Mod.Logger.Info("POSTURE_CHECK ALL PASSED");
    }

    private static void RedWindow()
    {
        const ulong opensAt = 100;
        const ulong impact = 111;
        foreach (ulong tick in new ulong[] { 98, 99, 100, 101, 110, 111, 112, 113 })
        {
            var posture = new BossPosture(98);
            Require(posture.Qi == 100 && posture.Phase == BossPosturePhase.Fighting,
                "fresh encounter starts fighting with 100 Qi");
            var strike = Begin(posture, 1, PostureCue.Red, impact, 30);
            Require(strike.ParryOpensAtTick == opensAt && strike.ImpactTick == impact
                && strike.CueTextKey.EndsWith(".RedCue", StringComparison.Ordinal), "red cue carries a 12-tick window");
            Require(posture.AdvanceTo(tick) && posture.HasActiveCue(strike) == (tick <= impact), $"red cue at tick {tick}");

            bool expected = tick >= opensAt && tick <= impact;
            Require(posture.TryPerfectParry(strike, 0) == expected, $"red acceptance at tick {tick}");
            Require(posture.Qi == (expected ? 70 : 100), $"Qi after red input at tick {tick}");
            Require(strike.IsParriedFor(0) == expected && !strike.IsParriedFor(1), $"target mark at tick {tick}");

            if (expected)
            {
                Require(!posture.HasActiveCue(strike), "a successfully parried cue is cleared");
                Require(!posture.TryPerfectParry(strike, 0) && !posture.TryPerfectParry(strike, 1),
                    "a repeated press or a second player cannot debit the same attack");
                Require(posture.BeginAttack(strike.Id, PostureCue.Red, tick + 20, 30) is null,
                    "redeclaring a resolved attack ID is rejected");
                Require(posture.AdvanceTo(impact + 1) && strike.IsParriedFor(0) && !strike.IsParriedFor(1)
                    && !posture.TryPerfectParry(strike, 0) && posture.Qi == 70,
                    "later hit segments see the original target mark and never debit again");
            }
        }
    }

    private static void GoldAndInvalidInputs()
    {
        var posture = new BossPosture(10);
        Require(posture.BeginAttack(0, PostureCue.Red, 21, 20) is null, "zero attack ID is invalid");
        Require(posture.BeginAttack(1, (PostureCue)42, 21, 20) is null, "unknown cue is invalid");
        Require(posture.BeginAttack(1, PostureCue.Red, 21, 0) is null
            && posture.BeginAttack(1, PostureCue.Red, 21, -1) is null
            && posture.BeginAttack(1, PostureCue.Red, 21, 101) is null, "invalid red Qi damage is rejected");
        Require(posture.BeginAttack(1, PostureCue.Gold, 21, 1) is null, "gold forbids Qi damage");
        Require(posture.BeginAttack(1, PostureCue.Red, 20, 20) is null
            && posture.BeginAttack(1, PostureCue.Red, 0, 20) is null
            && posture.BeginAttack(1, PostureCue.Gold, 9, 0) is null, "past impact and truncated windows are rejected");
        Require(!posture.AdvanceTo(9) && posture.CurrentTick == 10, "backdated time is rejected");

        var gold = Begin(posture, 1, PostureCue.Gold, 21, 0);
        Require(gold.ParryOpensAtTick is null && gold.CueTextKey.EndsWith(".GoldCue", StringComparison.Ordinal),
            "gold presents a distinct cue without a parry window");
        foreach (ulong tick in new ulong[] { 10, 20, 21, 22 })
        {
            Require(posture.AdvanceTo(tick) && posture.HasActiveCue(gold) == (tick <= 21), $"gold cue at tick {tick}");
            Require(!posture.TryPerfectParry(gold, 0) && gold.ParriedPlayerIndex is null && posture.Qi == 100,
                $"gold cannot be parried at tick {tick}");
        }

        var red = Begin(posture, 2, PostureCue.Red, 33, 20);
        var otherBoss = new BossPosture(22);
        var foreignStrike = Begin(otherBoss, 2, PostureCue.Red, 33, 20);
        Require(!posture.TryPerfectParry(null, 0) && !posture.TryPerfectParry(red, -1)
            && !posture.TryPerfectParry(red, Main.maxPlayers), "missing strike and invalid player slots are rejected");
        Require(!posture.HasActiveCue(foreignStrike) && !posture.TryPerfectParry(foreignStrike, 0)
            && !posture.TryCancelAttack(foreignStrike), "a different encounter's strike is rejected even with the same ID");
        Require(posture.BeginAttack(1, PostureCue.Red, 33, 20) is null, "out-of-order attack ID is rejected");
        Require(posture.TryCancelAttack(red) && !posture.TryCancelAttack(red) && !posture.HasActiveCue(red)
            && !posture.TryPerfectParry(red, 0) && red.ParriedPlayerIndex is null && posture.Qi == 100,
            "a cancelled cue cannot be reopened or parried");
    }

    private static void QiBreakAndRecovery()
    {
        const ulong breakTick = 1013;
        const ulong recovery = breakTick + 210;
        var posture = new BossPosture(1000);
        var first = Begin(posture, 1, PostureCue.Red, 1011, 55);
        var breaking = Begin(posture, 2, PostureCue.Red, 1024, 80);
        var pending = Begin(posture, 3, PostureCue.Gold, 1400, 0);
        Require(posture.TryPerfectParry(first, 0) && posture.Qi == 45 && posture.ExecutionWindow is null, "first strike drains Qi");
        Require(posture.AdvanceTo(breakTick) && posture.TryPerfectParry(breaking, 1), "second strike breaks Qi");
        var window = new QiExecutionWindow(breaking.Id, breakTick);
        Require(posture.Qi == 0 && posture.Phase == BossPosturePhase.Exhausted && posture.ExecutionWindow == window,
            "over-damage clamps Qi to zero and opens a single execution window immediately");
        Require(!posture.HasActiveCue(pending) && !posture.TryPerfectParry(breaking, 0) && breaking.IsParriedFor(1)
            && posture.ExecutionWindow == window && posture.BeginAttack(4, PostureCue.Gold, 1400, 0) is null,
            "break interrupts pending cues and preserves the breaking strike's mark without opening a second window");

        foreach (ulong tick in new[] { breakTick, breakTick + 1, recovery - 2, recovery - 1 })
            Require(posture.AdvanceTo(tick) && posture.Qi == 0 && posture.ExecutionWindow == window
                && posture.Phase == BossPosturePhase.Exhausted, $"Qi stays exhausted at tick {tick}");

        Require(posture.AdvanceTo(recovery) && posture.Qi == 100 && posture.ExecutionWindow is null
            && posture.Phase == BossPosturePhase.Fighting && !posture.HasActiveCue(pending)
            && !posture.TryExecute(window.Id, 1), "timeout refills Qi and invalidates old cues and execution");

        var next = Begin(posture, 4, PostureCue.Red, recovery + 11, 100);
        Require(posture.TryPerfectParry(next, 1) && posture.ExecutionWindow?.Id == next.Id
            && !posture.TryExecute(window.Id, 1) && posture.TryExecute(next.Id, 1),
            "a stale request cannot consume the next execution window");
    }

    private static void ExecutionBoundaries()
    {
        foreach (ulong elapsed in new ulong[] { 0, 1, 208, 209, 210, 211 })
        {
            var posture = new BossPosture(500);
            var strike = Begin(posture, 1, PostureCue.Red, 511, 100);
            Require(!posture.TryExecute(strike.Id, 0), "execution requires a broken posture");
            Require(posture.TryPerfectParry(strike, 0) && posture.AdvanceTo(500 + elapsed), "execution test reaches sampled tick");
            Require(!posture.TryExecute(2, 0) && !posture.TryExecute(strike.Id, -1)
                && !posture.TryExecute(strike.Id, Main.maxPlayers), "invalid window ID or player slot cannot execute");

            bool expected = elapsed < 210;
            Require(posture.TryExecute(strike.Id, 1) == expected, $"execution eligibility at elapsed tick {elapsed}");
            if (expected)
            {
                Require(posture.Phase == BossPosturePhase.Defeated && posture.ExecutionWindow is null
                    && !posture.TryExecute(strike.Id, 1) && !posture.TryExecute(strike.Id, 0),
                    "victory is committed before duplicate or reentrant calls");
                Require(posture.AdvanceTo(800) && posture.Phase == BossPosturePhase.Defeated && posture.Qi == 0
                    && posture.BeginAttack(2, PostureCue.Gold, 810, 0) is null, "time cannot revive a defeated encounter");
            }
            else
                Require(posture.Qi == 100 && posture.Phase == BossPosturePhase.Fighting,
                    "execution at or after expiration leaves the recovered encounter active");
        }
    }

    private static PostureAttack Begin(BossPosture posture, ulong id, PostureCue cue, ulong impact, int qiDamage) =>
        posture.BeginAttack(id, cue, impact, qiDamage)
            ?? throw new InvalidOperationException($"POSTURE_CHECK FAIL could not register {cue} attack {id}");

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException($"POSTURE_CHECK FAIL {message}");
    }
}
