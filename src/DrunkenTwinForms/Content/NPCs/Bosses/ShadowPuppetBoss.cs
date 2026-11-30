using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Common.Systems;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.NPCs.Bosses;

[AutoloadBossHead]
public sealed partial class ShadowPuppetBoss : ModNPC, IWindSenseRevealTarget
{
    private const float ArenaRadius = 780f;
    private const float ExecutionReach = 112f;
    private const int ExecutionDamagePercent = 15;
    private const float NeedleReach = 222f;
    private const float NeedleWidth = 30f;
    private const float ArcReach = 186f;
    private const float GoldRadiusX = 126f;
    private const float GoldRadiusY = 54f;
    private const float RingCenterLift = 27f;
    private const int ImpactTicks = 11;

    private enum Move : byte { Lunge, Reversal, Fan, Drop, Stitch, Echoes, RingToNeedle }
    private enum Shape : byte { Needle, Arc, Ring, Fan, Echoes }
    private enum Beat : byte { Waiting, Warning, Impact, Cancelled, Recovery, Exhausted }
    private readonly record struct Segment(Shape Shape, int Windup, int FollowThrough, int Damage, int Qi = 0);
    private sealed record Routine(Move Move, int Recovery, params Segment[] Segments);

    private static readonly Routine[] FirstAct =
    {
        new(Move.Lunge, 32, new Segment(Shape.Needle, 44, 8, 34, 30)),
        new(Move.Reversal, 36, new Segment(Shape.Arc, 33, 12, 30, 25), new Segment(Shape.Arc, 25, 10, 32, 25)),
        new(Move.Fan, 43, new Segment(Shape.Fan, 32, 12, 25)),
        new(Move.Drop, 58, new Segment(Shape.Ring, 55, 13, 46))
    };

    private static readonly Routine[] SecondAct =
    {
        new(Move.Stitch, 40, new Segment(Shape.Needle, 27, 8, 32, 25), new Segment(Shape.Needle, 23, 8, 36, 25),
            new Segment(Shape.Needle, 50, 11, 42, 35)),
        new(Move.Echoes, 45, new Segment(Shape.Echoes, 46, 15, 29)),
        new(Move.RingToNeedle, 52, new Segment(Shape.Ring, 52, 17, 50), new Segment(Shape.Needle, 30, 10, 44, 35))
    };

    private BossPosture posture;
    private ulong encounterId, nextStrikeId, until;
    private ulong? executionRecoveryAt;
    private PostureAttack strike;
    private Routine routine;
    private Segment segment;
    private int nextRoutine, segmentIndex, strikeTarget = -1, vacantTicks;
    private bool secondAct, arenaInitialized;
    private BoundaryStoneReference? challengeSource;
    private readonly HashSet<object> challengeParticipants = new();

    // Geometry is frozen at commitment and replicated together with the current beat.
    private Beat beat;
    private Move move;
    private Shape shape;
    private Vector2 origin, aim, mark;
    private int facing = 1, visualTicks;

    private Vector2 Arena => new(NPC.ai[0], NPC.ai[1]);
    internal bool IsExhausted => beat == Beat.Exhausted;

    internal void SetChallengeSource(BoundaryStoneReference source, SharedEntryPlayer challenger)
    {
        challengeSource = source;
        challengeParticipants.Add(challenger.ConnectionToken);
    }

    public override void SetStaticDefaults()
    {
        NPCID.Sets.MPAllowedEnemies[Type] = false;
        NPCID.Sets.ShouldBeCountedAsBoss[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = 58;
        NPC.height = 72;
        NPC.lifeMax = 4400;
        NPC.defense = 12;
        NPC.damage = 34;
        NPC.boss = true;
        NPC.aiStyle = -1;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.knockBackResist = 0;
        NPC.value = Item.buyPrice(gold: 3);
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath6;
        NPC.netAlways = true;
        if (!Main.dedServ)
            Music = MusicID.Boss2;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) =>
        NPC.lifeMax = (int)(NPC.lifeMax * balance * bossAdjustment);

    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;
    public override bool? CanBeHitByItem(Player player, Item item) => Participates(player) ? null : false;

    public override bool? CanBeHitByProjectile(Projectile projectile) =>
        (uint)projectile.owner < Main.maxPlayers && Participates(Main.player[projectile.owner]) ? null : false;

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (beat == Beat.Exhausted || beat == Beat.Recovery && move == Move.Drop)
            modifiers.Defense *= 0.5f;
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (!MartialCombatMath.Authority)
            return;
        if (Arena == Vector2.Zero)
        {
            NPC.ai[0] = NPC.Center.X;
            NPC.ai[1] = NPC.Center.Y;
        }
        arenaInitialized = true;
        RegisterPosture();
        SetBeat(Beat.Waiting, Main.GameUpdateCount, 50);
    }

