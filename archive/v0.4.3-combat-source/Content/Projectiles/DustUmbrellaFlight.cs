using System;
using System.Collections.Generic;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

internal enum DustThrow { Light, Charged, Martial }

public sealed class DustUmbrellaFlight : ModProjectile
{
    private const int ReturnFlag = 8;
    private const int EnhanceFlag = 4;
    private const int CatchFlag = 16;
    private const int CatchRadius = 91;
    private const int ArrivalRadius = 22;
    private const int FlightSize = 50;
    private const int KeepAliveTicks = 180;
    private const float MaximumOutboundDistance = 495f;
    private readonly HashSet<int> outboundHits = new();
    private readonly HashSet<int> returnHits = new();
    private readonly DustHitGroup hits = new();
    private DustAttack attack;
    private float charge;
    private int outboundTicks;
    private int ticks;
    private int returnTicks;
    private bool playedThrow;
    private Vector2? closestImpact;

    public override string Texture => "DrunkenTwinForms/Assets/DustCanopy";
    public int OwnerId => (int)Projectile.ai[0];
    public bool IsReturning => (Flags & ReturnFlag) != 0;
    private bool Enhanced => (Flags & EnhanceFlag) != 0;
    private int Flags => (int)Projectile.ai[1];
    private DustThrow Style => (DustThrow)(Flags & 3);
    internal bool WantsPhantom { get; private set; }
    internal DustAttack Attack => attack;
    internal Vector2? ClosestImpact => closestImpact;

    internal static int Pack(DustThrow style, bool enhanced) => (int)style | (enhanced ? EnhanceFlag : 0);

    internal void Configure(DustAttack profile, float fraction, bool wantsPhantom)
    {
        attack = profile;
        charge = fraction;
        int duration = Style switch
        {
            DustThrow.Charged => 34 + (int)(charge * 12f),
            DustThrow.Martial => 39,
            _ => 32
        };
        outboundTicks = Math.Min(duration, (int)(MaximumOutboundDistance / Projectile.velocity.Length()));
        WantsPhantom = wantsPhantom;
    }

    public override void SetDefaults()
    {
        Projectile.width = FlightSize;
        Projectile.height = FlightSize;
        Projectile.friendly = false;
        Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = KeepAliveTicks;
        Projectile.netImportant = true;
    }

    public override bool ShouldUpdatePosition() => false;

    public override void AI()
    {
        bool authority = DustCombatMath.Authority;
        if ((uint)OwnerId >= Main.maxPlayers)
        {
            Projectile.Kill();
            return;
        }
        Player owner = Main.player[OwnerId];
        if (authority && (!owner.active || owner.dead || Projectile.owner != Main.myPlayer || attack.Damage <= 0))
        {
            Projectile.Kill();
            return;
        }
        if (!owner.active || owner.dead)
            return;

        // The authority ends a live flight at the owner's hand. Flight time can span a long return.
        Projectile.timeLeft = KeepAliveTicks;
        ticks++;
        if (authority)
            RunFlight(owner);
        else
            PredictMovement(owner);

        if (!Main.dedServ && Projectile.active)
            Animate();
    }

    private void RunFlight(Player owner)
    {
        Vector2 center = Projectile.Center;
        Vector2 hand = FitWithinWorld(owner.MountedCenter);
        DustCombatPlayer combat = owner.GetModPlayer<DustCombatPlayer>();
        if (IsReturning)
        {
            returnTicks++;
            Vector2 toHand = hand - center;
            if (toHand.LengthSquared() <= ArrivalRadius * ArrivalRadius)
            {
                combat.Arrived(this, returnTicks >= 2);
                Projectile.Kill();
                return;
            }

            int flags = CanCatch(owner) ? Flags | CatchFlag : Flags & ~CatchFlag;
            if (flags != Flags)
            {
                Projectile.ai[1] = flags;
                Projectile.netUpdate = true;
            }
            Projectile.velocity = ReturnVelocity(toHand);
        }
        else
        {
            Vector2 next = center + Projectile.velocity;
            if (ticks > outboundTicks || next != FitWithinWorld(next))
            {
                Projectile.ai[1] = Flags | ReturnFlag;
                Projectile.velocity = ReturnVelocity(hand - center);
                Projectile.netUpdate = true;
                combat.AtTurn(this);
                return;
            }
        }

        Projectile.Center = FitWithinWorld(center + Projectile.velocity);
        if (Projectile.Center != center)
            HitAlong(combat, center, Projectile.Center);
        if (ticks % 8 == 0)
            Projectile.netUpdate = true;
    }

    private void PredictMovement(Player owner)
    {
        Vector2 center = Projectile.Center;
        if (IsReturning)
        {
            Projectile.velocity = ReturnVelocity(FitWithinWorld(owner.MountedCenter) - center);
            Projectile.Center = FitWithinWorld(center + Projectile.velocity);
            return;
        }

        Vector2 next = center + Projectile.velocity;
        if (next == FitWithinWorld(next))
            Projectile.Center = next;
    }

