using System;
using System.IO;
using System.Linq;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

internal static class YuFanCombat
{
    internal const int FollowUpMana = 8;
    internal const int DungeonFollowUpMana = 5;
    internal const int PrimaryMana = 6;
    internal const int FollowUpRange = 360;

    private const int PrimaryLock = 18;
    private const int FollowUpLock = 24;
    private const int FollowUpDuration = 21;
    private const float AcquireRange = FollowUpRange;
    private const float AimPriorityRange = 270f;

    internal static bool CanFollowUp(Player owner, Vector2 target)
    {
        return SelectFollowUp(owner, target) != null;
    }

    internal static bool TryCast(Player owner, YuMove move, Vector2 direction, Vector2 target,
        MartialAttack attack, out int lockTicks)
    {
        lockTicks = 0;
        if (!MartialCombatMath.Authority || !MartialCombatMath.Available(owner)
            || attack.Damage <= 0 || !MartialCombatMath.Finite(direction)
            || !MartialCombatMath.Finite(target) || direction.LengthSquared() < .001f)
            return false;

        direction.Normalize();
        int pay = move switch
        {
            YuMove.Primary => PrimaryMana,
            YuMove.FollowUp when attack.Plantera => 0,
            YuMove.FollowUp when attack.Dungeon => DungeonFollowUpMana,
            YuMove.FollowUp => FollowUpMana,
            _ => 0
        };
        if (!YuCasting.CanPay(owner, pay))
            return false;

        NPC followTarget = null;
        if (move == YuMove.FollowUp)
        {
            followTarget = SelectFollowUp(owner, target);
            if (followTarget == null
                || Vector2.DistanceSquared(owner.Center, followTarget.Center) > FollowUpRange * FollowUpRange
                || !MartialCombatMath.Visible(owner.Center, followTarget))
                return false;
        }

        int index = Projectile.NewProjectile(owner.GetSource_ItemUse(owner.HeldItem),
            owner.MountedCenter, direction, ModContent.ProjectileType<YuFanTechnique>(), 0, 0f,
            Main.myPlayer, owner.whoAmI, (int)move, (attack.Tier << 12) | (followTarget?.whoAmI ?? 0));
        if ((uint)index >= Main.maxProjectiles
            || Main.projectile[index].ModProjectile is not YuFanTechnique technique)
            return false;

        technique.Configure(attack, target, followTarget?.whoAmI ?? -1,
            YuCasting.ManaCost(owner, pay));
        Main.projectile[index].netUpdate = true;
        if (move != YuMove.Primary && !YuCasting.Pay(owner, pay))
        {
            Main.projectile[index].Kill();
            return false;
        }

        switch (move)
        {
            case YuMove.Primary:
                lockTicks = PrimaryLock;
                break;
            case YuMove.Martial:
                lockTicks = 12;
                break;
            case YuMove.Special:
                lockTicks = 30;
                break;
            case YuMove.FollowUp:
                lockTicks = FollowUpLock;
                owner.GetModPlayer<MartialCombatPlayer>().GrantYuInvulnerability(FollowUpDuration);
                break;
        }
        return true;
    }

    private static NPC SelectFollowUp(Player owner, Vector2 aim)
    {
        if (!MartialCombatMath.Available(owner) || !MartialCombatMath.Finite(aim))
            return null;

        NPC aimed = null;
        float aimDistance = AimPriorityRange * AimPriorityRange;
        NPC nearest = null;
        float nearestDistance = AcquireRange * AcquireRange;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc) || !YuLinks.CanPursue(npc)
                || Vector2.DistanceSquared(owner.Center, npc.Center) > AcquireRange * AcquireRange
                || !MartialCombatMath.Visible(owner.MountedCenter, npc))
                continue;

            float fromAim = Vector2.DistanceSquared(aim, npc.Center);
            if (fromAim <= aimDistance)
            {
                aimed = npc;
                aimDistance = fromAim;
            }

            float fromPlayer = Vector2.DistanceSquared(owner.Center, npc.Center);
            if (fromPlayer < nearestDistance)
            {
                nearest = npc;
                nearestDistance = fromPlayer;
            }
        }
        return aimed ?? nearest;
    }
}