    private void RegisterPosture()
    {
        if (encounterId != 0)
            BossPostureSystem.Unregister(NPC, encounterId);
        posture = new BossPosture(Main.GameUpdateCount);
        encounterId = BossPostureSystem.Register(NPC, posture, Participates, SelectStrike);
    }

    public override void AI()
    {
        if (!MartialCombatMath.Authority)
        {
            if (visualTicks >= 0)
                visualTicks--;
            return;
        }

        ulong now = Main.GameUpdateCount;
        if (posture == null || !posture.AdvanceTo(now))
            return;
        if (executionRecoveryAt is { } recovery && now >= recovery)
        {
            executionRecoveryAt = null;
            RegisterPosture();
            SetBeat(Beat.Waiting, now, 36);
        }
        visualTicks = now < until ? (int)(until - now) : 0;

        Player target = FindTarget();
        if (target == null)
        {
            if (vacantTicks == 0 && beat != Beat.Exhausted)
            {
                posture.TryCancelAttack(strike);
                strike = null;
                routine = null;
                SetBeat(Beat.Waiting, now, 42);
            }
            NPC.velocity *= 0.82f;
            if (++vacantTicks >= 150)
                Withdraw();
            return;
        }
        if (vacantTicks > 0)
        {
            vacantTicks = 0;
            if (beat != Beat.Exhausted)
                SetBeat(Beat.Waiting, now, 42);
        }
        NPC.timeLeft = 750;

        if (executionRecoveryAt.HasValue)
            return;

        if (posture.ExecutionWindow is { } window)
        {
            if (beat != Beat.Exhausted)
            {
                NPC.Center = MartialCombatMath.KeepInWorld(ClampToArena(NPC.Center + aim * 34f));
                if (strike?.ParriedPlayerIndex is int breakingPlayer)
                    NPC.PlayerInteraction(breakingPlayer);
                ClearShuttles();
                strike = null;
                routine = null;
                SetBeat(Beat.Exhausted, now, (int)(window.OpenedAtTick + BossPosture.ExhaustedTicks - now));
            }
            return;
        }
        if (beat == Beat.Exhausted)
            SetBeat(Beat.Waiting, now, 36);

        if (!secondAct && NPC.life <= NPC.lifeMax / 2)
        {
            secondAct = true;
            nextRoutine = 0;
            routine = null;
            bool cancelled = posture.TryCancelAttack(strike);
            strike = null;
            SetBeat(cancelled ? Beat.Cancelled : Beat.Waiting, now, cancelled ? 20 : 42);
            ShadowPuppetEncounter.Tell(target, "SecondAct");
            return;
        }

        if (beat == Beat.Warning && strike?.ParriedPlayerIndex is int parrier)
        {
            NPC.PlayerInteraction(parrier);
            SetBeat(Beat.Cancelled, now, Math.Max(ImpactTicks, visualTicks + segment.FollowThrough));
            return;
        }

        if (beat is Beat.Waiting or Beat.Recovery)
            Hover(target);
        if (beat == Beat.Warning && shape == Shape.Ring && visualTicks > segment.Windup / 2)
            NPC.velocity = new Vector2(0, -1.4f);
        else if (beat == Beat.Warning)
            NPC.velocity = Vector2.Zero;
        if (now < until)
            return;

        switch (beat)
        {
            case Beat.Warning:
                ResolveImpact();
                SetBeat(Beat.Impact, now, ImpactTicks + segment.FollowThrough);
                break;
            case Beat.Impact:
            case Beat.Cancelled:
                AdvanceRoutine(target, now);
                break;
            default:
                Routine[] act = secondAct ? SecondAct : FirstAct;
                routine = act[nextRoutine];
                nextRoutine = (nextRoutine + 1) % act.Length;
                segmentIndex = 0;
                StartSegment(target, now);
                break;
        }
    }

