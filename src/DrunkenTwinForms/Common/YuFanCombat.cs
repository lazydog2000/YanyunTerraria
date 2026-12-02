using System;
using System.IO;
using System.Linq;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using ArmStretch = Terraria.Player.CompositeArmStretchAmount;

namespace DrunkenTwinForms.Common;

internal static class YuFanCombat
{
    internal const int FollowUpMana = 8;
    internal const int DungeonFollowUpMana = 5;
    internal const int PrimaryMana = 6;
    internal const int FollowUpRange = 360;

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

        int targetOrFacing = followTarget?.whoAmI ?? (owner.direction < 0 ? 1 : 0);
        int index = Projectile.NewProjectile(owner.GetSource_ItemUse(owner.HeldItem),
            owner.MountedCenter, direction, ModContent.ProjectileType<YuFanTechnique>(), 0, 0f,
            Main.myPlayer, owner.whoAmI, (int)move, (attack.Tier << 12) | targetOrFacing);
        if ((uint)index >= Main.maxProjectiles
            || Main.projectile[index].ModProjectile is not YuFanTechnique technique)
            return false;

        technique.Configure(attack, target, followTarget, YuCasting.ManaCost(owner, pay));
        Main.projectile[index].netUpdate = true;
        if (move != YuMove.Primary && !YuCasting.Pay(owner, pay))
        {
            Main.projectile[index].Kill();
            return false;
        }

