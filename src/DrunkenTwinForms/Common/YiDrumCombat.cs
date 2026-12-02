using System;
using System.Collections.Generic;
using System.Linq;
using DrunkenTwinForms.Content.Buffs;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public sealed partial class YiCombatPlayer
{
    public const int MaximumRhythm = 100;
    private const int FlightDuration = 20 * 60;
    private const float FlightSpeed = 8.4f;
    private const float FlightAcceleration = .85f;
    private const float FlightBraking = .70f;
    private const int BindingDuration = 210;
    private const int OrdinaryDuration = 240;
    private const float MartialBindReach = 245f;
    private const float FollowUpBindReach = 390f;
    private int ordinaryBeat;
    private int drumMartialDelay;
    private int beatRecovery;
    private int fullShieldDelay;
    private int flightBeatsPlayed;
    private MartialAttack flightAttack;
    private Vector2 velocityBeforeFlightMovement;
    private readonly DrumBinding martialBinding = new();
    private readonly DrumBinding followUpBinding = new();

    private sealed class DrumBinding
    {
        internal readonly List<YiTarget> Targets = new();
        internal int Expiry;
        internal MartialAttack Attack;

        internal void Clear()
        {
            foreach (YiTarget target in Targets)
                if (target.IsCurrent && MartialCombatMath.CanImmobilize(target.Entity))
                    target.Entity.GetGlobalNPC<YiStatusNPC>().ReleaseRibbon(target.Entity, this);
            Targets.Clear();
            Expiry = 0;
        }
    }

    internal static int DrumMartialMana(int tier) => tier >= DustTempering.PlanteraTier ? 48 : 24;
    internal static int DrumFollowUpMana(int tier) => tier >= DustTempering.PlanteraTier ? 24 : 10;
    internal static int DrumOrdinaryMana(int tier) => tier >= DustTempering.PlanteraTier ? 12 : 0;
    internal static int DrumFlightMana(int tier) => tier >= DustTempering.PlanteraTier ? 36 : 0;
    internal bool ShowingBeat => action == YiAction.DrumBeat || FlightTicks > 0 && beatRecovery >= 10;
    internal float FlightPoseBlend => Math.Clamp((FlightDuration - FlightTicks) / 12f, 0f, 1f);

    private bool CanUseDrum(YiInput input)
    {
        int tier = DustTempering.EffectiveTier(Player.HeldItem);
        return input switch
        {
            YiInput.Primary => true,
            YiInput.Martial => HasMartialBinding || drumMartialDelay == 0 && HasMana(DrumMartialMana(tier)),
            YiInput.Special => Rhythm >= MaximumRhythm && beatRecovery == 0 && HasMana(DrumFlightMana(tier)),
            YiInput.FollowUp => HasOrdinaryBeat ? HasMana(DrumOrdinaryMana(tier))
                : HasFollowUpBinding || HasMana(DrumFollowUpMana(tier)),
            _ => false
        };
    }

    private bool UseDrum(YiInput input, Vector2 heading, MartialAttack snapshot)
    {
        if (FlightTicks > 0)
        {
            if (input == YiInput.FollowUp)
                EndFlight(60);
            else
                PlayFlightBeat();
            return true;
        }

        switch (input)
        {
            case YiInput.Primary:
                Begin(YiAction.DrumWindup, heading, snapshot);
                return true;
            case YiInput.Martial:
                return UseBinding(martialBinding, heading, snapshot, martial: true);
            case YiInput.Special:
                return BeginFlight(snapshot);
            case YiInput.FollowUp:
                if (!HasOrdinaryBeat)
                    return UseBinding(followUpBinding, heading, snapshot, martial: false);
                if (snapshot.Plantera && !PayMana(DrumOrdinaryMana(snapshot.Tier)))
                    return false;
                ordinaryBeat = 0;
                Begin(YiAction.DrumBeat, heading, snapshot, 19);
                if (snapshot.Hardmode)
                    Protect(19);
                int hit = DrumExplosion(Player.MountedCenter, 124f, snapshot, 1.22f, 13.5f, 100,
                    new HashSet<int>(), YiEffectKind.DerivedDrumBurst);
                GainRhythm(Math.Min(hit * 10, 40));
                return true;
            default:
                return false;
        }
    }

    private void UpdateDrumTimers()
    {
        Tick(ref ordinaryBeat);
        Tick(ref drumMartialDelay);
        Tick(ref beatRecovery);
        Tick(ref fullShieldDelay);
        if (Tick(ref martialBinding.Expiry))
            martialBinding.Clear();
        if (Tick(ref followUpBinding.Expiry))
            followUpBinding.Clear();
        if (FlightTicks <= 0)
            return;
        if (!MartialCombatMath.Authority)
        {
            FlightTicks--;
            return;
        }
        if (!CanAct || !HoldingDrum || Player.HeldItem != flightItem)
        {
            EndFlight(0);
            return;
        }
        if (FlightTicks > 1)
        {
            FlightTicks--;
            return;
        }
        if (flightBeatsPlayed == 0)
            PlayFlightBeat();
        EndFlight(0);
    }

    private void ResetDrum()
    {
        Rhythm = FlightTicks = FlightBeatsLeft = ordinaryBeat = drumMartialDelay = beatRecovery = fullShieldDelay = 0;
        flightBeatsPlayed = 0;
        martialBinding.Clear();
        followUpBinding.Clear();
    }

    private void GainRhythm(int amount) => Rhythm = Math.Min(MaximumRhythm, Rhythm + amount);

    private void UpdateDrum()
    {
        switch (action)
        {
            case YiAction.DrumWindup:
                if (!Player.controlUseItem)
                    Continue(YiAction.DrumWhips, 38);
                else if (elapsed >= 17)
                    Continue(YiAction.DrumCharge, 60);
                break;
            case YiAction.DrumWhips:
                if (elapsed is 6 or 18 or 31)
                    Lash(elapsed == 31, charged: false);
                if (elapsed == lockTicks)
                    ArmOrdinaryBeat();
                break;
            case YiAction.DrumCharge:
                if (!Player.controlUseItem || elapsed >= lockTicks)
                {
                    ArmOrdinaryBeat();
                    EndAction();
                }
                else if (elapsed % 12 == 1)
                    Lash(pull: false, charged: true);
                break;
        }
    }

    private void ArmOrdinaryBeat() => ordinaryBeat = OrdinaryDuration;

    private void Lash(bool pull, bool charged)
    {
        Vector2 center = Player.MountedCenter;
        float reach = charged ? 95f : 150f;
        YiEffect.Spawn(Source(), Player, YiEffectKind.RibbonSweep, center, direction, reach);
        MartialHitPath path = MartialHitPath.Line(center, center + direction * reach, charged ? 55f : 46f, 27f);
        path.CutTiles();
        var roots = new HashSet<int>();
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc) || !path.Intersects(npc.Hitbox)
                || Vector2.Dot(npc.Center - center, direction) < -9f || !MartialCombatMath.Visible(center, npc)
                || !roots.Add(MartialCombatMath.Root(npc).whoAmI))
                continue;
            if (!MartialCombatMath.Strike(Player, npc, center, attack, charged ? .65f : .72f, pull ? 0f : .8f))
                continue;
            if (!pull)
                MartialCombatMath.Push(npc, center, charged ? 6f : 5f);
            else if (MartialCombatMath.CanImmobilize(npc))
            {
                MartialCombatMath.Pull(npc, center + direction * 34f);
                YuLinks.ApplySilence(npc, 150);
            }
        }
    }

    private bool UseBinding(DrumBinding binding, Vector2 heading, MartialAttack snapshot, bool martial)
    {
        if (binding.Expiry > 0)
        {
            Begin(YiAction.DrumBeat, heading, snapshot, 17);
            if (snapshot.Plantera && !martial)
                Protect(17);
            YiEffect.Spawn(Source(), Player, YiEffectKind.DerivedBeatCue, Player.MountedCenter, Vector2.Zero, 0f);

            var roots = new HashSet<int>();
            YiTarget[] lit = binding.Targets.Where(target => target.IsCurrent).ToArray();
            int hit = 0;
            foreach (YiTarget target in lit)
                hit += DrumExplosion(target.Entity.Center, martial ? 79f : 65f, binding.Attack, 1.23f, 7f, 0,
                    roots, YiEffectKind.DrumBurst);
            GainRhythm(martial ? Math.Min(hit * 30, 60) : Math.Min(lit.Length * 10, 30));
            binding.Clear();
            if (martial)
                drumMartialDelay = 105;
            return true;
        }

        Vector2 center = Player.MountedCenter;
        float reach = martial ? MartialBindReach : FollowUpBindReach;
        YiTarget[] selected = YiCombatMath.InCircle(center, reach)
            .Where(npc => MartialCombatMath.CanAutoTarget(npc) && (martial
                || Vector2.Dot((npc.Center - center).SafeNormalize(heading), heading) >= .36f
                    && (YiCombatMath.HasInk(npc) || YuLinks.HasAirborne(npc))))
            .GroupBy(npc => MartialCombatMath.Root(npc).whoAmI)
            .Select(group => group.OrderBy(npc => Vector2.DistanceSquared(center, npc.Center)).First())
            .Select(YiTarget.From).ToArray();
        int mana = martial ? DrumMartialMana(snapshot.Tier) : DrumFollowUpMana(snapshot.Tier);
        if (selected.Length == 0 || !PayMana(mana))
            return false;

        Begin(YiAction.DrumBeat, heading, snapshot, 16);
        if (snapshot.Plantera && !martial)
            Protect(16);
        binding.Attack = snapshot;
        binding.Expiry = BindingDuration;
        binding.Targets.AddRange(selected);
        YiEffectKind ribbon = YiEffectKind.RibbonSweep;
        foreach (YiTarget target in selected)
        {
            NPC npc = target.Entity;
            if (MartialCombatMath.CanImmobilize(npc))
            {
                npc.GetGlobalNPC<YiStatusNPC>().BindRibbon(npc, binding, BindingDuration);
                if (martial)
                    YuLinks.ApplySilence(npc, BindingDuration);
            }
            Vector2 path = npc.Center - center;
            YiEffect.Spawn(Source(), Player, ribbon, center, path.SafeNormalize(heading), path.Length());
            ribbon = YiEffectKind.Ribbon;
        }
        return true;
    }

    private bool BeginFlight(MartialAttack snapshot)
    {
        if (snapshot.Plantera && !PayMana(DrumFlightMana(snapshot.Tier)))
            return false;
        FlightTicks = FlightDuration;
        FlightBeatsLeft = snapshot.Plantera ? 5 : 3;
        flightBeatsPlayed = 0;
        flightAttack = snapshot;
        flightItem = Player.HeldItem;
        ordinaryBeat = 0;
        velocityBeforeFlightMovement = Player.velocity;
        if (snapshot.Hardmode)
        {
            foreach (Player ally in MartialCombatMath.Allies(Player))
            {
                if (ally == Player || !MartialCombatMath.Near(Player.Center, 300f, ally.Hitbox))
                    continue;
                var recipient = ally.GetModPlayer<YiCombatPlayer>();
                // Ink is normally an enemy debuff. Other sources may also put it on a player.
                if (ally.HasBuff(ModContent.BuffType<YiInkBuff>()))
                {
                    if (recipient.fullShieldDelay > 0)
                        continue;
                    recipient.fullShieldDelay = 3600;
                    recipient.GrantDrumShield(ally.statLife);
                }
                else
                    recipient.GrantDrumShield(Math.Max(1, ally.statLifeMax2 / 2));
            }
        }
        return true;
    }

    private void MoveDrumFlight()
    {
        Vector2 heading = new((Player.controlRight ? 1 : 0) - (Player.controlLeft ? 1 : 0),
            (Player.controlDown ? 1 : 0) - (Player.controlUp || Player.controlJump ? 1 : 0));
        Vector2 target = heading.SafeNormalize(Vector2.Zero) * FlightSpeed;
        Vector2 current = velocityBeforeFlightMovement;
        if (current.LengthSquared() > FlightSpeed * FlightSpeed)
            current = current.SafeNormalize(Vector2.Zero) * FlightSpeed;

        // Use the previous tick's collision-adjusted velocity before vanilla gravity and wing movement.
        Vector2 change = target - current;
        float step = heading == Vector2.Zero ? FlightBraking : FlightAcceleration;
        Player.velocity = change.LengthSquared() <= step * step ? target : current + change.SafeNormalize(Vector2.Zero) * step;
        Player.gravity = 0f;
        Player.fallStart = (int)(Player.position.Y / 16f);
    }

    private void PlayFlightBeat()
    {
        Vector2 center = Player.MountedCenter;
        float radius = flightAttack.Plantera ? 230f : 198f;
        DrumExplosion(center, radius, flightAttack, 2.25f, 11f, 90, new HashSet<int>(), YiEffectKind.FlightDrumBurst);
        flightBeatsPlayed++;
        FlightBeatsLeft--;
        beatRecovery = 27;
        if (flightAttack.Dungeon)
        {
            Protect(30);
            YiField.Spawn(Source(), Player, center, radius * .76f, flightAttack, drum: true);
        }
        if (FlightBeatsLeft == 0)
            EndFlight(0);
    }

    private void EndFlight(int retainedRhythm)
    {
        if (FlightTicks <= 0)
            return;
        FlightTicks = FlightBeatsLeft = 0;
        flightItem = null;
        Rhythm = retainedRhythm;
        Player.fallStart = (int)(Player.position.Y / 16f);
        if (beatRecovery > 0 && HoldingDrum)
            Begin(YiAction.DrumBeat, Vector2.UnitX * Player.direction, flightAttack, 16);
        SendState();
    }

    private int DrumExplosion(Vector2 center, float radius, MartialAttack snapshot, float power, float push,
        int airborne, HashSet<int> roots, YiEffectKind effect)
    {
        YiEffect.Spawn(Source(), Player, effect, center, Vector2.Zero, radius);
        int hits = 0;
        foreach (NPC npc in YiCombatMath.InCircle(center, radius))
        {
            if (!roots.Add(MartialCombatMath.Root(npc).whoAmI)
                || !MartialCombatMath.Strike(Player, npc, center, snapshot, power, 1.2f))
                continue;
            hits++;
            MartialCombatMath.Push(npc, center, push);
            if (airborne > 0)
                YiCombatMath.Lift(npc, airborne);
        }
        return hits;
    }
}