    private static Vector2 ReturnVelocity(Vector2 toHand)
    {
        float distance = toHand.Length();
        if (distance <= 0f || !float.IsFinite(distance))
            return Vector2.Zero;
        float speed = Math.Min(distance, MathHelper.Clamp(12f + distance * .04f, 14f, 100f));
        return toHand * (speed / distance);
    }

    internal bool CanCatch(Player owner) => IsReturning && returnTicks >= 2
        && Vector2.DistanceSquared(Projectile.Center, FitWithinWorld(owner.MountedCenter)) <= CatchRadius * CatchRadius;

    internal static Vector2 FitWithinWorld(Vector2 center)
    {
        // The engine retires any projectile whose hitbox reaches the world boundary before ModProjectile.AI.
        const float padding = FlightSize * .5f + 1f;
        return Vector2.Clamp(center, new Vector2(Main.leftWorld + padding, Main.topWorld + padding),
            new Vector2(Main.rightWorld - padding, Main.bottomWorld - padding));
    }

    public override void OnKill(int timeLeft)
    {
        if (DustCombatMath.Authority && (uint)OwnerId < Main.maxPlayers)
            Main.player[OwnerId].GetModPlayer<DustCombatPlayer>().EndFlight(this);
    }

    private void HitAlong(DustCombatPlayer combat, Vector2 start, Vector2 end)
    {
        HashSet<int> phase = IsReturning ? returnHits : outboundHits;
        int limit = IsReturning ? 2 : 3;
        if (phase.Count >= limit)
            return;
        float width = Style == DustThrow.Charged ? 45f : 35f;
        Vector2 midpoint = (start + end) * .5f;
        float reach = Vector2.Distance(start, end) * .5f + width;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!DustCombatMath.CanStrike(npc) || !DustCombatMath.InRadius(midpoint, reach, npc.Hitbox))
                continue;
            int root = DustSoulMarks.Root(npc).whoAmI;
            if (phase.Contains(root))
                continue;
            float collisionPoint = 0f;
            if (!Collision.CheckAABBvLineCollision(npc.position, npc.Size, start, end, width, ref collisionPoint))
                continue;

            int stacks = DustSoulMarks.Stacks(npc, OwnerId);
            float power = Style switch { DustThrow.Charged => 1.07f + charge * .42f, DustThrow.Martial => 1.22f, _ => 1f };
            power *= (Enhanced ? 1.33f : 1f) * (IsReturning ? .66f : 1f) * (1f + .072f * stacks);
            if (!combat.Strike(npc, end, attack, power, IsReturning ? .35f : .72f))
                continue;
            phase.Add(root);
            if (WantsPhantom && !IsReturning && (closestImpact is not Vector2 previous
                || Vector2.DistanceSquared(combat.Player.Center, end) < Vector2.DistanceSquared(combat.Player.Center, previous)))
                closestImpact = end;
            if (hits.Record(npc, combat) && Style == DustThrow.Martial)
                combat.MartialHit();
            if (phase.Count >= limit)
                return;
        }
    }

    private void Animate()
    {
        if (!playedThrow)
        {
            playedThrow = true;
            SoundEngine.PlaySound(SoundID.Item1 with { Volume = .56f, Pitch = .3f }, Projectile.Center);
        }
        if (ticks % 4 == 0)
        {
            var particle = Dust.NewDustPerfect(Projectile.Center, Enhanced ? DustID.GoldFlame : DustID.Cloud,
                -Projectile.velocity * .16f, 100, Color.White, .72f);
            particle.noGravity = true;
        }
        Vector3 light = ((Flags & CatchFlag) != 0 || Enhanced)
            ? new Vector3(.25f, .4f, .26f) : new Vector3(.12f, .28f, .17f);
        Lighting.AddLight(Projectile.Center, light);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        var texture = TextureAssets.Projectile[Type].Value;
        Color glow = Enhanced ? DustArt.Gold : DustArt.Jade;
        float rotation = ticks * (IsReturning ? -.29f : .38f) + Projectile.identity;
        float size = Style == DustThrow.Charged ? 1.1f : .93f;
        DustArt.Sprite(texture, Projectile.Center - Projectile.velocity * .68f, rotation + .26f, size * .96f, glow * .34f);
        DustArt.Sprite(texture, Projectile.Center, rotation, size, Color.Lerp(lightColor, Color.White, .6f));
        if ((Flags & CatchFlag) != 0)
            DustArt.Ring(Projectile.Center, 30f + 3f * MathF.Sin(ticks * .48f), 12, glow * .86f,
                2.5f, ticks * .12f);
        return false;
    }
}