        switch (move)
        {
            case YuMove.Primary:
                lockTicks = YuFanTechnique.PrimaryDuration;
                break;
            case YuMove.Martial:
                lockTicks = YuFanTechnique.MartialDuration;
                break;
            case YuMove.Special:
                lockTicks = 30;
                break;
            case YuMove.FollowUp:
                lockTicks = YuFanTechnique.FollowUpDuration;
                owner.GetModPlayer<MartialCombatPlayer>().GrantYuInvulnerability(YuFanTechnique.DashEnd + 1);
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
    internal const int PrimaryWindup = 42;
    private const int MartialRelease = 9;
    private const int BackflipTicks = 26;
    private const int DashStart = 4;
    internal const int DashEnd = 20;
    private const int FollowUpHitInterval = 12;
    private const int FollowUpLastHit = FollowUpHitInterval * 3;
    private const int FollowUpRecovery = 6;
    private const int MaximumDashStep = 21;
    private const float FollowUpStoppingGap = 30f;
    private const float FollowUpHitReach = 70f;
    internal const int PrimaryDuration = PrimaryWindup + 6;
    internal const int MartialDuration = MartialRelease + BackflipTicks + 1;
    internal const int FollowUpDuration = DashEnd + FollowUpLastHit + FollowUpRecovery + 2;

    private static readonly (float Ready, float Contact, float Finish, float Lean)[] FanSwings =
    {
        (-1.35f, -.14f, .92f, .17f),
        (1.48f, .16f, -1.05f, -.15f),
        (-1.8f, -.48f, .55f, .22f),
        (-1.24f, .06f, 1.48f, .34f)
    };

    private readonly System.Collections.Generic.HashSet<int> struck = new();
    private MartialAttack attack;
    private Vector2 followTarget;
    private int followTargetId = -1;
    private ulong followTargetIdentity;
    private int followUpMana;
    private int age;
    private int comboStart;
    private int comboSide;
    private int followUpHitAge = -6;
    private int playedHitAge = -6;
    private bool launched;
    private bool dashMarked;
    private bool playedDashMark;
    private bool playedMoveCue;
    private bool playedPrimaryRelease;

    public override string Texture => "DrunkenTwinForms/Assets/Wave";
    private int OwnerId => (int)Projectile.ai[0];
    private YuMove Move => (YuMove)(int)Projectile.ai[1];
    private int Tier => (int)Projectile.ai[2] >> 12;

    internal void Configure(MartialAttack cast, Vector2 target, NPC enemy, int manaPaid)
    {
        attack = cast;
        followTarget = target;
        if (enemy != null)
        {
            followTargetId = enemy.whoAmI;
            followTargetIdentity = enemy.GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().EnsureIdentity();
            followUpMana = manaPaid;
        }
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
        if (Move == YuMove.FollowUp)
        {
            writer.Write((byte)comboStart);
            writer.Write((sbyte)followUpHitAge);
        }
        else if (Move == YuMove.Special)
            writer.Write(dashMarked);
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
        int windupEnd = 0;
        int hitAge = -6;
        bool marked = false;
        if (Move == YuMove.FollowUp)
        {
            windupEnd = reader.ReadByte();
            hitAge = reader.ReadSByte();
        }
        else if (Move == YuMove.Special)
            marked = reader.ReadBoolean();
        if (MartialCombatMath.Authority)
            return;

        age = replicatedAge;
        attack = new MartialAttack(damage, knockback, crit, Tier);
        followTargetId = targetId;
        followTarget = target;
        launched = released;
        followUpMana = manaPaid;
        comboStart = windupEnd;
        followUpHitAge = hitAge;
        dashMarked = marked;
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
                if (age > MartialRelease && age < MartialDuration)
                    Backflip(owner);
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
        if (age >= (Move == YuMove.Primary ? PrimaryDuration : Move == YuMove.Martial ? MartialDuration
            : Move == YuMove.Special ? DashEnd + 3 : FollowUpDuration))
        {
            if (Move == YuMove.FollowUp && struck.Count == 0 && MartialCombatMath.Authority)
                RefundFollowUp(owner);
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

    private void Backflip(Player owner)
    {
        int castFacing = ((int)Projectile.ai[2] & 1) == 0 ? 1 : -1;
        int facing = MathF.Abs(Projectile.velocity.X) < .01f ? castFacing : Math.Sign(Projectile.velocity.X);
        float progress = (age - MartialRelease) / (float)BackflipTicks;
        if (!Main.dedServ)
            owner.GetModPlayer<YuAerialDrawPlayer>().SetRotation(-facing * owner.gravDir * MathHelper.TwoPi * progress);
        if (!MartialCombatMath.Authority)
            return;

        float previous = progress - 1f / BackflipTicks;
        // Take the difference between adjacent points on the arc, so a blocked step never jumps through a tile.
        float heightStep = 62f * 4f * (progress * (1f - progress) - previous * (1f - previous));
        MoveOwner(owner, new Vector2(-facing * (84f / BackflipTicks), -owner.gravDir * heightStep));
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
            if (!dashMarked)
            {
                dashMarked = true;
                Projectile.netUpdate = true;
            }
            AddHitSpark(npc.Center);
        }
    }

    private void Pursue(Player owner)
    {
        Projectile.Center = owner.MountedCenter;
        if (!MartialCombatMath.Authority || age < DashStart)
            return;

        if (comboStart > 0 && age - comboStart > FollowUpLastHit)
        {
            if (age - comboStart >= FollowUpLastHit + FollowUpRecovery)
                EndPursuit(owner);
            return;
        }

        if ((uint)followTargetId >= Main.maxNPCs)
        {
            EndPursuit(owner);
            return;
        }
        NPC target = Main.npc[followTargetId];
        if (!MartialCombatMath.CanStrike(target)
            || target.GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().EnsureIdentity() != followTargetIdentity
            || !MartialCombatMath.Visible(owner.MountedCenter, target)
            || (comboStart == 0 && (!YuLinks.CanPursue(target) || age > DashEnd)))
        {
            EndPursuit(owner);
            return;
        }

        Vector2 from = owner.MountedCenter;
        Vector2 displacement = target.Center - from;
        float distance = displacement.Length();
        if (comboStart == 0)
        {
            Projectile.velocity = displacement.SafeNormalize(Projectile.velocity);
            Vector2 desired = Projectile.velocity * MathHelper.Clamp(distance - FollowUpStoppingGap, 0f, MaximumDashStep);
            Vector2 step = MoveOwner(owner, desired);
            if (distance > FollowUpStoppingGap + MaximumDashStep)
            {
                if (Vector2.DistanceSquared(step, desired) > .25f)
                    EndPursuit(owner);
                else
                    Projectile.netUpdate = age % 3 == 0;
                return;
            }
            comboStart = age;
            comboSide = Projectile.velocity.X == 0f ? owner.direction : Math.Sign(Projectile.velocity.X);
            Projectile.netUpdate = true;
        }

        int elapsed = age - comboStart;
        if (distance > FollowUpHitReach * 1.5f)
        {
            EndPursuit(owner);
            return;
        }

        // Stay beside the lifted target while keeping the later hits inside melee reach.
        float gap = comboSide * FollowUpStoppingGap;
        Vector2 offset = target.Center - owner.MountedCenter - new Vector2(gap, owner.gravDir * 16f);
        MoveOwner(owner, Vector2.Clamp(offset * .45f, new Vector2(-7f, -9f), new Vector2(7f, 9f)));
        Projectile.velocity = (target.Center - owner.MountedCenter).SafeNormalize(Projectile.velocity);
        MartialCombatPlayer combat = owner.GetModPlayer<MartialCombatPlayer>();
        if (combat.YuInvulnerabilityTicks <= 1)
            combat.GrantYuInvulnerability(4);

        if (elapsed % FollowUpHitInterval == 0 && MartialCombatMath.Near(owner.MountedCenter, FollowUpHitReach, target.Hitbox)
            && MartialCombatMath.Visible(owner.MountedCenter, target))
        {
            bool finisher = elapsed == FollowUpLastHit;
            if (MartialCombatMath.Strike(owner, target, owner.MountedCenter, attack,
                finisher ? .44f : .27f, 0f, ballistic: true))
            {
                AddHitSpark(target.Center);
                followUpHitAge = age;
                if (struck.Count == 0)
                    ResolveFirstFollowUpHit(owner, target);
                if (MartialCombatMath.CanControl(target))
                {
                    YuLinks.ApplyAirborne(target);
                    if (finisher)
                        MartialCombatMath.Push(target, new Vector2(owner.Center.X, target.Center.Y), 11f);
                    else
                    {
                        target.velocity.Y = Math.Min(target.velocity.Y, elapsed == 0 ? -6.5f : -2.8f);
                        target.netUpdate = true;
                    }
                }
                Projectile.netUpdate = true;
            }
        }
    }

    private Vector2 MoveOwner(Player owner, Vector2 desired)
    {
        Vector2 step = Collision.TileCollision(owner.position, desired, owner.width, owner.height,
            fallThrough: desired.Y * owner.gravDir <= 0f, gravDir: (int)owner.gravDir);
        owner.position += step;
        owner.GetModPlayer<MartialCombatPlayer>().SyncPositionAndStop();
        Projectile.Center = owner.MountedCenter;
        return step;
    }

    private void EndPursuit(Player owner)
    {
        if (struck.Count == 0)
            RefundFollowUp(owner);
        Projectile.Kill();
    }

    private void ResolveFirstFollowUpHit(Player owner, NPC primary)
    {
        struck.Add(MartialCombatMath.Root(primary).whoAmI);
        YuLinks.ApplyBone(primary, attack.Tier);
        if (attack.Hardmode)
            SpawnFollowUpPellets(owner, primary);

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
        if (Move == YuMove.FollowUp)
        {
            FollowUpPose(owner).Apply(owner);
            if (playedHitAge != followUpHitAge)
            {
                playedHitAge = followUpHitAge;
                bool finisher = followUpHitAge - comboStart == FollowUpLastHit;
                SoundEngine.PlaySound(SoundID.Item1 with { Pitch = finisher ? -.34f : .15f,
                    Volume = finisher ? .70f : .50f }, owner.Center);
                if (!MartialCombatMath.Authority)
                    AddHitSpark(Projectile.Center + Projectile.velocity * 32f);
            }
        }
        if (!playedMoveCue && age >= (Move == YuMove.Martial ? MartialRelease + 1 : Move == YuMove.Primary ? 1 : DashStart))
        {
            playedMoveCue = true;
            var cue = Move == YuMove.Primary
                ? SoundID.Item29 with { Volume = .38f, Pitch = .42f }
                : SoundID.Item1 with { Volume = .39f, Pitch = Move == YuMove.Martial ? -.14f : .38f };
            SoundEngine.PlaySound(cue, owner.Center);
        }
        if (dashMarked && !playedDashMark)
        {
            playedDashMark = true;
            SoundEngine.PlaySound(SoundID.Item8 with { Volume = .37f, Pitch = -.37f }, owner.Center);
        }
        if (Move == YuMove.Primary && launched && !playedPrimaryRelease)
        {
            playedPrimaryRelease = true;
            SoundEngine.PlaySound(SoundID.Item29 with { Volume = .63f, Pitch = -.30f }, Projectile.Center);
        }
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

    private YuAerialPose FollowUpPose(Player owner)
    {
        float heading = Projectile.velocity.ToRotation();
        float side = MathF.Abs(Projectile.velocity.X) < .08f ? owner.direction : Math.Sign(Projectile.velocity.X);
        float mirror = side * owner.gravDir;
        if (comboStart == 0)
            return new(.22f * mirror, heading - 1.35f * mirror, heading + 1.75f * mirror, ArmStretch.ThreeQuarters);

        int elapsed = age - comboStart;
        int index = Math.Clamp((elapsed + FollowUpHitInterval / 2) / FollowUpHitInterval, 0, FanSwings.Length - 1);
        int swingTime = elapsed - index * FollowUpHitInterval;
        var swing = FanSwings[index];
        float stroke = swingTime < 0
            ? MathHelper.SmoothStep(swing.Ready, swing.Contact, MathHelper.Clamp((swingTime + 6f) / 6f, 0f, 1f))
            : MathHelper.SmoothStep(swing.Contact, swing.Finish, MathHelper.Clamp(swingTime / 5f, 0f, 1f));
        float lean = MathHelper.Lerp(.4f, 1f, 1f - Math.Min(Math.Abs(swingTime), 6) / 6f);
        return new(swing.Lean * lean * mirror, heading + stroke * mirror,
            heading + (1.7f - stroke * .3f) * mirror, ArmStretch.Full, -.28f * mirror);
    }

    private static void AddHitSpark(Vector2 center)
    {
        if (Main.dedServ)
            return;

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
        Vector2 center = Move == YuMove.Primary
            ? owner.MountedCenter + Projectile.velocity * (27f + Math.Min(age, PrimaryWindup) * 1.4f)
            : Projectile.Center;
        float progress = MathHelper.Clamp(age / (float)PrimaryWindup, 0f, 1f);

        if (!owner.invis && (Move != YuMove.Primary || !launched) && owner.HeldItem.ModItem is YuFan)
        {
            float aim = Projectile.velocity.ToRotation();
            Main.instance.LoadItem(owner.HeldItem.type);
            float rotation = Move == YuMove.Martial ? owner.GetModPlayer<YuAerialDrawPlayer>().Rotation : 0f;
            YuAerialPose pose = Move == YuMove.FollowUp
                ? FollowUpPose(owner) : new(rotation, aim, aim, ArmStretch.Full);
            pose.DrawWeapon(owner, TextureAssets.Item[owner.HeldItem.type].Value,
                Color.Lerp(lightColor, Color.White, .45f));
        }

        switch (Move)
        {
            case YuMove.Primary when !launched:
                YuFanVisuals.DrawGather(center, Projectile.velocity, progress, .95f);
                break;
            case YuMove.Martial when age >= MartialRelease - 3 && age <= MartialRelease:
                YuFanVisuals.DrawGather(center, Projectile.velocity, (age - (MartialRelease - 3)) / 3f, .78f);
                break;
            case YuMove.FollowUp:
                float flash = MathHelper.Clamp(1f - (age - followUpHitAge) / 6f, 0f, 1f);
                Vector2 facing = Projectile.velocity.SafeNormalize(Vector2.UnitX);
                YuFanVisuals.DrawWhirl(center + facing * (flash * 19f), facing, age, .66f + flash * .34f);
                break;
            case YuMove.Special:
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

    internal static void DrawGather(Vector2 center, Vector2 facing, float progress, float opacity)
    {
        float rotation = facing.SafeNormalize(Vector2.UnitX).ToRotation();
        MartialTechniqueSprites.Draw(TechniqueSprite.YuVortex, center, progress,
            Vector2.Lerp(new Vector2(54f, 42f), new Vector2(31f, 24f), progress), rotation,
            Color.White * (opacity * (.50f + .42f * progress)));
    }

    internal static void DrawWhirl(Vector2 center, Vector2 direction, int age, float opacity) =>
        MartialTechniqueSprites.Draw(TechniqueSprite.YuVortex, center, MartialTechniqueSprites.Loop(age, 3),
            new Vector2(58f, 50f), direction.ToRotation(), Color.White * (opacity * .78f));
}
