using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class PairedTechnique : ModProjectile
{
    private const int FervorFlag = 1;
    private const int EmpoweredFlag = 2;
    private const int CounterFlag = 4;
    private readonly HashSet<int> hitRoots = new();
    private MartialAttack attack;
    private int itemType;
    private int caster = -1;
    private int slot;
    private int age;
    private Vector2 start;
    private Vector2 aim;
    private Vector2 companionEnd;
    private bool hasCompanionTarget;

    public override string Texture => "Terraria/Images/Projectile_0";
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    private PairedMove Move => (PairedMove)Projectile.ai[0];
    private int Flags => (int)Projectile.ai[1];
    private bool Fervor => (Flags & FervorFlag) != 0;
    private bool Empowered => (Flags & EmpoweredFlag) != 0;
    private bool Counter => (Flags & CounterFlag) != 0;
    private PairedMotion Motion => PairedMotion.For(Move, Fervor);
    private float Reach => Motion.EffectiveReach((int)Projectile.ai[2], Empowered, Move);

    internal static int Cost(PairedMove move, int tier) => move switch
    {
        PairedMove.WeiReprisal or PairedMove.WeiQuake => 2,
        PairedMove.JunCounter => 2,
        PairedMove.JunSlam => tier >= DustTempering.PlanteraTier ? 3 : 2,
        PairedMove.YuanSlam => 4,
        _ => 0
    };

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 120;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
    }

    internal static int Start(Player player, PairedWeapon weapon, PairedInput input, Vector2 direction,
        out int cooldown)
    {
        cooldown = 0;
        var state = player.GetModPlayer<PairedCombatPlayer>();
        MartialAttack snapshot = MartialAttack.From(player, input == PairedInput.Primary);
        PairedMove move = PairedMotion.Select(weapon.Kind, input, state.HeavyStance);
        bool tryFervor = move == PairedMove.FengFlurry && (state.FervorTicks > 0 || state.Count(PairedSchool.Feng) >= 3);
        bool fervor = tryFervor || move == PairedMove.FengCut && state.FervorTicks > 0;
        bool edge = weapon is TingSpear && input != PairedInput.Primary && state.EdgeTicks > 0;
        int cost = Cost(move, snapshot.Tier);
        bool powered = cost > 0 && state.Count(weapon.School) >= cost;
        var motion = PairedMotion.For(move, fervor);
        int flags = (fervor ? FervorFlag : 0) | (powered || edge ? EmpoweredFlag : 0);
        Vector2 center = player.MountedCenter;
        int index = Projectile.NewProjectile(player.GetSource_ItemUse(player.HeldItem), center, Vector2.Zero,
            ModContent.ProjectileType<PairedTechnique>(), 0, 0f, Main.myPlayer);
        if ((uint)index >= Main.maxProjectiles || Main.projectile[index].ModProjectile is not PairedTechnique technique)
            return 0;

        technique.Projectile.ai[0] = (int)move;
        technique.Projectile.ai[1] = flags;
        technique.Projectile.ai[2] = snapshot.Tier;
        technique.caster = player.whoAmI;
        technique.attack = snapshot;
        technique.itemType = player.HeldItem.type;
        technique.slot = player.selectedItem;
        technique.start = center;
        technique.aim = direction;
        technique.Projectile.timeLeft = motion.Duration + 3;

        if (tryFervor)
            state.StartFervor(snapshot.Tier);
        if (edge)
            state.SpendEdge();
        if (move is PairedMove.WeiGuard or PairedMove.TingGuard)
            state.RaiseGuard(weapon.School, snapshot.Tier);
        if (move == PairedMove.WeiShout)
            state.Challenge(snapshot.Tier);
        if (move is PairedMove.JunSlide or PairedMove.FengRush)
            MoveOwner(player, direction, move == PairedMove.FengRush ? 10f : 8f);
        if (motion.Shape == PairedShape.Companion)
            technique.SetCompanionEnd(player, weapon, state);

        cooldown = motion.Cooldown;
        technique.Projectile.netUpdate = true;
        return motion.Duration;
    }

    private static void MoveOwner(Player owner, Vector2 direction, float speed)
    {
        if (owner.mount.Active || owner.grapCount > 0)
            return;
        owner.GetModPlayer<MartialCombatPlayer>().SetVelocity(direction * speed);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(itemType);
        writer.Write((byte)caster);
        writer.Write((byte)slot);
        writer.Write((byte)age);
        writer.WriteVector2(start);
        writer.WriteVector2(aim);
        writer.Write(hasCompanionTarget);
        writer.WriteVector2(companionEnd);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        int syncedType = reader.ReadInt32();
        int syncedCaster = reader.ReadByte();
        int syncedSlot = reader.ReadByte();
        int syncedAge = reader.ReadByte();
        Vector2 syncedStart = reader.ReadVector2();
        Vector2 syncedAim = reader.ReadVector2();
        bool syncedTarget = reader.ReadBoolean();
        Vector2 syncedEnd = reader.ReadVector2();
        if (MartialCombatMath.Authority)
            return;

        itemType = syncedType;
        caster = syncedCaster;
        slot = syncedSlot;
        age = syncedAge;
        start = syncedStart;
        aim = syncedAim;
        hasCompanionTarget = syncedTarget;
        companionEnd = syncedEnd;
        Projectile.timeLeft = Math.Max(1, Motion.Duration - age + 3);
    }

    private void SetCompanionEnd(Player owner, PairedWeapon weapon, PairedCombatPlayer state)
    {
        NPC target = state.CompanionTarget(weapon.School, owner.MountedCenter, Reach);
        hasCompanionTarget = target != null;
        companionEnd = target?.Center ?? Vector2.Zero;
    }

    public override void AI()
    {
        if (itemType == 0 || (uint)caster >= Main.maxPlayers)
            return;
        Player owner = Main.player[caster];
        if (!MartialCombatMath.Available(owner))
        {
            Projectile.Kill();
            return;
        }

        var motion = Motion;
        bool activeWeapon = owner.selectedItem == slot && owner.HeldItem.type == itemType
            && !owner.CCed && !owner.noItems;
        if (MartialCombatMath.Authority && (!activeWeapon || motion.Charged && age < motion.Windup
            && (Math.Abs(owner.MountedCenter.X - start.X) > 30f || Math.Abs(owner.MountedCenter.Y - start.Y) > 56f)))
        {
            if (activeWeapon && motion.Charged)
                owner.GetModPlayer<MartialCombatPlayer>().CancelPairedCharge();
            Projectile.Kill();
            return;
        }

        age++;
        Projectile.Center = owner.MountedCenter;
        if (age >= motion.Duration)
        {
            Projectile.Kill();
            return;
        }

        int facing = Facing(owner);
        if (activeWeapon)
        {
            owner.ChangeDir(facing);
            float arm = ArmRotation(owner, facing);
            owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, arm);
            if (Move is >= PairedMove.FengCut and <= PairedMove.FengFlurry)
                owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters, arm - .64f * facing);
        }

        if (!MartialCombatMath.Authority || !motion.IsImpact(age))
            return;

        var weapon = (PairedWeapon)owner.HeldItem.ModItem;
        var state = owner.GetModPlayer<PairedCombatPlayer>();
        int cost = Cost(Move, attack.Tier);
        if (Empowered && cost > 0 && !state.TrySpend(weapon.School, cost))
        {
            Projectile.ai[1] = Flags & ~EmpoweredFlag;
            Projectile.netUpdate = true;
        }
        if (Move == PairedMove.TingGuard && state.GuardTicks == 0 && state.SpendEdge())
        {
            Projectile.ai[1] = Flags | CounterFlag;
            Projectile.netUpdate = true;
        }
        if (motion.Shape == PairedShape.Companion)
        {
            SetCompanionEnd(owner, weapon, state);
            Projectile.netUpdate = true;
        }

        Strike(owner, weapon, state, motion);
    }

    private int Facing(Player owner) => aim.X < -.01f ? -1 : aim.X > .01f ? 1 : owner.direction;

    private float ArmRotation(Player owner, int facing) =>
        WeaponAngle(facing, age) * owner.gravDir - MathHelper.PiOver2;

    private Vector2 Hand(Player owner) => owner.RotatedRelativePoint(owner.GetFrontHandPosition(
        Player.CompositeArmStretchAmount.Full, ArmRotation(owner, Facing(owner))));

    private static Vector2 Clip(Vector2 start, Vector2 end)
    {
        Vector2 span = end - start;
        float length = span.Length();
        Vector2 unit = span.SafeNormalize(Vector2.UnitX);
        for (float distance = 8f; distance < length; distance += 8f)
        {
            Vector2 step = start + unit * distance;
            if (!Collision.CanHitLine(start, 1, 1, step, 1, 1))
                return step - unit * 8f;
        }
        return Collision.CanHitLine(start, 1, 1, end, 1, 1) ? end : end - unit * Math.Min(8f, length);
    }

    private Vector2 ImpactCenter(Player owner)
    {
        if (Move is PairedMove.JunSlam or PairedMove.YuanSlam)
            return Clip(owner.MountedCenter, owner.Center + new Vector2(aim.X * 11f, (owner.height * .5f - 4f) * owner.gravDir));
        return owner.MountedCenter;
    }

    private MartialHitPath Path(Player owner, PairedMotion motion, int facing)
    {
        Vector2 hand = Hand(owner);
        if (!Collision.CanHitLine(owner.MountedCenter, 1, 1, hand, 1, 1))
            hand = owner.MountedCenter;

        if (motion.Shape == PairedShape.Burst)
            return MartialHitPath.Circle(ImpactCenter(owner), Reach);
        if (motion.Shape == PairedShape.Companion && hasCompanionTarget)
            return MartialHitPath.Circle(companionEnd, motion.Width);
        if (motion.Shape != PairedShape.Sweep)
        {
            float reach = motion.Shape == PairedShape.Companion ? 58f : Reach;
            return MartialHitPath.Line(hand, Clip(hand, hand + aim * reach), Math.Max(18f, motion.Width), 10f);
        }

        return new MartialHitPath(hand, Clip(hand, hand + aim.RotatedBy(.60f * facing) * Reach),
            Clip(hand, hand + aim.RotatedBy(-.60f * facing) * Reach), motion.Width, OriginRadius: 14f);
    }

    private void Strike(Player owner, PairedWeapon weapon, PairedCombatPlayer state, PairedMotion motion)
    {
        bool powered = Empowered || Counter;
        MartialHitPath path = Path(owner, motion, owner.direction);
        path.CutTiles();
        MartialHitPath? innerSweep = null;
        if (motion.Shape == PairedShape.Sweep)
        {
            // Fill the interior between the outer edges of the swing.
            Vector2 hand = path.Origin;
            innerSweep = new MartialHitPath(hand, Clip(hand, hand + aim.RotatedBy(.23f) * Reach),
                Clip(hand, hand + aim.RotatedBy(-.23f) * Reach), motion.Width);
            innerSweep.Value.CutTiles();
        }
        hitRoots.Clear();
        bool linked = false;
        bool singleDart = Move is PairedMove.FengMark or PairedMove.YuanThrow or PairedMove.YuanTether;
        NPC firstDartHit = null;
        float firstDartDistance = float.PositiveInfinity;

        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc) || (!path.Intersects(npc.Hitbox) && innerSweep?.Intersects(npc.Hitbox) != true)
                || !MartialCombatMath.Visible(owner.MountedCenter, npc))
                continue;

            if (singleDart)
            {
                float distance = Vector2.DistanceSquared(path.Origin, npc.Center);
                if (distance < firstDartDistance)
                {
                    firstDartHit = npc;
                    firstDartDistance = distance;
                }
                continue;
            }

            NPC root = MartialCombatMath.Root(npc);
            if (hitRoots.Contains(root.whoAmI))
                continue;

            int bleed = Move == PairedMove.YingFinish ? state.BleedStacks(npc) : 0;
            float bonus = bleed * (attack.Plantera ? .37f : .28f);
            if (powered)
                bonus += attack.Plantera ? .79f : .53f;
            if (Fervor && state.IsWindTarget(npc))
                bonus += attack.Dungeon ? .33f : .21f;
            if (Move == PairedMove.YuanApproach && !hasCompanionTarget)
                bonus -= .27f;
            if (!MartialCombatMath.Strike(owner, npc, path.Origin, attack, motion.Power + bonus, .70f))
                continue;

            hitRoots.Add(root.whoAmI);
            if (hitRoots.Count <= 3)
                ShowImpact(weapon.School, npc, path.Origin);
            switch (Move)
            {
                case PairedMove.YingCut:
                case PairedMove.YingSequence:
                    state.ApplyBleed(npc, attack, Move == PairedMove.YingSequence && attack.Dungeon
                        && age == motion.Windup ? 2 : 1);
                    break;
                case PairedMove.YingJab:
                case PairedMove.YingSpin:
                case PairedMove.YingSweep:
                    state.ApplyBleed(npc, attack, 0, refreshOnly: true);
                    break;
                case PairedMove.YingFinish when bleed > 0:
                    state.ConsumeBleed(npc);
                    break;
            }

            if (!linked)
                linked = ApplyLink(owner, state, npc);
            if (Move == PairedMove.YuanHawk && hasCompanionTarget && MartialCombatMath.CanControl(npc))
                MartialCombatMath.Pull(npc, Vector2.Lerp(npc.Center, companionEnd, .65f));
        }

        if (firstDartHit != null && MartialCombatMath.Strike(owner, firstDartHit, path.Origin, attack, motion.Power, .70f))
        {
            ShowImpact(weapon.School, firstDartHit, path.Origin);
            ApplyLink(owner, state, firstDartHit);
        }
    }

    private void ShowImpact(PairedSchool school, NPC npc, Vector2 origin)
    {
        Vector2 point = Vector2.Clamp(origin, npc.Hitbox.TopLeft(), npc.Hitbox.BottomRight());
        PairedImpact.Spawn(Projectile, school, point, aim);
    }

    private bool ApplyLink(Player owner, PairedCombatPlayer state, NPC npc)
    {
        switch (Move)
        {
            case PairedMove.TingJab:
            case PairedMove.TingHeavyCut:
            case PairedMove.TingPursuit:
            case PairedMove.TingWheel:
                state.Gain(PairedSchool.Ting, 1);
                if (Move == PairedMove.TingPursuit)
                    MoveOwner(owner, (npc.Center - owner.Center).SafeNormalize(aim), 11f);
                return true;

            case PairedMove.WeiJab:
            case PairedMove.WeiCut:
            case PairedMove.WeiShout:
                state.Gain(PairedSchool.Wei, Move == PairedMove.WeiShout ? 2 : 1);
                return true;

            case PairedMove.JunSlide:
            case PairedMove.JunCleaver:
                state.Gain(PairedSchool.Jun, 1);
                return true;

            case PairedMove.FengMark:
                state.MarkWind(npc);
                return true;
            case PairedMove.FengCut or PairedMove.FengRush or PairedMove.FengRat when state.IsWindTarget(npc):
                state.Gain(PairedSchool.Feng, Move == PairedMove.FengRat ? 2 : 1);
                return true;

            case PairedMove.YuanThrow:
            case PairedMove.YuanTether:
                state.MarkHawk(npc);
                if (Move == PairedMove.YuanTether)
                {
                    if (MartialCombatMath.CanControl(npc))
                        MartialCombatMath.Pull(npc, owner.Center + aim * 45f);
                    else
                        MoveOwner(owner, aim, 10f);
                }
                return true;
            case PairedMove.YuanJab:
            case PairedMove.YuanHawk when state.IsHawkTarget(npc):
            case PairedMove.YuanApproach when state.IsHawkTarget(npc):
                state.Gain(PairedSchool.Yuan, 1);
                if (Move == PairedMove.YuanApproach && hasCompanionTarget)
                    MoveOwner(owner, (npc.Center - owner.Center).SafeNormalize(aim), 12f);
                return true;
            default:
                return false;
        }
    }

    private float WeaponAngle(int facing, int tick)
    {
        PairedMotion motion = Motion;
        int hitNumber = Math.Clamp((tick - motion.Windup + motion.Interval / 2) / motion.Interval, 0, motion.Hits - 1);
        int phase = tick - motion.Windup - hitNumber * motion.Interval;
        float cut = MathHelper.Lerp(-.95f, .76f, Utils.GetLerpValue(-6f, 4f, phase, true));
        if (motion.Shape == PairedShape.Sweep)
            return aim.ToRotation() + cut * ((hitNumber & 1) == 0 ? facing : -facing);
        if (motion.Shape is PairedShape.Guard or PairedShape.Burst && tick < motion.Windup)
            return aim.ToRotation() - facing * 1.08f;
        return aim.ToRotation();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if ((uint)caster >= Main.maxPlayers || itemType == 0 || ItemLoader.GetItem(itemType) is not PairedWeapon weapon)
            return false;

        Player owner = Main.player[caster];
        PairedMotion motion = Motion;
        int facing = Facing(owner);
        Vector2 hand = Hand(owner);
        PairedTechniqueArt.Draw(owner, weapon, Move, motion, age, facing, WeaponAngle(facing, age), aim, hand,
            ImpactCenter(owner), Path(owner, motion, facing), hasCompanionTarget, Empowered || Counter, lightColor);
        return false;
    }
}
