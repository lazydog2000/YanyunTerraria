using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using static DrunkenTwinForms.Content.Projectiles.MartialTechniqueKind;

namespace DrunkenTwinForms.Content.Projectiles;

public enum MartialTechniqueKind : byte
{
    ZunKnucklesBasic, ZunKnucklesMartial, ZunKnucklesSpecial, ZunKnucklesEmpowered,
    ZunBladesBasic, ZunBladesMartial, ZunBladesSpecial, ZunBladesEmpowered,
    DustUmbrellaBasic, DustUmbrellaMartial, DustUmbrellaSpecial,
    DustDartBasic, DustDartMartial, DustDartSpecial,
    LinFanBasic, LinFanMartial, LinFanSpecial,
    LinUmbrellaBasic, LinUmbrellaMartial, LinUmbrellaSpecial,
    YuFanBasic, YuFanMartial, YuFanSpecial,
    YuUmbrellaBasic, YuUmbrellaMartial, YuUmbrellaSpecial,
    YiFanBasic, YiFanMartial, YiFanSpecial,
    YiDrumBasic, YiDrumMartial, YiDrumSpecial,
    HongSwordBasic, HongSwordMartial, HongSwordSpecial,
    HongSpearBasic, HongSpearMartial, HongSpearSpecial,
    Parry
}

public sealed partial class MartialTechnique : ModProjectile
{
    private const int FistFirst = 3;
    private const int FistSpacing = 7;
    internal const float FinisherTigerScale = 2.10f;
    private const int BladeDrink = 15;
    internal const int ZunBladeFrontCutStart = 6;
    internal const int ZunBladeFrontCutEnd = 10;
    internal const int ZunBladeFrontRecoveryEnd = 14;
    internal const int ZunBladeRearWindupStart = 10;
    internal const int ZunBladeRearCutStart = 14;
    internal const int ZunBladeRearCutEnd = 18;
    internal const int ZunBladeRearRecoveryEnd = 24;
    internal const int ZunBladeBasicDuration = 25;
    internal const float BladeDiveRange = 560f;
    internal const float BladeDiveSpeed = 17f;
    private const int BladeDiveRiseTicks = 7;
    private const int BladeDiveLaunchAge = BladeDrink + 1;
    private const int BladeDiveDashAge = BladeDrink + BladeDiveRiseTicks + 1;
    private const int DartPull = 11;
    private const int DartFollowUp = 16;
    private const float DartPullHalfAngle = MathHelper.Pi * .4f;
    private const int SwordRelease = 18;
    private const int SpearWind = 17;
    private const int SupportRelease = 9;
    private const int DustUmbrellaQuickRelease = 4;
    private const int DustUmbrellaRelease = 8;

    private readonly HashSet<int> struck = new();
    private MartialAttack attack;
    private Vector2 target;
    private int hitPhase = -1;
    private int lastTarget = -1;
    private bool opportunityGranted;
    private bool zunSnakeMarkGranted;
    private bool diveFinished;

    public override string Texture => "DrunkenTwinForms/Assets/DustDart";
    public int OwnerId => (int)Projectile.ai[0];
    public MartialTechniqueKind Kind => (MartialTechniqueKind)(int)Projectile.ai[1];
    public int Age { get; private set; }
    public int Tier => (int)Projectile.ai[2] / 2;
    public Vector2 Direction => Projectile.velocity;
    public float TigerHeadScale
    {
        get
        {
            if (Kind != ZunKnucklesEmpowered || Age < FirstPunch)
                return 0f;

            PunchAge(out int phase);
            return phase switch
            {
                0 => .80f,
                1 => 1.15f,
                2 => 1.60f,
                _ => FinisherTigerScale
            };
        }
    }

    private int Facing => ((int)Projectile.ai[2] & 1) == 0 ? 1 : -1;
    private Vector2 Forward => Vector2.UnitX * Facing;
    private bool Dungeon => Tier >= DustTempering.DungeonTier;
    private bool Plantera => Tier >= DustTempering.PlanteraTier;
    private bool Empowered => IsEmpowered(Kind);
    private int DrinkTicks => Kind is ZunKnucklesSpecial or ZunKnucklesEmpowered ? Dungeon ? 11 : 18
        : Kind is ZunBladesSpecial or ZunBladesEmpowered ? BladeDrink : 0;
    private bool Drinking => Age < DrinkTicks;
    private int FistCount => Kind == ZunKnucklesEmpowered ? 4 : 3;
    private int FirstPunch => Kind == ZunKnucklesBasic ? 5 : DrinkTicks + FistFirst;
    private int LastPunch => FirstPunch + (FistCount - 1) * FistSpacing;
    private int CastTick => Kind switch
    {
        DustUmbrellaBasic => DustUmbrellaQuickRelease,
        DustUmbrellaSpecial => DustUmbrellaRelease,
        _ => SupportRelease
    };
    private float PullRadius => Dungeon ? 236f : 170f;
    private Vector2 Pivot => Projectile.Center;

