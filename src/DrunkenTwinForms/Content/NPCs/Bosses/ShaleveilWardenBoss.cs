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
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.NPCs.Bosses;

[AutoloadBossHead]
public sealed partial class ShaleveilWardenBoss : ModNPC, IWindSenseRevealTarget
{
    internal const int BodyWidth = 42;
    private const int BodyHeight = 60;
    private const float ArenaRadius = 720;
    private const int VeilDuration = 114;
    private const int GoldWidth = 104;
    private const int GoldHeight = 64;

    private enum Phase : byte { Blade, Veil, Effigy }
    private enum Beat : byte { Approach, Sink, Hidden, Warning, Impact, Cancelled, Recover, Shift, Exhausted }
    private enum Move : byte { Cut, Red, Ambush, Effigy }
    private readonly record struct Attack(int Warning, int Impact, int Recover, int Damage, int Qi = 0);
    private readonly record struct EffigyField(Vector2 Ground)
    {
        internal Rectangle Bounds => new((int)Ground.X - GoldWidth / 2, (int)Ground.Y - GoldHeight,
            GoldWidth, GoldHeight);
    }

    private static readonly Move[][] Cycles =
    {
        new[] { Move.Cut, Move.Red, Move.Red },
        new[] { Move.Ambush, Move.Red },
        new[] { Move.Effigy, Move.Red, Move.Effigy, Move.Red, Move.Red }
    };

    private readonly HashSet<object> participants = new();
    private readonly Dictionary<int, object> attackerSlots = new();
    private BossPosture posture;
    private PostureAttack strike;
    private ulong postureId, nextStrikeId, previousRevealEnd;
    private BoundaryStoneReference? challengeSource;
    private Phase phase;
    private Beat beat;
    private Move move;
    private int cycleIndex, ticks, vacantTicks;
    private int facing = 1;
    private float fallSpeed;
    private bool revealed;
    private Vector2 bladeOrigin, diveOrigin;
    private EffigyField? effigy;

    public Vector2 ArenaCenter => new(NPC.ai[0], NPC.ai[1]);
    public BoundaryStoneReference? ChallengeSource => challengeSource;

    /// <summary>Authority-side participation for the current encounter and connection.</summary>
    public bool IsParticipant(Player player) => participants.Contains(player.GetModPlayer<SharedEntryPlayer>().ConnectionToken);

    private int NextThreshold => phase switch
    {
        Phase.Blade => NPC.lifeMax * 72 / 100,
        Phase.Veil => NPC.lifeMax * 35 / 100,
        _ => 0
    };

    private Attack CurrentAttack => move switch
    {
        Move.Cut => new(28, 13, 22, 67),
        Move.Red => new(phase == Phase.Blade ? 40 : 35, 14, phase == Phase.Blade ? 22 : 28, 83, 26),
        Move.Ambush => new(36, 16, 46, 114, 32),
        _ => new(58, 20, 48, 128)
    };

    public override string Texture => AtlasDirectory + "ShaleveilPoses";
    public override string BossHeadTexture => AtlasDirectory + "ShaleveilHead";

    public override void SetStaticDefaults()
    {
        NPCID.Sets.ShouldBeCountedAsBoss[Type] = true;
        NPCID.Sets.MustAlwaysDraw[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = BodyWidth;
        NPC.height = BodyHeight;
        NPC.lifeMax = 38500;
        NPC.damage = 83;
        NPC.defense = 35;
        NPC.knockBackResist = 0;
        NPC.boss = true;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.lavaImmune = true;
        NPC.value = Item.buyPrice(gold: 10);
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath6;
        Music = MusicID.Boss3;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) =>
        NPC.lifeMax = (int)(NPC.lifeMax * .8f * balance * bossAdjustment);

    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;
    public override bool? CanBeHitByItem(Player player, Item item) => InArena(player) && !NPC.dontTakeDamage ? null : false;
    public override bool? CanBeHitByProjectile(Projectile projectile) =>
        (uint)projectile.owner < Main.maxPlayers && InArena(Main.player[projectile.owner]) && !NPC.dontTakeDamage ? null : false;

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (NextThreshold > 0)
            modifiers.SetMaxDamage(Math.Max(1, NPC.life - NextThreshold));
        if (beat == Beat.Exhausted)
            modifiers.FinalDamage *= 1.3f;
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (!MartialCombatMath.Authority)
            return;
        if (ArenaCenter == Vector2.Zero)
        {
            NPC.ai[0] = NPC.Bottom.X;
            NPC.ai[1] = NPC.Bottom.Y;
        }
        posture = new BossPosture(Main.GameUpdateCount);
        postureId = BossPostureSystem.Register(NPC, posture, InArena, SelectStrike, allowsExecution: false);
        SetBeat(Beat.Approach, 40);
    }

