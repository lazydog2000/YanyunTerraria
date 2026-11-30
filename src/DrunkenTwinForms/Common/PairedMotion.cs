using System;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;

namespace DrunkenTwinForms.Common;

internal enum PairedInput : byte { Primary, Martial, Special }
internal enum PairedShape : byte { Sweep, Thrust, Burst, Guard, Rope, Companion }
internal enum PairedMove : byte
{
    YingCut, YingSequence, YingFinish, YingJab, YingSpin, YingSweep,
    TingJab, TingPursuit, TingWheel, TingHeavyCut, TingGuard, TingHeavyWheel,
    WeiCut, WeiGuard, WeiReprisal, WeiJab, WeiShout, WeiQuake,
    JunCut, JunSlide, JunCounter, JunHeavyCut, JunCleaver, JunSlam,
    FengCut, FengRush, FengFlurry, FengThrow, FengMark, FengRat,
    YuanJab, YuanApproach, YuanSlam, YuanThrow, YuanTether, YuanHawk
}

internal readonly record struct PairedMotion(PairedShape Shape, int Windup, int Interval, int Hits,
    int Recovery, float Reach, float Width, float Power, int Cooldown)
{
    internal int Duration => Windup + (Hits - 1) * Interval + Recovery;
    internal bool Charged => Windup >= 23;
    internal bool IsImpact(int age) => age >= Windup && age <= Duration - Recovery
        && (age - Windup) % Interval == 0;

    internal float EffectiveReach(int tier, bool empowered, PairedMove move) =>
        Reach * (tier >= DustTempering.PlanteraTier ? 1.15f : tier >= DustTempering.DungeonTier ? 1.08f : 1f)
        * (empowered && move is PairedMove.YuanSlam or PairedMove.JunSlam or PairedMove.WeiQuake ? 1.25f : 1f);

    internal static PairedMotion For(PairedMove move, bool fervor = false)
    {
        const PairedShape sweep = PairedShape.Sweep;
        const PairedShape thrust = PairedShape.Thrust;
        const PairedShape burst = PairedShape.Burst;
        const PairedShape guard = PairedShape.Guard;
        const PairedShape rope = PairedShape.Rope;
        const PairedShape companion = PairedShape.Companion;

        return move switch
        {
            PairedMove.YingCut       => new(sweep,  6, 1, 1,  9,  58, 20, 1.00f,   0),
            PairedMove.YingSequence  => new(sweep,  8, 8, 2, 11,  74, 24,  .83f, 100),
            PairedMove.YingFinish    => new(thrust,13, 1, 1, 13, 108, 30, 1.70f, 170),
            PairedMove.YingJab       => new(thrust, 7, 1, 1, 10,  96, 18, 1.02f,   0),
            PairedMove.YingSpin      => new(burst,  7, 8, 3, 10,  76,  0,  .62f, 118),
            PairedMove.YingSweep     => new(sweep, 12, 1, 1, 14, 112, 28, 1.72f, 150),
            PairedMove.TingJab       => new(thrust, 6, 1, 1, 10,  98, 18, 1.00f,   0),
            PairedMove.TingPursuit   => new(thrust,10, 1, 1, 11, 184, 20, 1.38f, 105),
            PairedMove.TingWheel     => new(sweep,  9, 9, 2, 10, 103, 26,  .94f, 155),
            PairedMove.TingHeavyCut  => new(sweep, 10, 1, 1, 12,  86, 25, 1.18f,   0),
            PairedMove.TingGuard     => new(guard,19, 1, 1, 12,  96, 28, 1.42f, 130),
            PairedMove.TingHeavyWheel=> new(burst, 23, 1, 1, 17, 115,  0, 2.24f, 185),
            PairedMove.WeiCut        => new(sweep, 10, 1, 1, 12,  72, 24, 1.08f,   0),
            PairedMove.WeiGuard      => new(guard,16, 1, 1, 10,  72, 27, 1.00f, 142),
            PairedMove.WeiReprisal   => new(sweep, 25, 1, 1, 15, 105, 32, 2.00f, 173),
            PairedMove.WeiJab        => new(thrust, 8, 1, 1, 10, 101, 19, 1.00f,   0),
            PairedMove.WeiShout      => new(burst, 11, 1, 1, 14, 127,  0,  .84f, 165),
            PairedMove.WeiQuake      => new(burst, 16, 1, 1, 16,  87,  0, 1.63f, 174),
            PairedMove.JunCut        => new(sweep,  7, 1, 1, 10,  65, 20, 1.05f,   0),
            PairedMove.JunSlide      => new(sweep,  9, 1, 1, 12,  77, 27, 1.37f,  94),
            PairedMove.JunCounter    => new(thrust, 8, 1, 1, 12, 111, 29, 1.76f, 135),
            PairedMove.JunHeavyCut   => new(sweep, 12, 1, 1, 12,  78, 27, 1.12f,   0),
            PairedMove.JunCleaver    => new(sweep, 14, 1, 1, 15, 109, 34, 1.65f, 115),
            PairedMove.JunSlam       => new(burst, 31, 1, 1, 18,  83,  0, 2.10f, 190),
            PairedMove.FengCut when fervor
                                     => new(sweep,  4, 5, 2,  6,  58, 21,  .77f,   0),
            PairedMove.FengCut       => new(sweep,  5, 7, 2,  8,  54, 18,  .66f,   0),
            PairedMove.FengRush      => new(thrust, 7, 8, 2,  9,  81, 24,  .86f,  99),
            PairedMove.FengFlurry when fervor
                                     => new(sweep,  5, 6, 3, 10,  83, 27,  .99f, 145),
            PairedMove.FengFlurry    => new(sweep,  7, 7, 2, 10,  69, 24,  .85f, 145),
            PairedMove.FengThrow     => new(rope,   8, 1, 1, 11, 147, 15,  .92f,   0),
            PairedMove.FengMark      => new(rope,  10, 1, 1, 13, 201, 21, 1.18f, 110),
            PairedMove.FengRat       => new(companion, 13, 1, 1, 12, 240, 30, 1.42f, 158),
            PairedMove.YuanJab       => new(thrust, 7, 1, 1,  9,  52, 23, 1.10f,   0),
            PairedMove.YuanApproach  => new(companion, 11, 1, 1, 13, 218, 42, 1.43f, 110),
            PairedMove.YuanSlam      => new(burst, 27, 1, 1, 16,  77,  0, 2.05f, 178),
            PairedMove.YuanThrow     => new(rope,   8, 1, 1, 11, 151, 17,  .93f,   0),
            PairedMove.YuanTether    => new(rope,  10, 1, 1, 14, 214, 22, 1.11f, 113),
            PairedMove.YuanHawk      => new(companion, 15, 1, 1, 14, 241, 38, 1.53f, 157),
            _ => throw new ArgumentOutOfRangeException(nameof(move))
        };
    }

    internal static PairedMove Select(MartialWeaponKind weapon, PairedInput input, bool heavy)
    {
        PairedMove primary = weapon switch
        {
            MartialWeaponKind.YingSword => PairedMove.YingCut,
            MartialWeaponKind.YingSpear => PairedMove.YingJab,
            MartialWeaponKind.TingSpear => heavy ? PairedMove.TingHeavyCut : PairedMove.TingJab,
            MartialWeaponKind.WeiGreatblade => PairedMove.WeiCut,
            MartialWeaponKind.WeiSpear => PairedMove.WeiJab,
            MartialWeaponKind.JunSabre => PairedMove.JunCut,
            MartialWeaponKind.JunGreatblade => PairedMove.JunHeavyCut,
            MartialWeaponKind.FengBlades => PairedMove.FengCut,
            MartialWeaponKind.FengDart => PairedMove.FengThrow,
            MartialWeaponKind.YuanGauntlets => PairedMove.YuanJab,
            MartialWeaponKind.YuanDart => PairedMove.YuanThrow,
            _ => throw new ArgumentOutOfRangeException(nameof(weapon))
        };
        return primary + (byte)input;
    }
}
