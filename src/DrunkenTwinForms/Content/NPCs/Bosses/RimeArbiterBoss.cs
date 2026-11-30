using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Combat;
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
public sealed partial class RimeArbiterBoss : ModNPC
{
    private const float ArenaRadius = 720f;
    private const int FrostWarning = 44;
    private const int FrostDuration = 204;
    private const int FrostFade = 16;
    private const int FrostInterval = 24;
    private const int ShiftDuration = 72;

    private enum Beat : byte { Approach, Warning, Impact, Cancelled, Recover, Shift, Exhausted }
    private enum Move : byte { Plain, LowHook, HighHook, Gold, Frost }
    private readonly record struct Attack(int Warning, int Impact, int Damage, int Qi = 0);

    private static readonly Move[][] VeilPatterns =
    {
        new[] { Move.Plain },
        new[] { Move.LowHook, Move.HighHook },
        new[] { Move.Gold }
    };
    private static readonly Move[][] RimePatterns =
    {
        new[] { Move.Frost },
        new[] { Move.LowHook, Move.HighHook, Move.LowHook },
        new[] { Move.Gold }
    };

    private BossPosture posture;
    private PostureAttack strike;
    private ulong postureId, nextStrikeId;
    private readonly HashSet<object> participants = new();
    private readonly Dictionary<int, object> attackingConnections = new();
    private BoundaryStoneReference? challengeSource;
    private Beat beat;
    private Move move;
    private int patternIndex, segmentIndex, ticks, frostTicks, vacantTicks;
    private bool rimeAspect;
    private int facing = 1;
    private Vector2 hookOrigin, goldGround, frostGround;

    private Vector2 Arena => new(NPC.ai[0], NPC.ai[1]);
    private Move[][] Patterns => rimeAspect ? RimePatterns : VeilPatterns;
    private bool IsRed => move is Move.LowHook or Move.HighHook;
    private Attack CurrentAttack => move switch
    {
        Move.Plain => new(30, 16, 56),
        Move.LowHook => new(rimeAspect ? 29 : 37, 14, 62, 27),
        Move.HighHook => new(rimeAspect ? 25 : 32, 15, 68, 29),
        Move.Gold => new(52, 18, 92),
        _ => new(FrostWarning, 18, 0)
    };

    public override string Texture => "DrunkenTwinForms/Assets/Bosses/RimeArbiterPoses";
    public override string BossHeadTexture => "DrunkenTwinForms/Assets/Bosses/RimeArbiterHead";

    public override void SetStaticDefaults()
    {
        NPCID.Sets.ShouldBeCountedAsBoss[Type] = true;
        // Gold and frost marks can be on screen while the boss is off screen.
        NPCID.Sets.MustAlwaysDraw[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = 46;
        NPC.height = 54;
        NPC.lifeMax = 21000;
        NPC.damage = 62;
        NPC.defense = 26;
        NPC.knockBackResist = 0;
        NPC.boss = true;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.value = Item.buyPrice(gold: 7);
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath6;
        Music = MusicID.Boss3;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) =>
        NPC.lifeMax = (int)(NPC.lifeMax * .8f * balance * bossAdjustment);

    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;
    public override bool? CanBeHitByItem(Player player, Item item) => CanFight(player) ? null : false;
    public override bool? CanBeHitByProjectile(Projectile projectile) =>
        (uint)projectile.owner < Main.maxPlayers && CanFight(Main.player[projectile.owner]) ? null : false;

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (!rimeAspect)
            modifiers.SetMaxDamage(Math.Max(1, NPC.life - NPC.lifeMax / 2));
        if (beat == Beat.Exhausted)
            modifiers.FinalDamage *= 1.3f;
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
        posture = new BossPosture(Main.GameUpdateCount);
        postureId = BossPostureSystem.Register(NPC, posture, InArena, SelectStrike, allowsExecution: false);
        SetBeat(Beat.Approach, 44);
    }

