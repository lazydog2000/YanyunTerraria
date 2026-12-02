using System;
using System.Collections.Generic;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using static DrunkenTwinForms.Content.Projectiles.MartialTechniqueKind;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed partial class MartialTechnique
{
    private static readonly Color ZunGold = new(255, 179, 97);
    private static readonly Color LinGreen = new(145, 244, 190);
    private static readonly Color YiAmber = new(255, 200, 115);
    private static readonly Color HongRed = new(255, 104, 99);
    private const int SpearReadyTicks = 10;
    private const float SpearSpinStep = .34f;

    private bool Fist => Kind is ZunKnucklesBasic or ZunKnucklesMartial or ZunKnucklesSpecial or ZunKnucklesEmpowered;
    private bool Blades => Kind is ZunBladesBasic or ZunBladesMartial or ZunBladesSpecial or ZunBladesEmpowered;
    private bool Dart => Kind is DustDartBasic or DustDartMartial or DustDartSpecial;
    private bool IsHongSword => Kind is HongSwordBasic or HongSwordMartial or HongSwordMartialFollowup or HongSwordSpecial;
    private bool IsHongSpear => Kind is HongSpearBasic or HongSpearMartial or HongSpearSpecial;
    internal bool ShowsHongSword => IsHongSword && Age > 0 && Age < Duration;
    private float DrinkLift => MathF.Sin(MathHelper.Pi * Age / DrinkTicks);

    private Player.CompositeArmStretchAmount FrontArmStretch => Kind switch
    {
        HongSwordMartialFollowup when Age < SwordCutFirst => Player.CompositeArmStretchAmount.ThreeQuarters,
        HongSpearBasic when SpearSpinAge == 0 => Player.CompositeArmStretchAmount.ThreeQuarters,
        ZunKnucklesMartial or HongSwordMartial or HongSwordSpecial => Player.CompositeArmStretchAmount.ThreeQuarters,
        _ when Drinking => Player.CompositeArmStretchAmount.ThreeQuarters,
        _ => Player.CompositeArmStretchAmount.Full
    };

    private Color Glow => Kind switch
    {
        LinFanBasic or LinFanMartial or LinFanSpecial or LinUmbrellaBasic or LinUmbrellaMartial or LinUmbrellaSpecial => LinGreen,
        YiFanBasic or YiFanMartial or YiFanSpecial or YiDrumBasic or YiDrumMartial or YiDrumSpecial => YiAmber,
        HongSwordBasic or HongSwordMartial or HongSwordMartialFollowup or HongSwordSpecial => HongSwordArt.LightBlue,
        HongSpearBasic or HongSpearMartial or HongSpearSpecial => HongRed,
        DustDartMartial or DustDartSpecial => DustArt.Violet,
        _ => Fist || Blades ? ZunGold : DustArt.Jade
    };

    public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs,
        List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) => overPlayers.Add(index);

    private void Animate(Player owner)
    {
        if (Kind == Parry)
        {
            if (Age == 1)
                SoundEngine.PlaySound(SoundID.Item37 with { Pitch = .4f, Volume = .52f }, Pivot);
            return;
        }

        float angle = PoseAngle(owner);
        float back = Blades ? BackBladeAngle(owner) : OffHandAngle(owner);
        if (Kind is HongSwordMartial or HongSwordMartialFollowup)
            back = Forward.ToRotation() + 1.13f * Facing * owner.gravDir;
        float front = angle;
        if (Kind == HongSpearBasic)
        {
            float side = Facing * owner.gravDir;
            front = SpearFrontArmAngle(owner, angle);
            back = Forward.ToRotation() + (SpearSpinAge > 0
                ? .94f : MathHelper.Lerp(.24f, -.52f, Unit(Age / (float)SpearReadyTicks))) * side;
        }
        owner.SetCompositeArmFront(true, FrontArmStretch, owner.gravDir * front - MathHelper.PiOver2);
        owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters,
            owner.gravDir * back - MathHelper.PiOver2);

        if (Drinking && Age == DrinkTicks / 2)
        {
            SoundEngine.PlaySound(SoundID.Item3 with { Pitch = Empowered ? .21f : -.12f, Volume = .65f }, Pivot);
            return;
        }

        EmitBladeDiveParticles(owner);

        if (!StrikeCue())
            return;

        var sound = Fist || Kind == YiDrumBasic ? SoundID.Item7 : SoundID.Item1;
        bool tigerRelease = Kind == ZunKnucklesEmpowered && Age == LastPunch;
        float volume = tigerRelease ? .75f : .55f;
        float pitch = tigerRelease ? -.33f : Fist || Dart ? -.16f : .2f;
        SoundEngine.PlaySound(sound with { Volume = volume, Pitch = pitch }, Pivot);
        if (Duration >= 22 && !IsHongSpear && !Dart
            && Kind is not (ZunBladesBasic or HongSwordMartialFollowup or DustUmbrellaMartial))
        {
            int dust = Fist || Blades ? DustID.GoldFlame : DustID.Cloud;
            Vector2 direction = angle.ToRotationVector2();
            for (int i = 0; i < 5; i++)
            {
                Vector2 velocity = direction.RotatedByRandom(.8f) * Main.rand.NextFloat(1.2f, 4.1f);
                Dust.NewDustPerfect(Pivot + direction * 26f, dust, velocity, 128, Glow, .82f).noGravity = true;
            }
        }

    }

    private void EmitBladeDiveParticles(Player owner)
    {
        if (Blades && Kind == ZunBladesEmpowered
            && Age is BladeDiveLaunchAge or BladeDiveDashAge)
        {
            Vector2 direction = Age == BladeDiveDashAge ? Projectile.velocity.SafeNormalize(Forward)
                : -Vector2.UnitY * owner.gravDir;
            ZunTigerParticle.Emit(ZunTigerParticle.Frame.Flash, Pivot,
                Vector2.Zero, direction.ToRotation(), Microsoft.Xna.Framework.Color.White, .96f);
            for (int i = 0; i < 8; i++)
            {
                Vector2 velocity = direction.RotatedByRandom(.9f) * Main.rand.NextFloat(1.8f, 4.3f);
                ZunTigerParticle.Emit(i % 2 == 0 ? ZunTigerParticle.Frame.Spark : ZunTigerParticle.Frame.Streak,
                    Pivot, velocity, velocity.ToRotation(), ZunGold, Main.rand.NextFloat(.55f, .82f));
            }
        }

        if (Blades && Kind == ZunBladesEmpowered && Age > BladeDiveDashAge && Age % 3 == 0)
        {
            Vector2 direction = Projectile.velocity.SafeNormalize(Forward);
            Vector2 velocity = -direction * Main.rand.NextFloat(1.1f, 2.4f)
                + Main.rand.NextVector2Circular(1f, 1f);
            ZunTigerParticle.Emit(ZunTigerParticle.Frame.Streak, Pivot, velocity,
                direction.ToRotation(), ZunGold, Main.rand.NextFloat(.45f, .68f));
        }
    }

    private bool StrikeCue() => Kind switch
    {
        ZunBladesBasic => Age is ZunBladeFrontCutStart or ZunBladeRearCutStart,
        ZunKnucklesMartial => Age == 8,
        HongSwordMartial => Age == SwordDashFirst,
        HongSwordMartialFollowup => Age == SwordCutStart,
        HongSpearMartial => Age == SpearMartialHitTick,
        ZunKnucklesSpecial or ZunKnucklesEmpowered => PunchAge(out _) == 0,
        ZunBladesMartial => Age is 7 or 20,
        ZunBladesSpecial => Age is 19 or 28,
        ZunBladesEmpowered => Age is BladeDiveLaunchAge or BladeDiveDashAge,
        DustUmbrellaMartial or HongSpearSpecial => Age == 7,
        DustDartSpecial => Age == DartPull || (Plantera && Age == 16),
        DustDartBasic or DustDartMartial => Age == 6,
        HongSpearBasic => SpearSpinAge == 1 || (SpearSpinAge > 0 && SpearSpinAge % 20 == 0),
        HongSwordBasic => swordTapStart >= 0 ? Age == swordTapStart + SwordTapFirst : SwordWaveFlashAge == 0,
        HongSwordSpecial => Age == SwordRelease,
        _ => Age == (IsSupport(Kind) ? CastTick : 5)
    };

    private float BackBladeAngle(Player owner)
    {
        float side = Facing * owner.gravDir;
        switch (Kind)
        {
            case ZunBladesBasic:
                return BasicBladeAngle(owner, Age, ZunBladeRearWindupStart, ZunBladeRearCutStart,
                    ZunBladeRearCutEnd, ZunBladeRearRecoveryEnd, .96f, .72f, -.62f);
            case ZunBladesMartial:
                return Age is >= 20 and <= 26
                    ? SwingAngle(owner, Age, 20, 26, Forward, -.74f, 1.1f)
                    : PoseAngle(owner) + 1.02f * side;
            case ZunBladesSpecial:
                return Age is >= 28 and <= 31
                    ? SwingAngle(owner, Age, 28, 31, Forward, .76f, -.58f)
                    : PoseAngle(owner) + .92f * side;
            case ZunBladesEmpowered:
                return Age >= BladeDiveDashAge
                    ? Projectile.velocity.SafeNormalize(Forward).ToRotation() - .55f * side
                    : Forward.ToRotation() + .82f * side;
            default:
                return PoseAngle(owner) + .82f * side;
        }
    }

    private float PoseAngle(Player owner)
    {
        float side = Facing * owner.gravDir;
        float aim = Direction.ToRotation();
        float ahead = Forward.ToRotation();
        if (Drinking)
            return ahead - (Fist ? .38f + .72f * DrinkLift : 1.10f) * side;

        switch (Kind)
        {
            case ZunKnucklesMartial:
                return ahead - .86f * side;
            case ZunKnucklesBasic:
                return Age >= 5 ? aim : aim + .4f * side;
            case ZunKnucklesSpecial or ZunKnucklesEmpowered:
                int punchAge = PunchAge(out int punch);
                return aim + PunchOffset(owner, punch) + (punchAge is >= 0 and <= 2 ? 0f : .32f * side);
            case ZunBladesBasic:
                return BasicBladeAngle(owner, Age, 1, ZunBladeFrontCutStart, ZunBladeFrontCutEnd,
                    ZunBladeFrontRecoveryEnd, .62f, -.82f, .68f);
            case ZunBladesMartial:
                return Age is >= 7 and <= 12 ? SwingAngle(owner, Age, 7, 12, Forward, .36f, -1.12f)
                    : Age is >= 20 and <= 26 ? Forward.ToRotation() + .76f * side
                    : Forward.ToRotation() + .50f * side;
            case ZunBladesSpecial:
                if (Age is >= 19 and <= 25)
                    return SwingAngle(owner, Age, 19, 25, Forward, -.72f, .54f);
                if (Kind == ZunBladesSpecial)
                    return Forward.ToRotation() + .46f * side;
                return Direction.ToRotation();
            case ZunBladesEmpowered:
                return Age >= BladeDiveDashAge
                    ? Projectile.velocity.SafeNormalize(Forward).ToRotation() + .12f * side
                    : Forward.ToRotation() - .76f * side;
            case DustUmbrellaMartial:
                return ahead + Age * .38f * side;
            case DustDartBasic or DustDartMartial or DustDartSpecial:
                return DartAngle(owner, Age);
            case HongSwordBasic when swordTapStart >= 0:
                if (Age <= swordTapStart + SwordTapLast)
                    return SwingAngle(owner, Age, swordTapStart + SwordTapFirst,
                        swordTapStart + SwordTapLast, Forward, SwordTapFrom, SwordTapTo);
                return ahead + SwordTapTo * (1f - Unit((Age - swordTapStart - SwordTapLast) /
                    (float)(SwordTapDuration - SwordTapLast))) * side;
            case HongSwordBasic or HongSwordSpecial:
                int releaseAge = SwordWaveReleaseAge;
                float cut = releaseAge is >= 0 and < SwordReleaseRecovery
                    ? .48f * MathF.Sin((releaseAge + 1f) / (SwordReleaseRecovery + 1) * MathF.PI)
                    : 0f;
                return SwordPoseDirection(owner).ToRotation() + cut * side;
            case HongSwordMartial:
                return aim;
            case HongSwordMartialFollowup:
                if (Age < SwordCutFirst)
                    return ahead + MathHelper.SmoothStep(.16f, -SwordCutAngle, Age / (float)SwordCutFirst) * side;
                return SwordSwingAngle(owner);
            case HongSpearBasic:
                if (SpearSpinAge > 0)
                    return aim + (.12f + (SpearSpinAge - 1) * SpearSpinStep) * side;
                if (Age <= SpearReadyTicks)
                    return aim + MathHelper.SmoothStep(-1.12f, -.65f, Age / (float)SpearReadyTicks) * side;
                return aim + MathHelper.SmoothStep(-.65f, .12f, SpearChargeProgress) * side;
            case HongSpearMartial or YiDrumBasic:
                return aim;
            case HongSpearSpecial:
                return aim + MathHelper.Clamp((6f - Age) / 6f, 0f, 1f) * .62f * side;
            case DustUmbrellaBasic:
                return aim + MathHelper.Lerp(-.68f, .22f, Unit(Age / (float)CastTick)) * side;
            default:
                return IsSupport(Kind) ? aim + MathHelper.Lerp(-.84f, .33f, Unit((Age - 2f) / 8f)) * side
                    : SwingAngle(owner, Age, 5, 11, Direction, -.97f, .88f);
        }
    }

    private float BasicBladeAngle(Player owner, int age, int windupStart, int cutStart, int cutEnd,
        int recoveryEnd, float readyOffset, float startOffset, float endOffset)
    {
        float side = Facing * owner.gravDir;
        float ready = Direction.ToRotation() + readyOffset * side;
        if (age < cutStart)
            return age < windupStart ? ready
                : EasedBladeAngle(owner, age, windupStart, cutStart, readyOffset, startOffset);
        if (age <= cutEnd)
            return SwingAngle(owner, age, cutStart, cutEnd, Direction, startOffset, endOffset);
        return age >= recoveryEnd ? ready
            : EasedBladeAngle(owner, age, cutEnd, recoveryEnd, endOffset, readyOffset);
    }

    private float EasedBladeAngle(Player owner, int age, int first, int last, float startOffset, float endOffset)
    {
        float progress = Unit((age - first) / (float)(last - first));
        progress = progress * progress * (3f - 2f * progress);
        return Direction.ToRotation()
            + MathHelper.Lerp(startOffset, endOffset, progress) * Facing * owner.gravDir;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if ((uint)OwnerId >= Main.maxPlayers || Age <= 0)
            return false;

        Player owner = Main.player[OwnerId];
        if (!MartialCombatMath.Available(owner))
            return false;

        float fade = Unit((Duration - Age) / 6f);
        float angle = PoseAngle(owner);
        if (Kind == Parry)
        {
            float start = Direction.ToRotation() - 1.32f;
            float strength = Unit((19f - Age) / 6f);
            DustArt.PartialRing(Pivot, 29f + Age * .72f, 24, 10, DustArt.Jade * (.86f * strength), 3f, start);
            DustArt.PartialRing(Pivot + Direction * 5f, 22f + Age * .37f, 28, 10,
                DustArt.Gold * (.55f * strength), 1.8f, start + .21f);
        }
        else if (Fist || Blades)
            DrawZun(owner, angle, fade, lightColor);
        else if (Dart)
            DrawDart(owner, fade);
        else if (Kind == DustUmbrellaMartial)
            DrawSpinningUmbrella(owner, lightColor, fade);
        else if (IsHongSword)
        {
            DrawHongSword(owner, angle, lightColor, fade);
            return false;
        }
        else if (IsHongSpear)
        {
            DrawHongSpear(owner, angle, lightColor, fade);
            return false;
        }
        else
            DrawWeapon(angle, lightColor, fade);

        return false;
    }

    private float OffHandAngle(Player owner) => Forward.ToRotation() + .64f * Facing * owner.gravDir;

    private void DrawZun(Player owner, float angle, float fade, Color light)
    {
        if (Drinking)
        {
            if (Blades)
            {
                float side = Facing * owner.gravDir;
                ZunCombatArt.DrawBladePair(owner, angle, angle + 1.02f * side,
                    light, fade, largeSparkleAge: -1, smallSparkleAge: -1,
                    diving: false, Projectile.velocity);
                ZunCombatArt.Draw(owner, ZunMove.QuickDrink, Age, DrinkTicks, 0, Forward.ToRotation(), -1, Pivot, blades: true);
                return;
            }

            float offHandAngle = OffHandAngle(owner);
            Vector2 offHand = owner.RotatedRelativePoint(owner.GetBackHandPosition(
                Player.CompositeArmStretchAmount.ThreeQuarters, owner.gravDir * offHandAngle - MathHelper.PiOver2));
            Vector2 drinkingHand = owner.RotatedRelativePoint(owner.GetFrontHandPosition(
                FrontArmStretch, owner.gravDir * angle - MathHelper.PiOver2));
            DrawFist(owner, offHand, offHandAngle, light, fade);
            ZunCombatArt.DrawDrinkingGourd(drinkingHand, Facing, owner.gravDir, DrinkLift, light, fade);
            return;
        }

        if (Fist)
        {
            if (Kind == ZunKnucklesMartial)
            {
                float progress = Unit((Age - 4f) / 12f);
                MartialTechniqueSprites.Draw(TechniqueSprite.ZunImpact, Pivot + Forward * (22f + progress * 16f),
                    progress, new Vector2(84f, 66f), Forward.ToRotation(),
                    Color.White * (.78f * fade * MathF.Sin(progress * MathF.PI)));
                DrawFist(owner, Pivot + Forward * 12f, angle, light, fade);
                return;
            }

            int punchAge = PunchAge(out int phase);
            bool launchesTiger = Empowered && phase == FistCount - 1;
            Vector2 origin = PunchHand(owner, angle);
            var move = Kind == ZunKnucklesBasic ? ZunMove.FistLight
                : launchesTiger ? ZunMove.Dragon : ZunMove.DrunkLight;
            DrawFist(owner, origin, angle, light, fade);
            ZunCombatArt.Draw(owner, move, Age, Duration, phase, angle, launchesTiger ? -1 : punchAge, origin,
                blades: false, tigerScale: TigerHeadScale);
            if (launchesTiger)
                ZunCombatArt.DrawTigerRelease(origin, Direction, punchAge);
            return;
        }

        var bladeMove = Kind switch
        {
            ZunBladesBasic => ZunMove.BladeLight,
            ZunBladesMartial => ZunMove.Rise,
            ZunBladesEmpowered when Age >= BladeDiveDashAge => ZunMove.BladeDive,
            ZunBladesEmpowered => ZunMove.Rise,
            _ => ZunMove.Rush
        };
        float back = BackBladeAngle(owner);
        (int largeSparkleAge, int smallSparkleAge) = BladeSparkleAges();
        ZunCombatArt.DrawBladePair(owner, angle, back, light, fade, largeSparkleAge, smallSparkleAge,
            diving: bladeMove == ZunMove.BladeDive, Projectile.velocity);
    }

    private (int Large, int Small) BladeSparkleAges() => Kind switch
    {
        ZunBladesBasic => (Age >= ZunBladeFrontCutStart && Age <= ZunBladeFrontCutStart + 6
                ? Age - ZunBladeFrontCutStart : -1,
            Age >= ZunBladeRearCutStart && Age <= ZunBladeRearCutStart + 6
                ? Age - ZunBladeRearCutStart : -1),
        ZunBladesMartial => (Age is >= 7 and <= 13 ? Age - 7 : -1,
            Age is >= 20 and <= 26 ? Age - 20 : -1),
        ZunBladesSpecial => (Age is >= 19 and <= 25 ? Age - 19 : -1,
            Age is >= 28 and <= 34 ? Age - 28 : -1),
        ZunBladesEmpowered => (Age is >= BladeDiveLaunchAge and <= BladeDiveLaunchAge + 6
                ? Age - BladeDiveLaunchAge : -1,
            Age is >= BladeDiveDashAge and <= BladeDiveDashAge + 6 ? Age - BladeDiveDashAge : -1),
        _ => (-1, -1)
    };

    private void DrawFist(Player owner, Vector2 hand, float angle, Color light, float fade)
    {
        Texture2D glove = ModContent.Request<Texture2D>("DrunkenTwinForms/Assets/KilnKnucklesHeld").Value;
        bool mirror = Facing * owner.gravDir < 0f;
        Main.EntitySpriteDraw(glove, hand - Main.screenPosition, null, Color.Lerp(light, ZunGold, .27f) * fade,
            angle, glove.Size() * .5f, .76f, mirror ? SpriteEffects.FlipVertically : SpriteEffects.None);
    }

    private float DartAngle(Player owner, int age) => Kind switch
    {
        DustDartMartial => SwingAngle(owner, age, 6, 17, Direction, -1.25f, 1.25f),
        DustDartSpecial when Plantera && Age >= DartFollowUp => SwingAngle(owner, age, DartFollowUp, 24, Forward, -1.3f, 1.3f),
        DustDartSpecial => Forward.ToRotation(),
        _ => SwingAngle(owner, age, 6, 12, Direction, -.88f, .88f)
    };

    private void DrawDart(Player owner, float fade)
    {
        if (Kind == DustDartSpecial && (!Plantera || Age < DartFollowUp))
        {
            DrawGatheringDart(fade);
            return;
        }

        float length = Kind switch
        {
            DustDartMartial => 174f,
            DustDartSpecial => 155f,
            _ => 112f
        };
        float extension = .35f + .65f * MathF.Sin(MathF.PI * Unit((Age + 3f) / (Duration + 1f)));
        if (Kind == DustDartBasic && BasicMelee(owner) is MeleeHit hit)
            extension = Vector2.Distance(hit.Path.Origin, hit.Path.End) / length;
        Vector2 start = Pivot + Forward * 9f;
        Vector2 end = DartTip(owner, Age, length * extension);
        Vector2 middle = Vector2.Lerp(start, end, .53f) + Vector2.UnitY * (9f * owner.gravDir);
        float angle = DartAngle(owner, Age);
        DrawRope(start, middle, fade);
        DrawRope(middle, DartTail(end, angle), fade);
        int sweepStart = Kind == DustDartSpecial ? DartFollowUp : 6;
        if (Age >= sweepStart)
        {
            bool mirror = Facing * owner.gravDir < 0f;
            Vector2 anchor = new(49f / 64f, .5f);

            if (Kind == DustDartMartial)
            {
                if (Age - 4 >= sweepStart)
                    DrawSweepAt(owner, Age - 4, sweepStart, length * extension,
                        new Vector2(86f, 62f), fade, .16f, anchor, mirror);
                if (Age - 2 >= sweepStart)
                    DrawSweepAt(owner, Age - 2, sweepStart, length * extension,
                        new Vector2(98f, 70f), fade, .30f, anchor, mirror);
                DrawSweepAt(owner, Age, sweepStart, length * extension,
                    new Vector2(112f, 78f), fade, .82f, anchor, mirror);
            }
            else
                DrawSweepAt(owner, Age, sweepStart, length * extension,
                    new Vector2(80f, 57f), fade, 1f, anchor, mirror);
        }
        DrawDartHead(end, angle, fade);
    }

    private void DrawSweepAt(Player owner, int tick, int sweepStart, float reach, Vector2 size,
        float fade, float opacity, Vector2 anchor, bool mirror)
    {
        float frame = Unit((tick - sweepStart) / 12f);
        Vector2 tip = DartTip(owner, tick, reach);
        Vector2 sweep = tip - DartTip(owner, tick - 1, reach);
        MartialTechniqueSprites.Draw(TechniqueSprite.DustSweep, tip, frame, size,
            sweep.SafeNormalize(Forward).ToRotation(), Color.White * (fade * (1f - frame) * opacity), anchor, mirror);
    }

    private Vector2 DartTip(Player owner, int age, float reach) => Pivot + DartAngle(owner, age).ToRotationVector2() * reach;

    private void DrawGatheringDart(float fade)
    {
        var (start, tip) = GatheringDartLine();
        float angle = Forward.ToRotation();
        float fraction = Age <= DartPull ? Unit(Age / (float)DartPull) : 1f - Unit((Age - DartPull) / 11f);
        float radius = MathHelper.Lerp(48f, PullRadius, fraction);
        MartialTechniqueSprites.Pulse(TechniqueSprite.DustGather, Pivot, radius, Age / (float)Duration,
            fade * (.25f + .55f * fraction), angle);
        DustArt.PetalRing(tip, 12f + 26f * fraction, MartialTechniqueSprites.Loop(Age, 3),
            .64f * fade, -Age * .11f, DustArt.Gold);
        DrawRope(start, DartTail(tip, angle), fade);
        DrawDartHead(tip, angle, fade);
    }

    private void DrawDartHead(Vector2 tip, float angle, float fade)
    {
        Texture2D texture = TextureAssets.Projectile[Type].Value;
        Main.EntitySpriteDraw(texture, tip - Main.screenPosition, null, Color.White * fade, angle,
            new Vector2(30f, 9f), .82f, SpriteEffects.None);
    }

    private static Vector2 DartTail(Vector2 tip, float angle) => tip - angle.ToRotationVector2() * (27f * .82f);

    private void DrawRope(Vector2 from, Vector2 to, float fade)
    {
        int sections = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(from, to) / 22f));
        for (int section = 0; section < sections; section++)
            MartialTechniqueSprites.Textile(TechniqueSprite.DustRope, Vector2.Lerp(from, to, section / (float)sections),
                Vector2.Lerp(from, to, (section + 1f) / sections), 5f,
                MartialTechniqueSprites.Loop(Age + section * 2, 2), Color.White * fade);
    }

    private (Vector2 Start, Vector2 Tip) GatheringDartLine()
    {
        const float handReach = 25f;
        int returnTick = Plantera ? DartFollowUp : Duration;
        float reach = Age <= DartPull
            ? MathHelper.Lerp(handReach, PullRadius, Unit(Age / (float)DartPull))
            : MathHelper.Lerp(PullRadius, handReach, Unit((Age - DartPull) / (float)(returnTick - DartPull)));
        return (Pivot + Forward * 9f, Pivot + Forward * reach);
    }

    private void DrawSpinningUmbrella(Player owner, Color light, float fade)
    {
        Texture2D canopy = ModContent.Request<Texture2D>(DustArt.PaperCanopyTexture).Value;
        Vector2 center = Pivot - Vector2.UnitY * (9f * owner.gravDir);
        float progress = Unit((Age - 3f) / 18f);
        float radius = Age is >= 7 and <= 15 ? DustUmbrellaSpinRadius
            : MathHelper.Lerp(35f, DustUmbrellaSpinRadius, MathF.Sin(progress * MathF.PI * .78f));
        DustArt.PetalRing(Pivot, radius, MartialTechniqueSprites.Loop(Age, 3), .92f * fade, Age * .18f * Facing);
        DustArt.Sprite(canopy, center, Age * .38f * Facing, .85f, Color.Lerp(light, Color.White, .52f) * fade);
    }

    private void DrawHongSword(Player owner, float angle, Color light, float fade)
    {
        if (owner.invis || !ShowsHongSword)
            return;

        Vector2 hand = owner.RotatedRelativePoint(owner.GetFrontHandPosition(FrontArmStretch,
            owner.gravDir * angle - MathHelper.PiOver2));
        var (guard, tip) = HongSwordArt.DrawSword(hand, angle, Facing, owner.gravDir, light, fade);
        if (Kind == HongSwordMartial)
        {
            if (Age <= SwordDashLast)
                HongSwordWaveArt.DrawCharge(guard, Unit(Age / (float)SwordDashLast), Age, fade);
            return;
        }
        if (Kind == HongSwordMartialFollowup)
        {
            int swingAge = Age - SwordCutStart;
            if (swingAge is >= 0 and < SwordCutLength + 5)
            {
                float linger = 1f - Unit((Age - SwordCutEnd) / 6f);
                float side = Facing * owner.gravDir * (SwordCutDown ? -1f : 1f);
                HongSwordWaveArt.DrawSwordSlash(tip, angle, side, SwordCutReach,
                    Unit(swingAge / (float)(SwordCutLength - 1)), fade * linger);
            }
            return;
        }
        if (swordTapStart >= 0)
            return;

        int releaseAge = SwordWaveReleaseAge;
        int flashAge = SwordWaveFlashAge;
        if (flashAge is >= 0 and < SwordReleaseRecovery)
        {
            HongSwordWaveArt.DrawRelease(guard, Direction, flashAge / (float)SwordReleaseRecovery);
            return;
        }

        if (releaseAge >= 0 && (Kind == HongSwordSpecial || !Plantera))
            return;

        int chargeTicks = Kind == HongSwordSpecial ? SwordRelease : SwordChargeTicks;
        float charge = releaseAge < 0 ? 1f + releaseAge / (float)chargeTicks
            : (releaseAge - SwordVolleyRecoveryEnd) / (float)(chargeTicks - SwordVolleyRecoveryEnd);
        HongSwordWaveArt.DrawCharge(guard, Unit(charge), Age, fade);
    }

    private float SpearChargeProgress => Unit((Age - SpearReadyTicks) / (float)(SpearChargeTicks - SpearReadyTicks));

    private float SpearFrontArmAngle(Player owner, float angle) => SpearSpinAge > 0
        ? Forward.ToRotation() - .14f * Facing * owner.gravDir : angle;

    private void DrawHongSpear(Player owner, float angle, Color light, float fade)
    {
        if (owner.invis)
            return;

        float side = Facing * owner.gravDir;
        float front = Kind == HongSpearBasic ? SpearFrontArmAngle(owner, angle) : angle;
        Vector2 hand = owner.RotatedRelativePoint(owner.GetFrontHandPosition(FrontArmStretch,
            owner.gravDir * front - MathHelper.PiOver2));
        if (Kind == HongSpearBasic)
        {
            if (SpearSpinAge > 0)
            {
                HongSpearArt.DrawSpinRange(Pivot, SpearSpinRadius, SpearSpinAge, fade);
                HongSpearArt.DrawSpin(hand, angle, SpearSpinStep * side, SpearSpinAge, fade);
            }
            else if (Age > SpearReadyTicks)
                HongSpearArt.DrawCharge(hand, angle, SpearChargeProgress, Age, fade);
        }
        else if (Kind == HongSpearMartial && Age is >= SpearMartialHitTick and < SpearMartialHitTick + 14)
        {
            float progress = (Age - SpearMartialHitTick) / 14f;
            HongSpearArt.DrawMartialStrike(hand, angle, NamelessSpearMartialPath(), progress, Age, fade);
        }
        else if (Kind == HongSpearSpecial && Age is >= SpearDashFirstHit and < SpearDashLastHit + 6)
        {
            float ramp = Unit((Age - SpearDashFirstHit + 1f) / 3f);
            float settle = 1f - Unit((Age - SpearDashLastHit) / 6f);
            HongSpearArt.DrawSpecialThrust(hand, angle, Direction, Age - SpearDashFirstHit, ramp * settle, fade);
        }
        HongSpearArt.DrawHeld(hand, angle, side, light, fade);
    }

    private void DrawWeapon(float angle, Color light, float fade)
    {
        int release = CastTick;
        if ((Kind is DustUmbrellaBasic or DustUmbrellaSpecial) && Age >= release)
            return;

        int item = WeaponTexture();
        Main.instance.LoadItem(item);
        Texture2D sprite = TextureAssets.Item[item].Value;
        Vector2 direction = angle.ToRotationVector2();
        float impact = MathF.Sin(Unit((Age + 1f) / Duration) * MathF.PI);
        float reach = 12f + impact * 8f;
        Player owner = Main.player[OwnerId];
        Vector2 hand = owner.RotatedRelativePoint(owner.GetFrontHandPosition(FrontArmStretch,
            owner.gravDir * angle - MathHelper.PiOver2));
        if (Kind is LinFanBasic or LinFanMartial or LinFanSpecial or LinUmbrellaBasic or LinUmbrellaMartial or LinUmbrellaSpecial)
        {
            bool mirror = Facing * owner.gravDir < 0f;
            if (BasicMelee(owner) is MeleeHit hit)
            {
                float progress = Unit((Age - 5f) / 8f);
                Vector2 end = hit.Path.End;
                MartialTechniqueSprites.Draw(TechniqueSprite.LinWind, end, progress, new Vector2(64f, 48f),
                    (end - hit.Path.Origin).ToRotation(), Color.White * (.78f * fade * (1f - progress)),
                    new Vector2(46f / 64f, .5f), mirror);
            }
            var held = MartialTechniqueSprites.HeldItem(sprite, hand, angle, mirror, Color.Lerp(light, Color.White, .4f) * fade);
            if (Kind is LinFanBasic or LinFanMartial or LinFanSpecial)
            {
                // The upright fan has its wooden grip on the centerline, 37 pixels down the 50-pixel sprite.
                held.origin = new Vector2(sprite.Width * .5f, sprite.Height * (mirror ? .26f : .74f));
                held.rotation = angle + (mirror ? -MathHelper.PiOver2 : MathHelper.PiOver2);
            }
            Main.EntitySpriteDraw(held);
            return;
        }
        Vector2 center = Pivot + direction * reach;
        DustArt.Sprite(sprite, center, angle + MathHelper.PiOver2, .86f, Color.Lerp(light, Color.White, .4f) * fade);
    }

    private int WeaponTexture() => Kind switch
    {
        DustUmbrellaBasic or DustUmbrellaSpecial => ModContent.ItemType<SpringUmbrella>(),
        LinFanBasic or LinFanMartial or LinFanSpecial => ModContent.ItemType<LinFan>(),
        LinUmbrellaBasic or LinUmbrellaMartial or LinUmbrellaSpecial => ModContent.ItemType<LinUmbrella>(),
        YiFanBasic or YiFanMartial or YiFanSpecial => ModContent.ItemType<YiFan>(),
        YiDrumBasic or YiDrumMartial or YiDrumSpecial => ModContent.ItemType<YiDrum>(),
        _ => ModContent.ItemType<HongSpear>()
    };

    private static float Unit(float value) => MathHelper.Clamp(value, 0f, 1f);
}
