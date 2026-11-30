using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Common.Systems;

[Flags]
internal enum TrialHonors : byte
{
    None = 0, Timed = 1, NoHit = 2, Perfect = 4
}

internal readonly record struct TrialRecord(int LastTicks, int LastHits, int FastestTicks, int FewestHits, TrialHonors Honors)
{
    internal bool Cleared => LastTicks > 0;

    internal static TrialHonors Rate(TrialWarden warden, int ticks, int hits)
    {
        bool timed = ticks <= WardenTrials.LimitSeconds(warden) * 60;
        if (hits == 0 && timed)
            return TrialHonors.NoHit | TrialHonors.Timed | TrialHonors.Perfect;
        return hits == 0 ? TrialHonors.NoHit : timed ? TrialHonors.Timed : TrialHonors.None;
    }

    internal TrialRecord Add(TrialWarden warden, int ticks, int hits) => new(ticks, hits,
        Cleared ? Math.Min(ticks, FastestTicks) : ticks,
        Cleared ? Math.Min(hits, FewestHits) : hits,
        Honors | Rate(warden, ticks, hits));
}

public sealed class WardenTrialPlayer : ModPlayer
{
    private const string RecordsTag = "wardenTrialRecords";
    private const string DisplayTag = "wardenTrialDisplay";
    private readonly TrialRecord[] records = new TrialRecord[WardenTrials.WardenCount];
    internal TrialWarden? Displayed { get; private set; }

    internal TrialRecord Record(TrialWarden warden) => records[(int)warden];

    internal bool ToggleDisplay(TrialWarden warden)
    {
        if (Record(warden).Honors == TrialHonors.None)
            return false;
        Displayed = Displayed == warden ? null : warden;
        return true;
    }

    internal void Award(TrialWarden warden, int ticks, int hits)
    {
        int index = (int)warden;
        records[index] = records[index].Add(warden, ticks, hits);
        if (Main.myPlayer == Player.whoAmI)
            WardenTrialPresentation.ShowResult(warden, ticks, hits);
    }

    public override void OnHurt(Player.HurtInfo info)
    {
        if (MartialCombatMath.Authority && !info.Cancelled && info.Damage > 0)
            WardenTrials.CountHurt(Player);
    }

    public override void UpdateDead()
    {
        if (MartialCombatMath.Authority)
            WardenTrials.Forfeit(Player);
    }

    public override void PlayerDisconnect()
    {
        if (MartialCombatMath.Authority)
            WardenTrials.Forfeit(Player);
    }

    public override void SaveData(TagCompound tag)
    {
        var entries = new List<TagCompound>();
        for (int index = 0; index < records.Length; index++)
        {
            TrialRecord record = records[index];
            if (record.Cleared)
                entries.Add(new TagCompound
                {
                    ["warden"] = index, ["time"] = record.LastTicks, ["hits"] = record.LastHits,
                    ["bestTime"] = record.FastestTicks, ["bestHits"] = record.FewestHits,
                    ["honors"] = (byte)record.Honors
                });
        }
        if (entries.Count > 0)
            tag[RecordsTag] = entries;
        if (Displayed is { } displayed)
            tag[DisplayTag] = (int)displayed;
    }

    public override void LoadData(TagCompound tag)
    {
        Array.Clear(records);
        Displayed = null;
        foreach (TagCompound entry in tag.GetList<TagCompound>(RecordsTag))
        {
            if (!entry.ContainsKey("warden"))
                continue;
            int index = entry.GetInt("warden");
            int time = entry.GetInt("time"), hits = entry.GetInt("hits");
            int bestTime = entry.GetInt("bestTime"), bestHits = entry.GetInt("bestHits");
            if ((uint)index >= records.Length || time <= 0 || bestTime <= 0 || bestTime > time || bestHits < 0 || bestHits > hits)
                continue;
            var honors = (TrialHonors)(entry.GetByte("honors") & 7);
            records[index] = new TrialRecord(time, hits, bestTime, bestHits, honors);
        }
        if (tag.ContainsKey(DisplayTag))
        {
            int index = tag.GetInt(DisplayTag);
            if ((uint)index < records.Length && records[index].Honors != TrialHonors.None)
                Displayed = (TrialWarden)index;
        }
    }
}
