using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.NPCs.Bosses;

[AutoloadBossHead]
public sealed partial class RampartWardenBoss : ModNPC
{
    internal const int BodyWidth = 40, BodyHeight = 52;
    private const float ArenaRadius = 680f;
    private const float RushSpeed = 11f;
    private const float GoldHalfWidth = 92f, GoldHeight = 34f;
    private const float BladeWidth = 19f;
    private const int ExecutionPercent = 15;

    private enum Move : byte { Plain, RedChain, Charge, Gold }
    private enum Beat : byte { Wait, Warning, Impact, Cancelled, Rush, Recovery, Phase, Exhausted }

    private readonly record struct Cut(int Warning, int FollowThrough, int Damage, int Qi, int CuePose, int HitPose);
    private static readonly Cut Plain = new(33, 16, 38, 0, 1, 2);
    private static readonly Cut[] FirstCuts =
    {
        new(46, 17, 44, 25, 4, 5),
        new(40, 19, 48, 30, 6, 7),
        new(54, 25, 56, 40, 8, 9)
    };
    private static readonly Cut[] SecondCuts =
    {
        new(40, 15, 49, 25, 4, 5),
        new(34, 17, 53, 30, 6, 7),
        new(49, 23, 62, 40, 8, 9)
    };
    private static readonly Move[] FirstAct = { Move.Plain, Move.RedChain, Move.Charge, Move.Gold };
    private static readonly Move[] SecondAct = { Move.RedChain, Move.Charge, Move.Gold, Move.RedChain, Move.Gold };

    private readonly HashSet<object> participants = new();
    private readonly HashSet<object> rushHits = new();
    private BoundaryStoneReference? challengeSource;
    private BossPosture posture;
    private PostureAttack strike;
    private ulong encounter, attackId, until, executionRecovery;
    private bool secondAct;
    private int vacant, nextMove, cutIndex, facing = 1, visualTicks, chaseTicks;
    private float fallSpeed;
    private Move move;
    private Beat beat;
    private Vector2 origin, mark;

    public override string Texture => "DrunkenTwinForms/Assets/Bosses/RampartWardenPoses";
    public override string BossHeadTexture => "DrunkenTwinForms/Content/NPCs/Bosses/RampartWardenBoss_Head_Boss";

    private Vector2 Arena => new(NPC.ai[0], NPC.ai[1]);
    private Cut CurrentCut => move == Move.Plain ? Plain : (secondAct ? SecondCuts : FirstCuts)[cutIndex];

    public override void SetStaticDefaults() => NPCID.Sets.ShouldBeCountedAsBoss[Type] = true;

    public override void SetDefaults()
    {
        NPC.width = BodyWidth;
        NPC.height = BodyHeight;
        NPC.lifeMax = 5200;
        NPC.defense = 17;
        NPC.damage = 44;
        NPC.boss = true;
        NPC.aiStyle = -1;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.knockBackResist = 0;
        NPC.value = Item.buyPrice(gold: 4);
        NPC.HitSound = SoundID.NPCHit4;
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

    public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone)
    {
        if (MartialCombatMath.Authority && damageDone > 0 && Participates(player))
            Remember(player);
    }