    internal void SetChallengeSource(BoundaryStoneReference source, Player player)
    {
        challengeSource = source;
        RecordParticipation(player);
    }

    public override void AI()
    {
        if (ticks > 0)
            ticks--;
        if (!MartialCombatMath.Authority || posture == null || !posture.AdvanceTo(Main.GameUpdateCount))
            return;

        Player target = FindTarget();
        if (target == null)
        {
            if (vacantTicks++ == 0)
                ResetCycle(40);
            if (vacantTicks >= 150)
                Withdraw();
            return;
        }
        if (vacantTicks > 0)
        {
            vacantTicks = 0;
            ResetCycle(40);
        }
        NPC.timeLeft = 750;

        if (NextThreshold > 0 && NPC.life <= NextThreshold)
        {
            ClearAttack();
            cycleIndex = 0;
            phase = phase == Phase.Blade ? Phase.Veil : Phase.Effigy;
            SetBeat(Beat.Shift, 50);
            ShaleveilWardenEncounter.Tell(target, phase == Phase.Veil ? "VeilPhase" : "EffigyPhase");
            return;
        }
        if (beat == Beat.Shift)
        {
            if (ticks == 0)
                SetBeat(Beat.Approach, 22);
            return;
        }

        if (beat == Beat.Warning && strike?.ParriedPlayerIndex is int index)
        {
            Player parrier = Main.player[index];
            RecordParticipation(parrier);
            NPC.PlayerInteraction(index);
            SetBeat(Beat.Cancelled, Math.Max(12, ticks) + CurrentAttack.Impact);
        }
        if (posture.ExecutionWindow is { } window)
        {
            if (beat != Beat.Exhausted)
            {
                EffigyField? interrupted = beat == Beat.Warning ? effigy : null;
                ClearAttack();
                effigy = interrupted;
                SetBeat(Beat.Exhausted, (int)(window.OpenedAtTick + BossPosture.ExhaustedTicks - Main.GameUpdateCount));
            }
            return;
        }
        if (beat == Beat.Exhausted)
        {
            ResetCycle(30);
            return;
        }

        if (beat == Beat.Hidden)
        {
            RefreshReveal();
            if (ticks == 0)
                BeginWarning(target, Move.Ambush);
            return;
        }
        if (beat == Beat.Approach)
        {
            Approach(target);
            if (ticks == 0 && Math.Abs(NPC.velocity.Y) > .5f)
                ticks = 4;
        }
        if (ticks != 0)
            return;

        switch (beat)
        {
            case Beat.Approach:
                WindUp(target);
                break;
            case Beat.Sink:
                EnterVeil(target);
                break;
            case Beat.Warning:
                ResolveImpact();
                SetBeat(Beat.Impact, CurrentAttack.Impact);
                break;
            case Beat.Cancelled:
            case Beat.Impact:
                Recover();
                break;
            case Beat.Recover:
                SetBeat(Beat.Approach, 12);
                break;
        }
    }

    private void SetBeat(Beat next, int duration)
    {
        beat = next;
        ticks = duration;
        NPC.velocity = Vector2.Zero;
        fallSpeed = 0;
        ApplyVisibility();
        NPC.netUpdate = true;
    }

    private void ApplyVisibility()
    {
        NPC.dontTakeDamage = beat == Beat.Shift || (beat == Beat.Hidden && !revealed);
        NPC.chaseable = !NPC.dontTakeDamage;
        NPC.ShowNameOnHover = beat != Beat.Hidden || revealed;
    }

    private void ClearAttack()
    {
        posture.TryCancelAttack(strike);
        strike = null;
        effigy = null;
        revealed = false;
    }

    private void ResetCycle(int duration)
    {
        ClearAttack();
        cycleIndex = 0;
        SetBeat(Beat.Approach, duration);
    }

    private void Recover()
    {
        ClearAttack();
        cycleIndex = (cycleIndex + 1) % Cycles[(int)phase].Length;
        SetBeat(Beat.Recover, CurrentAttack.Recover);
    }

    private void WindUp(Player target)
    {
        Move next = Cycles[(int)phase][cycleIndex];
        if (next == Move.Ambush)
        {
            move = next;
            Face(target);
            diveOrigin = PixelFoot;
            SetBeat(Beat.Sink, 25);
            return;
        }
        if (next != Move.Effigy && (Math.Abs(target.Center.X - NPC.Center.X) > 115
            || Math.Abs(target.Center.Y - NPC.Center.Y) > 56 || !MartialCombatMath.Visible(NPC.Center, target)))
        {
            ticks = 10;
            return;
        }
        BeginWarning(target, next);
    }

