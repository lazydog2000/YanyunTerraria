using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public enum MartialUmbrellaKind : byte { Dust, Lin, Yu }

internal enum DustUmbrellaCast : byte { Basic, Special, Quick }

public sealed class MartialUmbrella : ModProjectile
{
    private const float DustCatchRadius = 18f;
    private const float DustPromptRadius = 138f;
    private const int HoverDuration = 360;
    private const int LinPulseInterval = 50;
    private const float LinRadius = 155f;
    private const float LinDungeonRadius = 228f;
    private const float YuReach = 420f;
    private const int YuShotInterval = 42;

    private readonly HashSet<int> outboundHits = new();
    private readonly HashSet<int> returnHits = new();
    private static uint nextDustFlightId;
    private MartialAttack attack;
    private int age;
    private bool observed;
    private bool offeredCatch;
    private bool resonated;

    public override string Texture => "DrunkenTwinForms/Assets/DustCanopy";
    public int OwnerId => (int)Projectile.ai[0];
    public MartialUmbrellaKind Kind => (MartialUmbrellaKind)((int)Projectile.ai[1] & 3);
    public bool IsReturning => Kind == MartialUmbrellaKind.Dust && Projectile.ai[2] != 0f;
    public uint FlightId { get; private set; }
    public bool QuickThrow => Kind == MartialUmbrellaKind.Dust && Cast == DustUmbrellaCast.Quick;
    public bool CatchReady => Projectile.active && IsReturning && (uint)OwnerId < Main.maxPlayers
        && MartialCombatMath.Available(Main.player[OwnerId])
        && Vector2.DistanceSquared(Projectile.Center, DustHand(Main.player[OwnerId])) <= DustPromptRadius * DustPromptRadius;
    private DustUmbrellaCast Cast => (DustUmbrellaCast)(((int)Projectile.ai[1] >> 2) & 3);
    private int Tier => (int)Projectile.ai[1] >> 4;
    private bool Dungeon => Tier >= DustTempering.DungeonTier;
    private bool Plantera => Tier >= DustTempering.PlanteraTier;
    internal int TemperingTier => Tier;
    private float HealRadius => Dungeon ? LinDungeonRadius : LinRadius;
    private int DustOutboundTicks => Cast switch
    {
        DustUmbrellaCast.Special => 30,
        DustUmbrellaCast.Quick => 20,
        _ => 28
    };

    public int EstimatedReturnTicks
    {
        get
        {
            if (Kind != MartialUmbrellaKind.Dust || !Projectile.active || (uint)OwnerId >= Main.maxPlayers)
                return 0;

            int outbound = IsReturning ? 0 : Math.Max(0, DustOutboundTicks - age);
            Vector2 turn = MartialCombatMath.KeepInWorld(Projectile.Center + Projectile.velocity * outbound);
            Vector2 hand = DustHand(Main.player[OwnerId]);
            float distance = Vector2.Distance(turn, hand);
            int returnTicks = (int)MathF.Ceiling(Math.Max(0f, distance - DustCatchRadius) / DustReturnSpeed(distance * .45f));
            return Math.Max(1, outbound + returnTicks);
        }
    }