    internal void SetChallengeSource(BoundaryStoneReference source, Player player)
    {
        challengeSource = source;
        participants.Add(player.GetModPlayer<SharedEntryPlayer>().ConnectionToken);
    }

    public override void AI()
    {
        if (ticks > 0)
            ticks--;
        if (!MartialCombatMath.Authority)
        {
            if (frostTicks > 0)
                frostTicks--;
            return;
        }

        ulong now = Main.GameUpdateCount;
        if (posture == null || !posture.AdvanceTo(now))
            return;
        Player target = FindTarget();
        if (target == null)
        {
            if (vacantTicks++ == 0)
            {
                CancelStrike();
                frostTicks = 0;
                if (beat != Beat.Shift)
                    ResetPattern(36);
                NPC.netUpdate = true;
            }
            if (vacantTicks >= 144)
                Withdraw();
            return;
        }
        if (vacantTicks > 0)
        {
            vacantTicks = 0;
            if (beat != Beat.Shift)
                SetBeat(Beat.Approach, 36);
        }
        NPC.timeLeft = 750;
        UpdateFrost();

        if (beat == Beat.Shift)
        {
            if (ticks == 0)
            {
                NPC.dontTakeDamage = false;
                ResetPattern(22);
            }
            return;
        }
        if (!rimeAspect && NPC.life <= NPC.lifeMax / 2)
        {
            CancelStrike();
            rimeAspect = true;
            NPC.dontTakeDamage = true;
            SetBeat(Beat.Shift, ShiftDuration);
            RimeArbiterEncounter.Tell(target, "RimeAspect");
            return;
        }

        if (strike?.ParriedPlayerIndex is int parrier && beat == Beat.Warning)
        {
            Player player = Main.player[parrier];
            NPC.PlayerInteraction(parrier);
            participants.Add(player.GetModPlayer<SharedEntryPlayer>().ConnectionToken);
            SetBeat(Beat.Cancelled, Math.Max(8, ticks) + CurrentAttack.Impact);
        }
        if (posture.ExecutionWindow is { } window)
        {
            if (beat != Beat.Exhausted)
            {
                CancelStrike();
                SetBeat(Beat.Exhausted, (int)(window.OpenedAtTick + BossPosture.ExhaustedTicks - now));
            }
            return;
        }
        if (beat == Beat.Exhausted)
            ResetPattern(28);
        if (beat is Beat.Approach or Beat.Recover)
            Approach(target);
        if (ticks != 0)
            return;

        switch (beat)
        {
            case Beat.Warning:
                ResolveImpact();
                SetBeat(Beat.Impact, CurrentAttack.Impact);
                break;
            case Beat.Impact:
            case Beat.Cancelled:
                AdvancePattern();
                break;
            case Beat.Approach:
            case Beat.Recover:
                StartAttack(target, now);
                break;
        }
    }

    private void SetBeat(Beat next, int duration)
    {
        beat = next;
        ticks = duration;
        NPC.velocity = Vector2.Zero;
        NPC.netUpdate = true;
    }

    private void ResetPattern(int duration)
    {
        patternIndex = segmentIndex = 0;
        NPC.dontTakeDamage = false;
        SetBeat(Beat.Approach, duration);
    }

    private void AdvancePattern()
    {
        strike = null;
        if (++segmentIndex < Patterns[patternIndex].Length)
        {
            SetBeat(Beat.Approach, 10);
            return;
        }
        segmentIndex = 0;
        patternIndex = (patternIndex + 1) % Patterns.Length;
        SetBeat(Beat.Recover, move == Move.Gold ? 44 : 28);
    }