    private void EnterVeil(Player target)
    {
        // Use the server's target and terrain for the real position and leave dust at the dive point.
        int side = target.Center.X >= NPC.Center.X ? 1 : -1;
        for (int offset = 68; offset <= 100; offset += 32)
        {
            if (TryCombatGround(target.Bottom + new Vector2(side * offset, -28), BodyWidth, BodyHeight, out var ground)
                && MartialCombatMath.Visible(ground - new Vector2(0, 42), target))
            {
                NPC.Bottom = ground;
                break;
            }
        }
        Face(target);
        int previousRemaining = NPC.GetGlobalNPC<WindSenseExposure>().RevealVisualTicks;
        previousRevealEnd = Main.GameUpdateCount + (uint)previousRemaining;
        SetBeat(Beat.Hidden, VeilDuration);
    }

    private void RefreshReveal()
    {
        int remaining = NPC.GetGlobalNPC<WindSenseExposure>().RevealVisualTicks;
        bool visible = remaining > 0 && Main.GameUpdateCount + (uint)remaining > previousRevealEnd;
        if (revealed == visible)
            return;

        revealed = visible;
        ApplyVisibility();
        NPC.netUpdate = true;
    }

    bool IWindSenseRevealTarget.CanRevealWithWindSense(Player caster) => beat == Beat.Hidden && InArena(caster);

    private void BeginWarning(Player target, Move next)
    {
        move = next;
        Face(target);
        bladeOrigin = PixelFoot;
        revealed = false;

        if (next == Move.Effigy)
        {
            if (!TryCombatGround(target.Bottom - new Vector2(0, 20), GoldWidth, GoldHeight, out var ground)
                && !TryCombatGround(bladeOrigin - new Vector2(0, 22), GoldWidth, GoldHeight, out ground))
            {
                Recover();
                return;
            }
            effigy = new EffigyField(ground);
        }

        Attack attack = CurrentAttack;
        ulong impact = Main.GameUpdateCount + (uint)attack.Warning;
        strike = next switch
        {
            Move.Red or Move.Ambush => posture.BeginAttack(++nextStrikeId, PostureCue.Red, impact, attack.Qi),
            Move.Effigy => posture.BeginAttack(++nextStrikeId, PostureCue.Gold, impact, 0),
            _ => null
        };
        SetBeat(Beat.Warning, attack.Warning);
    }

    private bool TryCombatGround(Vector2 start, int width, int height, out Vector2 ground) =>
        ShaleveilWardenEncounter.TryGround(start, width, height, out ground)
        && Vector2.DistanceSquared(ground, ArenaCenter) <= (ArenaRadius - width) * (ArenaRadius - width);

    private Vector2 PixelFoot => NPC.Bottom.ToPoint().ToVector2();

    private void Face(Player player)
    {
        int next = player.Center.X >= NPC.Center.X ? 1 : -1;
        if (facing != next)
            NPC.netUpdate = true;
        facing = NPC.direction = NPC.spriteDirection = next;
    }

    private void Approach(Player player)
    {
        Face(player);
        float separation = Math.Abs(player.Center.X - NPC.Center.X);
        float speed = separation > 77 ? facing * 6f : separation < 52 ? -facing * 3.5f : 0f;
        if (Math.Abs(NPC.Center.X + speed - ArenaCenter.X) > ArenaRadius - 46)
            speed = 0;
        Vector2 stride = new(speed, 0);
        bool grounded = RampartWardenEncounter.ClipMotion(NPC.position, new Vector2(0, 2), BodyWidth, BodyHeight).Y < 2;
        if (grounded && speed != 0 && (player.Bottom.Y < NPC.Bottom.Y - 24
            || RampartWardenEncounter.ClipMotion(NPC.position, stride, BodyWidth, BodyHeight) != stride))
            fallSpeed = -8f;

        Vector2 motion = new(speed, fallSpeed = Math.Min(fallSpeed + .4f, 9f));
        NPC.velocity = RampartWardenEncounter.ClipMotion(NPC.position, motion, BodyWidth, BodyHeight);
        if (NPC.velocity.Y != motion.Y)
            fallSpeed = 0;
    }

    internal bool InArena(Player player) => MartialCombatMath.Available(player)
        && Vector2.DistanceSquared(player.Center, ArenaCenter) <= ArenaRadius * ArenaRadius;

