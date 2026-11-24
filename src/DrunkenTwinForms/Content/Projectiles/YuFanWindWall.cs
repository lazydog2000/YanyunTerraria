using Microsoft.Xna.Framework;
using DrunkenTwinForms.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class YuFanWindWall : ModProjectile
{
    private const int Duration = 100;
    private const float HalfLength = 142f;
    private const float Thickness = 20f;

    public override string Texture => "DrunkenTwinForms/Assets/Wave";
    internal int OwnerId => (int)Projectile.ai[0];
    private int Tier => (int)Projectile.ai[1];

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
        Color color = YuFanVisuals.Glow;
        Lighting.AddLight(Projectile.Center, color.ToVector3() * .22f);
        if (elapsed % 5 == 0)
        {
            Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            Vector2 across = direction.RotatedBy(MathHelper.PiOver2);
            Vector2 start = Projectile.Center - across * HalfLength;
            Vector2 end = Projectile.Center + across * HalfLength;
            Vector2 position = Vector2.Lerp(start, end, Main.rand.NextFloat());
            float edge = Main.rand.NextBool() ? -1f : 1f;
            Dust dust = Dust.NewDustPerfect(position + direction * edge * 8f, DustID.Cloud,
                direction * edge * Main.rand.NextFloat(1f, 2.5f), 65,
                color, .76f);
            dust.noGravity = true;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        int elapsed = Duration - Projectile.timeLeft;
        float fadeIn = MathHelper.Clamp(elapsed / 7f, .14f, 1f);
        float fadeOut = MathHelper.Clamp(Projectile.timeLeft / 15f, 0f, 1f);
        float fade = fadeIn * fadeOut;
        Color color = YuFanVisuals.Glow;
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 across = direction.RotatedBy(MathHelper.PiOver2);
        Vector2 start = Projectile.Center - across * HalfLength;
        Vector2 end = Projectile.Center + across * HalfLength;
        for (int strand = -1; strand <= 1; strand++)
        {
            float offset = strand * 7f;
            DustArt.Line(start + direction * offset, end - direction * offset,
                color * ((strand == 0 ? .66f : .35f) * fade), strand == 0 ? 3.4f : 2.2f);
        }
        return false;
    }
}
