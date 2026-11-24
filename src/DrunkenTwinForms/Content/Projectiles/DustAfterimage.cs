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

public sealed class DustAfterimage : ModProjectile
{
    private const int Duration = 216;
    private const int SweepTick = 12;
    private const int ResonanceDuration = 32;
    private const float TriggerRadius = 32f;
    private const float SweepRadius = 108f;
    private const float ResonanceRadius = 124f;

    private MartialAttack attack;
    private uint sourceFlight;
    private uint lastResonantFlight;
    private int age;
    private int animatedResonance;

    public override string Texture => "DrunkenTwinForms/Assets/DustCanopy";
    public int OwnerId => (int)Projectile.ai[0];
    public int ResonanceCount { get; private set; }
    public bool HasResonated => ResonanceCount > 0;
    public bool IsResonating => HasResonated && age - ResonanceTick < ResonanceDuration;
    private bool Plantera => Projectile.ai[1] != 0f;
    private int ResonanceTick => (int)Projectile.ai[2];

    internal static void Deploy(IEntitySource source, Player owner, Vector2 center, MartialAttack attack, uint flightId)
    {
        if (!MartialCombatMath.Authority || flightId == 0)
            return;

        int index = Projectile.NewProjectile(source, center, Vector2.Zero, ModContent.ProjectileType<DustAfterimage>(),
            0, 0f, Main.myPlayer, owner.whoAmI, attack.Plantera ? 1f : 0f);
        if ((uint)index >= Main.maxProjectiles || Main.projectile[index].ModProjectile is not DustAfterimage next)
            return;

        MartialCombatPlayer combat = owner.GetModPlayer<MartialCombatPlayer>();
        combat.DeployedDustAfterimage?.Projectile.Kill();
        next.attack = attack;
        next.sourceFlight = flightId;
        combat.ObserveDustAfterimage(next);
    }

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 145;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 42;
        Projectile.timeLeft = Duration + ResonanceDuration + 5;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.noEnchantmentVisuals = true;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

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

        age++;
        if (authority)
        {
            if (Plantera && age == SweepTick)
                Pulse(owner, SweepRadius, .62f);
            if (age >= Duration && !IsResonating)
            {
                Projectile.Kill();
                return;
            }
            if (age % 48 == 0)
                Projectile.netUpdate = true;
        }

        if (!Main.dedServ)
            Animate();
    }

    internal bool TryResonate(Player owner, uint flightId, Vector2 start, Vector2 end)
    {
        if (!MartialCombatMath.Authority || Projectile.owner != Main.myPlayer || !Projectile.active || age >= Duration
            || OwnerId != owner.whoAmI || flightId == 0 || flightId == sourceFlight || flightId == lastResonantFlight)
            return false;

        Vector2 path = end - start;
        float lengthSquared = path.LengthSquared();
        float progress = lengthSquared > 0f
            ? MathHelper.Clamp(Vector2.Dot(Projectile.Center - start, path) / lengthSquared, 0f, 1f) : 0f;
        if (Vector2.DistanceSquared(start + path * progress, Projectile.Center) > TriggerRadius * TriggerRadius)
            return false;

        lastResonantFlight = flightId;
        ResonanceCount++;
        Projectile.ai[2] = age;
        Projectile.netUpdate = true;
        Pulse(owner, ResonanceRadius, .94f);
        return true;
    }

    private void Pulse(Player owner, float radius, float power)
    {
        Vector2 center = Projectile.Center;
        var hitRoots = new HashSet<int>();
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (MartialCombatMath.CanStrike(npc) && MartialCombatMath.Near(center, radius, npc.Hitbox))
                MartialSupport.StrikeOnce(owner, npc, center, attack, power, .32f, hitRoots);
        }
    }

    public override void OnKill(int timeLeft)
    {
        if (MartialCombatMath.Authority && (uint)OwnerId < Main.maxPlayers)
            Main.player[OwnerId].GetModPlayer<MartialCombatPlayer>().ClearDustAfterimage(this);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((short)age);
        writer.Write((ushort)ResonanceCount);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        int replicatedAge = reader.ReadInt16();
        int replicatedCount = reader.ReadUInt16();
        if (!MartialCombatMath.Authority)
        {
            age = replicatedAge;
            ResonanceCount = replicatedCount;
        }
    }

    private void Animate()
    {
        Color color = IsResonating ? DustArt.Gold : DustArt.Jade;
        Lighting.AddLight(Projectile.Center, color.ToVector3() * .43f);
        if (age == 1)
            SoundEngine.PlaySound(SoundID.Item29 with { Volume = .35f, Pitch = .62f }, Projectile.Center);
        if (animatedResonance != ResonanceCount)
        {
            animatedResonance = ResonanceCount;
            if (IsResonating)
            {
                SoundEngine.PlaySound(SoundID.Item29 with { Volume = .62f, Pitch = .14f }, Projectile.Center);
                for (int i = 0; i < 18; i++)
                {
                    Vector2 direction = (i * MathHelper.TwoPi / 18f).ToRotationVector2();
                    Dust spark = Dust.NewDustPerfect(Projectile.Center + direction * 15f, DustID.GoldFlame,
                        direction * (3.3f + i % 3), 55, color, .90f);
                    spark.noGravity = true;
                }
            }
        }
        if (age % 6 == 0)
        {
            Vector2 offset = (age * .17f).ToRotationVector2() * 23f;
            Dust mote = Dust.NewDustPerfect(Projectile.Center + offset, DustID.Cloud, new Vector2(0, -.9f), 100, color, .82f);
            mote.noGravity = true;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 center = Projectile.Center;
        Color color = IsResonating ? DustArt.Gold : DustArt.Jade;
        float fade = IsResonating ? 1f : MathHelper.Clamp((Duration - age) / 25f, 0f, 1f);
        var texture = TextureAssets.Projectile[Type].Value;
        DustArt.Sprite(texture, center + new Vector2(0f, 3f), -age * .016f, 1.06f, color * (.34f * fade));
        DustArt.Sprite(texture, center, age * .035f, .89f, Color.Lerp(color, Color.White, .28f) * (.72f * fade));
        DustArt.Ring(center, TriggerRadius, 14, color * (.71f * fade), 1.4f, -age * .024f);

        if (Plantera && age < 26)
        {
            float sweep = MathHelper.Clamp(age / (float)SweepTick, 0f, 1f);
            float opacity = MathHelper.Clamp((26f - age) / 14f, 0f, 1f);
            DustArt.Ring(center, MathHelper.Lerp(32f, SweepRadius, sweep), 20, DustArt.Gold * (.55f * opacity), 2f, age * .063f);
        }
        if (IsResonating)
        {
            float wave = MathHelper.Clamp((age - ResonanceTick) / (float)ResonanceDuration, 0f, 1f);
            float artProgress = MathHelper.Clamp((age - ResonanceTick - 1f) / 26f, 0f, .999f);
            float expanded = 1f - (1f - wave) * (1f - wave);
            float radius = MathHelper.Lerp(27f, ResonanceRadius, expanded);
            if (age - ResonanceTick <= 27)
                PixelFxArt.Draw(PixelFxCue.Resonance, center, artProgress, .9f);
            DustArt.Ring(center, radius, 27, DustArt.Gold * (.58f * (1f - wave)), 2.2f, wave * .78f);
            DustArt.Ring(center, radius * .82f, 21, DustArt.Jade * (.48f * (1f - wave)), 1.6f, -wave * .91f);
        }
        return false;
    }
}
