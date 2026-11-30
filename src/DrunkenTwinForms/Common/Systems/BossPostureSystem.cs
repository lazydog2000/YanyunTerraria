using System;
using System.Collections.Generic;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Growth;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common.Systems;

internal readonly record struct BossPostureDisplay(ulong Encounter, ulong Attack, int Qi, PostureCue Cue, bool CanExecute);

public enum PosturePressResult
{
    Stale,
    OutsideWindow,
    Parried
}

/// <summary>Routes V and participant HUD state for boss encounters on the game thread.</summary>
public sealed class BossPostureSystem : ModSystem
{
    private sealed record Encounter(ulong Id, NPC Boss, ModNPC Owner, BossPosture Posture,
        Func<Player, bool> Participates, Func<Player, PostureAttack> SelectStrike, bool AllowsExecution)
    {
        internal bool IsLive => Boss.active && Boss.life > 0 && ReferenceEquals(Main.npc[Boss.whoAmI], Boss)
            && ReferenceEquals(Boss.ModNPC, Owner);
    }

    private readonly Dictionary<int, Encounter> encounters = new();
    private readonly BossPostureDisplay[] sentDisplays = new BossPostureDisplay[Main.maxPlayers];
    private ulong nextEncounter;
    private BossPostureDisplay display;

    internal static BossPostureSystem Instance => ModContent.GetInstance<BossPostureSystem>();

    public override void ClearWorld()
    {
        encounters.Clear();
        Array.Clear(sentDisplays);
        nextEncounter = 0;
        display = default;
    }

    /// <summary>
    /// Register on boss spawn on the authority. Participation gates the HUD and all V intents;
    /// selectStrike must return the strike currently targeting and able to hit the given player.
    /// The boss owns attack scheduling, strike geometry, checking IsParriedFor at hit time
    /// and validating / committing execution through BossPosture.TryExecute.
    /// </summary>
    public static ulong Register(NPC boss, BossPosture posture, Func<Player, bool> participates,
        Func<Player, PostureAttack> selectStrike) => Register(boss, posture, participates, selectStrike, true);

    internal static ulong Register(NPC boss, BossPosture posture, Func<Player, bool> participates,
        Func<Player, PostureAttack> selectStrike, bool allowsExecution)
    {
        if (!MartialCombatMath.Authority || boss is not { active: true } || posture == null || participates == null
            || selectStrike == null || (uint)boss.whoAmI >= Main.maxNPCs || !ReferenceEquals(Main.npc[boss.whoAmI], boss))
            return 0;
        var system = Instance;
        if (system.encounters.TryGetValue(boss.whoAmI, out var previous)
            && previous.IsLive && ReferenceEquals(previous.Posture, posture))
            return previous.Id;
        ulong id = ++system.nextEncounter;
        system.encounters[boss.whoAmI] = new Encounter(id, boss, boss.ModNPC, posture, participates, selectStrike, allowsExecution);
        return id;
    }

    /// <summary>Call when an encounter ends early while its NPC is still active.</summary>
    public static void Unregister(NPC boss, ulong id)
    {
        if (MartialCombatMath.Authority && boss != null
            && Instance.encounters.TryGetValue(boss.whoAmI, out var encounter) && encounter.Id == id
            && ReferenceEquals(encounter.Boss, boss))
            Instance.encounters.Remove(boss.whoAmI);
    }

    internal static bool IsRegistered(NPC boss) =>
        Instance.encounters.TryGetValue(boss.whoAmI, out var encounter) && encounter.IsLive;

    internal static bool TryApplyMysticPressure(Player player, NPC boss, int amount)
    {
        return MartialCombatMath.Authority && MartialCombatMath.Available(player)
            && Instance.encounters.TryGetValue(boss.whoAmI, out var encounter)
            && ReferenceEquals(encounter.Boss, boss) && encounter.IsLive && encounter.Participates(player)
            && encounter.Posture.AdvanceTo(Main.GameUpdateCount)
            && encounter.Posture.TryApplyPressure(WindSenseExposure.ScalePostureDamage(boss, player, amount));
    }

    internal void ForgetPlayer(int player) => sentDisplays[player] = default;