    public int Duration => Kind switch
    {
        ZunKnucklesBasic => 15,
        ZunBladesBasic => ZunBladeBasicDuration,
        HongSwordBasic => 17,
        DustDartBasic or HongSpearBasic => 19,
        ZunKnucklesMartial => 22,
        ZunKnucklesSpecial => DrinkTicks + 28,
        ZunKnucklesEmpowered => DrinkTicks + 36,
        ZunBladesMartial => 33,
        ZunBladesSpecial => 35,
        ZunBladesEmpowered => 76,
        DustUmbrellaBasic => 12,
        DustUmbrellaMartial => 25,
        DustUmbrellaSpecial => 22,
        DustDartMartial => 26,
        DustDartSpecial => Plantera ? 33 : 23,
        HongSwordMartial or HongSpearMartial => 23,
        HongSwordSpecial => 29,
        HongSpearSpecial => 27,
        Parry => 21,
        _ => IsSupport(Kind) ? 24 : 16
    };

    private static (MartialTechniqueKind Basic, MartialTechniqueKind Martial, MartialTechniqueKind Special)
        Techniques(MartialWeaponKind weapon) => weapon switch
    {
        MartialWeaponKind.ZunKnuckles => (ZunKnucklesBasic, ZunKnucklesMartial, ZunKnucklesSpecial),
        MartialWeaponKind.ZunBlades => (ZunBladesBasic, ZunBladesMartial, ZunBladesSpecial),
        MartialWeaponKind.DustUmbrella => (DustUmbrellaBasic, DustUmbrellaMartial, DustUmbrellaSpecial),
        MartialWeaponKind.DustDart => (DustDartBasic, DustDartMartial, DustDartSpecial),
        MartialWeaponKind.LinFan => (LinFanBasic, LinFanMartial, LinFanSpecial),
        MartialWeaponKind.LinUmbrella => (LinUmbrellaBasic, LinUmbrellaMartial, LinUmbrellaSpecial),
        MartialWeaponKind.YuFan => (YuFanBasic, YuFanMartial, YuFanSpecial),
        MartialWeaponKind.YuUmbrella => (YuUmbrellaBasic, YuUmbrellaMartial, YuUmbrellaSpecial),
        MartialWeaponKind.YiFan => (YiFanBasic, YiFanMartial, YiFanSpecial),
        MartialWeaponKind.YiDrum => (YiDrumBasic, YiDrumMartial, YiDrumSpecial),
        MartialWeaponKind.HongSword => (HongSwordBasic, HongSwordMartial, HongSwordSpecial),
        MartialWeaponKind.HongSpear => (HongSpearBasic, HongSpearMartial, HongSpearSpecial),
        _ => throw new ArgumentOutOfRangeException(nameof(weapon))
    };

    internal static MartialTechniqueKind Basic(MartialWeaponKind weapon) => Techniques(weapon).Basic;
    internal static MartialTechniqueKind Martial(MartialWeaponKind weapon) => Techniques(weapon).Martial;
    internal static MartialTechniqueKind Special(MartialWeaponKind weapon, bool empowered) => (weapon, empowered) switch
    {
        (MartialWeaponKind.ZunKnuckles, true) => ZunKnucklesEmpowered,
        (MartialWeaponKind.ZunBlades, true) => ZunBladesEmpowered,
        _ => Techniques(weapon).Special
    };

    internal static int MartialCooldown(MartialTechniqueKind kind) => kind switch
    {
        ZunKnucklesMartial => 120,
        ZunBladesMartial or DustDartMartial => 135,
        DustUmbrellaMartial or HongSwordMartial => 125,
        HongSpearMartial => 115,
        _ => 180
    };