    private void StartAttack(Player target, ulong now)
    {
        Move nextMove = Patterns[patternIndex][segmentIndex];
        if (nextMove is Move.Plain or Move.LowHook or Move.HighHook
            && (Math.Abs(target.Center.X - NPC.Center.X) > 132f || Math.Abs(target.Center.Y - NPC.Center.Y) > 80f
                || !MartialCombatMath.Visible(NPC.Center, target)))
        {
            ticks = 12;
            return;
        }

        move = nextMove;
        Face(target);
        hookOrigin = NPC.Bottom.ToPoint().ToVector2();
        if (move is Move.Gold or Move.Frost)
        {
            if (!RimeArbiterEncounter.TryGround(target.Bottom - new Vector2(0, 16), out var ground)
                && !RimeArbiterEncounter.TryGround(Arena - new Vector2(0, 48), out ground))
            {
                AdvancePattern();
                return;
            }
            if (move == Move.Frost)
            {
                frostGround = ground;
                frostTicks = FrostWarning + FrostDuration + FrostFade;
            }
            else
                goldGround = ground;
        }
        Attack attack = CurrentAttack;
        strike = IsRed ? posture.BeginAttack(++nextStrikeId, PostureCue.Red, now + (ulong)attack.Warning, attack.Qi)
            : move == Move.Gold ? posture.BeginAttack(++nextStrikeId, PostureCue.Gold, now + (ulong)attack.Warning, 0)
            : null;
        SetBeat(Beat.Warning, attack.Warning);
    }

    private void CancelStrike()
    {
        posture.TryCancelAttack(strike);
        strike = null;
    }

    private void Approach(Player player)
    {
        int side = player.Center.X >= NPC.Center.X ? -1 : 1;
        Vector2 destination = player.Center + new Vector2(72 * side, -8);
        Vector2 offset = destination - Arena;
        float limit = ArenaRadius - 40;
        if (offset.LengthSquared() > limit * limit)
            destination = Arena + offset.SafeNormalize(Vector2.Zero) * limit;
        Vector2 delta = MartialCombatMath.KeepInWorld(destination, 64) - NPC.Center;
        float speed = rimeAspect ? 10.4f : 8.6f;
        NPC.velocity = delta.LengthSquared() > speed * speed * 9 ? delta.SafeNormalize(Vector2.Zero) * speed : delta / 3f;
        if (Face(player))
            NPC.netUpdate = true;
    }

    private bool Face(Player player)
    {
        int previous = facing;
        facing = NPC.direction = NPC.spriteDirection = player.Center.X >= NPC.Center.X ? 1 : -1;
        return previous != facing;
    }

    internal bool InArena(Player player) => MartialCombatMath.Available(player)
        && Vector2.DistanceSquared(player.Center, Arena) <= ArenaRadius * ArenaRadius;
    private bool CanFight(Player player) => beat != Beat.Shift && InArena(player);

