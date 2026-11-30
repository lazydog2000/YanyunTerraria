using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Systems;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.NPCs.Bosses;

[AutoloadBossHead]
public sealed partial class BreakwaterHelmsmithBoss : ModNPC
{
    private const int FireWarning = 50, FireDuration = 196, FireFade = 18, FireInterval = 24;
    private const int OpeningDuration = 74, RushDuration = 22;
    private const int ArenaX = 370, ArenaY = 224;
    private enum Beat : byte { Approach, Warning, Impact, Cancelled, Recover, Opening, Exhausted }
    private enum Move : byte { Ram, LowRam, HighRam, Rush, Stoke }
    private readonly record struct Attack(int Warning, int Impact, int Damage, int Qi = 0);
    private static readonly Move[] SealedPattern = { Move.Ram, Move.LowRam, Move.HighRam, Move.Rush };
    private static readonly Move[] OpenPattern = { Move.Stoke, Move.LowRam, Move.HighRam, Move.LowRam, Move.Rush };

    private readonly HashSet<object> participants = new();
    private readonly HashSet<object> contacted = new();
    private BoundaryStoneReference? source;
    private BreakwaterDeck deck;
    private BossPosture posture;
    private PostureAttack strike;
    private ulong encounterId, attackId;
    private Beat beat;
    private Move move;
    private int ticks, index, vacantTicks, fireTicks, fireMask;
    private int facing = 1;
    private bool boilerOpen, fireCancelled;
    private Vector2 ramOrigin;
    private float rushStart, rushEnd;

    public ulong StartedAtTick { get; private set; }
    public bool HasParticipated(Player player) => participants.Contains(BreakwaterHelmsmithEncounter.Connection(player));

    private Vector2 Anchor => new(NPC.ai[0], NPC.ai[1]);
    private Move[] Pattern => boilerOpen ? OpenPattern : SealedPattern;
    private bool RedRam => move is Move.LowRam or Move.HighRam;
    private Attack CurrentAttack => move switch
    {
        Move.LowRam => new(boilerOpen ? 29 : 40, 12, boilerOpen ? 92 : 78, 26),
        Move.HighRam => new(boilerOpen ? 26 : 34, 13, boilerOpen ? 102 : 88, 30),
        Move.Rush => new(48, RushDuration, boilerOpen ? 114 : 98),
        Move.Stoke => new(FireWarning, 16, 0),
        _ => new(34, 14, 68)
    };

    public override string Texture =>
        "DrunkenTwinForms/Assets/Bosses/breakwater-helmsmith/BreakwaterPoses";
    public override string BossHeadTexture =>
        "DrunkenTwinForms/Assets/Bosses/breakwater-helmsmith/BreakwaterHead";

    public override void SetStaticDefaults()
    {
        NPCID.Sets.ShouldBeCountedAsBoss[Type] = true;
        NPCID.Sets.MustAlwaysDraw[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = 64;
        NPC.height = 53;
        NPC.lifeMax = 56000;
        NPC.damage = 86;
        NPC.defense = 38;
        NPC.knockBackResist = 0;
        NPC.boss = true;
        NPC.noGravity = NPC.noTileCollide = true;
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath6;
        NPC.value = Item.buyPrice(gold: 12);
        Music = MusicID.Boss3;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) =>
        NPC.lifeMax = (int)(NPC.lifeMax * .8f * balance * bossAdjustment);

    internal void Begin(BoundaryStoneReference challenge, BreakwaterDeck venue, Player challenger)
    {
        source = challenge;
        deck = venue;
        StartedAtTick = Main.GameUpdateCount;
        posture = new BossPosture(StartedAtTick);
        encounterId = BossPostureSystem.Register(NPC, posture, InArena, SelectStrike, allowsExecution: false);
        NPC.Bottom = deck.WheelAt(NPC.Center.X);
        Face(challenger.Center.X);
        Remember(challenger);
        SetBeat(Beat.Approach, 48);
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;
    public override bool? CanBeHitByItem(Player player, Item item) => CanFight(player) ? null : false;
    public override bool? CanBeHitByProjectile(Projectile projectile) =>
        (uint)projectile.owner < Main.maxPlayers && CanFight(Main.player[projectile.owner]) ? null : false;

    private bool CanFight(Player player) => beat != Beat.Opening
        && (boilerOpen || NPC.life > NPC.lifeMax / 2) && InArena(player);

    public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone)
    {
        if (MartialCombatMath.Authority && damageDone > 0 && InArena(player))
            Remember(player);
    }

    public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone)
    {
        if (MartialCombatMath.Authority && damageDone > 0 && (uint)projectile.owner < Main.maxPlayers
            && InArena(Main.player[projectile.owner]))
            Remember(Main.player[projectile.owner]);
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (!boilerOpen)
            modifiers.SetMaxDamage(Math.Max(1, NPC.life - NPC.lifeMax / 2));
        if (beat == Beat.Exhausted || beat == Beat.Recover && move == Move.Rush)
            modifiers.Defense *= .5f;
    }