    internal static bool Deploy(IEntitySource source, Player owner, Vector2 position, Vector2 direction,
        MartialUmbrellaKind kind, MartialAttack attack, DustUmbrellaCast cast = DustUmbrellaCast.Basic)
    {
        if (!MartialCombatMath.Authority)
            return false;

        MartialCombatPlayer combat = owner.GetModPlayer<MartialCombatPlayer>();
        if (kind == MartialUmbrellaKind.Dust && combat.DeployedUmbrella is { Kind: MartialUmbrellaKind.Dust })
            return false;

        float speed = cast switch { DustUmbrellaCast.Special => 18f, DustUmbrellaCast.Quick => 28f, _ => 20f };
        Vector2 velocity = kind == MartialUmbrellaKind.Dust ? direction * speed : Vector2.Zero;
        int index = Projectile.NewProjectile(source, position, velocity, ModContent.ProjectileType<MartialUmbrella>(),
            0, 0f, Main.myPlayer, owner.whoAmI, (attack.Tier << 4) | ((int)cast << 2) | (int)kind);
        if ((uint)index >= Main.maxProjectiles || Main.projectile[index].ModProjectile is not MartialUmbrella next)
            return false;

        MartialUmbrella replaced = combat.DeployedUmbrella;
        replaced?.Projectile.Kill();
        next.attack = attack;
        if (kind == MartialUmbrellaKind.Dust)
        {
            if (++nextDustFlightId == 0)
                nextDustFlightId = 1;
            next.FlightId = nextDustFlightId;
            next.Projectile.netUpdate = true;
        }
        next.observed = true;
        combat.ObserveUmbrella(next);
        if (kind == MartialUmbrellaKind.Yu)
            owner.GetModPlayer<YuUmbrellaPlayer>().OnUmbrellaDeployed(next);
        return true;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 48;
        Projectile.timeLeft = 600;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.noEnchantmentVisuals = true;
    }

    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    public override void AI()
    {
        bool authority = MartialCombatMath.Authority;
        if ((uint)OwnerId >= Main.maxPlayers || (authority && (Projectile.owner != Main.myPlayer || attack.Damage <= 0)))
        {
            Projectile.Kill();
            return;
        }

        Player owner = Main.player[OwnerId];
        if (!MartialCombatMath.Available(owner))
        {
            if (authority)
                Projectile.Kill();
            return;
        }
        if (!observed)
        {
            observed = true;
            owner.GetModPlayer<MartialCombatPlayer>().ObserveUmbrella(this);
        }

        age++;
        if (Kind == MartialUmbrellaKind.Dust)
        {
            Projectile.timeLeft = 600;
            FlyDust(owner, authority);
        }
        else
        {
            FollowOwner(owner);
            if (authority)
                UpdateHover(owner);
            if (Kind == MartialUmbrellaKind.Yu)
                Projectile.timeLeft = 2;
        }

        if (!Projectile.active)
            return;
        if (authority && age % (Kind == MartialUmbrellaKind.Dust ? 12 : 24) == 0)
            Projectile.netUpdate = true;
        if (!Main.dedServ)
            Animate();
    }

    private void FlyDust(Player owner, bool authority)
    {
        Vector2 start = Projectile.Center;
        Vector2 end = MartialCombatMath.KeepInWorld(start + Projectile.velocity);
        if (!IsReturning && (age > DustOutboundTicks || end != start + Projectile.velocity))
        {
            Projectile.ai[2] = 1f;
            if (authority)
            {
                Projectile.netUpdate = true;
                if (Cast == DustUmbrellaCast.Special)
                    DustAfterimage.Deploy(Projectile.GetSource_FromAI(), owner, start, attack, FlightId);
            }
        }

        bool arrived = false;
        if (IsReturning)
        {
            Vector2 toHand = DustHand(owner) - start;
            float distance = toHand.Length();
            float speed = DustReturnSpeed(distance);
            arrived = distance <= Math.Max(DustCatchRadius, speed);
            Projectile.velocity = arrived ? toHand : toHand * (speed / distance);
            end = MartialCombatMath.KeepInWorld(start + Projectile.velocity);
        }

        Projectile.Center = end;
        if (!authority)
            return;

        MartialCombatPlayer combat = owner.GetModPlayer<MartialCombatPlayer>();
        HitDustLeg(owner, start, end);
        if (!resonated && combat.DeployedDustAfterimage is DustAfterimage afterimage)
            resonated = afterimage.TryResonate(owner, FlightId, start, end);
        if (arrived)
        {
            if (offeredCatch)
                combat.RecordDustAutoReturn(this);
            Projectile.Kill();
        }
        else if (CatchReady)
            offeredCatch = true;
    }

    private static Vector2 DustHand(Player owner) => MartialCombatMath.KeepInWorld(owner.MountedCenter);
    private static float DustReturnSpeed(float distance) => MathHelper.Clamp(14f + distance * .042f, 18f, 125f);