    internal static int SpecialCooldown(MartialTechniqueKind kind) => kind switch
    {
        DustUmbrellaSpecial => 0,
        ZunKnucklesSpecial or ZunKnucklesEmpowered => 195,
        ZunBladesSpecial or ZunBladesEmpowered => 215,
        DustDartSpecial => 220,
        HongSwordSpecial => 195,
        HongSpearSpecial => 205,
        _ => 240
    };

    private static bool IsEmpowered(MartialTechniqueKind kind) => kind is ZunKnucklesEmpowered or ZunBladesEmpowered;

    private static bool IsSupport(MartialTechniqueKind kind) => kind is DustUmbrellaBasic or DustUmbrellaSpecial
        or LinFanMartial or LinFanSpecial or LinUmbrellaMartial or LinUmbrellaSpecial
        or YuFanMartial or YuFanSpecial or YuUmbrellaMartial or YuUmbrellaSpecial
        or YiFanMartial or YiFanSpecial or YiDrumMartial or YiDrumSpecial;

    internal static MartialTechnique Spawn(IEntitySource source, Player owner, Vector2 center, Vector2 direction,
        MartialTechniqueKind kind, MartialAttack attack, Vector2 target, bool empowered)
    {
        if (!MartialCombatMath.Authority || attack.Damage <= 0 || empowered != IsEmpowered(kind))
            return null;

        Vector2 aim = direction.SafeNormalize(Vector2.UnitX * owner.direction);
        bool facingLeft = MathF.Abs(aim.X) > .08f ? aim.X < 0f : owner.direction < 0;
        // The service owns the visual projectile. ai[0] identifies the player credited with its hits.
        int index = Projectile.NewProjectile(source, center, aim, ModContent.ProjectileType<MartialTechnique>(),
            0, 0f, Main.myPlayer, owner.whoAmI, (int)kind, attack.Tier * 2 + (facingLeft ? 1 : 0));
        if ((uint)index >= Main.maxProjectiles || Main.projectile[index].ModProjectile is not MartialTechnique technique)
            return null;

        technique.attack = attack;
        if (kind == ZunBladesEmpowered)
        {
            Vector2 offset = target - owner.Center;
            float distance = offset.Length();
            if (distance > BladeDiveRange)
                target = owner.Center + offset * (BladeDiveRange / distance);
            technique.target = MartialCombatMath.KeepInWorld(target);
        }
        else
            technique.target = target;
        return technique;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.timeLeft = 100;
        Projectile.friendly = Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.hide = true;
        Projectile.noEnchantmentVisuals = true;
    }

    public override bool ShouldUpdatePosition() => false;

    public override bool? CanDamage() => false;