    public override bool CheckDead()
    {
        if (boilerOpen && beat != Beat.Opening || source == null)
            return true;
        NPC.life = NPC.lifeMax / 2;
        return false;
    }

    public override void AI()
    {
        if (ticks > 0)
            ticks--;
        if (!MartialCombatMath.Authority)
        {
            if (fireTicks > 0)
                fireTicks--;
            return;
        }

        ulong now = Main.GameUpdateCount;
        if (posture == null)
        {
            Withdraw();
            return;
        }
        if (!posture.AdvanceTo(now))
            return;
        if (fireTicks > 0 && --fireTicks is FireDuration + FireFade or FireFade or 0)
            NPC.netUpdate = true;
        if (now % 8 == 0 && (!BoundaryStoneTravelSystem.ValidStone(source.Value) || !deck.StillMatches()))
        {
            Withdraw(terrainChanged: true);
            return;
        }

        Player target = FindTarget();
        if (target == null)
        {
            if (vacantTicks++ == 0)
            {
                CancelHazards();
                if (beat != Beat.Opening)
                    ResetPattern(36);
            }
            if (vacantTicks >= 144)
                Withdraw();
            return;
        }
        vacantTicks = 0;
        NPC.timeLeft = 750;

        if (!boilerOpen && NPC.life <= NPC.lifeMax / 2)
        {
            CancelHazards();
            boilerOpen = true;
            NPC.dontTakeDamage = true;
            SetBeat(Beat.Opening, OpeningDuration);
            BreakwaterHelmsmithEncounter.Tell(target, "BoilerOpen");
            return;
        }
        if (beat == Beat.Opening)
        {
            if (ticks == 0)
                ResetPattern(22);
            return;
        }

        if (strike?.ParriedPlayerIndex is int parrier && beat == Beat.Warning)
        {
            Player player = Main.player[parrier];
            if (InArena(player))
                Remember(player);
            SetBeat(Beat.Cancelled, 16);
        }
        if (posture.ExecutionWindow is { } window)
        {
            if (beat != Beat.Exhausted)
            {
                CancelHazards();
                SetBeat(Beat.Exhausted, (int)(window.OpenedAtTick + BossPosture.ExhaustedTicks - now));
            }
            return;
        }
        if (beat == Beat.Exhausted)
            ResetPattern(28);

        if (fireTicks > FireFade && fireTicks <= FireDuration + FireFade
            && (FireDuration + FireFade - fireTicks) % FireInterval == 0
            && !ResolveDamage(FireDamage, 48))
            return;

        if (beat == Beat.Approach || beat == Beat.Recover && move != Move.Rush && ticks <= 12)
            Approach(target);
        if (beat == Beat.Impact && move == Move.Rush && !DriveRush())
            return;
        if (ticks != 0)
            return;

        switch (beat)
        {
            case Beat.Approach:
            case Beat.Recover:
                StartAttack(target, now);
                break;
            case Beat.Warning:
                if (move != Move.Stoke && move != Move.Rush && !ResolveDamage(RamDamage, CurrentAttack.Damage))
                    return;
                SetBeat(Beat.Impact, CurrentAttack.Impact);
                break;
            case Beat.Cancelled:
            case Beat.Impact:
                strike = null;
                index = (index + 1) % Pattern.Length;
                if (move == Move.Rush)
                    SetBeat(Beat.Recover, 44);
                else
                    SetBeat(Beat.Recover, RedRam && Pattern[index] is Move.LowRam or Move.HighRam ? 12 : 24);
                break;
        }
    }

    private void SetBeat(Beat next, int duration)
    {
        beat = next;
        ticks = duration;
        NPC.netUpdate = true;
    }

    private void ResetPattern(int duration)
    {
        index = 0;
        NPC.dontTakeDamage = false;
        SetBeat(Beat.Approach, duration);
    }

    private void CancelHazards()
    {
        posture.TryCancelAttack(strike);
        strike = null;
        if (fireTicks > 0)
        {
            fireCancelled = fireTicks > FireDuration + FireFade;
            fireTicks = Math.Min(fireTicks, FireFade);
        }
        NPC.netUpdate = true;
    }

