using System;
using System.Runtime.CompilerServices;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Content.Items;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Common.Growth;

/// <summary>Character Jingyuan. Only the authority can change an initialized profile.</summary>
public sealed class JingyuanPlayer : ModPlayer
{
    private const int BaseCapacity = 100;
    private const int CapacityStep = 20;
    private const int PrimaryRecovery = 4;
    private const int ParryRecovery = 20;
    private const int HealingRecovery = 8;
    private const int LastDraught = 2;
    private readonly ConditionalWeakTable<PostureAttack, object> creditedParries = new();
    private static readonly object Credit = new();
    private int draughts;
    private bool ready;
    private bool dirty;
    private int joinRetry;
    private ulong nextProfileReply;
    internal object RecoverySession { get; private set; } = new();

    public int Current { get; private set; } = BaseCapacity;
    public int Capacity => CapacityFor(draughts);
    public bool IsReady => Main.netMode == NetmodeID.SinglePlayer || ready;
    private bool CanMutate => MartialCombatMath.Authority && IsReady && MartialCombatMath.Available(Player);

    internal JingyuanUse NativeUse { get; set; }
    internal int HealingBefore { get; set; }
    internal int Draughts => draughts;

    public override void SaveData(TagCompound tag)
    {
        tag["version"] = 1;
        tag["draughts"] = draughts;
        tag["current"] = Current;
    }

    public override void LoadData(TagCompound tag)
    {
        if (tag.GetInt("version") == 1)
            SetProfile(Math.Clamp(tag.GetInt("draughts"), 0, LastDraught), tag.GetInt("current"));
    }

    public override void OnEnterWorld()
    {
        ready = dirty = false;
        joinRetry = 0;
        nextProfileReply = 0;
        ResetRecovery();
    }

    public override void PlayerDisconnect()
    {
        if (Main.netMode == NetmodeID.Server || Player.whoAmI != Main.myPlayer)
            SetProfile(0, BaseCapacity);
        ready = dirty = false;
        nextProfileReply = 0;
        ResetRecovery();
    }

    public override void PostUpdate()
    {
        if (JingyuanProtocol.RoutingEnabled && Main.netMode == NetmodeID.MultiplayerClient
            && Player.whoAmI == Main.myPlayer && !ready && joinRetry-- <= 0 && JingyuanProtocol.SendProfile(this))
            joinRetry = 120;

        if (Main.netMode == NetmodeID.Server && dirty && JingyuanProtocol.SendSnapshot(this))
            dirty = false;
    }

    public override void UpdateDead()
    {
        NativeUse = null;
        PostUpdate();
    }

    internal JingyuanPrimaryCredit BeginPrimary() =>
        new(this, RecoverySession, WeaponTuning.Has(Player.HeldItem, Tuning.Recovery) ? 2 : 0);