    private void AdvanceRoutine(Player target, ulong now)
    {
        strike = null;
        if (routine != null && ++segmentIndex < routine.Segments.Length)
        {
            StartSegment(target, now);
            return;
        }
        if (routine == null)
        {
            SetBeat(Beat.Waiting, now, 28);
            return;
        }
        if (move == Move.Drop && beat == Beat.Impact)
            facing = -facing;
        SetBeat(Beat.Recovery, now, routine.Recovery);
    }

    private void StartSegment(Player target, ulong now)
    {
        segment = routine.Segments[segmentIndex];
        move = routine.Move;
        shape = segment.Shape;
        strikeTarget = target.whoAmI;
        if (shape is Shape.Needle or Shape.Arc)
        {
            int side = NPC.Center.X <= target.Center.X ? -1 : 1;
            if (move == Move.Reversal && segmentIndex == 1)
                side = facing;
            NPC.Center = MartialCombatMath.KeepInWorld(ClampToArena(
                target.Center + new Vector2(side * 130, -14)));
        }
        origin = NPC.Center;
        mark = MartialCombatMath.KeepInWorld(target.Bottom - new Vector2(0, 12));
        aim = (target.Center - origin).SafeNormalize(new Vector2(facing, 0));
        facing = aim.X < 0 ? -1 : 1;
        strike = shape switch
        {
            Shape.Needle or Shape.Arc => posture.BeginAttack(++nextStrikeId, PostureCue.Red,
                now + (ulong)segment.Windup, segment.Qi),
            Shape.Ring => posture.BeginAttack(++nextStrikeId, PostureCue.Gold, now + (ulong)segment.Windup, 0),
            _ => null
        };
        SetBeat(Beat.Warning, now, segment.Windup);
    }

    private void SetBeat(Beat next, ulong now, int duration)
    {
        beat = next;
        until = now + (ulong)duration;
        visualTicks = duration;
        NPC.velocity = Vector2.Zero;
        NPC.netUpdate = true;
    }

    internal bool Participates(Player player) => MartialCombatMath.Available(player)
        && (!arenaInitialized || Vector2.DistanceSquared(player.Center, Arena) <= ArenaRadius * ArenaRadius);

    bool IWindSenseRevealTarget.CanRevealWithWindSense(Player caster) => shape == Shape.Echoes
        && beat is Beat.Warning or Beat.Impact && Participates(caster);

    private Player FindTarget()
    {
        Player nearest = null;
        float closest = float.MaxValue;
        foreach (Player player in Main.ActivePlayers)
        {
            if (!Participates(player))
                continue;
            if (challengeSource.HasValue && NPC.playerInteraction[player.whoAmI])
                challengeParticipants.Add(player.GetModPlayer<SharedEntryPlayer>().ConnectionToken);
            float distance = NPC.DistanceSQ(player.Center);
            if (distance < closest)
            {
                closest = distance;
                nearest = player;
            }
        }
        if (nearest != null)
            NPC.target = nearest.whoAmI;
        return nearest;
    }

    private Vector2 ClampToArena(Vector2 point)
    {
        Vector2 offset = point - Arena;
        float limit = ArenaRadius - 64;
        return offset.LengthSquared() > limit * limit ? Arena + offset.SafeNormalize(Vector2.Zero) * limit : point;
    }

    private void Hover(Player target)
    {
        if (beat == Beat.Recovery && move == Move.Drop)
            return;
        int side = NPC.Center.X < target.Center.X ? -1 : 1;
        Vector2 desired = ClampToArena(target.Center + new Vector2(side * 150f, -68f));
        Vector2 delta = desired - NPC.Center;
        NPC.velocity = delta.LengthSquared() > 1600 ? delta.SafeNormalize(Vector2.Zero) * 5.4f : delta * 0.12f;
    }

