using System;
using Microsoft.Xna.Framework;
using DrunkenTwinForms.Common;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class YuFanWindWall : ModProjectile
{
    private const int Duration = 100;
    private const float HalfLength = 142f;
    private const float Thickness = 20f;
    private bool playedLaunch;
    private int observedBlocks;
    private int nextBlockCue;

    public override string Texture => "DrunkenTwinForms/Assets/Wave";
    internal int OwnerId => (int)Projectile.ai[0];

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 340;

    public override void SetDefaults()
    {
        Projectile.width = 16;
        Projectile.height = 16;
        Projectile.timeLeft = Duration;
        Projectile.friendly = false;
        Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.noEnchantmentVisuals = true;
    }

    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    public override void AI()
    {
        if ((uint)OwnerId >= Main.maxPlayers || !MartialCombatMath.Available(Main.player[OwnerId]))
        {
            Projectile.Kill();
            return;
        }

        int elapsed = Duration - Projectile.timeLeft;
        if (MartialCombatMath.Authority)
            BlockProjectiles(elapsed);
        if (!Main.dedServ)
            Animate(elapsed);
    }

    private void BlockProjectiles(int elapsed)
    {
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 across = direction.RotatedBy(MathHelper.PiOver2);
        Vector2 start = Projectile.Center - across * HalfLength;
        Vector2 end = Projectile.Center + across * HalfLength;
        for (int i = 0; i < Main.maxProjectiles; i++)
        {
            Projectile hostile = Main.projectile[i];
            if (!hostile.active || !YuLinks.IsBlockableHostile(hostile))
                continue;

            Rectangle sweptHitbox = hostile.Hitbox;
            Rectangle previousHitbox = hostile.Hitbox;
            previousHitbox.Offset((-hostile.velocity).ToPoint());
            sweptHitbox = Rectangle.Union(sweptHitbox, previousHitbox);
            float collisionPoint = 0f;
            if (!Collision.CheckAABBvLineCollision(sweptHitbox.TopLeft(), sweptHitbox.Size(),
                start, end, Thickness, ref collisionPoint))
                continue;
            if (!MartialCombatMath.Visible(Projectile.Center, hostile))
                continue;

            YuLinks.BlockHostile(hostile);
            Projectile.ai[2]++;
            Projectile.netUpdate = true;
            if (elapsed % 8 == 0 && !Main.dedServ)
            {
                Vector2 point = Vector2.Lerp(start, end, collisionPoint);
                Dust dust = Dust.NewDustPerfect(point, DustID.Cloud,
                    direction * Main.rand.NextFloat(1.2f, 3.2f), 40,
                    YuFanVisuals.Glow, .9f);
                dust.noGravity = true;
            }
        }
    }

    private void Animate(int elapsed)
    {
        if (!playedLaunch)
        {
            playedLaunch = true;
            SoundEngine.PlaySound(SoundID.Item29 with { Volume = .53f, Pitch = -.09f }, Projectile.Center);
        }
        int blockCount = (int)Projectile.ai[2];
        if (observedBlocks != blockCount)
        {
            observedBlocks = blockCount;
            if (elapsed >= nextBlockCue)
            {
                nextBlockCue = elapsed + 8;
                SoundEngine.PlaySound(SoundID.Item27 with { Volume = .42f, Pitch = .10f }, Projectile.Center);
            }
        }
        Color color = YuFanVisuals.Glow;
        Lighting.AddLight(Projectile.Center, color.ToVector3() * .22f);
        if (elapsed % 5 == 0)
        {
            Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            Vector2 across = direction.RotatedBy(MathHelper.PiOver2);
            float side = Main.rand.NextBool() ? 1f : -1f;
            Vector2 position = Projectile.Center + across * Main.rand.NextFloat(-HalfLength, HalfLength)
                + direction * Main.rand.NextFloat(-Thickness * .5f, Thickness * .5f);
            Dust dust = Dust.NewDustPerfect(position, DustID.Cloud,
                across * side * Main.rand.NextFloat(2f, 4f) + direction * Main.rand.NextFloat(-.5f, .5f),
                75, color, .68f);
            dust.noGravity = true;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        int elapsed = Duration - Projectile.timeLeft;
        float fadeIn = MathHelper.Clamp(elapsed / 7f, .14f, 1f);
        float fadeOut = MathHelper.Clamp(Projectile.timeLeft / 15f, 0f, 1f);
        float fade = fadeIn * fadeOut;
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 across = direction.RotatedBy(MathHelper.PiOver2);

        // Taper the wall at either end and carry the highlights along its length.
        Color body = new(153, 119, 239);
        Color crest = new(237, 217, 255);
        const int segments = 24;
        for (int i = 0; i < segments; i++)
        {
            float start = i / (float)segments;
            float end = (i + 1) / (float)segments;
            float middle = (start + end) * .5f;
            float taper = MathF.Sin(MathHelper.Pi * middle);
            Vector2 from = Projectile.Center + across * MathHelper.Lerp(-HalfLength, HalfLength, start);
            Vector2 to = Projectile.Center + across * MathHelper.Lerp(-HalfLength, HalfLength, end);
            float width = 9f + 19f * taper;
            DustArt.Line(from, to, body * (.24f * fade * taper), width);
            DustArt.Line(from, to, YuFanVisuals.Glow * (.16f * fade * taper), width * .54f);
        }

        for (int strand = -1; strand <= 1; strand++)
        {
            float time = elapsed * (strand == 0 ? -.29f : .23f);
            float offset = strand * 10f;
            Vector2 previous = Projectile.Center - across * HalfLength;
            for (int i = 1; i <= segments; i++)
            {
                float progress = i / (float)segments;
                float phase = progress * MathHelper.TwoPi * 2f + time + strand * 1.7f;
                float taper = MathF.Sin(MathHelper.Pi * progress);
                Vector2 point = Projectile.Center + across * MathHelper.Lerp(-HalfLength, HalfLength, progress)
                    + direction * ((offset + MathF.Sin(phase) * 5f) * taper);
                float flow = .25f + .75f * MathF.Pow(.5f + .5f * MathF.Cos(phase * 1.5f), 2f);
                DustArt.Line(previous, point, crest * (fade * taper * flow * .74f), strand == 0 ? 2.8f : 1.7f);
                previous = point;
            }
        }
        return false;
    }
}