    public override bool PreItemCheck()
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
            HealingBefore = Player.HeldItem.healLife > 0 ? Player.statLife : 0;
        return true;
    }

    public override void PostItemCheck()
    {
        if (HealingBefore == 0)
            return;
        bool credited = false;
        RewardHealing(HealingBefore, ref credited);
        HealingBefore = 0;
    }

    public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Main.netMode == NetmodeID.SinglePlayer && NativeUse is { } use && ReferenceEquals(use.Item, item))
            RewardPrimaryHit(target, damageDone, ref use.Credited);
    }

    public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Main.netMode == NetmodeID.SinglePlayer && proj.GetGlobalProjectile<JingyuanNativeProjectile>().Use is { } use)
            RewardPrimaryHit(target, damageDone, ref use.Credited);
    }

    /// <summary>Spends the full amount on the authority, or leaves the resource untouched.</summary>
    public bool TrySpend(int amount)
    {
        if (!CanMutate || amount <= 0 || amount > Current)
            return false;
        ChangeCurrent(Current - amount);
        return true;
    }

    /// <summary>Restores an amount from a trusted gameplay transaction and returns the actual gain.</summary>
    public int Restore(int amount)
    {
        if (!CanMutate || amount <= 0)
            return 0;
        int gained = Math.Min(amount, Capacity - Current);
        ChangeCurrent(Current + gained);
        return gained;
    }

    /// <summary>Keep one credit flag on the authoritative basic attack and share it across all of its hits.</summary>
    public int RewardPrimaryHit(NPC target, int damageDone, ref bool credited) =>
        RewardPrimaryHit(target, damageDone, ref credited, 0);

    internal int RewardPrimaryHit(NPC target, int damageDone, ref bool credited, int tuningBonus)
    {
        if (!CanMutate || credited || damageDone <= 0 || target == null || target.friendly || target.immortal
            || target.dontTakeDamage || target.type == NPCID.TargetDummy)
            return 0;
        credited = true;
        return Restore(PrimaryRecovery + tuningBonus);
    }

    /// <summary>Call after the authoritative red strike has a successful parry mark for this player.</summary>
    public int RewardPerfectParry(PostureAttack strike)
    {
        if (!CanMutate || strike == null || strike.Cue != PostureCue.Red || !strike.IsParriedFor(Player.whoAmI)
            || !creditedParries.TryAdd(strike, Credit))
            return 0;
        return Restore(draughts == LastDraught ? ParryRecovery * 5 / 4 : ParryRecovery);
    }

    /// <summary>Call immediately after a discrete heal. Share the flag if several callbacks observe it.</summary>
    public int RewardHealing(int lifeBefore, ref bool credited)
    {
        if (!CanMutate || credited || lifeBefore <= 0 || Math.Min(Player.statLife, Player.statLifeMax2) <= lifeBefore)
            return 0;
        credited = true;
        return Restore(HealingRecovery);
    }

    internal bool CanDrink(int tier) => IsReady && MartialCombatMath.Available(Player)
        && !Player.noItems && !Player.CCed && tier is 1 or 2 && tier == draughts + 1
        && DustProgression.Stage >= (tier == 1 ? 1 : 3);

    internal bool TryDrink(int slot, int tier)
    {
        if (!CanMutate || !CanDrink(tier) || (uint)slot >= 10 || Player.selectedItem != slot
            || Player.inventory[slot] is not { IsAir: false, ModItem: JingyuanDraught draught }
            || draught.Tier != tier)
            return false;

        GrowthItemReceipt.Consume(Player, slot);
        draughts = tier;
        Current += CapacityStep;
        dirty = Main.netMode == NetmodeID.Server;
        return true;
    }

    internal void AcceptProfile(int tier, int current)
    {
        if (Main.netMode != NetmodeID.Server || Main.GameUpdateCount < nextProfileReply || !ValidProfile(tier, current))
            return;
        nextProfileReply = Main.GameUpdateCount + 120;
        // The local Terraria character file supplies the initial profile once per connection.
        if (!ready)
        {
            SetProfile(tier, current);
            ready = true;
        }
        dirty = true;
    }

    internal void ApplySnapshot(int tier, int current)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient || !ValidProfile(tier, current))
            return;
        SetProfile(tier, current);
        ready = true;
    }

    private void ResetRecovery()
    {
        NativeUse = null;
        HealingBefore = 0;
        creditedParries.Clear();
        RecoverySession = new object();
    }

    private void ChangeCurrent(int amount)
    {
        if (Current == amount)
            return;
        Current = amount;
        dirty = Main.netMode == NetmodeID.Server;
    }

    private void SetProfile(int tier, int current)
    {
        draughts = tier;
        Current = Math.Clamp(current, 0, Capacity);
    }

    private static int CapacityFor(int tier) => BaseCapacity + tier * CapacityStep;

    internal static bool ValidProfile(int tier, int current) =>
        tier is >= 0 and <= LastDraught && current >= 0 && current <= CapacityFor(tier);
}

internal sealed class JingyuanPrimaryCredit(JingyuanPlayer state, object session, int tuningBonus)
{
    private bool credited;

    internal void Reward(Player owner, NPC target, int damageDone)
    {
        if (state.Player == owner && state.RecoverySession == session)
            state.RewardPrimaryHit(target, damageDone, ref credited, tuningBonus);
    }
}