    private PostureAttack SelectStrike(Player player)
    {
        if (beat != Beat.Warning || strike == null || !Intersects(player))
            return null;
        return strike;
    }

    private bool Intersects(Player player)
    {
        if (shape == Shape.Ring)
        {
            Vector2 nearest = Vector2.Clamp(mark, player.Hitbox.TopLeft(), player.Hitbox.BottomRight());
            Vector2 normalized = (nearest - mark) / new Vector2(GoldRadiusX, GoldRadiusY);
            return normalized.LengthSquared() <= 1f && MartialCombatMath.Visible(mark, player);
        }

        if (shape is not (Shape.Needle or Shape.Arc) || player.whoAmI != strikeTarget
            || !MartialCombatMath.Visible(origin, player))
            return false;
        return shape == Shape.Needle
            ? MartialCombatMath.Along(origin, origin + aim * NeedleReach, NeedleWidth, player.Hitbox)
            : MartialCombatMath.Along(origin, origin + aim * ArcReach, 85f, player.Hitbox);
    }

    private void ResolveImpact()
    {
        if (shape is Shape.Fan or Shape.Echoes)
        {
            FireShuttles();
            return;
        }
        NPC.Center = MartialCombatMath.KeepInWorld(shape == Shape.Ring
            ? mark - new Vector2(0, RingCenterLift)
            : ClampToArena(origin + aim * 45f));
        foreach (Player player in Main.ActivePlayers)
        {
            if (Participates(player) && strike?.IsParriedFor(player.whoAmI) != true && Intersects(player))
                Hurt(player, shape == Shape.Ring ? mark : origin, segment.Damage);
        }
    }