    private void StartAttack(Player target, ulong now)
    {
        move = Pattern[index];
        Face(target.Center.X);
        ramOrigin = NPC.Bottom;
        Attack attack = CurrentAttack;
        contacted.Clear();
        if (move == Move.Rush)
        {
            rushStart = NPC.Bottom.X;
            if (facing > 0 && deck.DriveMax - rushStart < 60 || facing < 0 && rushStart - deck.DriveMin < 60)
                Face(rushStart - facing);
            rushEnd = Math.Clamp(rushStart + facing * (boilerOpen ? 168 : 128), deck.DriveMin, deck.DriveMax);
        }
        else if (move == Move.Stoke)
        {
            // The stopped boiler leaves its own sector cold and lights alternating sectors.
            fireMask = (deck.SectorAt(NPC.Bottom.X) & 1) == 0 ? 0b01010 : 0b10101;
            fireTicks = FireWarning + FireDuration + FireFade;
            fireCancelled = false;
        }
        strike = RedRam ? posture.BeginAttack(++attackId, PostureCue.Red, now + (ulong)attack.Warning, attack.Qi)
            : move is Move.Rush or Move.Stoke
                ? posture.BeginAttack(++attackId, PostureCue.Gold, now + (ulong)attack.Warning, 0)
                : null;
        SetBeat(Beat.Warning, attack.Warning);
    }

    private void Approach(Player player)
    {
        float x = NPC.Bottom.X;
        float delta = player.Center.X - x;
        float speed = boilerOpen ? 4.9f : 3.7f;
        float next = x + Math.Sign(delta) * Math.Clamp(Math.Abs(delta) - 65, 0, speed);
        if (fireTicks > FireFade && IsHot(deck.SectorAt(next) * BreakwaterDeck.StripsPerSector))
            next = x;
        NPC.Bottom = deck.WheelAt(next);
        if (Face(player.Center.X) || Main.GameUpdateCount % 12 == 0)
            NPC.netUpdate = true;
    }

    private bool DriveRush()
    {
        float previous = NPC.Bottom.X;
        float next = MathHelper.Lerp(rushStart, rushEnd, (RushDuration - ticks) / (float)RushDuration);
        NPC.Bottom = deck.WheelAt(next);
        if (ticks % 4 == 0)
            NPC.netUpdate = true;
        return ResolveDamage(player => StripContact(player, hotOnly: false, previous, next), CurrentAttack.Damage,
            oncePerMove: true);
    }

    private bool Face(float x)
    {
        int previous = facing;
        facing = NPC.direction = NPC.spriteDirection = x >= NPC.Bottom.X ? 1 : -1;
        return previous != facing;
    }

    internal bool InArena(Player player) => MartialCombatMath.Available(player)
        && Math.Abs(player.Center.X - Anchor.X) <= ArenaX && Math.Abs(player.Center.Y - Anchor.Y) <= ArenaY;

    private void Remember(Player player) => participants.Add(BreakwaterHelmsmithEncounter.Connection(player));

    private Player FindTarget()
    {
        Player nearest = null;
        float closest = float.MaxValue;
        foreach (Player player in Main.ActivePlayers)
        {
            CreditInteraction(player);
            float distance = NPC.DistanceSQ(player.Center);
            if (!InArena(player) || distance >= closest)
                continue;
            closest = distance;
            nearest = player;
        }
        if (nearest != null)
            NPC.target = nearest.whoAmI;
        return nearest;
    }

    private void CreditInteraction(Player player)
    {
        // Vanilla multiplayer hit packets credit the attacker on the server even when
        // the item or projectile hook ran on the attacking client.
        if (NPC.playerInteraction[player.whoAmI] && InArena(player))
            Remember(player);
    }

    private Rectangle RamBounds => new((int)ramOrigin.X + (facing > 0 ? 24 : -91),
        (int)ramOrigin.Y - (move == Move.HighRam ? 73 : 50), 67, move == Move.HighRam ? 43 : 35);
    private bool RamDamage(Player player) => RamBounds.Intersects(player.Hitbox)
        && MartialCombatMath.Visible(ramOrigin - new Vector2(0, 32), player);

    private bool IsHot(int strip) => (fireMask & (1 << (strip / BreakwaterDeck.StripsPerSector))) != 0;
    private bool FireDamage(Player player) => StripContact(player, hotOnly: true, 0, 0);