    private void HitDustLeg(Player owner, Vector2 start, Vector2 end)
    {
        bool returning = IsReturning;
        float width = returning && Dungeon ? 68f : 35f;
        HashSet<int> hits = returning ? returnHits : outboundHits;
        float power = Cast == DustUmbrellaCast.Special ? returning ? .78f : 1.1f : returning ? .62f : .89f;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc) || !MartialCombatMath.Along(start, end, width, npc.Hitbox))
                continue;

            MartialSupport.StrikeOnce(owner, npc, start, attack, power, returning ? .45f : .75f, hits);
        }
    }

    private void FollowOwner(Player owner)
    {
        Vector2 hand = MartialCombatMath.KeepInWorld(owner.MountedCenter);
        Vector2 hover = MartialCombatMath.KeepInWorld(hand + new Vector2(owner.direction * 14f,
            -(49f + MathF.Sin(age * .1f) * 4f) * owner.gravDir));
        if (!Collision.CanHitLine(hand, 1, 1, hover, 1, 1))
            hover = hand;

        Vector2 next = Vector2.Lerp(Projectile.Center, hover, .28f);
        Projectile.Center = Vector2.DistanceSquared(hover, Projectile.Center) > 220f * 220f
            || !Collision.CanHitLine(hand, 1, 1, next, 1, 1) ? hover : next;
    }

    private void UpdateHover(Player owner)
    {
        if (Kind == MartialUmbrellaKind.Lin && age >= HoverDuration)
        {
            if (Plantera && Kind == MartialUmbrellaKind.Lin)
                MartialCombatMath.MostWounded(owner, Projectile.Center, HealRadius)?.GetModPlayer<MartialCombatPlayer>().Heal(32);

            Projectile.Kill();
            return;
        }

        if (Kind == MartialUmbrellaKind.Lin && age % LinPulseInterval == 0)
        {
            foreach (Player ally in MartialCombatMath.Allies(owner))
            {
                if (MartialCombatMath.Near(Projectile.Center, HealRadius, ally.Hitbox))
                    ally.GetModPlayer<MartialCombatPlayer>().Heal(ally == owner ? 9 : 14);
            }
        }
        else if (Kind == MartialUmbrellaKind.Yu && age % YuShotInterval == 0)
            FireYu(owner);
    }

    private void FireYu(Player owner)
    {
        Vector2 center = Projectile.Center;
        NPC target = MartialCombatMath.NearestEnemy(center, YuReach, center);
        if (target == null)
            return;

        IEntitySource source = Projectile.GetSource_FromAI();
        Vector2 direction = (target.Center - center).SafeNormalize(Vector2.UnitX * owner.direction);
        YuUmbrellaAttack.SpawnHoverBolt(source, owner, center, direction * 16f, attack, target);
    }

    public override void OnKill(int timeLeft)
    {
        if (observed && (uint)OwnerId < Main.maxPlayers)
        {
            Main.player[OwnerId].GetModPlayer<MartialCombatPlayer>().ClearUmbrella(this);
            if (Kind == MartialUmbrellaKind.Yu)
                Main.player[OwnerId].GetModPlayer<YuUmbrellaPlayer>().OnUmbrellaRemoved(this);
        }
    }

    internal void CloseForBlossomExhaustion()
    {
        if (!MartialCombatMath.Authority || Kind != MartialUmbrellaKind.Yu
            || (uint)OwnerId >= Main.maxPlayers)
            return;

        Main.player[OwnerId].GetModPlayer<YuUmbrellaPlayer>().CompleteNaturalReturn(this);
        Projectile.Kill();
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(age);
        writer.Write(FlightId);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        int replicatedAge = reader.ReadInt32();
        uint replicatedFlight = reader.ReadUInt32();
        if (!MartialCombatMath.Authority)
        {
            age = replicatedAge;
            FlightId = replicatedFlight;
        }
    }

    private void Animate()
    {
        if (age == 1)
            SoundEngine.PlaySound(SoundID.Item1 with { Volume = .56f, Pitch = QuickThrow ? .50f : .25f }, Projectile.Center);

        Color color = Kind == MartialUmbrellaKind.Lin ? MartialSupportEffect.LinColor
            : Kind == MartialUmbrellaKind.Yu ? MartialSupportEffect.YuColor : DustFlightColor;
        Lighting.AddLight(Projectile.Center, color.ToVector3() * .37f);
        if (Kind == MartialUmbrellaKind.Dust)
        {
            if (age % 2 == 0)
            {
                Vector2 cross = Projectile.velocity.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
                Vector2 back = Projectile.Center - Projectile.velocity * .5f;
                TrailParticle(back + cross * 8f, color, .97f);
                TrailParticle(back - cross * 8f, Color.Lerp(color, Color.White, .37f), .76f);
            }
            if (age % 4 == 0)
            {
                Vector2 cross = Projectile.velocity.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
                Vector2 spin = cross * MathF.Sin(age * .38f);
                Dust spark = Dust.NewDustPerfect(Projectile.Center + spin * 9f,
                    DustID.Enchanted_Gold, -Projectile.velocity * .055f + spin * 1.6f,
                    110, DustArt.Gold, .46f);
                spark.noGravity = true;
            }
            return;
        }
        if (age % 7 != 0)
            return;

        Dust particle = Dust.NewDustPerfect(Projectile.Center, DustID.Cloud, -Projectile.velocity * .15f, 125, color, .68f);
        particle.noGravity = true;
    }

    private Color DustFlightColor => QuickThrow || CatchReady || IsReturning && Dungeon ? DustArt.Gold : DustArt.Jade;

    private void TrailParticle(Vector2 position, Color color, float scale)
    {
        Dust particle = Dust.NewDustPerfect(position, DustID.Cloud, -Projectile.velocity * .18f, 85, color, scale);
        particle.noGravity = true;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        var texture = TextureAssets.Projectile[Type].Value;
        if (Kind == MartialUmbrellaKind.Dust)
        {
            Color glow = DustFlightColor;
            float rotation = age * (IsReturning ? -.3f : .38f);
            if (QuickThrow)
            {
                Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
                DustArt.Line(Projectile.Center - direction * 40f, Projectile.Center - direction * 9f,
                    DustArt.Gold * .54f, 2.2f);
                DustArt.Line(Projectile.Center - direction * 31f, Projectile.Center - direction * 12f,
                    Color.Lerp(DustArt.Gold, Color.White, .4f) * .38f, 1f);
            }
            DustArt.Sprite(texture, Projectile.Center - Projectile.velocity * 1.2f, rotation + .41f, .90f, glow * .20f);
            DustArt.Sprite(texture, Projectile.Center - Projectile.velocity * .66f, rotation + .26f, .94f, glow * .42f);
            DustArt.Sprite(texture, Projectile.Center, rotation, 1f, Color.Lerp(lightColor, Color.White, .68f));
            if (CatchReady)
            {
                float pulse = .5f + .5f * MathF.Sin(age * .61f);
                DustArt.Ring(Projectile.Center, 26f + 7f * pulse, 16, glow * .92f, 2.8f, age * .15f);
            }
            else if (IsReturning && Dungeon)
                DustArt.Ring(Projectile.Center, 33f, 14, glow * .72f, 2.5f, rotation);
            return false;
        }

        Color color = Kind == MartialUmbrellaKind.Lin ? MartialSupportEffect.LinColor : MartialSupportEffect.YuColor;
        float tilt = MathF.Sin(age * .1f) * .14f;
        DustArt.Sprite(texture, Projectile.Center + new Vector2(0, 3f), tilt, 1.11f, color * .44f);
        DustArt.Sprite(texture, Projectile.Center, tilt, 1.01f, Color.Lerp(lightColor, color, .72f));
        DustArt.Ring(Projectile.Center, 28f, 12, color * .62f, 1.5f, age * .06f);
        if (Kind == MartialUmbrellaKind.Lin)
        {
            float pulse = age % LinPulseInterval / (float)LinPulseInterval;
            DustArt.Ring(Projectile.Center, 30f + (HealRadius - 30f) * pulse, 22, color * (.25f - pulse * .14f), 1.7f, age * .012f);
        }
        return false;
    }
}
