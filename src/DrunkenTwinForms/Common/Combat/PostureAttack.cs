#nullable enable

namespace DrunkenTwinForms.Common.Combat;

public enum PostureCue
{
    Red = 1,
    Gold
}

/// <summary>One logical strike. All hitboxes and segments of that strike share this handle.</summary>
public sealed class PostureAttack
{
    internal BossPosture Owner { get; }
    internal bool Cancelled { get; set; }

    public ulong Id { get; }
    public PostureCue Cue { get; }
    public ulong ImpactTick { get; }
    public int QiDamage { get; }
    public int? ParriedPlayerIndex { get; internal set; }

    /// <summary>The first of 12 eligible ticks, ending at and including ImpactTick. Gold has no window.</summary>
    public ulong? ParryOpensAtTick => Cue == PostureCue.Red
        ? ImpactTick - (BossPosture.PerfectParryTicks - 1u) : null;

    public string CueTextKey => Cue == PostureCue.Red
        ? "Mods.DrunkenTwinForms.Posture.RedCue" : "Mods.DrunkenTwinForms.Posture.GoldCue";

    internal PostureAttack(BossPosture owner, ulong id, PostureCue cue, ulong impactTick, int qiDamage)
    {
        Owner = owner;
        Id = id;
        Cue = cue;
        ImpactTick = impactTick;
        QiDamage = qiDamage;
    }

    /// <summary>Hit resolution can read this mark after the cue expires or Qi breaks.</summary>
    public bool IsParriedFor(int playerIndex) => ParriedPlayerIndex == playerIndex;
}