public sealed class YuFanTechnique : ModProjectile
{
    private const int PrimaryWindup = 12;
    private const int MartialRelease = 9;
    private const int DashStart = 4;
    private const int DashEnd = 20;
    private const int MaximumDashStep = 21;
    private const float FollowUpStoppingGap = 36f;

    private readonly System.Collections.Generic.HashSet<int> struck = new();
    private MartialAttack attack;
    private Vector2 followTarget;
    private int followTargetId = -1;
    private int followUpMana;
    private int age;
    private bool launched;

    public override string Texture => "DrunkenTwinForms/Assets/Wave";
    private int OwnerId => (int)Projectile.ai[0];
    private YuMove Move => (YuMove)(int)Projectile.ai[1];
    private int Tier => (int)Projectile.ai[2] >> 12;

    internal void Configure(MartialAttack cast, Vector2 target, int targetId, int manaPaid)
    {
        attack = cast;
        followTarget = target;
        followTargetId = targetId;
        followUpMana = targetId >= 0 ? manaPaid : 0;
    }

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 500;

    public override void SetDefaults()
    {
        Projectile.width = 20;
        Projectile.height = 20;
        Projectile.timeLeft = 90;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.hide = false;
        Projectile.noEnchantmentVisuals = true;
    }

    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((byte)age);
        writer.Write((byte)attack.Crit);
        writer.Write(attack.Damage);
        writer.Write(attack.Knockback);
        writer.Write((short)followTargetId);
        writer.Write(followTarget.X);
        writer.Write(followTarget.Y);
        writer.Write(launched);
        writer.Write((byte)followUpMana);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        int replicatedAge = reader.ReadByte();
        int crit = reader.ReadByte();
        int damage = reader.ReadInt32();
        float knockback = reader.ReadSingle();
        int targetId = reader.ReadInt16();
        Vector2 target = new(reader.ReadSingle(), reader.ReadSingle());
        bool released = reader.ReadBoolean();
        int manaPaid = reader.ReadByte();
        if (MartialCombatMath.Authority)
            return;

