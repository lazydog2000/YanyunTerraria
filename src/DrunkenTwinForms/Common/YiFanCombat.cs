using System;
using System.Collections.Generic;
using System.Linq;
using DrunkenTwinForms.Content.Buffs;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public sealed partial class YiCombatPlayer
{
    private const int MaximumFlow = 5;
    private const int FlowDuration = 360;
    private const int ChargeRefill = 210;
    private int fanMartialDelay;
    private int fanSpecialDelay;
    private int windRecharge;
    private int flowTicks;
    private float throwReach;
    private float throwDistance;
    private Vector2 throwPosition;
    private Vector2 castView;
    private Vector2 pursuitOrigin;
    private bool doubleCircle;
    private YiTarget rushTarget;
    private Vector2 lastRushPoint;
    private readonly List<YiTarget> pursuitTargets = new();
    private int pursuitIndex;

    internal static int FanMartialMana(int tier) => tier >= DustTempering.PlanteraTier ? 44 : 22;
    internal const int FanSpecialMana = 10;

    private bool CanUseFan(YiInput input)
    {
        int tier = DustTempering.EffectiveTier(Player.HeldItem);
        return input switch
        {
            YiInput.Primary => tier < DustTempering.PlanteraTier || Player.statMana > 0,
            YiInput.Martial => fanMartialDelay == 0 && HasMana(FanMartialMana(tier)),
            YiInput.Special => WindCharges > 0 && tier >= DustTempering.HardmodeTier
                || fanSpecialDelay == 0 && HasMana(FanSpecialMana),
            YiInput.FollowUp => FlowStacks >= MaximumFlow,
            _ => false
        };
    }

    private bool UseFan(YiInput input, Vector2 heading, Vector2 view, MartialAttack snapshot)
    {
        switch (input)
        {
            case YiInput.Primary:
                if (snapshot.Plantera && !YuCasting.Pay(Player, 1, minimumMana: 1))
                    return false;
                Begin(YiAction.FanCharge, heading, snapshot);
                return true;
            case YiInput.Martial:
                if (!PayMana(FanMartialMana(snapshot.Tier)))
                    return false;
                Begin(YiAction.FanCircle, heading, snapshot, 24);
                fanMartialDelay = 120;
                doubleCircle = HasFavor;
                FanCircle(first: true);
                return true;
            case YiInput.Special:
                if (snapshot.Hardmode && WindCharges > 0)
                {
                    WindCharges--;
                    if (windRecharge == 0)
                        windRecharge = ChargeRefill;
                }
                else if (!PayMana(FanSpecialMana))
                    return false;
                Begin(YiAction.FanGust, heading, snapshot, 25);
                castView = view;
                fanSpecialDelay = 55;
                Combat.SetVelocity(-heading * 8.5f);
                if (snapshot.Dungeon)
                    Protect(snapshot.Hardmode ? 72 : 25);
                return true;
            case YiInput.FollowUp:
                return BeginPursuit(heading, view, snapshot);
            default:
                return false;
        }
    }

    private void UpdateFanTimers()
    {
        Tick(ref fanMartialDelay);
        Tick(ref fanSpecialDelay);
        if (!MartialCombatMath.Authority)
            return;
        if (Tick(ref flowTicks))
        {
            FlowStacks = 0;
            SendState();
        }
        if (HoldingFan && DustTempering.EffectiveTier(Player.HeldItem) >= DustTempering.HardmodeTier
            && WindCharges < 3)
        {
            if (windRecharge == 0)
                windRecharge = ChargeRefill;
            if (Tick(ref windRecharge))
            {
                WindCharges++;
                SendState();
            }
        }
    }

    private void ResetFan()
    {
        FlowStacks = WindCharges = flowTicks = windRecharge = fanMartialDelay = fanSpecialDelay = 0;
        rushTarget = default;
        pursuitTargets.Clear();
    }

    internal void GrantFlow(bool full, bool addStack)
    {
        int next = full ? MaximumFlow : Math.Min(MaximumFlow, FlowStacks + (addStack ? 1 : 0));
        if (next == 0)
            return;

        flowTicks = FlowDuration;
        YiCombatMath.BuffPlayer<YiFlowBuff>(Player, FlowDuration);
        if (next != FlowStacks)
        {
            FlowStacks = next;
            SendState();
        }
    }

    private void UpdateFan()
    {
        switch (action)
        {
            case YiAction.FanCharge:
                if (elapsed >= 16 && (!Player.controlUseItem || elapsed >= 44)
                    || attack.Plantera && elapsed % 8 == 0 && !YuCasting.Pay(Player, 1, minimumMana: 1))
                {
                    throwReach = MathHelper.Lerp(310f, 445f, MathHelper.Clamp((elapsed - 16f) / 28f, 0f, 1f));
                    throwDistance = 0f;
                    throwPosition = Player.MountedCenter;
                    Continue(YiAction.FanThrow);
                }
                break;
            case YiAction.FanThrow:
                AdvanceFanThrow();
                break;
            case YiAction.FanRush:
                AdvanceFanRush();
                break;
            case YiAction.FanGust:
                if (elapsed is 1 or 9 or 17)
                {
                    float reach = attack.Dungeon ? Math.Min(castView.X / Math.Max(.001f, Math.Abs(direction.X)),
                        castView.Y / Math.Max(.001f, Math.Abs(direction.Y))) : 218f;
                    YiGust.Spawn(Source(), Player, direction, reach, attack);
                }
                break;
            case YiAction.FanCircle:
                if (doubleCircle && elapsed == 13)
                    FanCircle(first: false);
                break;
            case YiAction.FanPursuit:
                if (elapsed % 7 == 1)
                    AdvancePursuit();
                break;
        }
    }

    private void AdvanceFanThrow()
    {
        Vector2 step = direction * Math.Min(22f, throwReach - throwDistance);
        Vector2 start = throwPosition;
        Vector2 safeStep = Collision.TileCollision(start - Vector2.One * 3f, step, 6, 6);
        throwPosition += safeStep;
        throwDistance += safeStep.Length();
        if (elapsed % 3 == 1)
            YiEffect.Spawn(Source(), Player, YiEffectKind.FanThrow, start, direction, 33f);

        MartialHitPath path = MartialHitPath.Line(start, throwPosition, 20f, 18f);
        path.CutTiles();
        NPC hit = Main.npc.Where(npc => MartialCombatMath.CanStrike(npc) && path.Intersects(npc.Hitbox)
            && Vector2.Dot(npc.Center - startingPoint, direction) >= -7f && MartialCombatMath.Visible(start, npc))
            .OrderBy(npc => Vector2.DistanceSquared(start, npc.Center)).FirstOrDefault();
        if (hit != null)
        {
            rushTarget = YiTarget.From(hit);
            Continue(YiAction.FanRush, 13);
        }
        else if (throwDistance >= throwReach - .02f || Vector2.DistanceSquared(step, safeStep) > .01f)
            EndAction();
    }

    private void AdvanceFanRush()
    {
        if (elapsed is not (1 or 9))
            return;
        if (elapsed == 1 && !rushTarget.IsCurrent)
        {
            EndAction();
            return;
        }

        int side = elapsed == 1 ? 1 : -1;
        if (rushTarget.IsCurrent)
            lastRushPoint = rushTarget.Entity.Center;
        Vector2 goal = lastRushPoint + direction * (side * 34f);
        Vector2 departure = Player.MountedCenter;
        TravelTo(goal);
        Vector2 arrival = Player.MountedCenter;
        YiEffect.Spawn(Source(), Player, YiEffectKind.FanDash, departure,
            (arrival - departure).SafeNormalize(direction), Vector2.Distance(departure, arrival));

        var hitRoots = new HashSet<int>();
        foreach (NPC npc in YiCombatMath.InCircle(arrival, 84f))
        {
            if (!hitRoots.Add(MartialCombatMath.Root(npc).whoAmI))
                continue;
            if (!MartialCombatMath.Strike(Player, npc, arrival, attack, elapsed == 1 ? .92f : 1.12f, .6f))
                continue;
            YiCombatMath.Lift(npc, 75);
            if (attack.Dungeon)
                YiCombatMath.BuffPlayer<YiFavorBuff>(Player, 360);
            if (attack.Plantera && elapsed == 1)
                Combat.Heal(Math.Max(1, attack.Damage / 8));
        }
        if (attack.Plantera && elapsed == 1)
        {
            YiEffect.Spawn(Source(), Player, YiEffectKind.WindBurst, arrival, Vector2.Zero, 96f);
            hitRoots.Clear();
            foreach (NPC npc in YiCombatMath.InCircle(arrival, 96f))
                if (hitRoots.Add(MartialCombatMath.Root(npc).whoAmI))
                    MartialCombatMath.Strike(Player, npc, arrival, attack, .6f, .5f);
        }
    }

    private void FanCircle(bool first)
    {
        Vector2 center = startingPoint;
        float radius = doubleCircle ? (first ? 210f : 260f) : 152f;
        if (first)
            YiField.Spawn(Source(), Player, center, radius, attack, drum: false);
        YiEffect.Spawn(Source(), Player, YiEffectKind.WindBurst, center, Vector2.Zero, radius);
        var hitRoots = new HashSet<int>();
        foreach (NPC npc in YiCombatMath.InCircle(center, radius))
        {
            if (!hitRoots.Add(MartialCombatMath.Root(npc).whoAmI))
                continue;
            if (MartialCombatMath.Strike(Player, npc, center, attack, first ? .95f : .8f, 1.6f))
                MartialCombatMath.Push(npc, center, first ? 12f : 15f);
        }
    }

    private bool BeginPursuit(Vector2 heading, Vector2 view, MartialAttack snapshot)
    {
        Vector2 origin = Player.MountedCenter;
        pursuitTargets.AddRange(Main.npc.Where(npc =>
            MartialCombatMath.CanAutoTarget(npc) && YiCombatMath.HasInk(npc)
            && Math.Abs(npc.Center.X - origin.X) <= view.X && Math.Abs(npc.Center.Y - origin.Y) <= view.Y
            && TryFindBlinkPoint(npc, heading, out _))
            .GroupBy(npc => MartialCombatMath.Root(npc).whoAmI)
            .Select(group => group.OrderBy(npc => Vector2.DistanceSquared(origin, npc.Center)).First())
            .OrderBy(npc => Vector2.DistanceSquared(origin, npc.Center)).Take(5).Select(YiTarget.From));
        if (pursuitTargets.Count == 0)
            return false;

        FlowStacks = flowTicks = 0;
        int flow = Player.FindBuffIndex(ModContent.BuffType<YiFlowBuff>());
        if (flow >= 0)
        {
            Player.DelBuff(flow);
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.PlayerBuffs, number: Player.whoAmI);
        }
        pursuitOrigin = Player.position;
        pursuitIndex = 0;
        Begin(YiAction.FanPursuit, heading, snapshot);
        return true;
    }

    private void AdvancePursuit()
    {
        if (pursuitIndex >= pursuitTargets.Count)
        {
            ReturnFromPursuit(strike: true);
            EndAction();
            return;
        }
        YiTarget target = pursuitTargets[pursuitIndex++];
        if (!target.IsCurrent || !TryFindBlinkPoint(target.Entity, direction, out Vector2 position))
            return;
        Blink(position);
        MartialCombatMath.Strike(Player, target.Entity, Player.Center, attack, 1.2f, 0f);
        YiCombatMath.Root(target.Entity, 45);
    }

    private void ReturnFromPursuit(bool strike)
    {
        if (CanStand(pursuitOrigin))
            Blink(pursuitOrigin);
        if (!strike)
            return;

        YiEffect.Spawn(Source(), Player, YiEffectKind.WindBurst, Player.Center, Vector2.Zero, 92f);
        for (int index = 0; index < pursuitIndex; index++)
        {
            YiTarget target = pursuitTargets[index];
            if (!target.IsCurrent)
                continue;
            YiEffect.Spawn(Source(), Player, YiEffectKind.WindBurst, target.Entity.Center, Vector2.Zero, 44f);
            MartialCombatMath.Strike(Player, target.Entity, Player.Center, attack, 1.35f, .75f);
            YiCombatMath.Lift(target.Entity, 235);
        }
    }

    private bool TryFindBlinkPoint(NPC npc, Vector2 heading, out Vector2 position)
    {
        int side = heading.X < 0f ? 1 : -1;
        float gap = (npc.width + Player.width) * .5f + 8f;
        position = npc.Center - Player.Size * .5f + new Vector2(side * gap, 0f);
        if (CanStand(position))
            return true;
        position.X -= side * gap * 2f;
        if (CanStand(position))
            return true;
        position = npc.Top - Player.Size * .5f - Vector2.UnitY * (Player.height * .5f + 6f);
        return CanStand(position);
    }

    private bool CanStand(Vector2 position) => MartialCombatMath.KeepInWorld(position) == position
        && MartialCombatMath.KeepInWorld(position + Player.Size) == position + Player.Size
        && !Collision.SolidCollision(position, Player.width, Player.height);

    private void Blink(Vector2 position)
    {
        Vector2 start = Player.Center;
        Player.position = position;
        Combat.SyncPositionAndStop();
        Vector2 path = Player.Center - start;
        YiEffect.Spawn(Source(), Player, YiEffectKind.FanDash, start, path.SafeNormalize(direction), path.Length());
    }

    private void TravelTo(Vector2 destination)
    {
        Vector2 path = destination - Player.MountedCenter;
        int count = Math.Max(1, (int)MathF.Ceiling(path.Length() / 8f));
        Vector2 step = path / count;
        for (int index = 0; index < count; index++)
        {
            Vector2 safe = Collision.TileCollision(Player.position, step, Player.width, Player.height,
                gravDir: (int)Player.gravDir);
            if (!CanStand(Player.position + safe))
                break;
            Player.position += safe;
            if (Vector2.DistanceSquared(step, safe) > .01f)
                break;
        }
        Combat.SyncPositionAndStop();
    }
}