    internal void Hurt(Player player, Vector2 source, int damage)
    {
        if (!MartialCombatMath.Authority || !Participates(player))
            return;
        int scaled = WardenTrials.ScaleDamage(NPC, Main.masterMode ? damage * 3 / 2 : Main.expertMode ? damage * 5 / 4 : damage);
        double dealt = player.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), scaled,
            player.Center.X < source.X ? -1 : 1, out Player.HurtInfo hit, quiet: true,
            cooldownCounter: ImmunityCooldownID.Bosses);
        if (dealt > 0 && Main.netMode == NetmodeID.Server)
            NetMessage.SendPlayerHurt(player.whoAmI, hit);
    }

    private Vector2 EchoOrigin(int side) => origin + new Vector2(side * 134, -32);

    private void FireShuttles()
    {
        if (shape == Shape.Fan)
        {
            for (int i = -2; i <= 2; i++)
                Launch(origin, aim.RotatedBy(i * 0.19) * 9.2f);
        }
        else
        {
            for (int side = -1; side <= 1; side++)
            {
                Vector2 start = side == 0 ? origin : EchoOrigin(side);
                Launch(start, (mark - start).SafeNormalize(aim) * 10.5f);
            }
        }
    }

    private void Launch(Vector2 start, Vector2 velocity)
    {
        int slot = Projectile.NewProjectile(NPC.GetSource_FromAI(), start, velocity,
            ModContent.ProjectileType<ShadowPuppetShuttle>(), 0, 0, Main.myPlayer, ai0: segment.Damage);
        if ((uint)slot < Main.maxProjectiles && Main.projectile[slot].ModProjectile is ShadowPuppetShuttle shuttle)
            shuttle.Boss = this;
    }

    private void ClearShuttles()
    {
        foreach (Projectile projectile in Main.ActiveProjectiles)
        {
            if (projectile.ModProjectile is ShadowPuppetShuttle shuttle && shuttle.Boss == this)
                projectile.Kill();
        }
    }

    internal bool TryExecute(Player player)
    {
        ulong now = Main.GameUpdateCount;
        if (!MartialCombatMath.Authority || posture == null || !Participates(player) || !NPC.active
            || !MartialCombatMath.Near(NPC.Center, ExecutionReach, player.Hitbox)
            || !MartialCombatMath.Visible(NPC.Center, player) || !posture.AdvanceTo(now)
            || posture.ExecutionWindow is not { } window || !posture.TryExecute(window.Id, player.whoAmI))
            return false;

        if (strike?.ParriedPlayerIndex is int parrier)
            NPC.PlayerInteraction(parrier);
        NPC.PlayerInteraction(player.whoAmI);
        executionRecoveryAt = window.OpenedAtTick + BossPosture.ExhaustedTicks;
        if (beat != Beat.Exhausted)
        {
            ClearShuttles();
            strike = null;
            routine = null;
        }
        SetBeat(Beat.Exhausted, now, (int)(executionRecoveryAt.Value - now));
        int damage = Math.Max(1, (int)(NPC.lifeMax * (long)ExecutionDamagePercent / 100));
        damage = WindSenseExposure.ScaleExecutionDamage(NPC, player, damage);
        var hit = new NPC.HitInfo
        {
            Damage = damage,
            SourceDamage = damage,
            HitDirection = player.Center.X < NPC.Center.X ? 1 : -1
        };
        if (NPC.StrikeNPC(hit, noPlayerInteraction: true) > 0)
        {
            player.GetModPlayer<JingyuanPlayer>().Restore(35);
            player.GetModPlayer<InnerWayPlayer>().RewardExecution();
        }
        if (Main.netMode == NetmodeID.Server)
        {
            NetMessage.SendStrikeNPC(NPC, hit);
            NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
        }
        ShadowPuppetEncounter.Tell(player, NPC.active ? "Executed" : "ExecutionVictory");
        return true;
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<ShadowPuppetThread>(), 1, 4, 6));
        npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<ShadowPuppetTrainingNotes>()));
    }

    public override void OnKill()
    {
        if (!MartialCombatMath.Authority)
            return;
        ClearShuttles();
        BossPostureSystem.Unregister(NPC, encounterId);
        if (WardenTrials.For(NPC) == null)
            ModContent.GetInstance<ShadowPuppetEncounter>().RewardFirstVictory(NPC, Participates);
    }

    internal void Withdraw()
    {
        ClearShuttles();
        BossPostureSystem.Unregister(NPC, encounterId);
        NPC.active = false;
        if (challengeSource is { } source && BoundaryStoneTravelSystem.ValidStone(source))
        {
            foreach (Player player in Main.ActivePlayers)
            {
                var session = player.GetModPlayer<SharedEntryPlayer>();
                if (!challengeParticipants.Contains(session.ConnectionToken))
                    continue;
                session.FailedChallenge = source;
                ShadowPuppetEncounter.Tell(player, "RetryReady");
            }
        }
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((byte)beat);
        writer.Write((byte)move);
        writer.Write((byte)shape);
        writer.Write((byte)segmentIndex);
        writer.Write((sbyte)facing);
        writer.Write((short)visualTicks);
        writer.WriteVector2(origin);
        writer.WriteVector2(aim);
        writer.WriteVector2(mark);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        arenaInitialized = true;
        beat = (Beat)reader.ReadByte();
        move = (Move)reader.ReadByte();
        shape = (Shape)reader.ReadByte();
        segmentIndex = reader.ReadByte();
        facing = reader.ReadSByte();
        visualTicks = reader.ReadInt16();
        origin = reader.ReadVector2();
        aim = reader.ReadVector2();
        mark = reader.ReadVector2();
    }

    internal bool TryHitWithShuttle(Projectile projectile, Player player)
    {
        if (!Participates(player) || !player.Hitbox.Intersects(projectile.Hitbox)
            || !MartialCombatMath.Visible(projectile.Center, player))
            return false;
        Hurt(player, projectile.Center, (int)projectile.ai[0]);
        return true;
    }
}

public sealed class ShadowPuppetShuttle : ModProjectile
{
    internal ShadowPuppetBoss Boss { get; set; }

    public override void SetDefaults()
    {
        Projectile.width = 18;
        Projectile.height = 14;
        Projectile.timeLeft = 100;
        Projectile.netImportant = true;
    }

    public override void AI()
    {
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (!MartialCombatMath.Authority)
            return;
        if (Boss?.NPC is not { active: true, life: > 0 } npc || npc.ModNPC != Boss)
        {
            Projectile.Kill();
            return;
        }
        foreach (Player player in Main.ActivePlayers)
        {
            if (Boss.TryHitWithShuttle(Projectile, player))
            {
                Projectile.Kill();
                break;
            }
        }
    }
}
