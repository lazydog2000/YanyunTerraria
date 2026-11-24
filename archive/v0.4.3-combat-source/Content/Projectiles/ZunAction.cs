using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class ZunAction : ModProjectile
{
    internal const int SlotFactor = 32;
    internal const int BladeFlag = 16;
    internal const int SkillDrink = 1;
    internal const int PerfectDrink = 2;
    private const int BladeHoldDuration = 90;
    private const int SipInterval = 15;
    private const int AirSlashFirst = 29;
    private const int AirSlashSpacing = 6;
    private const int AirSlashCount = 8;
    private const int FinisherEndStrike = 82;

    private static readonly int[] LightStrikes = { 5 };
    private static readonly int[] ShoulderStrikes = { 7 };
    private static readonly int[] DrunkShoulderStrikes = { 6, 14 };
    private static readonly int[] KickStrikes = { 7, 16 };
    private static readonly int[] DrunkKickStrikes = { 5, 12, 19, 26 };
    private static readonly int[] LieStrikes = { 6 };
    private static readonly int[] PointStrikes = { 8 };
    private static readonly int[] FloorStrikes = { 4, 11, 18, 25 };
    private static readonly int[] DragonStrikes = { 7 };
    private static readonly int[] BladeStrikes = { 7, 19, 31, 43, 55, 67, 79, 88 };
    private static readonly int[] DrunkBladeStrikes = { 7, 17, 29, 39, 48, 56, 63, 69, 75, 81, 87 };
    private static readonly int[] FastBladeStrikes = { 7, 15, 25, 34, 42, 49, 55, 60, 65, 70, 75, 80, 85 };
    private static readonly int[] RiseStrikes = { 5, 12 };
    private static readonly int[] AdvanceStrikes = { 9, 16 };
    private static readonly int[] RushStrikes = { 6, 12 };
    private static readonly int[] FinisherStrikes = { 20, FinisherEndStrike };

    private Item sourceItem;
    private int recoveryStart = -1;
    private int landedTick = -1;
    private int strikeTick = -1;
    private int strikeIndex = -1;
    private int lastSoundStrike = -1;
    private int finisherTarget = -1;
    private Vector2 punchOrigin;
    private bool completed;
    private bool heavyReleased;
    private bool resourceGranted;
    private bool defenseTriggered;
    private bool falconCalled;
    private bool bodyBent;
    private bool punchOriginCaptured;
    private float bodyRotation;
    private Vector2 oldRotationOrigin;

    private Player Owner => Main.player[Projectile.owner];
    private bool Owned => Projectile.owner == Main.myPlayer;
    private ZunCombatPlayer Combat => Owner.GetModPlayer<ZunCombatPlayer>();
    private DrunkenFormPlayer Form => Owner.GetModPlayer<DrunkenFormPlayer>();
    private int Packed => (int)Projectile.ai[2];
    private bool Blades => (Packed & BladeFlag) != 0;
    private bool ShowTigerOverPlayer => !Blades && (Move is ZunMove.FistLight or ZunMove.DrunkLight or ZunMove.Dragon);
    private int Facing => MathF.Cos(AimAngle) < 0f ? -1 : 1;
    private Vector2 Pivot => Owner.MountedCenter;
    private float FacingAngle => Facing > 0 ? 0f : MathHelper.Pi;
    private float AimAngle => Projectile.ai[1];
    private bool IsHeavyBlade => Move is ZunMove.BladeHeavy or ZunMove.DrunkBladeHeavy;
    private bool StrikeLive => strikeTick >= 0 && Tick >= strikeTick && Tick <= strikeTick + StrikeTail;
    private int StrikeTail => Move switch
    {
        ZunMove.Rush => strikeIndex == 0 ? 4 : 6,
        ZunMove.Finisher when strikeIndex == 1 => 4,
        _ => 2
    };

    public override string Texture => "DrunkenTwinForms/Content/Projectiles/CrescentSlash";
    public ZunMove Move => (ZunMove)(int)Projectile.ai[0];
    public int Variant => Packed & (BladeFlag - 1);
    public int Tick { get; private set; }
    public int Stage => Move is ZunMove.FistLight or ZunMove.DrunkLight or ZunMove.BladeLight or ZunMove.Dragon
        ? Variant + 1 : Math.Max(strikeIndex + 1, 1);
    public bool Landed => landedTick >= 0;
    public bool FullHeavy { get; private set; }
    public bool SourceStillHeld => Owner.selectedItem == Packed / SlotFactor
        && Owner.HeldItem.type == (Blades ? ModContent.ItemType<CrescentPair>() : ModContent.ItemType<KilnKnuckles>())
        && (sourceItem == null || ReferenceEquals(Owner.HeldItem, sourceItem));
    public bool CanLeaveLieDown => Move == ZunMove.LieDown && Tick >= 15 && ZunCombatPlayer.IsGrounded(Owner);
    public bool CanBufferGeneral => (Move != ZunMove.Drink || recoveryStart >= 0)
        && (!IsHeavyBlade || recoveryStart >= 0)
        && (Move != ZunMove.Slam || Landed)
        && Tick >= Duration - 6;
    public bool CanBufferDrink => DrinkStrike > 0 && Tick >= DrinkStrike - 3;
    public bool IsPerfectDrinkTick => CanBufferDrink && Tick >= DrinkStrike && Tick <= DrinkStrike + 5;
    public bool DodgeWindow => Move switch
    {
        ZunMove.Parry => Tick is >= 4 and <= 11,
        ZunMove.LieDown => Tick is >= 7 and <= 16,
        ZunMove.QuickDrink => !Owner.hostile && Tick is >= 3 and <= 9,
        ZunMove.Retreat => Tick is >= 4 and <= 12,
        ZunMove.Finisher => !Owner.hostile && Tick is >= AirSlashFirst and < AirSlashFirst + AirSlashSpacing * AirSlashCount,
        _ => false
    };
    public bool Poised => Move == ZunMove.Dragon && Tick is >= 3 and <= 16;
    public bool IsFirstFloorKick => Move == ZunMove.FloorKicks && strikeIndex == 0 && StrikeLive;

    private int DrinkStrike => Move switch
    {
        ZunMove.FistLight or ZunMove.DrunkLight => LightStrikes[0],
        ZunMove.Kicks => KickStrikes[^1],
        ZunMove.DrunkKicks => DrunkKickStrikes[^1],
        ZunMove.Point => PointStrikes[0],
        ZunMove.FloorKicks => FloorStrikes[^1],
        _ => -1
    };

    public int Duration => Move switch
    {
        ZunMove.FistLight => 16 + Variant / 3,
        ZunMove.DrunkLight => 15 + Variant / 3,
        ZunMove.Shoulder => 22,
        ZunMove.DrunkShoulder => 27,
        ZunMove.Kicks => 28,
        ZunMove.DrunkKicks => 38,
        ZunMove.LieDown => 86,
        ZunMove.Point => 20,
        ZunMove.FloorKicks => 36,
        ZunMove.Dragon => Variant == 3 ? 22 : 18,
        ZunMove.BladeLight => 16 + Variant / 2,
        ZunMove.BladeHeavy or ZunMove.DrunkBladeHeavy => recoveryStart >= 0 ? recoveryStart + 14 : BladeHoldDuration + 14,
        ZunMove.Rise => 23,
        ZunMove.Slam => Landed ? landedTick + 12 : 66,
        ZunMove.Advance => 26,
        ZunMove.Retreat => 25,
        ZunMove.Rush => 26,
        ZunMove.Finisher => 96,
        ZunMove.Drink => recoveryStart >= 0 ? recoveryStart + 10 : 25,
        ZunMove.QuickDrink => 17,
        ZunMove.Parry => 23,
        _ => 1
    };

    public override void SetDefaults()
    {
        Projectile.width = 16;
        Projectile.height = 16;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.MeleeNoSpeed;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = 120;
        Projectile.netImportant = true;
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (source is EntitySource_ItemUse itemUse)
            sourceItem = itemUse.Item;
    }

    public override bool ShouldUpdatePosition() => false;

    public override bool? CanDamage() => StrikeLive ? null : false;

    public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs,
        List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
    {
        if (Projectile.hide && ShowTigerOverPlayer)
            overWiresUI.Add(index);
    }

    public override void AI()
    {
        if (Projectile.owner < 0 || Projectile.owner >= Main.maxPlayers || !Owner.active || Owner.dead
            || Owner.CCed || Owner.noItems || (Owned && !SourceStillHeld))
        {
            Projectile.Kill();
            return;
        }

        Projectile.timeLeft = 2;
        Projectile.hide = ShowTigerOverPlayer;
        Tick++;
        Projectile.Center = Pivot;
        Owner.ChangeDir(Facing);

        if (Owned)
            UpdateOwnerAction();
        else if (Move == ZunMove.Drink && recoveryStart < 0 && Tick > SipInterval)
            Tick = 1;

        SetStrike();
        UpdatePose();
        CapturePunchOrigin();
        if (Tick < Duration)
            return;

        if (IsHeavyBlade && recoveryStart < 0 && !Owned)
            return;

        completed = true;
        if (Owned)
            Combat.FinishAction(this);
        Projectile.Kill();
    }

    private void UpdateOwnerAction()
    {
        switch (Move)
        {
            case ZunMove.BladeHeavy:
            case ZunMove.DrunkBladeHeavy:
                if (Tick >= 2 && !Combat.HeavyHeld)
                    heavyReleased = true;
                if (recoveryStart < 0 && Tick >= 10 &&
                    (heavyReleased || Tick >= BladeHoldDuration || (Move == ZunMove.DrunkBladeHeavy && !Form.Tipsy)))
                {
                    FullHeavy = Tick >= BladeHoldDuration;
                    BeginRecovery();
                }
                break;
            case ZunMove.Drink:
                if (recoveryStart >= 0)
                    break;
                if (Tick >= 2 && !Combat.HeavyHeld)
                    BeginRecovery();
                else if (Tick == SipInterval)
                {
                    if (!Form.SipContinuously())
                        BeginRecovery();
                    else
                    {
                        PlaySip(false);
                        Tick = 0;
                    }
                }
                break;
            case ZunMove.QuickDrink:
                if (Tick == 7)
                {
                    if ((Variant & SkillDrink) != 0)
                        Form.DrinkAfterSkill();
                    else
                        Form.DrinkMarks();
                    if ((Variant & PerfectDrink) != 0)
                        CallFalcon();
                }
                break;
            case ZunMove.Slam:
                if (!Landed && Tick >= 3 && ZunCombatPlayer.IsGrounded(Owner))
                {
                    landedTick = Tick;
                    Projectile.netUpdate = true;
                }
                break;
            case ZunMove.Retreat:
                if (Tick == 8)
                {
                    SpawnWave(0, AimAngle - 0.23f);
                    SpawnWave(1, AimAngle + 0.23f);
                }
                break;
            case ZunMove.Finisher:
                int age = Tick - AirSlashFirst;
                if (age >= 0 && age < AirSlashCount * AirSlashSpacing && age % AirSlashSpacing == 0)
                    SpawnFinisherWave(age / AirSlashSpacing);
                break;
        }
    }

    private void BeginRecovery()
    {
        recoveryStart = Tick;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(Tick);
        writer.Write(recoveryStart);
        writer.Write(landedTick);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        int sentTick = reader.ReadInt32();
        int sentRecovery = reader.ReadInt32();
        int sentLanding = reader.ReadInt32();
        if (Owned)
            return;

        recoveryStart = sentRecovery;
        landedTick = sentLanding;
        if (Tick == 0 || IsHeavyBlade || Move is ZunMove.Slam or ZunMove.Drink)
            Tick = sentTick;
    }

    private void SetStrike()
    {
        strikeTick = -1;
        strikeIndex = -1;
        if (Move == ZunMove.Slam && Landed)
        {
            strikeTick = landedTick;
            strikeIndex = 0;
        }
        else if (IsHeavyBlade && recoveryStart >= 0)
        {
            strikeIndex = Tick >= recoveryStart + 8 ? 21 : 20;
            strikeTick = recoveryStart + (strikeIndex == 21 ? 8 : 3);
        }
        else
        {
            ReadOnlySpan<int> schedule = StrikeSchedule();
            for (int i = schedule.Length - 1; i >= 0; i--)
            {
                if (schedule[i] > Tick)
                    continue;
                strikeTick = schedule[i];
                strikeIndex = i;
                break;
            }
        }

        if (!StrikeLive || strikeTick == lastSoundStrike)
            return;

        lastSoundStrike = strikeTick;
        Projectile.ResetLocalNPCHitImmunity();
        PlayStrike();
    }

    private ReadOnlySpan<int> StrikeSchedule() => Move switch
    {
        ZunMove.FistLight or ZunMove.DrunkLight or ZunMove.BladeLight => LightStrikes,
        ZunMove.Shoulder => ShoulderStrikes,
        ZunMove.DrunkShoulder => DrunkShoulderStrikes,
        ZunMove.Kicks => KickStrikes,
        ZunMove.DrunkKicks => DrunkKickStrikes,
        ZunMove.LieDown => LieStrikes,
        ZunMove.Point => PointStrikes,
        ZunMove.FloorKicks => FloorStrikes,
        ZunMove.Dragon => DragonStrikes,
        ZunMove.BladeHeavy => BladeStrikes,
        ZunMove.DrunkBladeHeavy => Variant == 1 ? FastBladeStrikes : DrunkBladeStrikes,
        ZunMove.Rise => RiseStrikes,
        ZunMove.Advance => AdvanceStrikes,
        ZunMove.Rush => RushStrikes,
        ZunMove.Finisher => FinisherStrikes,
        _ => ReadOnlySpan<int>.Empty
    };

    private void CapturePunchOrigin()
    {
        if (Main.dedServ || !ShowTigerOverPlayer || punchOriginCaptured
            || strikeTick < 0 || Tick < strikeTick)
            return;

        float frontRotation = Owner.gravDir * AimAngle - MathHelper.PiOver2;
        Vector2 hand = Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, frontRotation);
        punchOrigin = Owner.RotatedRelativePoint(hand);
        punchOriginCaptured = true;
    }

    public override bool? Colliding(Rectangle projectileHitbox, Rectangle targetHitbox)
    {
        if (!StrikeLive)
            return false;

        Vector2 origin = Pivot;
        float angle = AimAngle;
        float reach = 58f;
        float width = 18f;
        float spread = 0f;
        switch (Move)
        {
            case ZunMove.FistLight:
            case ZunMove.DrunkLight:
                reach = 47f + 2f * Variant;
                spread = Variant >= 4 ? 0.24f : 0.10f;
                break;
            case ZunMove.Shoulder:
            case ZunMove.DrunkShoulder:
                angle = FacingAngle;
                reach = 54f;
                width = 28f;
                break;
            case ZunMove.Kicks:
            case ZunMove.DrunkKicks:
            case ZunMove.LieDown:
                origin.Y += 7f * Owner.gravDir;
                reach = 60f;
                spread = 0.21f;
                break;
            case ZunMove.FloorKicks:
                origin.Y += 13f * Owner.gravDir;
                angle = FacingAngle;
                reach = 60f;
                width = 22f;
                break;
            case ZunMove.Point:
                reach = 64f;
                width = 17f;
                break;
            case ZunMove.Dragon:
                reach = 72f;
                width = 24f;
                spread = 0.18f;
                break;
            case ZunMove.BladeLight:
            case ZunMove.BladeHeavy:
            case ZunMove.DrunkBladeHeavy:
                reach = Move == ZunMove.BladeLight ? 68f : 76f;
                spread = 0.48f;
                break;
            case ZunMove.Rise:
                angle = FacingAngle - Facing * Owner.gravDir * 0.43f;
                reach = 70f;
                spread = 0.55f;
                break;
            case ZunMove.Slam:
                angle = FacingAngle + Facing * Owner.gravDir * 0.42f;
                reach = 82f;
                width = 27f;
                spread = 0.56f;
                break;
            case ZunMove.Advance:
                reach = 83f;
                width = 23f;
                spread = 0.55f;
                break;
            case ZunMove.Rush:
                angle = FacingAngle;
                origin.X -= 19f * Facing;
                reach = 78f;
                width = 25f;
                spread = 0.24f;
                break;
            case ZunMove.Finisher:
                angle = FacingAngle;
                reach = strikeIndex == 0 ? 74f : 94f;
                width = 30f;
                spread = 0.27f;
                if (strikeIndex == 1)
                {
                    origin.X -= 50f * Facing;
                    origin.Y += 6f * Owner.gravDir;
                    angle += 0.27f * Facing * Owner.gravDir;
                    width = 37f;
                }
                break;
        }

        bool inReach = RayHits(origin, angle, reach, width, targetHitbox)
            || (spread > 0f && (RayHits(origin, angle - spread, reach, width, targetHitbox)
                || RayHits(origin, angle + spread, reach, width, targetHitbox)));
        return inReach && Collision.CanHitLine(Pivot, 1, 1, targetHitbox.TopLeft(), targetHitbox.Width, targetHitbox.Height);
    }

    private static bool RayHits(Vector2 origin, float angle, float reach, float width, Rectangle target)
    {
        Vector2 direction = angle.ToRotationVector2();
        float collisionPoint = 0f;
        return Collision.CheckAABBvLineCollision(target.TopLeft(), target.Size(), origin - direction * 4f,
            origin + direction * reach, width, ref collisionPoint);
    }

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        modifiers.HitDirectionOverride = target.Center.X < Pivot.X ? -1 : 1;
        modifiers.SourceDamage *= DamageScale();
        if (Move == ZunMove.Point)
            modifiers.ScalingArmorPenetration += 0.55f;
        if ((Move is ZunMove.Rise or ZunMove.Finisher) && strikeIndex == 0)
            modifiers.Knockback *= 1.35f;
        else if (Move is ZunMove.Kicks or ZunMove.DrunkKicks or ZunMove.FloorKicks or ZunMove.BladeHeavy or ZunMove.DrunkBladeHeavy)
            modifiers.Knockback *= 0.45f;
    }

    public override void ModifyHitPlayer(Player target, ref Player.HurtModifiers modifiers)
    {
        modifiers.SourceDamage *= DamageScale();
        if (Move == ZunMove.Point)
            modifiers.ScalingArmorPenetration += 0.35f;
    }

    private float DamageScale() => Move switch
    {
        ZunMove.FistLight => 0.88f + 0.09f * Variant,
        ZunMove.DrunkLight => 1.03f + 0.09f * Variant,
        ZunMove.Shoulder => 1.35f,
        ZunMove.DrunkShoulder => 0.98f,
        ZunMove.Kicks => 1.04f,
        ZunMove.DrunkKicks or ZunMove.FloorKicks => 0.77f,
        ZunMove.LieDown => 0.75f,
        ZunMove.Point => 1.45f,
        ZunMove.Dragon => 1.28f + 0.23f * Variant,
        ZunMove.BladeLight => 0.90f + 0.13f * Variant,
        ZunMove.BladeHeavy => strikeIndex == 0 ? 1.08f : recoveryStart >= 0 ? 0.83f : 0.51f,
        ZunMove.DrunkBladeHeavy => strikeIndex == 0 ? 1.19f : recoveryStart >= 0 ? 0.96f : 0.56f,
        ZunMove.Rise => 0.94f,
        ZunMove.Slam => 1.82f,
        ZunMove.Advance => 1.05f,
        ZunMove.Rush => 1.07f,
        ZunMove.Finisher => strikeIndex == 0 ? 1.18f : 2.35f,
        _ => 1f
    };

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!Owned || damageDone <= 0 || !ZunFalcon.IsCombatTarget(target))
            return;

        switch (Move)
        {
            case ZunMove.FistLight:
            case ZunMove.DrunkLight:
                if (!resourceGranted)
                {
                    resourceGranted = true;
                    Form.AddMark();
                    if (Move == ZunMove.FistLight && Variant == 5)
                        CallFalcon(target);
                }
                break;
            case ZunMove.Point:
                ZunMarks.ApplyWild(target, Projectile.owner);
                break;
            case ZunMove.Rise:
            case ZunMove.Slam:
                ZunMarks.ApplyHunt(target, Projectile.owner);
                break;
            case ZunMove.Rush:
                if (!resourceGranted)
                {
                    resourceGranted = true;
                    Form.GainRush();
                    if (Form.FlyingRank >= 6)
                        ZunMarks.ApplyDrunkslay(target, Projectile.owner);
                }
                break;
            case ZunMove.Finisher:
                if (strikeIndex == 0 && finisherTarget < 0)
                    finisherTarget = target.whoAmI;
                break;
        }

        if (Move is ZunMove.DrunkLight or ZunMove.DrunkShoulder or ZunMove.DrunkKicks or ZunMove.LieDown
            or ZunMove.Point or ZunMove.FloorKicks or ZunMove.Dragon or ZunMove.DrunkBladeHeavy or ZunMove.Advance or ZunMove.Finisher)
            ZunMarks.RecordEnhanced(target, Projectile.owner, damageDone);
    }

    internal bool RegisterDefense()
    {
        if (defenseTriggered)
            return false;
        defenseTriggered = true;
        return true;
    }

    internal void CallFalcon(NPC target = null)
    {
        if (!Owned || falconCalled)
            return;
        falconCalled = true;

        target ??= FindTarget(360f, false);
        Vector2 start = Pivot - new Vector2(9f * Facing, 18f * Owner.gravDir);
        Vector2 direction = target == null ? AimAngle.ToRotationVector2() : (target.Center - start).SafeNormalize(Vector2.UnitX * Facing);
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), start, direction * 9.1f, ModContent.ProjectileType<ZunFalcon>(),
            Math.Max(1, (int)(Projectile.damage * 0.87f)), 2f, Projectile.owner, target == null ? 0 : target.whoAmI + 1);
    }

    private void SpawnFinisherWave(int part)
    {
        NPC target = finisherTarget >= 0 && finisherTarget < Main.maxNPCs ? Main.npc[finisherTarget] : null;
        if (target == null || !ZunFalcon.CanSeek(target))
            target = FindTarget(365f, true);

        float aim = AimAngle;
        if (target != null)
            aim = (target.Center - Pivot).ToRotation();
        float spread = (part % 2 == 0 ? -1f : 1f) * (0.13f + 0.018f * (part % 3));
        SpawnWave(part, aim + spread);
    }

    private void SpawnWave(int part, float angle)
    {
        if (!Owned)
            return;
        float speed = Move == ZunMove.Finisher ? 11.6f : 10.4f;
        float damage = Move == ZunMove.Finisher ? 0.78f : 0.96f;
        Vector2 direction = angle.ToRotationVector2();
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), Pivot, direction * speed,
            ModContent.ProjectileType<ZunWave>(), Math.Max(1, (int)(Projectile.damage * damage)), 1.5f,
            Projectile.owner, (int)Move, part);
    }

    private NPC FindTarget(float range, bool forwardOnly)
    {
        NPC nearest = null;
        float distance = range * range;
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC npc = Main.npc[i];
            if (!ZunFalcon.CanSeek(npc))
                continue;
            Vector2 delta = npc.Center - Pivot;
            float candidate = delta.LengthSquared();
            if (candidate >= distance || (forwardOnly && delta.X * Facing < -22f)
                || !Collision.CanHitLine(Pivot, 1, 1, npc.position, npc.width, npc.height))
                continue;
            distance = candidate;
            nearest = npc;
        }
        return nearest;
    }

    internal void MoveOwner()
    {
        float facing = Facing;
        float gravity = Owner.gravDir;
        switch (Move)
        {
            case ZunMove.Shoulder:
                Drive(6.8f * facing, 3, 10);
                break;
            case ZunMove.DrunkShoulder:
                if (Tick is >= 3 and <= 15)
                    Owner.velocity.X = (Tick is >= 9 and <= 11 ? 2.6f : 6.2f) * facing;
                else if (Tick == 16)
                    Owner.velocity.X *= 0.5f;
                break;
            case ZunMove.Kicks:
                Drive(2.6f * facing, 4, 15);
                break;
            case ZunMove.DrunkKicks:
                Drive(3.6f * facing, 4, 23);
                break;
            case ZunMove.LieDown:
                Drive(4.2f * facing, 2, 7);
                if (Tick >= 8)
                    Owner.velocity.X *= 0.65f;
                if (Tick >= 8 && !ZunCombatPlayer.IsGrounded(Owner))
                    Owner.velocity.Y = MathHelper.Clamp(Owner.velocity.Y * gravity, 3f, 9f) * gravity;
                break;
            case ZunMove.Point:
                Drive(3.1f * facing, 3, 7);
                break;
            case ZunMove.FloorKicks:
                Chase(5.1f, 1, 24);
                break;
            case ZunMove.Dragon:
                Chase(7.8f + Variant, 2, 9);
                break;
            case ZunMove.DrunkBladeHeavy:
                if (recoveryStart < 0 && Tick >= 7)
                    Owner.velocity.X = MathHelper.Lerp(2.0f, 5.2f, Tick / (float)BladeHoldDuration) * facing;
                else if (Tick == recoveryStart)
                    Owner.velocity.X *= 0.45f;
                break;
            case ZunMove.Rise:
                if (Tick == 3)
                    Owner.velocity.Y = -8.8f * gravity;
                else if (Tick == 10 && !ZunCombatPlayer.IsGrounded(Owner))
                    Owner.velocity.Y = Math.Min(Owner.velocity.Y * gravity, -5.2f) * gravity;
                break;
            case ZunMove.Slam:
                if (!Landed && Tick >= 1)
                    Owner.velocity.Y = 11.5f * gravity;
                break;
            case ZunMove.Advance:
                Chase(10.2f, 3, 15);
                break;
            case ZunMove.Retreat:
                Drive(-8.5f * facing, 3, 10);
                break;
            case ZunMove.Rush:
                Drive(11.5f * facing, 4, 15);
                break;
            case ZunMove.Finisher:
                if (Tick is >= 13 and <= 20)
                    Chase(9.5f, 13, 20);
                if (Tick == 21)
                    Owner.velocity.Y = -6.5f * gravity;
                if (Tick is >= AirSlashFirst - 2 and < AirSlashFirst + AirSlashSpacing * AirSlashCount)
                {
                    Owner.velocity.Y = 0.13f * MathF.Sin(Tick * 0.24f) * gravity;
                    Owner.velocity.X *= 0.77f;
                }
                if (Tick is >= 76 and <= 82)
                {
                    Owner.velocity.X = 11.9f * facing;
                    if (Tick >= 77)
                        Owner.velocity.Y = MathHelper.Clamp(Owner.velocity.Y * gravity + 1.1f, 2f, 6f) * gravity;
                }
                else if (Tick == 83)
                    Owner.velocity.X *= 0.55f;
                break;
            case ZunMove.Drink:
                if (recoveryStart < 0)
                    Owner.velocity.X = 0f;
                break;
        }
    }

    private void Drive(float speed, int start, int end)
    {
        if (Tick >= start && Tick <= end)
            Owner.velocity.X = speed;
        else if (Tick == end + 1)
            Owner.velocity.X *= 0.55f;
    }

    private void Chase(float speed, int start, int end)
    {
        if (Tick == start || (Tick >= start && Tick <= end && Tick % 5 == 0))
        {
            // Slow the lunge once an enemy is within striking distance.
            NPC target = FindTarget(150f, true);
            if (target != null && MathF.Abs(target.Center.Y - Pivot.Y) <= 56f)
                speed = MathHelper.Clamp((target.Center.X - Pivot.X) * Facing - 31f, 0.85f, speed);
            Owner.velocity.X = speed * Facing;
        }
        else if (Tick == end + 1)
            Owner.velocity.X *= 0.52f;
    }

    private void UpdatePose()
    {
        float front = AimAngle;
        float back = FacingAngle + 0.52f * Facing * Owner.gravDir;
        Player.CompositeArmStretchAmount stretch = Player.CompositeArmStretchAmount.Full;
        switch (Move)
        {
            case ZunMove.FistLight:
            case ZunMove.DrunkLight:
            case ZunMove.Point:
            case ZunMove.Dragon:
                if (!StrikeLive)
                {
                    stretch = Player.CompositeArmStretchAmount.ThreeQuarters;
                    front += 0.32f * Facing * Owner.gravDir;
                }
                if (((Variant & 1) == 1) && Move != ZunMove.Point && !ShowTigerOverPlayer)
                    (front, back) = (back, front);
                break;
            case ZunMove.Shoulder:
            case ZunMove.DrunkShoulder:
            case ZunMove.Kicks:
            case ZunMove.DrunkKicks:
            case ZunMove.FloorKicks:
                front = FacingAngle - 0.89f * Facing * Owner.gravDir;
                back = FacingAngle + 0.95f * Facing * Owner.gravDir;
                stretch = Player.CompositeArmStretchAmount.ThreeQuarters;
                break;
            case ZunMove.LieDown:
                front = FacingAngle + 0.49f * Facing * Owner.gravDir;
                back = FacingAngle - 0.65f * Facing * Owner.gravDir;
                break;
            case ZunMove.Drink:
            case ZunMove.QuickDrink:
                front = FacingAngle - 1.10f * Facing * Owner.gravDir;
                stretch = Player.CompositeArmStretchAmount.ThreeQuarters;
                break;
            case ZunMove.Parry:
                front = FacingAngle - 1.27f * Facing * Owner.gravDir;
                back = FacingAngle - 0.57f * Facing * Owner.gravDir;
                stretch = Player.CompositeArmStretchAmount.ThreeQuarters;
                break;
            default:
                int parity = Move == ZunMove.BladeLight ? Variant : Math.Max(0, strikeIndex);
                float swing = MathHelper.Clamp((Tick - Math.Max(2, strikeTick) + 2f) / 7f, 0f, 1f);
                float turn = MathHelper.Lerp(-0.86f, 0.76f, swing) * ((parity & 1) == 0 ? 1 : -1) * Facing * Owner.gravDir;
                front = AimAngle + turn;
                back = AimAngle - turn - 0.28f * Facing * Owner.gravDir;
                break;
        }

        SetBodyRotation();
        Projectile.rotation = front;
        Owner.SetCompositeArmFront(true, stretch, Owner.gravDir * front - MathHelper.PiOver2);
        Owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters, Owner.gravDir * back - MathHelper.PiOver2);
        if (Move == ZunMove.QuickDrink && Tick == 7)
            PlaySip((Variant & PerfectDrink) != 0);
    }

    private void SetBodyRotation()
    {
        if (Owner.mount.Active || (Move is not ZunMove.LieDown and not ZunMove.FloorKicks and not ZunMove.Point))
            return;

        if (!bodyBent)
        {
            bodyBent = true;
            oldRotationOrigin = Owner.fullRotationOrigin;
        }
        Owner.fullRotationOrigin = new Vector2(Owner.width * 0.5f, Owner.height * 0.81f);
        float down = Move switch
        {
            ZunMove.LieDown => MathHelper.SmoothStep(0f, 1.38f, MathHelper.Clamp((Tick - 6f) / 10f, 0f, 1f))
                * MathHelper.Clamp((Duration - Tick) / 9f, 0f, 1f),
            ZunMove.FloorKicks => 1.20f * MathHelper.Clamp((Duration - Tick) / 9f, 0f, 1f),
            ZunMove.Point => MathHelper.SmoothStep(1.38f, 0f, MathHelper.Clamp(Tick / 7f, 0f, 1f)),
            _ => 0f
        };
        bodyRotation = -down * Facing * Owner.gravDir;
        Owner.fullRotation = bodyRotation;
    }

    private void PlayStrike()
    {
        if (Main.dedServ)
            return;

        SoundStyle style = Blades ? SoundID.Item1 : SoundID.Item7;
        float pitch = Blades ? -0.1f + Math.Min(0.32f, strikeIndex * 0.042f) : -0.29f + 0.1f * (strikeIndex % 3);
        SoundEngine.PlaySound(style with { Pitch = pitch, Volume = 0.67f }, Pivot);
    }

    private void PlaySip(bool perfect)
    {
        if (Main.dedServ)
            return;

        SoundEngine.PlaySound(SoundID.Item3 with { Pitch = perfect ? 0.24f : -0.16f, Volume = 0.65f }, Pivot);
        if (perfect)
            SoundEngine.PlaySound(SoundID.MaxMana with { Volume = 0.42f }, Pivot);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        int punchAge = ShowTigerOverPlayer && punchOriginCaptured && strikeTick >= 0
            ? Tick - strikeTick : -1;
        ZunCombatArt.Draw(Owner, Move, Tick, Duration, Variant, AimAngle, punchAge, punchOrigin, Blades);
        return false;
    }

    public override void OnKill(int timeLeft)
    {
        if (Projectile.owner < 0 || Projectile.owner >= Main.maxPlayers)
            return;

        if (bodyBent && MathF.Abs(Owner.fullRotation - bodyRotation) < 0.005f)
        {
            Owner.fullRotation = 0f;
            Owner.fullRotationOrigin = oldRotationOrigin;
        }
        if (Owned)
            Combat.NotifyActionKilled(this, completed);
    }
}