        age = replicatedAge;
        attack = new MartialAttack(damage, knockback, crit, Tier);
        followTargetId = targetId;
        followTarget = target;
        launched = released;
        followUpMana = manaPaid;
    }

    public override void AI()
    {
        if ((uint)OwnerId >= Main.maxPlayers || !MartialCombatMath.Available(Main.player[OwnerId]))
        {
            Projectile.Kill();
            return;
        }

        Player owner = Main.player[OwnerId];
        age++;
        switch (Move)
        {
            case YuMove.Primary:
                HoldCharge(owner);
                break;
            case YuMove.Martial:
                if (MartialCombatMath.Authority && age == MartialRelease)
                    ReleaseMartial(owner);
                Projectile.Center = owner.MountedCenter;
                break;
            case YuMove.Special:
                DashAcross(owner);
                break;
            case YuMove.FollowUp:
                Pursue(owner);
                break;
        }

        if (!Projectile.active)
            return;
        if (age >= (Move == YuMove.Primary ? 18 : Move == YuMove.Martial ? 14
            : Move == YuMove.Special ? DashEnd + 3 : YuFanCombat.FollowUpRange / 18 + 6))
        {
            if (Move == YuMove.FollowUp && struck.Count == 0 && followUpMana > 0
                && MartialCombatMath.Authority)
                YuCasting.Restore(owner, followUpMana);
            if (Move == YuMove.Special && Tier >= DustTempering.PlanteraTier && launched
                && MartialCombatMath.Authority)
                YuCasting.Restore(owner, 40);
            Projectile.Kill();
            return;
        }

        if (!Main.dedServ)
            Animate(owner);
    }

    private void HoldCharge(Player owner)
    {
        Projectile.Center = owner.MountedCenter + Projectile.velocity * 34f;
        if (!MartialCombatMath.Authority || launched || age < PrimaryWindup)
            return;

        if (!YuCasting.CanPay(owner, YuFanCombat.PrimaryMana))
        {
            Projectile.Kill();
            return;
        }

        Vector2 origin = SafeSpawnCenter(owner, Projectile.velocity, 42f);
        // A single displacement can place the visual spawn past a thin wall.
        if (!Collision.CanHitLine(owner.MountedCenter, 1, 1, origin, 1, 1))
            origin = owner.MountedCenter;
        int gustIndex = YuFanGust.Spawn(Projectile.GetSource_FromThis(), owner, origin, Projectile.velocity, attack);
        if ((uint)gustIndex >= Main.maxProjectiles)
        {
            Projectile.Kill();
            return;
        }
        if (!YuCasting.Pay(owner, YuFanCombat.PrimaryMana))
        {
            Main.projectile[gustIndex].Kill();
            Projectile.Kill();
            return;
        }
        launched = true;
        Projectile.netUpdate = true;
    }

    private void ReleaseMartial(Player owner)
    {
        SpawnWindWall(owner);
        SpawnWindBlades(owner);
        if (Tier >= DustTempering.PlanteraTier)
        {
            owner.GetModPlayer<MartialCombatPlayer>().GrantYuInvulnerability(24);
            YuCasting.Restore(owner, 40);
        }
        launched = true;
        Projectile.netUpdate = true;
    }

    private void SpawnWindWall(Player owner)
    {
        for (int i = 0; i < Main.maxProjectiles; i++)
        {
            Projectile current = Main.projectile[i];
            if (current.active && current.ModProjectile is YuFanWindWall wall && wall.OwnerId == OwnerId)
                current.Kill();
        }

        Vector2 center = SafeSpawnCenter(owner, Projectile.velocity, 98f);
        int index = Projectile.NewProjectile(Projectile.GetSource_FromThis(), center, Projectile.velocity,
            ModContent.ProjectileType<YuFanWindWall>(), 0, 0f, Main.myPlayer, OwnerId, Tier);
        if ((uint)index < Main.maxProjectiles)
            Main.projectile[index].netUpdate = true;
    }

    private void SpawnWindBlades(Player owner)
    {
        if (Tier < DustTempering.DungeonTier)
        {
            SpawnBlade(owner, Projectile.velocity, -1);
            return;
        }

        NPC[] targets = Main.npc.Where(npc => npc.active && MartialCombatMath.CanAutoTarget(npc)
                && Vector2.DistanceSquared(owner.MountedCenter, npc.Center) <= 640f * 640f
                && MartialCombatMath.Visible(owner.MountedCenter, npc))
            .OrderBy(npc => Vector2.DistanceSquared(followTarget, npc.Center))
            .Take(3)
            .ToArray();

        if (targets.Length == 0)
        {
            SpawnBlade(owner, Projectile.velocity, -1);
            return;
        }

        foreach (NPC target in targets)
        {
            Vector2 direction = (target.Center - owner.MountedCenter).SafeNormalize(Projectile.velocity);
            SpawnBlade(owner, direction, Tier >= DustTempering.HardmodeTier ? target.whoAmI : -1);
        }
    }

    private void SpawnBlade(Player owner, Vector2 direction, int targetId)
    {
        Vector2 origin = SafeSpawnCenter(owner, direction, 30f);
        int index = Projectile.NewProjectile(Projectile.GetSource_FromThis(),
            origin, direction * 21f, ModContent.ProjectileType<YuFanWindBlade>(),
            0, 0f, Main.myPlayer, OwnerId, targetId + 1, Tier);
        if ((uint)index < Main.maxProjectiles && Main.projectile[index].ModProjectile is YuFanWindBlade blade)
        {
            blade.Configure(attack);
            Main.projectile[index].netUpdate = true;
        }
    }

    private static Vector2 SafeSpawnCenter(Player owner, Vector2 direction, float distance)
    {
        Vector2 desired = direction.SafeNormalize(Vector2.UnitX) * distance;
        Vector2 safe = Collision.TileCollision(owner.position, desired, owner.width, owner.height,
            fallThrough: true, gravDir: (int)owner.gravDir);
        return owner.MountedCenter + safe;
    }

    private void DashAcross(Player owner)
    {
        if (age == DashStart && Tier >= DustTempering.PlanteraTier && !launched
            && MartialCombatMath.Authority)
        {
            owner.GetModPlayer<MartialCombatPlayer>().GrantYuInvulnerability(24);
            launched = true;
            Projectile.netUpdate = true;
        }

        if (age < DashStart || age > DashEnd)
        {
            if (age == DashEnd + 1 && MartialCombatMath.Authority)
                owner.GetModPlayer<MartialCombatPlayer>().SyncPositionAndStop();
            return;
        }

        Vector2 start = owner.MountedCenter;
        Vector2 desired = Projectile.velocity * 10.5f;
        Vector2 step = Collision.TileCollision(owner.position, desired, owner.width, owner.height,
            fallThrough: true, gravDir: (int)owner.gravDir);
        if (MartialCombatMath.Authority)
        {
            Vector2 end = start + step;
            if (step.LengthSquared() > .01f)
                StrikeDashPath(owner, start, end);

            owner.GetModPlayer<MartialCombatPlayer>().SetVelocity(step);
            if (Vector2.DistanceSquared(step, desired) > .25f)
            {
                owner.GetModPlayer<MartialCombatPlayer>().SyncPositionAndStop();
                age = DashEnd;
                Projectile.netUpdate = true;
            }
            else if (age == DashEnd)
                owner.GetModPlayer<MartialCombatPlayer>().SyncPositionAndStop();
        }

        Projectile.Center = owner.MountedCenter;
    }

    private void StrikeDashPath(Player owner, Vector2 start, Vector2 end)
    {
        foreach (NPC npc in Main.ActiveNPCs)
        {
            int rootId = MartialCombatMath.Root(npc).whoAmI;
            if (struck.Contains(rootId) || !MartialCombatMath.CanStrike(npc)
                || !MartialCombatMath.Visible(start, npc)
                || !MartialCombatMath.Along(start, end, 60f, npc.Hitbox))
                continue;

            struck.Add(rootId);
            YuLinks.ApplyBone(npc, attack.Tier);
            YuLinks.ApplySilence(npc);
            AddHitSpark(npc.Center);
        }
    }

    private void Pursue(Player owner)
    {
        Projectile.Center = owner.MountedCenter;
        if (!MartialCombatMath.Authority)
            return;
        if ((uint)followTargetId >= Main.maxNPCs || age < DashStart || age > DashEnd)
        {
            if (age == DashEnd + 1)
                owner.GetModPlayer<MartialCombatPlayer>().SyncPositionAndStop();
            return;
        }

        NPC target = Main.npc[followTargetId];
        if (!YuLinks.CanPursue(target) || !MartialCombatMath.Visible(owner.MountedCenter, target))
        {
            RefundFollowUp(owner);
            Projectile.Kill();
            return;
        }

        Vector2 from = owner.MountedCenter;
        Vector2 displacement = target.Center - from;
        float distance = displacement.Length();
        if (distance <= FollowUpStoppingGap + MaximumDashStep)
        {
            Vector2 desired = displacement.SafeNormalize(Projectile.velocity) * Math.Max(0f, distance - FollowUpStoppingGap);
            Vector2 safe = Collision.TileCollision(owner.position, desired, owner.width, owner.height,
                fallThrough: true, gravDir: (int)owner.gravDir);
            owner.position += safe;
            owner.GetModPlayer<MartialCombatPlayer>().SyncPositionAndStop();
            ResolveFollowUp(owner, target);
            if (struck.Count == 0)
                RefundFollowUp(owner);
            Projectile.Kill();
            return;
        }

        Vector2 direction = displacement.SafeNormalize(Projectile.velocity);
        Vector2 desiredStep = direction * MaximumDashStep;
        Vector2 step = Collision.TileCollision(owner.position, desiredStep, owner.width, owner.height,
            fallThrough: true, gravDir: (int)owner.gravDir);
        if (Vector2.DistanceSquared(step, desiredStep) > .25f)
        {
            owner.GetModPlayer<MartialCombatPlayer>().SyncPositionAndStop();
            RefundFollowUp(owner);
            Projectile.Kill();
            return;
        }

        owner.position += step;
        owner.GetModPlayer<MartialCombatPlayer>().SyncPositionAndStop();
        Projectile.Center = owner.MountedCenter;
        Projectile.velocity = direction;
        Projectile.netUpdate = age % 3 == 0;
    }

    private void ResolveFollowUp(Player owner, NPC primary)
    {
        if (!MartialCombatMath.CanStrike(primary) || !YuLinks.CanPursue(primary)
            || !MartialCombatMath.Visible(owner.MountedCenter, primary))
            return;

        int primaryRoot = MartialCombatMath.Root(primary).whoAmI;
        if (!struck.Contains(primaryRoot)
            && MartialCombatMath.Strike(owner, primary, owner.MountedCenter, attack, 1.25f, .75f, ballistic: true))
        {
            struck.Add(primaryRoot);
            YuLinks.ApplyBone(primary, attack.Tier);
            AddHitSpark(primary.Center);
            if (attack.Hardmode)
                SpawnFollowUpPellets(owner, primary);
        }

        if (Tier < DustTempering.PlanteraTier)
            return;

        foreach (NPC npc in Main.npc.Where(npc => npc.active)
            .OrderBy(npc => Vector2.DistanceSquared(primary.Center, npc.Center)))
        {
            if (struck.Count >= 10 || !YuLinks.CanPursue(npc)
                || !MartialCombatMath.Near(primary.Center, 264f, npc.Hitbox)
                || !MartialCombatMath.Visible(primary.Center, npc))
                continue;

            int rootId = MartialCombatMath.Root(npc).whoAmI;
            if (struck.Contains(rootId))
                continue;

            if (MartialCombatMath.Strike(owner, npc, primary.Center, attack, .78f, .2f, ballistic: true))
            {
                struck.Add(rootId);
                YuLinks.ApplyBone(npc, Tier);
                AddHitSpark(npc.Center);
            }
        }
    }

    private void SpawnFollowUpPellets(Player owner, NPC primary)
    {
        int emitted = 0;
        foreach (NPC npc in Main.npc.Where(npc => npc.active)
            .OrderBy(npc => Vector2.DistanceSquared(primary.Center, npc.Center)))
        {
            if (emitted >= 3 || !MartialCombatMath.CanAutoTarget(npc)
                || !MartialCombatMath.Near(primary.Center, 340f, npc.Hitbox)
                || !MartialCombatMath.Visible(primary.Center, npc))
                continue;

            Vector2 velocity = (npc.Center - primary.Center).SafeNormalize(Projectile.velocity) * 14f;
            int index = Projectile.NewProjectile(Projectile.GetSource_FromThis(), primary.Center,
                velocity, ModContent.ProjectileType<YuFanPellet>(), 0, 0f, Main.myPlayer, OwnerId, npc.whoAmI + 1, Tier);
            if ((uint)index < Main.maxProjectiles && Main.projectile[index].ModProjectile is YuFanPellet pellet)
            {
                pellet.Configure(attack);
                Main.projectile[index].netUpdate = true;
                emitted++;
            }
        }
    }

    private void RefundFollowUp(Player owner)
    {
        if (followUpMana <= 0)
            return;
        YuCasting.Restore(owner, followUpMana);
        followUpMana = 0;
    }

    private void Animate(Player owner)
    {
        Color color = YuFanVisuals.Glow;
        Lighting.AddLight(Projectile.Center, color.ToVector3() * .32f);
        if (age % 3 != 0)
            return;

        Vector2 across = Projectile.velocity.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
        Vector2 position = Move == YuMove.Primary
            ? owner.MountedCenter + Projectile.velocity * (28f + age * 1.2f)
            : Projectile.Center;
        Dust dust = Dust.NewDustPerfect(position + across * Main.rand.NextFloat(-18f, 18f),
            DustID.Cloud, -Projectile.velocity * .25f + across * Main.rand.NextFloat(-1f, 1f),
            100, color, .6f + age * .02f);
        dust.noGravity = true;
    }

    private static void AddHitSpark(Vector2 center)
    {
        for (int i = 0; i < 5; i++)
        {
            Vector2 velocity = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 5f) * 3.2f;
            Dust dust = Dust.NewDustPerfect(center, DustID.Cloud, velocity, 30,
                YuFanVisuals.Glow, .88f);
            dust.noGravity = true;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if ((uint)OwnerId >= Main.maxPlayers || !Main.player[OwnerId].active)
            return false;

        Player owner = Main.player[OwnerId];
        Color color = YuFanVisuals.Glow;
        Vector2 center = Move == YuMove.Primary
            ? owner.MountedCenter + Projectile.velocity * (27f + Math.Min(age, PrimaryWindup) * 1.4f)
            : Projectile.Center;
        float progress = MathHelper.Clamp(age / (float)Math.Max(1, Move == YuMove.Primary ? PrimaryWindup : 14), 0f, 1f);

        switch (Move)
        {
            case YuMove.Primary when !launched:
                YuFanVisuals.DrawGather(center, Projectile.velocity, progress, .95f);
                break;
            case YuMove.Martial when age >= MartialRelease - 3:
                YuFanVisuals.DrawGather(center, Projectile.velocity, (age - (MartialRelease - 3)) / 3f, .78f);
                break;
            case YuMove.Special:
            case YuMove.FollowUp:
                Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
                YuFanVisuals.DrawWhirl(center, direction, age, .8f);
                break;
        }
        return false;
    }
}