    private Player FindTarget()
    {
        Player nearest = null;
        float closest = float.MaxValue;
        foreach (Player player in Main.ActivePlayers)
        {
            if (!NPC.playerInteraction[player.whoAmI])
                attackingConnections.Remove(player.whoAmI);
            else
            {
                var token = player.GetModPlayer<SharedEntryPlayer>().ConnectionToken;
                if (attackingConnections.TryAdd(player.whoAmI, token) || attackingConnections[player.whoAmI] == token)
                    participants.Add(token);
            }
            if (!InArena(player))
                continue;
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

    private Rectangle HookBounds => new((int)hookOrigin.X + (facing > 0 ? 24 : -116),
        (int)hookOrigin.Y - (move == Move.HighHook ? 84 : 49), 92, move == Move.HighHook ? 56 : 46);
    private Rectangle GoldBounds => GroundBounds(goldGround, 208, 72);
    private Rectangle FrostBounds => GroundBounds(frostGround, 152, 52);

    private static Rectangle GroundBounds(Vector2 ground, int width, int height) =>
        new((int)ground.X - width / 2, (int)ground.Y - height, width, height);

    private bool InStrike(Player player) => move == Move.Gold
        ? GoldBounds.Intersects(player.Hitbox) && MartialCombatMath.Visible(goldGround - new Vector2(0, 18), player)
        : HookBounds.Intersects(player.Hitbox) && MartialCombatMath.Visible(hookOrigin - new Vector2(0, 42), player);

    private PostureAttack SelectStrike(Player player) => beat == Beat.Warning && strike != null && InStrike(player)
        ? strike : null;

    private void ResolveImpact()
    {
        if (move == Move.Frost)
            return;
        foreach (Player player in Main.ActivePlayers)
        {
            if (InArena(player) && InStrike(player) && strike?.IsParriedFor(player.whoAmI) != true)
                Hurt(player, move == Move.Gold ? goldGround : hookOrigin, CurrentAttack.Damage);
        }
    }

    private void UpdateFrost()
    {
        if (frostTicks == 0)
            return;
        frostTicks--;
        int activeTime = frostTicks - FrostFade;
        if (activeTime is FrostDuration or 0 || frostTicks == 0)
            NPC.netUpdate = true;
        if (activeTime <= 0 || activeTime > FrostDuration || (FrostDuration - activeTime) % FrostInterval != 0)
            return;
        var center = frostGround - new Vector2(0, 15);
        foreach (Player player in Main.ActivePlayers)
        {
            if (InArena(player) && FrostBounds.Intersects(player.Hitbox) && MartialCombatMath.Visible(center, player)
                && Hurt(player, frostGround, 24))
            {
                player.AddBuff(BuffID.Chilled, 75);
                if (Main.netMode == NetmodeID.Server && player.HasBuff(BuffID.Chilled))
                    NetMessage.SendData(MessageID.AddPlayerBuff, player.whoAmI, number: player.whoAmI,
                        number2: BuffID.Chilled, number3: 75);
            }
        }
    }

    private bool Hurt(Player player, Vector2 source, int damage)
    {
        int scaled = WardenTrials.ScaleDamage(NPC, Main.masterMode ? damage * 3 / 2 : Main.expertMode ? damage * 5 / 4 : damage);
        double dealt = player.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), scaled, player.Center.X < source.X ? -1 : 1,
            out Player.HurtInfo hit, quiet: true, cooldownCounter: ImmunityCooldownID.Bosses);
        if (dealt > 0)
        {
            participants.Add(player.GetModPlayer<SharedEntryPlayer>().ConnectionToken);
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendPlayerHurt(player.whoAmI, hit);
        }
        return dealt > 0;
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot) =>
        npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<RimewovenRemnant>(), 1, 2, 4));

    public override void OnKill()
    {
        if (!MartialCombatMath.Authority)
            return;
        BossPostureSystem.Unregister(NPC, postureId);
        if (challengeSource.HasValue && WardenTrials.For(NPC) == null)
            ModContent.GetInstance<RimeArbiterEncounter>().RewardFirstVictory(NPC);
    }

    internal void Withdraw()
    {
        BossPostureSystem.Unregister(NPC, postureId);
        NPC.active = false;
        if (challengeSource is { } source && BoundaryStoneTravelSystem.ValidStone(source))
        {
            var world = ModContent.GetInstance<RimeArbiterEncounter>();
            foreach (Player player in Main.ActivePlayers)
            {
                if (participants.Contains(player.GetModPlayer<SharedEntryPlayer>().ConnectionToken))
                    world.RecordFailure(player, source);
            }
        }
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((byte)beat);
        writer.Write((byte)move);
        writer.Write((sbyte)facing);
        writer.Write((ushort)ticks);
        writer.Write(rimeAspect);
        writer.WriteVector2(hookOrigin);
        writer.WriteVector2(goldGround);
        writer.WriteVector2(frostGround);
        writer.Write((ushort)frostTicks);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        beat = (Beat)reader.ReadByte();
        move = (Move)reader.ReadByte();
        facing = reader.ReadSByte();
        ticks = reader.ReadUInt16();
        rimeAspect = reader.ReadBoolean();
        hookOrigin = reader.ReadVector2();
        goldGround = reader.ReadVector2();
        frostGround = reader.ReadVector2();
        frostTicks = reader.ReadUInt16();
        if (NPC != null)
            NPC.dontTakeDamage = beat == Beat.Shift;
    }
}
