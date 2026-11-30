#nullable enable

using System;
using DrunkenTwinForms.Common.Growth;
using Terraria;

namespace DrunkenTwinForms.Common.Combat;

public enum BossPosturePhase
{
    Fighting,
    Exhausted,
    Defeated
}

public readonly record struct QiExecutionWindow(ulong Id, ulong OpenedAtTick);

/// <summary>
/// Transient state for one live boss encounter. Create a fresh instance on spawn/restart and discard
/// it on despawn or world unload. Call all mutations on the single-player or server game thread.
/// A future packet handler must validate sender, encounter identity, and request freshness before routing
/// intents here. Replicate read state through snapshots.
/// </summary>
public sealed class BossPosture
{
    public const int MaxQi = 100;
    public const uint PerfectParryTicks = 12;
    public const uint ExhaustedTicks = 210;
    public const string ExecutionPromptKey = "Mods.DrunkenTwinForms.Posture.ExecutionPrompt";

    private ulong lastAttackId;
    private ulong interruptedThroughAttackId;
    private ulong directBreaks;

    public int Qi { get; private set; } = MaxQi;
    public BossPosturePhase Phase { get; private set; }
    public ulong CurrentTick { get; private set; }

    /// <summary>While present, display the execution highlight and associate intents with its Id.</summary>
    public QiExecutionWindow? ExecutionWindow { get; private set; }

    public BossPosture(ulong initialTick)
    {
        CurrentTick = initialTick;
    }

    /// <summary>
    /// Advance with the authoritative simulation tick before processing inputs or hits.
    /// The execution window includes its opening tick and expires at OpenedAtTick + ExhaustedTicks.
    /// </summary>
    public bool AdvanceTo(ulong nowTick)
    {
        if (!MartialCombatMath.Authority || nowTick < CurrentTick)
            return false;

        CurrentTick = nowTick;
        if (ExecutionWindow is { } window && nowTick - window.OpenedAtTick >= ExhaustedTicks)
        {
            ExecutionWindow = null;
            Qi = MaxQi;
            Phase = BossPosturePhase.Fighting;
        }

        return true;
    }

    /// <summary>
    /// Register a cue once with a strictly increasing, nonzero encounter-local attack ID.
    /// Register red by the start of its parry window with 1–100 Qi damage. Gold takes zero Qi damage.
    /// </summary>
    public PostureAttack? BeginAttack(ulong attackId, PostureCue cue, ulong impactTick, int qiDamage)
    {
        if (!MartialCombatMath.Authority || Phase != BossPosturePhase.Fighting ||
            attackId <= lastAttackId || impactTick < CurrentTick)
            return null;

        switch (cue)
        {
            case PostureCue.Red when qiDamage is >= 1 and <= MaxQi && impactTick - CurrentTick >= PerfectParryTicks - 1u:
            case PostureCue.Gold when qiDamage == 0:
                lastAttackId = attackId;
                return new PostureAttack(this, attackId, cue, impactTick, qiDamage);
            default:
                return null;
        }
    }

    public bool HasActiveCue(PostureAttack? attack) =>
        Phase == BossPosturePhase.Fighting &&
        attack is { Cancelled: false, ParriedPlayerIndex: null } && attack.Owner == this &&
        attack.Id > interruptedThroughAttackId && CurrentTick <= attack.ImpactTick;

    /// <summary>Clear a pending cue if the boss cancels its strike before impact.</summary>
    public bool TryCancelAttack(PostureAttack? attack)
    {
        if (!MartialCombatMath.Authority || attack is null || !HasActiveCue(attack))
            return false;

        attack.Cancelled = true;
        return true;
    }

    /// <summary>
    /// Resolve a fresh V press against the live strike selected by the server's target and geometry
    /// checks, before resolving that tick's hit. A successful return consumes the press and commits
    /// the hit mark and Qi loss. The caller may run effects once on success and route other presses
    /// through the existing V action. Use IsParriedFor at hit resolution for every segment.
    /// </summary>
    public bool TryPerfectParry(PostureAttack? attack, int playerIndex) =>
        TryPerfectParry(attack, playerIndex, attack?.QiDamage ?? 0);

    internal bool TryPerfectParry(PostureAttack? attack, int playerIndex, int qiDamage)
    {
        if (!MartialCombatMath.Authority || (uint)playerIndex >= Main.maxPlayers ||
            attack is not { ParryOpensAtTick: ulong opensAt } || !HasActiveCue(attack) || CurrentTick < opensAt)
            return false;

        attack.ParriedPlayerIndex = playerIndex;
        SpendQi(qiDamage, attack.Id);
        if (Main.player[playerIndex] is { active: true } player)
        {
            player.GetModPlayer<InnerWayPlayer>().RewardParry();
            player.GetModPlayer<SwallowStepPlayer>().RewardPerfectParry();
        }
        return true;
    }

    internal bool TryApplyPressure(int qiDamage)
    {
        if (!MartialCombatMath.Authority || qiDamage <= 0 || Phase != BossPosturePhase.Fighting)
            return false;
        // Direct breaks use the high end of the ID space, independent of scheduled strikes.
        ulong windowId = qiDamage >= Qi ? ulong.MaxValue - directBreaks++ : 0;
        SpendQi(qiDamage, windowId);
        return true;
    }

    private void SpendQi(int amount, ulong windowId)
    {
        Qi = Math.Max(0, Qi - amount);
        if (Qi == 0)
        {
            interruptedThroughAttackId = lastAttackId;
            Phase = BossPosturePhase.Exhausted;
            ExecutionWindow = new QiExecutionWindow(windowId, CurrentTick);
        }
    }

    /// <summary>
    /// Commit a validated execution against the named window. Call the boss's victory logic once
    /// on a successful return. The phase is already terminal if that logic reenters this method.
    /// </summary>
    public bool TryExecute(ulong windowId, int playerIndex)
    {
        if (!MartialCombatMath.Authority || (uint)playerIndex >= Main.maxPlayers ||
            ExecutionWindow is not { } window || windowId != window.Id)
            return false;

        ExecutionWindow = null;
        Phase = BossPosturePhase.Defeated;
        return true;
    }
}
