using System;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using static DrunkenTwinForms.Content.Projectiles.MartialTechniqueKind;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed partial class MartialTechnique
{
    private const int SwordTapLimit = 12;
    private const int SwordTapDuration = 12;
    private const int SwordTapFirst = 2;
    private const int SwordTapLast = 5;
    private const float SwordTapFrom = -.56f;
    private const float SwordTapTo = .67f;
    private const int SwordWaveSpacing = 5;
    private const int SwordReleaseRecovery = 6;

    private int swordSlot;
    private Vector2? swordAimPoint;
    private bool stopAfterSwordVolley;
    private sbyte swordTapStart = -1;
    private byte swordVolleySize;

    private int SwordChargeTicks => Common.Growth.TuningRules.ChargeTicks(
        Plantera ? 30 : Hardmode ? 60 : 90, tunedCharge);
    private int SwordWaveReleaseAge => Kind == HongSwordSpecial ? Age - SwordRelease
        : Plantera && Age >= SwordChargeTicks ? Age % SwordChargeTicks : Age - SwordChargeTicks;
    private int LastSwordWaveOffset => Math.Max(0, swordVolleySize - 1) * SwordWaveSpacing;
    private int SwordVolleyRecoveryEnd => LastSwordWaveOffset + SwordReleaseRecovery;
    private bool SwordIsCharging => swordTapStart < 0 && (SwordWaveReleaseAge < 0
        || (Kind == HongSwordBasic && Plantera && SwordWaveReleaseAge >= SwordVolleyRecoveryEnd));
    private int SwordWaveFlashAge
    {
        get
        {
            int age = SwordWaveReleaseAge;
            return age < 0 || Kind == HongSwordSpecial ? age
                : age - Math.Min(age / SwordWaveSpacing * SwordWaveSpacing, LastSwordWaveOffset);
        }
    }

    private bool AdvanceSwordPrimary(Player owner)
    {
        if (owner.selectedItem != swordSlot || owner.HeldItem.ModItem is not HongSword)
            return false;
        if (swordTapStart >= 0)
            return Age < swordTapStart + SwordTapDuration;

        if (Age < SwordChargeTicks)
        {
            if (owner.controlUseItem)
                return true;
            if (Age > SwordTapLimit)
                return false;

            swordTapStart = (sbyte)Age;
            Projectile.netUpdate = true;
            return true;
        }

        stopAfterSwordVolley |= !owner.controlUseItem;
        return (Plantera && !stopAfterSwordVolley) || SwordWaveReleaseAge < SwordVolleyRecoveryEnd;
    }

    internal void UpdateSwordTarget(int slot, Vector2 point)
    {
        if (slot == swordSlot && swordTapStart < 0 && (Kind == HongSwordBasic || Age < SwordRelease))
            swordAimPoint = MartialCombatMath.KeepInWorld(point);
    }

    private void UpdateSwordHeading()
    {
        if (swordAimPoint is not Vector2 point)
            return;

        bool tapping = swordTapStart >= 0;
        int releaseAge = SwordWaveReleaseAge;
        bool release = tapping ? Age == swordTapStart + 1 : releaseAge == 0;
        if (!release && !SwordIsCharging)
            return;

        Vector2 heading = (point - Pivot).SafeNormalize(Direction);
        if (MathF.Abs(heading.X) > .08f)
        {
            int facingBit = heading.X < 0f ? 1 : 0;
            if (((int)Projectile.ai[2] & 1) != facingBit)
            {
                Projectile.ai[2] = Tier * 2 + facingBit;
                Projectile.netUpdate = true;
            }
        }
        if (release || Vector2.DistanceSquared(Direction, heading) > .0003f)
        {
            Projectile.velocity = heading;
            Projectile.netUpdate = true;
        }
    }

    private Vector2 SwordPoseDirection(Player owner) =>
        SwordIsCharging && !Main.dedServ && owner.whoAmI == Main.myPlayer
            && !owner.mouseInterface && !Main.mapFullscreen
            ? (Main.MouseWorld - Pivot).SafeNormalize(Direction) : Direction;

    public override void OnKill(int timeLeft)
    {
        if (Kind == HongSwordBasic && MartialCombatMath.Authority && (uint)OwnerId < Main.maxPlayers)
            Main.player[OwnerId].GetModPlayer<MartialCombatPlayer>().FinishSwordPrimary(this);
    }

    private MeleeHit? SwordTapHit(Player owner) => SweepHit(owner, swordTapStart + SwordTapFirst,
        swordTapStart + SwordTapLast, Forward, SwordTapFrom, SwordTapTo, 59f, 19f, 1f);

    private static bool HasNamelessWaveBlessing(Player owner)
    {
        MartialCombatPlayer combat = owner.GetModPlayer<MartialCombatPlayer>();
        return combat.NamelessShield > 0 || combat.ShieldTicks > 0 || combat.ParryWindowTicks > 0
            || combat.HasNamelessFlow || owner.HasBuff(BuffID.Endurance) || owner.HasBuff(BuffID.Ironskin);
    }

    private void NamelessSwordBasic(Player owner)
    {
        if (swordTapStart >= 0)
            return;

        if (Dungeon && Age < SwordChargeTicks && Age % 15 == 0)
            Strike(owner, MartialHitPath.Circle(Pivot, 86f), .10f, .12f, phase: 20 + Age / 15);

        int releaseAge = SwordWaveReleaseAge;
        if (releaseAge < 0)
            return;
        if (releaseAge == 0)
        {
            swordVolleySize = (byte)(HasNamelessWaveBlessing(owner) ? 3 : 1);
            Projectile.netUpdate = true;
        }
        if (releaseAge > LastSwordWaveOffset || releaseAge % SwordWaveSpacing != 0)
            return;

        MartialAttack waveAttack = attack;
        if (Dungeon)
        {
            int defense = Math.Max(0, (int)owner.statDefense);
            waveAttack = waveAttack with { Crit = Math.Clamp(attack.Crit + defense / 2, 0, 100) };
        }
        MartialTrail.Spawn(Projectile.GetSource_FromThis(), owner, Pivot, Direction,
            MartialTrailKind.HongSwordWave, waveAttack);
    }
}