    private bool StripContact(Player player, bool hotOnly, float start, float end)
    {
        Rectangle hitbox = player.Hitbox;
        int first = Math.Max(0, (hitbox.Left - deck.Left) / BreakwaterDeck.StripWidth);
        int last = Math.Min(BreakwaterDeck.StripCount - 1, (hitbox.Right - 1 - deck.Left) / BreakwaterDeck.StripWidth);
        for (int i = first; i <= last; i++)
        {
            Rectangle bounds;
            bool covered = hotOnly
                ? deck.TryStrip(i, BreakwaterDeck.FireHeight, out bounds) && IsHot(i)
                : deck.TryRushStrip(i, start, end, out bounds);
            if (covered && bounds.Intersects(hitbox))
                return true;
        }
        return false;
    }

    private PostureAttack SelectStrike(Player player)
    {
        if (beat != Beat.Warning || strike == null)
            return null;
        bool threatened = move switch
        {
            Move.Rush => StripContact(player, hotOnly: false, rushStart, rushEnd),
            Move.Stoke => FireDamage(player),
            _ => RamDamage(player)
        };
        return threatened ? strike : null;
    }

    private bool ResolveDamage(Func<Player, bool> contact, int damage, bool oncePerMove = false)
    {
        if (!deck.StillMatches() || !BoundaryStoneTravelSystem.ValidStone(source.Value))
        {
            Withdraw(terrainChanged: true);
            return false;
        }
        foreach (Player player in Main.ActivePlayers)
        {
            if (!InArena(player) || !contact(player))
                continue;
            var token = BreakwaterHelmsmithEncounter.Connection(player);
            if (oncePerMove && !contacted.Add(token))
                continue;
            int scaled = WardenTrials.ScaleDamage(NPC, Main.masterMode ? damage * 3 / 2 : Main.expertMode ? damage * 5 / 4 : damage);
            double dealt = player.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), scaled,
                player.Center.X < NPC.Center.X ? -1 : 1, out Player.HurtInfo hit,
                quiet: true, cooldownCounter: ImmunityCooldownID.Bosses);
            if (dealt <= 0)
                continue;
            Remember(player);
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendPlayerHurt(player.whoAmI, hit);
            BreakwaterHelmsmithEncounter.Instance.RecordDamage(this, player, (int)dealt);
        }
        return true;
    }

    public override void OnKill()
    {
        if (MartialCombatMath.Authority && source.HasValue)
        {
            foreach (Player player in Main.ActivePlayers)
                CreditInteraction(player);
            BossPostureSystem.Unregister(NPC, encounterId);
            BreakwaterHelmsmithEncounter.Instance.Settle(this, won: true);
        }
    }

    internal void Withdraw(bool terrainChanged = false)
    {
        BossPostureSystem.Unregister(NPC, encounterId);
        NPC.active = false;
        if (source is { } stone)
        {
            var encounter = BreakwaterHelmsmithEncounter.Instance;
            bool canRetry = BoundaryStoneTravelSystem.ValidStone(stone);
            foreach (Player player in Main.ActivePlayers)
            {
                if (!HasParticipated(player))
                    continue;
                if (terrainChanged)
                    BreakwaterHelmsmithEncounter.Tell(player, "TerrainChanged");
                if (canRetry)
                    encounter.RecordFailure(player, stone);
            }
            encounter.Settle(this, won: false);
        }
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((byte)beat);
        writer.Write((byte)move);
        writer.Write((sbyte)facing);
        writer.Write((byte)ticks);
        writer.Write(boilerOpen);
        writer.WriteVector2(ramOrigin);
        writer.Write(rushStart);
        writer.Write(rushEnd);
        writer.Write((ushort)fireTicks);
        writer.Write((byte)fireMask);
        writer.Write(fireCancelled);
        writer.Write(deck != null);
        deck?.Write(writer);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        beat = (Beat)reader.ReadByte();
        move = (Move)reader.ReadByte();
        facing = reader.ReadSByte();
        ticks = reader.ReadByte();
        boilerOpen = reader.ReadBoolean();
        ramOrigin = reader.ReadVector2();
        rushStart = reader.ReadSingle();
        rushEnd = reader.ReadSingle();
        fireTicks = reader.ReadUInt16();
        fireMask = reader.ReadByte();
        fireCancelled = reader.ReadBoolean();
        deck = reader.ReadBoolean() ? BreakwaterDeck.Read(reader, Anchor.ToPoint()) : null;
        NPC.dontTakeDamage = beat == Beat.Opening || !boilerOpen && NPC.life <= NPC.lifeMax / 2;
    }
}