internal static class YuFanVisuals
{
    internal static readonly Color Glow = new(222, 136, 255);
    private static readonly Color Pale = new(248, 214, 255);

    internal static void DrawGather(Vector2 center, Vector2 facing, float progress, float opacity)
    {
        float rotation = facing.SafeNormalize(Vector2.UnitX).ToRotation();
        float pulse = .5f + .5f * MathF.Sin(progress * MathHelper.TwoPi * 1.5f);
        DustArt.Ring(center, MathHelper.Lerp(32f, 11f, progress), 18,
            Glow * (opacity * (.35f + .28f * pulse)), 2f, progress * MathHelper.TwoPi);
        DustArt.Line(center - facing * 17f, center + facing * (16f + progress * 9f),
            Pale * (opacity * (.7f + .18f * pulse)), 3f);
        Vector2 cross = new(MathF.Cos(rotation + MathHelper.PiOver2), MathF.Sin(rotation + MathHelper.PiOver2));
        DustArt.Line(center - cross * 8f, center + cross * 8f, Glow * (.62f * opacity), 2f);
    }

    internal static void DrawWhirl(Vector2 center, Vector2 direction, int age, float opacity)
    {
        Vector2 across = direction.RotatedBy(MathHelper.PiOver2);
        float phase = age * .24f;
        for (int strand = 0; strand < 3; strand++)
        {
            Vector2 previous = center - direction * 26f;
            for (int i = 1; i <= 5; i++)
            {
                float p = i / 5f;
                float angle = phase + strand * MathHelper.TwoPi / 3f + p * 2.8f;
                Vector2 point = center - direction * (26f - p * 52f)
                    + across * (MathF.Sin(angle) * (8f + p * 9f));
                DustArt.Line(previous, point, Glow * (.64f * opacity), 3.2f);
                DustArt.Line(previous, point, Pale * (.53f * opacity), 1.5f);
                previous = point;
            }
        }
    }
}