    private Player FindTarget()
    {
        Player closest = null;
        float best = float.MaxValue;
        foreach (Player player in Main.ActivePlayers)
        {
            int index = player.whoAmI;
            var token = player.GetModPlayer<SharedEntryPlayer>().ConnectionToken;
            if (attackerSlots.TryGetValue(index, out var previous) && previous != token)
            {
                // Vanilla's interaction bit belongs to the old connection for this slot.
                NPC.playerInteraction[index] = false;
                if (NPC.lastInteraction == index)
                    NPC.lastInteraction = Main.maxPlayers;
                attackerSlots.Remove(index);
            }
            if (NPC.playerInteraction[index])
                attackerSlots.TryAdd(index, token);
            if (!InArena(player))
                continue;

            if (NPC.playerInteraction[index])
                participants.Add(token);
            float distance = NPC.DistanceSQ(player.Center);
            if (distance < best)
            {
                closest = player;
                best = distance;
            }
        }
        if (closest != null)
            NPC.target = closest.whoAmI;
        return closest;
    }

    private void RecordParticipation(Player player) =>
        participants.Add(player.GetModPlayer<SharedEntryPlayer>().ConnectionToken);

    private Rectangle BladeBounds
    {
        get
        {
            (int near, int far, int height, int bottom) = move switch
            {
                Move.Cut => (16, 91, 42, -13),
                Move.Ambush => (12, 108, 44, -9),
                _ => (16, 101, 54, -20)
            };
            return new Rectangle((int)bladeOrigin.X + (facing > 0 ? near : -far),
                (int)bladeOrigin.Y + bottom - height, far - near, height);
        }
    }

    private bool InStrike(Player player)
    {
        if (effigy is { } field)
            return field.Bounds.Intersects(player.Hitbox)
                && MartialCombatMath.Visible(field.Ground - new Vector2(0, 20), player);

        return BladeBounds.Intersects(player.Hitbox)
            && MartialCombatMath.Visible(bladeOrigin - new Vector2(0, 42), player);
    }

    private PostureAttack SelectStrike(Player player) =>
        beat == Beat.Warning && strike != null && InStrike(player) ? strike : null;

    private void ResolveImpact()
    {
        Vector2 source = effigy?.Ground ?? bladeOrigin;
        int damage = CurrentAttack.Damage;
        if (Main.masterMode)
            damage = damage * 3 / 2;
        else if (Main.expertMode)
            damage = damage * 5 / 4;
        foreach (Player player in Main.ActivePlayers)
        {
            if (!InArena(player) || !InStrike(player))
                continue;

            if (player.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), WardenTrials.ScaleDamage(NPC, damage), player.Center.X < source.X ? -1 : 1,
                out Player.HurtInfo hit, quiet: true, cooldownCounter: ImmunityCooldownID.Bosses) <= 0)
                continue;

            RecordParticipation(player);
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendPlayerHurt(player.whoAmI, hit);
        }
    }

    public override void OnKill()
    {
        if (!MartialCombatMath.Authority)
            return;
        BossPostureSystem.Unregister(NPC, postureId);
        if (challengeSource.HasValue && WardenTrials.For(NPC) == null)
            ModContent.GetInstance<ShaleveilWardenEncounter>().RewardVictory(NPC);
    }

    internal void Withdraw()
    {
        BossPostureSystem.Unregister(NPC, postureId);
        NPC.active = false;
        if (challengeSource is { } source && BoundaryStoneTravelSystem.ValidStone(source))
        {
            var world = ModContent.GetInstance<ShaleveilWardenEncounter>();
            foreach (Player player in Main.ActivePlayers)
            {
                if (IsParticipant(player))
                    world.RecordFailure(player, source);
            }
        }
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((byte)phase);
        writer.Write((byte)beat);
        writer.Write((byte)move);
        writer.Write((sbyte)facing);
        writer.Write((ushort)ticks);
        writer.Write(revealed);
        writer.WriteVector2(bladeOrigin);
        writer.WriteVector2(diveOrigin);
        writer.Write(effigy.HasValue);
        if (effigy is { } field)
            writer.WriteVector2(field.Ground);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        phase = (Phase)reader.ReadByte();
        beat = (Beat)reader.ReadByte();
        move = (Move)reader.ReadByte();
        facing = reader.ReadSByte();
        ticks = reader.ReadUInt16();
        revealed = reader.ReadBoolean();
        bladeOrigin = reader.ReadVector2();
        diveOrigin = reader.ReadVector2();
        effigy = reader.ReadBoolean() ? new EffigyField(reader.ReadVector2()) : null;
        ApplyVisibility();
    }
}