    public override void SendExtraAI(BinaryWriter writer) => writer.Write((byte)Age);

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        int age = reader.ReadByte();
        if (!MartialCombatMath.Authority)
            Age = age;
    }

    public override void AI()
    {
        if ((uint)OwnerId >= Main.maxPlayers || !MartialCombatMath.Available(Main.player[OwnerId]))
        {
            Projectile.Kill();
            return;
        }

        Player owner = Main.player[OwnerId];
        if (Age >= Duration)
        {
            if (Kind == ZunBladesEmpowered && MartialCombatMath.Authority && !diveFinished)
                FinishBladeDive(owner, owner.Center);
            Projectile.Kill();
            return;
        }

        if (MartialCombatMath.Authority && (Projectile.owner != Main.myPlayer || attack.Damage <= 0
            || owner.CCed || owner.noItems))
        {
            Projectile.Kill();
            return;
        }

        Age++;
        Projectile.Center = owner.MountedCenter - Vector2.UnitY * (3f * owner.gravDir);
        if (Kind != Parry)
            owner.ChangeDir(Facing);

        if (MartialCombatMath.Authority)
            Execute(owner);
        if (!Main.dedServ)
            Animate(owner);
    }

    private void Execute(Player owner)
    {
        switch (Kind)
        {
            case ZunKnucklesMartial:
                Drive(owner, Facing, 7.6f, 4, 11);
                Thrust(owner, 8, 11, Forward, 59f, 26f, 1.35f, 1.15f);
                break;
            case ZunKnucklesSpecial:
            case ZunKnucklesEmpowered:
                PunchSequence(owner);
                break;
            case ZunBladesMartial:
                RiseAndFall(owner);
                break;
            case ZunBladesSpecial:
                BladeSequence(owner);
                break;
            case ZunBladesEmpowered:
                BladeDive(owner);
                break;
            case DustUmbrellaMartial:
                if (Age is >= 7 and <= 15)
                    Strike(owner, new HitPath(Pivot, Pivot, Pivot, 106f, Radial: true), 1.22f, .85f);
                break;
            case DustDartMartial:
                Sweep(owner, 6, 17, Direction, -1.25f, 1.25f, 174f, 20f, 1.26f);
                break;
            case DustDartSpecial:
                if (Age == DartPull)
                    PullEnemies(owner);
                if (Plantera)
                    Sweep(owner, DartFollowUp, 24, Forward, -1.3f, 1.3f, 155f, 24f, 1.34f);
                break;
            case HongSwordMartial:
                Sweep(owner, 7, 13, Forward, .52f, -1.14f, 105f, 24f, 1.35f);
                break;
            case HongSwordSpecial:
                if (Age == SwordRelease)
                    Launch(owner, MartialTrailKind.HongSwordWave, Direction);
                break;
            case HongSpearMartial:
                Thrust(owner, 8, 12, Direction, 148f, 19f, 1.42f, 1.15f);
                break;
            case HongSpearSpecial:
                Drive(owner, -Facing, Dungeon ? 11.8f : 7.6f, 4, Dungeon ? 14 : 11);
                Sweep(owner, 7, 15, Forward, -1.03f, 1.03f, 157f, 24f, 1.12f, knockback: 0f, push: true);
                if (Plantera && Age == SpearWind)
                    Launch(owner, MartialTrailKind.HongSpearWind, Forward);
                break;
            case Parry:
                break;
            default:
                if (IsSupport(Kind))
                {
                    if (Age == CastTick)
                        MartialSupport.Execute(Kind, owner, Direction, target, attack, Projectile.GetSource_FromThis());
                }
                else
                    Primary(owner);
                break;
        }
    }

    private void Primary(Player owner)
    {
        switch (Kind)
        {
            case ZunKnucklesBasic:
                Thrust(owner, 5, 8, Direction, 53f, 20f, 1f, 1f);
                break;
            case ZunBladesBasic:
                Sweep(owner, ZunBladeFrontCutStart, ZunBladeFrontCutEnd, Direction, -.82f, .68f,
                    78f, 21f, .60f, phase: 0, knockback: .72f);
                Sweep(owner, ZunBladeRearCutStart, ZunBladeRearCutEnd, Direction, .72f, -.62f,
                    61f, 18f, .40f, phase: 1, knockback: .78f);
                break;
            case DustDartBasic:
                Sweep(owner, 6, 12, Direction, -.88f, .88f, 112f, 17f, 1f);
                break;
            case LinUmbrellaBasic or YuUmbrellaBasic:
                Sweep(owner, 5, 10, Direction, -1.02f, .91f, 77f, 24f, 1f);
                break;
            case LinFanBasic or YuFanBasic or YiFanBasic:
                Sweep(owner, 5, 10, Direction, -.93f, .84f, 70f, 22f, 1f);
                break;
            case YiDrumBasic:
                Thrust(owner, 5, 8, Direction, 58f, 25f, 1f, .85f);
                break;
            case HongSwordBasic:
                Sweep(owner, 5, 11, Direction, -.96f, .91f, 83f, 21f, 1f);
                break;
            case HongSpearBasic:
                Thrust(owner, 6, 10, Direction, 109f, 16f, 1f, .9f);
                break;
        }
    }

    private void PunchSequence(Player owner)
    {
        int punchAge = PunchAge(out int phase);
        bool final = phase == FistCount - 1;
        if (Empowered && final)
        {
            if (punchAge == 0)
                FireTiger(owner);
            if (Plantera && Age == LastPunch + 3)
                CallFalcon(owner);
        }
        else if (punchAge is >= 0 and <= 2)
        {
            float power = final ? 1.13f : Empowered ? .75f : .67f;
            Vector2 direction = Direction.RotatedBy(PunchOffset(owner, phase));
            float reach = final ? 78f : 62f;
            Strike(owner, Line(direction, reach, final ? 29f : 21f), power, final ? 1.1f : .18f, phase);
        }
    }

    private int PunchAge(out int phase)
    {
        int elapsed = Age - FirstPunch;
        phase = Kind == ZunKnucklesBasic ? 0 : Math.Clamp(elapsed / FistSpacing, 0, FistCount - 1);
        return elapsed - phase * FistSpacing;
    }

    private static Vector2 PunchHand(Player owner, float angle)
    {
        Vector2 hand = owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,
            owner.gravDir * angle - MathHelper.PiOver2);
        return owner.RotatedRelativePoint(hand);
    }

    private void FireTiger(Player owner)
    {
        Vector2 hand = PunchHand(owner, Direction.ToRotation());
        // A hand showing inside a tile must never place the attack past that tile.
        if (!MartialCombatMath.Finite(hand) || !Collision.CanHitLine(Pivot, 1, 1, hand, 1, 1))
            hand = Pivot;

        MartialTrail.Spawn(Projectile.GetSource_FromThis(), owner, hand, Direction, MartialTrailKind.ZunTigerHead, attack);
    }

    private float PunchOffset(Player owner, int phase) => phase == FistCount - 1 ? 0f
        : ((phase & 1) == 0 ? -.11f : .15f) * Facing * owner.gravDir;

    private void RiseAndFall(Player owner)
    {
        if (Age == 4)
            Move(owner, new Vector2(owner.velocity.X, -7.1f * owner.gravDir));
        if (Age == 16)
            Move(owner, new Vector2(3.4f * Facing, 10.4f * owner.gravDir));

        Sweep(owner, 7, 12, Forward, .36f, -1.12f, 87f, 25f, .94f, phase: 0);
        Sweep(owner, 20, 26, Forward, -.74f, 1.1f, 99f, 28f, 1.45f, phase: 1, knockback: 1.22f);
    }

    private void BladeSequence(Player owner)
    {
        Drive(owner, Facing, Dungeon ? 13.6f : 9.8f, 16, Dungeon ? 25 : 22, brakeNearEnemy: true);
        Sweep(owner, 19, 25, Forward, -.72f, .54f, 91f, 27f, 1.10f, phase: 0, knockback: 1.05f);
        Sweep(owner, 28, 31, Forward, .76f, -.58f, 69f, 22f, .50f, phase: 1, knockback: .86f);
    }

    private void BladeDive(Player owner)
    {
        if (diveFinished)
        {
            Move(owner, Vector2.Zero);
            return;
        }

        if (Age < BladeDiveLaunchAge)
        {
            Move(owner, Vector2.Zero);
            return;
        }

        if (Age == BladeDiveLaunchAge)
        {
            Move(owner, new Vector2(owner.velocity.X * .35f, -8.8f * owner.gravDir));
            return;
        }

        if (Age < BladeDiveDashAge)
        {
            Move(owner, new Vector2(0f, -7.5f * owner.gravDir));
            return;
        }

        Vector2 displacement = target - owner.Center;
        float distance = displacement.Length();
        Vector2 direction = displacement.SafeNormalize(Direction);
        Vector2 desired = direction * Math.Min(BladeDiveSpeed, distance);
        Vector2 safe = Collision.TileCollision(owner.position, desired, owner.width, owner.height,
            gravDir: (int)owner.gravDir);
        if (Vector2.DistanceSquared(Projectile.velocity, direction) > .0025f)
        {
            Projectile.velocity = direction;
            Projectile.netUpdate = true;
        }

        StrikeDivePath(owner, safe);
        bool obstructed = Vector2.DistanceSquared(safe, desired) > .25f;
        if (obstructed || distance <= BladeDiveSpeed)
        {
            owner.position += safe;
            owner.GetModPlayer<MartialCombatPlayer>().SyncPositionAndStop();
            Vector2 impact = owner.Center;
            if (obstructed)
            {
                Vector2 blocked = desired - safe;
                if (blocked.LengthSquared() > .01f)
                    impact -= blocked.SafeNormalize(Vector2.Zero) * 5f;
            }
            else if (Grounded(owner))
                impact = owner.Center + new Vector2(0f, (owner.height * .5f - 5f) * owner.gravDir);

            FinishBladeDive(owner, MartialCombatMath.KeepInWorld(impact));
            return;
        }

        Move(owner, safe);
    }

    private void StrikeDivePath(Player owner, Vector2 displacement)
    {
        if (displacement.LengthSquared() < .01f)
            return;

        Strike(owner, new HitPath(Pivot, Pivot + displacement, Pivot + displacement, 24f),
            .56f, .88f, phase: 2);
    }

    private void FinishBladeDive(Player owner, Vector2 impact)
    {
        if (diveFinished)
            return;

        diveFinished = true;
        Move(owner, Vector2.Zero);
        int index = Projectile.NewProjectile(Projectile.GetSource_FromThis(), impact,
            Projectile.velocity.SafeNormalize(Forward), ModContent.ProjectileType<CrescentDiveImpact>(),
            attack.Damage, attack.Knockback, Main.myPlayer, owner.whoAmI, owner.gravDir < 0f ? 1f : 0f,
            attack.Crit);
        if ((uint)index < Main.maxProjectiles)
            Main.projectile[index].netUpdate = true;

        if (Plantera)
            MartialTrail.Spawn(Projectile.GetSource_FromThis(), owner, impact,
                Projectile.velocity.SafeNormalize(Forward), MartialTrailKind.ZunBladeWave, attack);

        owner.GetModPlayer<MartialCombatPlayer>().CompleteEmpoweredBladeDive();
        Projectile.netUpdate = true;
        Projectile.Kill();
    }

    private static bool Grounded(Player owner)
    {
        Vector2 probe = new(0f, owner.gravDir);
        Vector2 result = Collision.TileCollision(owner.position, probe, owner.width, owner.height,
            fallThrough: false, fall2: false, gravDir: (int)owner.gravDir);
        return result.Y * owner.gravDir <= 0f;
    }

    private void PullEnemies(Player owner)
    {
        float radius = PullRadius;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            Vector2 offset = npc.Center - Pivot;
            if (!MartialCombatMath.CanControl(npc) || Vector2.Dot(offset, Forward) <= offset.Length() * MathF.Cos(DartPullHalfAngle)
                || !MartialCombatMath.Near(Pivot, radius, npc.Hitbox)
                || !MartialCombatMath.Visible(Pivot, npc))
                continue;

            float height = npc.noGravity || owner.gravDir < 0f ? Pivot.Y : owner.Bottom.Y - npc.height * .5f;
            Vector2 destination = new(Pivot.X + Facing * (57f + npc.whoAmI % 4 * 4f), height);
            MartialCombatMath.Pull(npc, destination);
        }
    }

    private void Drive(Player owner, int direction, float speed, int first, int last, bool brakeNearEnemy = false)
    {
        if (Age >= first && Age <= last)
        {
            if (brakeNearEnemy)
                speed = BladeApproachSpeed(speed);
            Move(owner, new Vector2(direction * speed, owner.velocity.Y));
        }
        else if (Age == last + 1 && owner.velocity.X * direction > 0f)
            Move(owner, new Vector2(owner.velocity.X * .35f, owner.velocity.Y));
    }

    private float BladeApproachSpeed(float speed)
    {
        const float strikingGap = 30f;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            Vector2 offset = npc.Center - Pivot;
            float gap = offset.X * Facing;
            if (gap >= -15f && gap < strikingGap + speed && MathF.Abs(offset.Y) < 40f + npc.height * .5f
                && MartialCombatMath.CanAutoTarget(npc) && MartialCombatMath.Visible(Pivot, npc))
                speed = Math.Max(0f, gap - strikingGap);
        }

        return speed;
    }

    private static void Move(Player owner, Vector2 velocity)
    {
        if (Vector2.DistanceSquared(owner.velocity, velocity) > .01f)
            owner.GetModPlayer<MartialCombatPlayer>().SetVelocity(velocity);
    }

    private void CallFalcon(Player owner)
    {
        Vector2 origin = Pivot - new Vector2(9f * Facing, 16f * owner.gravDir);
        if (!Collision.CanHitLine(Pivot, 1, 1, origin, 1, 1))
            origin = Pivot;

        NPC enemy = (uint)lastTarget < Main.maxNPCs ? Main.npc[lastTarget] : null;
        if (enemy == null || !MartialCombatMath.CanAutoTarget(enemy) || !MartialCombatMath.Visible(origin, enemy))
        {
            Vector2 ahead = Pivot + Direction * 163f;
            enemy = MartialCombatMath.NearestEnemy(origin, 320f, ahead, 195f);
        }

        Vector2 direction = enemy == null ? Direction : (enemy.Center - origin).SafeNormalize(Direction);
        MartialTrail.Spawn(Projectile.GetSource_FromThis(), owner, origin, direction, MartialTrailKind.ZunFalcon,
            attack, enemy?.whoAmI ?? -1);
    }

    private void Launch(Player owner, MartialTrailKind kind, Vector2 direction) =>
        MartialTrail.Spawn(Projectile.GetSource_FromThis(), owner, Pivot, direction, kind, attack);

    private readonly record struct HitPath(Vector2 Origin, Vector2 End, Vector2 EarlierEnd, float Width, bool Radial = false)
    {
        internal bool Intersects(Rectangle hitbox) => Radial ? MartialCombatMath.Near(Origin, Width, hitbox)
            : MartialCombatMath.Along(Origin, End, Width, hitbox)
                || (EarlierEnd != End && (MartialCombatMath.Along(Origin, EarlierEnd, Width, hitbox)
                    || MartialCombatMath.Along(EarlierEnd, End, Width, hitbox)));
    }

    private HitPath Line(Vector2 direction, float reach, float width)
    {
        Vector2 tip = Pivot + direction * reach;
        return new HitPath(Pivot, tip, tip, width);
    }

    private void Thrust(Player owner, int first, int last, Vector2 direction, float reach, float width,
        float power, float knockback)
    {
        if (Age >= first && Age <= last)
            Strike(owner, Line(direction, reach, width), power, knockback);
    }

    private void Sweep(Player owner, int first, int last, Vector2 direction, float startAngle, float endAngle,
        float reach, float width, float power, int phase = 0, float knockback = .85f, bool push = false)
    {
        if (Age < first || Age > last)
            return;

        float now = SwingAngle(owner, Age, first, last, direction, startAngle, endAngle);
        float previous = SwingAngle(owner, Age - 1, first, last, direction, startAngle, endAngle);
        Strike(owner, new HitPath(Pivot, Pivot + now.ToRotationVector2() * reach,
            Pivot + previous.ToRotationVector2() * reach, width), power, knockback, phase, push);
    }

    private float SwingAngle(Player owner, int age, int first, int last, Vector2 direction,
        float startAngle, float endAngle)
    {
        float progress = MathHelper.Clamp((age - first) / (float)(last - first), 0f, 1f);
        return direction.ToRotation() + MathHelper.Lerp(startAngle, endAngle, progress) * Facing * owner.gravDir;
    }

    private void Strike(Player owner, HitPath path, float power, float knockback, int phase = 0, bool push = false)
    {
        if (hitPhase != phase)
        {
            hitPhase = phase;
            struck.Clear();
        }

        NPC bladeMarkCandidate = null;
        float bladeMarkDistance = float.PositiveInfinity;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc) || !path.Intersects(npc.Hitbox))
                continue;
            int root = MartialCombatMath.Root(npc).whoAmI;
            if (struck.Contains(root) || !MartialCombatMath.Visible(path.Origin, npc)
                || !MartialCombatMath.Strike(owner, npc, path.Origin, attack, power, knockback))
                continue;

            struck.Add(root);
            lastTarget = npc.whoAmI;
            if (push)
                MartialCombatMath.Push(npc, path.Origin, 10.5f);

            MartialCombatPlayer combat = owner.GetModPlayer<MartialCombatPlayer>();
            if (Kind == ZunBladesEmpowered && phase == 2
                && combat.TryConsumeZunSnakeMark(npc, out NPC markedTarget, out ulong markToken))
                ZunSnakeStrike.Spawn(Projectile.GetSource_FromThis(), owner, markedTarget, markToken, attack);

            if (!zunSnakeMarkGranted && Kind == ZunBladesMartial && MartialCombatMath.CanStrike(npc))
            {
                float distance = Vector2.DistanceSquared(npc.Center, target);
                if (distance < bladeMarkDistance)
                {
                    bladeMarkCandidate = npc;
                    bladeMarkDistance = distance;
                }
            }
            if (!opportunityGranted && Kind is ZunKnucklesMartial or ZunBladesMartial)
            {
                opportunityGranted = true;
                combat.GrantZunOpportunity();
            }
        }

        if (!zunSnakeMarkGranted && Kind == ZunBladesMartial && bladeMarkCandidate != null
            && MartialCombatMath.CanStrike(bladeMarkCandidate))
        {
            zunSnakeMarkGranted = true;
            MartialCombatPlayer combat = owner.GetModPlayer<MartialCombatPlayer>();
            combat.ApplyZunSnakeMark(bladeMarkCandidate);
        }
    }
}