    public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone)
    {
        if (MartialCombatMath.Authority && damageDone > 0 && (uint)projectile.owner < Main.maxPlayers
            && Participates(Main.player[projectile.owner]))
            Remember(Main.player[projectile.owner]);
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (beat == Beat.Exhausted || beat == Beat.Recovery && move is Move.Charge or Move.Gold)
            modifiers.Defense *= .5f;
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (!MartialCombatMath.Authority)
            return;
        if (Arena == Vector2.Zero)
        {
            NPC.ai[0] = NPC.Bottom.X;
            NPC.ai[1] = NPC.Bottom.Y;
        }
        RegisterPosture();
        SetBeat(Beat.Wait, Main.GameUpdateCount, 43);
    }

    private void RegisterPosture()
    {
        BossPostureSystem.Unregister(NPC, encounter);
        posture = new BossPosture(Main.GameUpdateCount);
        encounter = BossPostureSystem.Register(NPC, posture, Participates, SelectStrike);
    }

    internal void SetChallengeSource(BoundaryStoneReference source, Player challenger)
    {
        challengeSource = source;
        Remember(challenger);
    }

    internal bool Participates(Player player) => MartialCombatMath.Available(player)
        && Vector2.DistanceSquared(player.Center, Arena) <= ArenaRadius * ArenaRadius;

    private static object Connection(Player player) => player.GetModPlayer<SharedEntryPlayer>().ConnectionToken;

    private void Remember(Player player) => participants.Add(Connection(player));

    private Player ClosestParticipant()
    {
        Player closest = null;
        float distance = float.MaxValue;
        foreach (Player player in Main.ActivePlayers)
        {
            float candidate = NPC.DistanceSQ(player.Center);
            if (candidate >= distance || !Participates(player))
                continue;
            distance = candidate;
            closest = player;
        }
        if (closest != null)
            NPC.target = closest.whoAmI;
        return closest;
    }

    public override void AI()
    {
        if (!MartialCombatMath.Authority)
        {
            if (visualTicks > 0)
            {
                visualTicks--;
                if (beat == Beat.Rush)
                    NPC.Bottom = RushFeet(visualTicks);
            }
            return;
        }

        ulong now = Main.GameUpdateCount;
        if (posture == null || !posture.AdvanceTo(now))
            return;
        visualTicks = now < until ? (int)(until - now) : 0;
        Player target = ClosestParticipant();
        if (target == null)
        {
            if (++vacant == 1 && beat is Beat.Warning or Beat.Rush)
                Interrupt(now);
            if (vacant >= 150)
                Withdraw();
            return;
        }
        vacant = 0;
        NPC.timeLeft = 750;

        if (executionRecovery > 0)
        {
            if (now < executionRecovery)
                return;
            executionRecovery = 0;
            RegisterPosture();
        }
        if (posture.ExecutionWindow is { } window)
        {
            if (beat != Beat.Exhausted)
            {
                if (strike?.ParriedPlayerIndex is int parrier)
                    Remember(Main.player[parrier]);
                ClearStrike();
                SetBeat(Beat.Exhausted, now, (int)(window.OpenedAtTick + BossPosture.ExhaustedTicks - now));
            }
            return;
        }
        if (beat == Beat.Exhausted)
            SetBeat(Beat.Recovery, now, 36);

        if (!secondAct && NPC.life * 100L <= NPC.lifeMax * 55L)
        {
            ClearStrike();
            secondAct = true;
            nextMove = 0;
            SetBeat(Beat.Phase, now, 48);
            return;
        }

        if (beat == Beat.Warning && strike?.ParriedPlayerIndex is int playerIndex)
        {
            Remember(Main.player[playerIndex]);
            Interrupt(now, Math.Max(12, visualTicks + CurrentCut.FollowThrough));
            return;
        }
        if (beat == Beat.Rush)
        {
            AdvanceRush(now);
            return;
        }
        if (beat is Beat.Wait or Beat.Recovery or Beat.Phase)
        {
            float step = beat == Beat.Wait && Math.Abs(target.Center.X - NPC.Center.X) > 46f ? 2.8f : 0f;
            MoveOnTerrain(target, step);
        }
        if (now < until)
            return;

        switch (beat)
        {
            case Beat.Warning:
                ResolveImpact(now);
                break;
            case Beat.Impact:
            case Beat.Cancelled:
                strike = null;
                if (move == Move.RedChain && cutIndex + 1 < FirstCuts.Length)
                {
                    cutIndex++;
                    StartWarning(target, now);
                }
                else
                    SetBeat(Beat.Recovery, now, move is Move.Gold or Move.Charge ? 60 : 40);
                break;
            default:
                AdvanceRoutine(target, now);
                break;
        }
    }

    private void AdvanceRoutine(Player target, ulong now)
    {
        Move[] act = secondAct ? SecondAct : FirstAct;
        Move upcoming = act[nextMove];
        bool melee = upcoming is Move.Plain or Move.RedChain;
        if (melee && (Math.Abs(target.Center.X - NPC.Center.X) > 67f
            || Math.Abs(target.Center.Y - NPC.Center.Y) > 46f) && chaseTicks < 96)
        {
            chaseTicks += 8;
            SetBeat(Beat.Wait, now, 8);
            return;
        }
        chaseTicks = 0;
        move = upcoming;
        cutIndex = 0;
        nextMove = (nextMove + 1) % act.Length;
        StartWarning(target, now);
    }

    private void StartWarning(Player target, ulong now)
    {
        facing = target.Center.X >= NPC.Center.X ? 1 : -1;
        origin = NPC.Bottom;
        mark = origin;
        int duration;
        switch (move)
        {
            case Move.Charge:
                mark = FindRushEnd();
                duration = secondAct ? 37 : 49;
                if (Vector2.DistanceSquared(origin, mark) < 48f * 48f)
                {
                    Interrupt(now);
                    return;
                }
                break;
            case Move.Gold:
                mark = FindGroundMark(target.Bottom);
                duration = secondAct ? 53 : 64;
                strike = posture.BeginAttack(++attackId, PostureCue.Gold, now + (ulong)duration, 0);
                break;
            default:
                duration = CurrentCut.Warning;
                if (move == Move.RedChain)
                    strike = posture.BeginAttack(++attackId, PostureCue.Red, now + (ulong)duration, CurrentCut.Qi);
                break;
        }
        SetBeat(Beat.Warning, now, duration);
    }

    private void MoveOnTerrain(Player target, float speed)
    {
        if (speed > 0)
            facing = target.Center.X >= NPC.Center.X ? 1 : -1;
        Vector2 stride = new Vector2(speed * facing, 0);
        bool grounded = RampartWardenEncounter.ClipMotion(NPC.position, new Vector2(0, 2),
            NPC.width, NPC.height).Y < 2;
        Vector2 horizontal = RampartWardenEncounter.ClipMotion(NPC.position, stride, NPC.width, NPC.height);
        if (grounded && speed > 0 && (horizontal != stride || target.Bottom.Y < NPC.Bottom.Y - 30))
            fallSpeed = -7.5f;
        Vector2 motion = new(stride.X, fallSpeed = Math.Min(9f, fallSpeed + .39f));
        Vector2 safeMotion = RampartWardenEncounter.ClipMotion(NPC.position, motion, NPC.width, NPC.height);
        float left = Math.Max(Main.leftWorld + 48, Arena.X - ArenaRadius + 42);
        float right = Math.Min(Main.rightWorld - 48, Arena.X + ArenaRadius - 42);
        NPC.position.X = Math.Clamp(NPC.position.X + safeMotion.X, left, right - NPC.width);
        NPC.position.Y = Math.Clamp(NPC.position.Y + safeMotion.Y, Math.Max(Main.topWorld + 40, Arena.Y - 380),
            Math.Min(Main.bottomWorld - 72, Arena.Y + 380));
        if (safeMotion.Y != motion.Y)
            fallSpeed = 0;
        if (safeMotion != Vector2.Zero && Main.GameUpdateCount % 6 == 0)
            NPC.netUpdate = true;
    }

    private Vector2 FindRushEnd()
    {
        Vector2 end = origin;
        int limit = secondAct ? 286 : 220;
        for (int distance = 8; distance <= limit; distance += 8)
        {
            Vector2 next = end + new Vector2(facing * 8, 0);
            Vector2 nextPosition = next - new Vector2(NPC.width / 2f, NPC.height);
            if (Math.Abs(next.X - Arena.X) > ArenaRadius - 44 || !WorldGen.InWorld((int)next.X / 16, (int)next.Y / 16, 8)
                || Collision.SolidCollision(nextPosition, NPC.width, NPC.height)
                || RampartWardenEncounter.ClipMotion(nextPosition, new Vector2(0, 6), NPC.width, NPC.height).Y >= 6)
                break;
            end = next;
        }
        return end;
    }

    private Vector2 FindGroundMark(Vector2 targetFeet)
    {
        float x = Math.Clamp(targetFeet.X, Arena.X - ArenaRadius + GoldHalfWidth, Arena.X + ArenaRadius - GoldHalfWidth);
        Vector2 start = MartialCombatMath.KeepInWorld(new Vector2(x, targetFeet.Y - 18), 152);
        return RampartWardenEncounter.TryLand(start, 2, 2, 144, out Vector2 landing)
            ? landing + new Vector2(0, 2) : origin;
    }

    private Rectangle GoldArea() => new((int)mark.X - (int)GoldHalfWidth, (int)mark.Y - (int)GoldHeight,
        (int)GoldHalfWidth * 2, (int)GoldHeight + 1);

    private bool InStrike(Player player)
    {
        if (move == Move.Gold)
            return GoldArea().Intersects(player.Hitbox)
                && MartialCombatMath.Visible(mark - new Vector2(0, GoldHeight / 2f), player);

        Cut cut = CurrentCut;
        Vector2 grip = ArtAnchor(origin, PoseAnchors[cut.HitPose].Grip, facing);
        Vector2 tip = ArtAnchor(origin, PoseAnchors[cut.HitPose].Tip, facing);
        Vector2 windupTip = ArtAnchor(origin, PoseAnchors[cut.CuePose].Tip, facing);
        return MartialCombatMath.Visible(grip, player)
            && (MartialCombatMath.Along(grip, tip, BladeWidth, player.Hitbox)
                || MartialCombatMath.Along(windupTip, tip, BladeWidth, player.Hitbox));
    }

    private PostureAttack SelectStrike(Player player) =>
        beat == Beat.Warning && strike != null && InStrike(player) ? strike : null;

    private void ResolveImpact(ulong now)
    {
        if (move == Move.Charge)
        {
            rushHits.Clear();
            SetBeat(Beat.Rush, now, RushDuration());
            return;
        }
        int damage = move == Move.Gold ? secondAct ? 73 : 63 : CurrentCut.Damage;
        foreach (Player player in Main.ActivePlayers)
        {
            if (Participates(player) && InStrike(player))
                Hurt(player, move == Move.Gold ? mark : origin, damage);
        }
        strike = null;
        SetBeat(Beat.Impact, now, move == Move.Gold ? 24 : CurrentCut.FollowThrough);
    }

    private int RushDuration() => Math.Max(1, (int)MathF.Ceiling(Math.Abs(mark.X - origin.X) / RushSpeed));

    private Vector2 RushFeet(int remaining) => Vector2.Lerp(origin, mark,
        MathHelper.Clamp(1f - remaining / (float)RushDuration(), 0f, 1f));

    private void AdvanceRush(ulong now)
    {
        Vector2 intended = RushFeet(visualTicks) - NPC.Bottom;
        Vector2 allowed = RampartWardenEncounter.ClipMotion(NPC.position, intended, NPC.width, NPC.height);
        if (Math.Abs(allowed.X - intended.X) > .01f)
        {
            Interrupt(now);
            return;
        }
        Rectangle previous = NPC.Hitbox;
        NPC.Bottom += allowed;
        Rectangle sweep = Rectangle.Union(previous, NPC.Hitbox);
        foreach (Player player in Main.ActivePlayers)
        {
            if (Participates(player) && sweep.Intersects(player.Hitbox) && !rushHits.Contains(Connection(player))
                && Hurt(player, previous.Center.ToVector2(), secondAct ? 60 : 53))
                rushHits.Add(Connection(player));
        }
        if (visualTicks == 0)
            SetBeat(Beat.Impact, now, 20);
    }

    private bool Hurt(Player player, Vector2 source, int damage)
    {
        int scaled = WardenTrials.ScaleDamage(NPC, Main.masterMode ? damage * 3 / 2 : Main.expertMode ? damage * 5 / 4 : damage);
        double dealt = player.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), scaled,
            player.Center.X < source.X ? -1 : 1, out Player.HurtInfo hit, quiet: true, cooldownCounter: ImmunityCooldownID.Bosses);
        if (dealt <= 0)
            return false;
        Remember(player);
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendPlayerHurt(player.whoAmI, hit);
        return true;
    }

    private void SetBeat(Beat next, ulong now, int duration)
    {
        beat = next;
        until = now + (ulong)duration;
        visualTicks = duration;
        NPC.netUpdate = true;
        if (Main.netMode == NetmodeID.SinglePlayer)
            PlayBeatSound();
    }

    private void ClearStrike()
    {
        posture.TryCancelAttack(strike);
        strike = null;
        rushHits.Clear();
    }

    private void Interrupt(ulong now, int duration = 24)
    {
        ClearStrike();
        SetBeat(Beat.Cancelled, now, duration);
    }

    internal bool InExecutionReach(Player player) => Participates(player)
        && MartialCombatMath.Near(NPC.Center, 108, player.Hitbox) && MartialCombatMath.Visible(NPC.Center, player);

    internal bool TryExecute(Player player)
    {
        ulong now = Main.GameUpdateCount;
        if (!MartialCombatMath.Authority || !InExecutionReach(player) || !posture.AdvanceTo(now)
            || posture.ExecutionWindow is not { } window || !posture.TryExecute(window.Id, player.whoAmI))
            return false;
        Remember(player);
        NPC.PlayerInteraction(player.whoAmI);
        executionRecovery = window.OpenedAtTick + BossPosture.ExhaustedTicks;
        ClearStrike();
        SetBeat(Beat.Exhausted, now, (int)(executionRecovery - now));
        int damage = WindSenseExposure.ScaleExecutionDamage(NPC, player, NPC.lifeMax * ExecutionPercent / 100);
        var hit = new NPC.HitInfo
        {
            Damage = damage, SourceDamage = damage, HitDirection = player.Center.X < NPC.Center.X ? 1 : -1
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
        return true;
    }

    public override void ModifyNPCLoot(NPCLoot loot)
    {
        loot.Add(ItemDropRule.Common(ModContent.ItemType<RampartForgedIron>(), 1, 4, 6));
        loot.Add(ItemDropRule.Common(ModContent.ItemType<InnerWayNotes>()));
    }

    public override void OnKill()
    {
        if (!MartialCombatMath.Authority)
            return;
        BossPostureSystem.Unregister(NPC, encounter);
        if (WardenTrials.For(NPC) == null)
            ModContent.GetInstance<RampartWardenEncounter>().RewardFirstVictory(NPC);
    }

    internal void Withdraw()
    {
        BossPostureSystem.Unregister(NPC, encounter);
        NPC.active = false;
        if (challengeSource is { } source && BoundaryStoneTravelSystem.ValidStone(source))
        {
            foreach (Player player in Main.ActivePlayers)
            {
                if (!participants.Contains(Connection(player)))
                    continue;
                player.GetModPlayer<RampartChallengePlayer>().RetryStone = source;
                RampartWardenEncounter.Tell(player, "RetryReady");
            }
        }
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((byte)beat);
        writer.Write((byte)move);
        writer.Write((byte)cutIndex);
        writer.Write((sbyte)facing);
        writer.Write(secondAct);
        writer.Write((ushort)visualTicks);
        writer.WriteVector2(origin);
        writer.WriteVector2(mark);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        Beat previous = beat;
        beat = (Beat)reader.ReadByte();
        move = (Move)reader.ReadByte();
        cutIndex = reader.ReadByte();
        facing = reader.ReadSByte();
        secondAct = reader.ReadBoolean();
        visualTicks = reader.ReadUInt16();
        origin = reader.ReadVector2();
        mark = reader.ReadVector2();
        if (!Main.dedServ && previous != beat)
            PlayBeatSound();
    }
}