    public override void PostUpdateNPCs()
    {
        if (!MartialCombatMath.Authority)
            return;
        foreach (var (slot, encounter) in encounters)
        {
            if (!encounter.IsLive)
                encounters.Remove(slot);
            else
                encounter.Posture.AdvanceTo(Main.GameUpdateCount);
        }

        if (Main.netMode != NetmodeID.Server)
            return;
        foreach (Player player in Main.ActivePlayers)
        {
            int who = player.whoAmI;
            if (Netplay.Clients[who] is not { IsActive: true } client || !client.IsConnected())
                continue;
            BossPostureDisplay snapshot = GetDisplay(player);
            if (sentDisplays[who] == snapshot)
                continue;
            sentDisplays[who] = snapshot;
            using var packet = SharedEntryProtocol.Create(SharedEntryProtocol.PostureState);
            packet.Write(snapshot.Encounter);
            packet.Write(snapshot.Attack);
            packet.Write((byte)snapshot.Qi);
            packet.Write((byte)snapshot.Cue);
            packet.Write(snapshot.CanExecute);
            packet.Send(who);
        }
    }

    internal void ApplyDisplay(BossPostureDisplay snapshot) => display = snapshot;

    internal BossPostureDisplay GetDisplay(Player player)
    {
        if (!MartialCombatMath.Available(player))
            return default;
        if (!MartialCombatMath.Authority)
            return display;
        var encounter = FindEncounter(player, out var strike);
        return encounter == null ? default : new(encounter.Id, strike?.Id ?? 0,
            encounter.Posture.Qi, strike?.Cue ?? default, encounter.AllowsExecution && encounter.Posture.ExecutionWindow.HasValue);
    }

    private Encounter FindEncounter(Player player, out PostureAttack selectedStrike)
    {
        Encounter selected = null;
        selectedStrike = null;
        foreach (var encounter in encounters.Values)
        {
            if (!encounter.IsLive || !encounter.Participates(player))
                continue;
            var strike = encounter.SelectStrike(player);
            if (!encounter.Posture.HasActiveCue(strike))
                strike = null;
            if (selected == null || Prefer(encounter, strike, selected, selectedStrike))
            {
                selected = encounter;
                selectedStrike = strike;
            }
        }
        return selected;
    }

    private static bool Prefer(Encounter candidate, PostureAttack strike, Encounter selected, PostureAttack selectedStrike)
    {
        ulong impact = strike?.ImpactTick ?? ulong.MaxValue;
        ulong currentImpact = selectedStrike?.ImpactTick ?? ulong.MaxValue;
        return impact < currentImpact || (impact == currentImpact && candidate.Id < selected.Id);
    }

    internal bool RouteLocalV(Player player, Vector2 aim)
    {
        var snapshot = GetDisplay(player);
        if (snapshot.Cue != PostureCue.Red)
            return false;
        if (MartialCombatMath.Authority)
            return ResolvePress(player, snapshot.Encounter, snapshot.Attack) == PosturePressResult.Parried;
        using var packet = SharedEntryProtocol.BeginRequest(SharedEntryProtocol.Parry);
        if (packet == null || !MartialCombatMath.Finite(aim))
            return false;
        NetMessage.SendData(MessageID.PlayerControls, number: player.whoAmI);
        packet.Write(snapshot.Encounter);
        packet.Write(snapshot.Attack);
        packet.Write((byte)player.selectedItem);
        packet.Write(player.HeldItem.type);
        packet.Write(aim.X);
        packet.Write(aim.Y);
        packet.Send();
        return true;
    }

    public static PosturePressResult ResolvePress(Player player, ulong encounterId, ulong attackId)
    {
        if (!MartialCombatMath.Authority || player == null || !MartialCombatMath.Available(player) || player.CCed || player.noItems)
            return PosturePressResult.Stale;
        var encounter = Instance.FindEncounter(player, out var strike);
        if (encounter == null || encounter.Id != encounterId || strike is not { Cue: PostureCue.Red }
            || strike.Id != attackId || !encounter.Posture.AdvanceTo(Main.GameUpdateCount)
            || !encounter.Posture.HasActiveCue(strike))
            return PosturePressResult.Stale;
        int qiDamage = WindSenseExposure.ScalePostureDamage(encounter.Boss, player,
            TuningRules.ParryPressure(player.HeldItem, strike.QiDamage));
        if (!encounter.Posture.TryPerfectParry(strike, player.whoAmI, qiDamage))
            return PosturePressResult.OutsideWindow;
        player.GetModPlayer<JingyuanPlayer>().RewardPerfectParry(strike);
        return PosturePressResult.Parried;
    }
}
