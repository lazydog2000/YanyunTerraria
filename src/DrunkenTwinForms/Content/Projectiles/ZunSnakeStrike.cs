using System;
using System.IO;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class ZunSnakeStrike : ModProjectile
{
    private const int FirstStartAge = 1;
    private const int FirstHitAge = 6;
    private const int SecondStartAge = 7;
    private const int SecondHitAge = 12;
    private const int TargetGrace = 24;
    private ulong targetToken;
    private int targetType = -1;
    private int age;
    private int targetWait;
    private int crit;
    private int tier;
    private Vector2 approachFrom;
    private Vector2 firstApproachFrom;
    private Vector2 approachTarget;
    private bool hasApproach;
    private bool secondApproach;
    private bool targetValidForDraw;
    private bool firstImpactResolved;
    private bool secondImpactResolved;
    private bool firstParticlesEmitted;
    private bool secondParticlesEmitted;
    private Vector2 firstImpactCenter;
    private Vector2 secondImpactCenter;

    public override string Texture => "Terraria/Images/Projectile_1";
    public int OwnerId => (int)Projectile.ai[0];
    private int TargetIndex => (int)Projectile.ai[1];

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 180;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.timeLeft = 22;
        Projectile.friendly = Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    internal static bool Spawn(IEntitySource source, Player owner, NPC target, ulong token, MartialAttack attack)
    {
        if (!MartialCombatMath.Authority || !MartialCombatMath.Available(owner)
            || !MartialCombatMath.CanStrike(target) || attack.Damage <= 0 || token == 0)
            return false;

        int index = Projectile.NewProjectile(source, target.Center, Vector2.Zero,
            ModContent.ProjectileType<ZunSnakeStrike>(), attack.Damage, attack.Knockback,
            Main.myPlayer, owner.whoAmI, target.whoAmI);
        if ((uint)index >= Main.maxProjectiles
            || Main.projectile[index].ModProjectile is not ZunSnakeStrike strike)
            return false;

        strike.targetToken = token;
        strike.targetType = target.type;
        strike.crit = attack.Crit;
        strike.tier = attack.Tier;
        strike.Projectile.netUpdate = true;
        return true;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((byte)age);
        writer.Write(targetToken);
        writer.Write((short)targetType);
        writer.Write((byte)crit);
        writer.Write((byte)tier);
        writer.Write(approachFrom.X);
        writer.Write(approachFrom.Y);
        writer.Write(firstApproachFrom.X);
        writer.Write(firstApproachFrom.Y);
        writer.Write(approachTarget.X);
        writer.Write(approachTarget.Y);
        writer.Write(hasApproach);
        writer.Write(secondApproach);
        writer.Write(firstImpactResolved);
        writer.Write(secondImpactResolved);
        writer.Write(firstImpactCenter.X);
        writer.Write(firstImpactCenter.Y);
        writer.Write(secondImpactCenter.X);
        writer.Write(secondImpactCenter.Y);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        byte receivedAge = reader.ReadByte();
        ulong token = reader.ReadUInt64();
        int type = reader.ReadInt16();
        int receivedCrit = reader.ReadByte();
        int receivedTier = reader.ReadByte();
        Vector2 from = new(reader.ReadSingle(), reader.ReadSingle());
        Vector2 firstFrom = new(reader.ReadSingle(), reader.ReadSingle());
        Vector2 end = new(reader.ReadSingle(), reader.ReadSingle());
        bool valid = reader.ReadBoolean();
        bool second = reader.ReadBoolean();
        bool firstHit = reader.ReadBoolean();
        bool secondHit = reader.ReadBoolean();
        Vector2 firstHitCenter = new(reader.ReadSingle(), reader.ReadSingle());
        Vector2 secondHitCenter = new(reader.ReadSingle(), reader.ReadSingle());
        if (MartialCombatMath.Authority)
            return;

        age = receivedAge;
        targetToken = token;
        targetType = type;
        crit = receivedCrit;
        tier = receivedTier;
        approachFrom = from;
        firstApproachFrom = firstFrom;
        approachTarget = end;
        hasApproach = valid;
        secondApproach = second;
        firstImpactResolved = firstHit;
        secondImpactResolved = secondHit;
        firstImpactCenter = firstHitCenter;
        secondImpactCenter = secondHitCenter;
    }

    public override void AI()
    {
        targetValidForDraw = false;
        if ((uint)OwnerId >= Main.maxPlayers || (uint)TargetIndex >= Main.maxNPCs)
        {
            if (MartialCombatMath.Authority)
                Projectile.Kill();
            return;
        }

        Player owner = Main.player[OwnerId];
        NPC target = Main.npc[TargetIndex];
        if (MartialCombatMath.Authority && (Projectile.owner != Main.myPlayer
            || !MartialCombatMath.Available(owner) || !TargetIsCurrent(target)))
        {
            Projectile.Kill();
            return;
        }

        if (!MartialCombatMath.Authority && (!target.active || target.type != targetType
            || target.GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().Identity != targetToken))
        {
            if (targetWait++ < TargetGrace)
                return;
            Projectile.Kill();
            return;
        }

        targetValidForDraw = true;
        age++;
        int startAge = age < SecondStartAge ? FirstStartAge : SecondStartAge;
        int hitAge = age < SecondStartAge ? FirstHitAge : SecondHitAge;
        bool shortSnake = age >= SecondStartAge;

        if (MartialCombatMath.Authority && age == startAge)
        {
            Vector2 otherStart = shortSnake ? firstApproachFrom : Vector2.Zero;
            hasApproach = TryChooseApproach(owner, target, shortSnake, otherStart,
                out approachFrom);
            if (!shortSnake)
                firstApproachFrom = approachFrom;
            approachTarget = target.Center;
            secondApproach = shortSnake;
            Projectile.netUpdate = true;
        }

        if (hasApproach && age >= startAge && age <= hitAge)
        {
            float followDistance = Math.Max(40f, target.width * .82f);
            if (age > startAge && Vector2.DistanceSquared(target.Center, approachTarget) > followDistance * followDistance)
            {
                hasApproach = false;
                Projectile.netUpdate = true;
            }
            else if (hasApproach)
            {
                approachTarget = target.Center;
                float progress = MathHelper.Clamp((age - startAge) / (float)(hitAge - startAge), 0f, 1f);
                float eased = 1f - MathF.Pow(1f - progress, 2f);
                Projectile.Center = Vector2.Lerp(approachFrom, approachTarget, eased);
                if (MartialCombatMath.Authority)
                    Projectile.netUpdate = true;
            }
        }

        if (MartialCombatMath.Authority && age == hitAge
            && ResolveStrike(owner, target, shortSnake, out Vector2 impactCenter))
        {
            if (shortSnake)
                secondImpactCenter = impactCenter;
            else
                firstImpactCenter = impactCenter;
            Projectile.netUpdate = true;
        }

        if (!Main.dedServ && firstImpactResolved && !firstParticlesEmitted)
        {
            firstParticlesEmitted = true;
            EmitImpactParticles(false, firstImpactCenter);
        }
        if (!Main.dedServ && secondImpactResolved && !secondParticlesEmitted)
        {
            secondParticlesEmitted = true;
            EmitImpactParticles(true, secondImpactCenter);
        }

        if (MartialCombatMath.Authority && age >= SecondHitAge + 8)
            Projectile.Kill();
    }

    private bool TargetIsCurrent(NPC target) => target.active && target.life > 0 && target.type == targetType
        && ReferenceEquals(target, Main.npc[TargetIndex])
        && target.GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().Identity == targetToken;

    private bool TryChooseApproach(Player owner, NPC target, bool shortSnake, Vector2 otherStart,
        out Vector2 start)
    {
        float side = target.Center.X >= owner.Center.X ? -1f : 1f;
        float radius = MathHelper.Clamp(44f + target.width * .20f, 58f, 132f);
        Vector2[] offsets = shortSnake
            ? new[]
            {
                new Vector2(-side * radius, -radius * .58f),
                new Vector2(side * radius, -radius * .58f),
                new Vector2(-side * radius, 0f),
                new Vector2(side * radius, 0f),
                new Vector2(-side * radius * .62f, -radius),
                new Vector2(side * radius * .62f, -radius)
            }
            : new[]
            {
                new Vector2(side * radius, 0f),
                new Vector2(-side * radius, 0f),
                new Vector2(side * radius, -radius * .5f),
                new Vector2(-side * radius, -radius * .5f),
                new Vector2(side * radius, radius * .34f),
                new Vector2(-side * radius, radius * .34f)
            };

        foreach (Vector2 offset in offsets)
        {
            Vector2 candidate = MartialCombatMath.KeepInWorld(target.Center + offset, 10f);
            if (shortSnake && otherStart != Vector2.Zero
                && Vector2.DistanceSquared(candidate, otherStart) < 30f * 30f)
                continue;
            if (Collision.SolidCollision(candidate - new Vector2(5f), 10, 10)
                || !MartialCombatMath.Visible(candidate, target))
                continue;

            start = candidate;
            return true;
        }

        start = Vector2.Zero;
        return false;
    }

    private bool ResolveStrike(Player owner, NPC target, bool shortSnake, out Vector2 impactCenter)
    {
        impactCenter = Vector2.Zero;
        if (!hasApproach || !TargetIsCurrent(target) || !MartialCombatMath.CanStrike(target)
            || !MartialCombatMath.Visible(approachFrom, target))
            return false;

        var attack = new MartialAttack(Projectile.damage, Projectile.knockBack, crit, tier);
        if (!MartialCombatMath.Strike(owner, target, approachFrom, attack, .20f, .18f))
            return false;

        impactCenter = target.Center;
        if (shortSnake)
            secondImpactResolved = true;
        else
            firstImpactResolved = true;
        return true;
    }

    private void EmitImpactParticles(bool shortSnake, Vector2 center)
    {
        Vector2 direction = (approachTarget - approachFrom).SafeNormalize(Vector2.UnitX);
        Color tint = shortSnake ? new Color(176, 221, 212) : new Color(192, 235, 222);
        ZunTigerParticle.Emit(ZunTigerParticle.Frame.Flash, center, Vector2.Zero,
            direction.ToRotation(), Color.White, .70f);
        for (int i = 0; i < 6; i++)
        {
            float angle = direction.ToRotation() + MathHelper.TwoPi * i / 6f;
            Vector2 velocity = angle.ToRotationVector2() * Main.rand.NextFloat(1.4f, 3.4f);
            ZunTigerParticle.Emit(i % 2 == 0 ? ZunTigerParticle.Frame.Spark : ZunTigerParticle.Frame.Streak,
                center, velocity, angle, tint, Main.rand.NextFloat(.40f, .68f));
        }
        SoundEngine.PlaySound(SoundID.Item10 with { Volume = .28f, Pitch = shortSnake ? .12f : .24f }, center);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!targetValidForDraw || (uint)TargetIndex >= Main.maxNPCs || !Main.npc[TargetIndex].active
            || Main.npc[TargetIndex].type != targetType
            || Main.npc[TargetIndex].GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().Identity != targetToken)
            return false;

        float impactOpacity = .92f * MathHelper.Clamp(1f - Math.Max(0, age - FirstHitAge) / 21f, 0f, 1f);
        DrawImpact(firstImpactResolved, firstImpactCenter, FirstHitAge, false, impactOpacity);
        impactOpacity = .92f * MathHelper.Clamp(1f - Math.Max(0, age - SecondHitAge) / 21f, 0f, 1f);
        DrawImpact(secondImpactResolved, secondImpactCenter, SecondHitAge, true, impactOpacity);

        if (!hasApproach || age < FirstStartAge || approachFrom == Vector2.Zero)
            return false;

        bool shortSnake = age >= SecondStartAge;
        int startAge = shortSnake ? SecondStartAge : FirstStartAge;
        int hitAge = shortSnake ? SecondHitAge : FirstHitAge;
        float progress = MathHelper.Clamp((age - startAge) / (float)(hitAge - startAge), 0f, 1f);
        Vector2 direction = (approachTarget - approachFrom).SafeNormalize(Vector2.UnitX);
        float opacity = .92f * MathHelper.Clamp(1f - Math.Max(0, age - hitAge) / 8f, 0f, 1f);
        ZunSnakeArt.DrawFlyingSnake(Projectile.Center, direction, age, shortSnake, opacity);
        if (age <= hitAge && hasApproach)
            PixelFxArt.Draw(PixelFxCue.ThrustTip, Projectile.Center, progress,
                shortSnake ? .46f : .52f, direction.ToRotation(), new Color(189, 237, 225) * opacity);
        return false;
    }

    private void DrawImpact(bool resolved, Vector2 center, int hitAge, bool shortSnake, float opacity)
    {
        if (!resolved || age < hitAge || age >= hitAge + 21)
            return;

        float progress = MathHelper.Clamp((age - hitAge) / 21f, 0f, .999f);
        float scale = shortSnake ? .45f : .50f;
        PixelFxArt.Draw(PixelFxCue.CriticalHit, center, progress, scale,
            (approachTarget - approachFrom).ToRotation(), new Color(190, 232, 220) * opacity);
        PixelFxArt.Draw(PixelFxCue.HitSpark, center, progress, scale * .88f,
            (approachTarget - approachFrom).ToRotation(), new Color(255, 216, 149) * opacity);
    }
}
