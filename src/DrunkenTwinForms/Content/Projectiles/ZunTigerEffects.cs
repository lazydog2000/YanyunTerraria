using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class ZunTigerParticle : ModDust
{
    internal enum Frame { Flash, Spark, Streak, Ember }

    public override string Texture => "DrunkenTwinForms/Assets/TigerPunchParticles";

    internal static void Emit(Frame frame, Vector2 center, Vector2 velocity, float angle, Color color, float scale)
    {
        if (Main.dedServ)
            return;

        Dust dust = Dust.NewDustPerfect(center, ModContent.DustType<ZunTigerParticle>(), velocity, 0, color, scale);
        int size = ZunCombatArt.ParticleFrameSize;
        dust.frame = new Rectangle((int)frame % 2 * size, (int)frame / 2 * size, size, size);
        dust.rotation = angle;
        dust.noGravity = true;
        dust.noLight = true;
    }

    public override bool Update(Dust dust)
    {
        dust.position += dust.velocity;
        dust.velocity *= .87f;
        dust.scale *= .96f;
        dust.alpha += 15;
        if (dust.alpha >= 255)
            dust.active = false;
        return false;
    }

    public override bool PreDraw(Dust dust)
    {
        int size = ZunCombatArt.ParticleFrameSize;
        int frame = dust.frame.Y / size * 2 + dust.frame.X / size;
        float opacity = 1f - dust.alpha / 255f;
        ZunCombatArt.DrawTigerParticle(frame, dust.position, dust.rotation, dust.color * opacity, dust.scale, SpriteEffects.None);
        return false;
    }
}

public sealed class ZunTigerImpact : ModProjectile
{
    private const int ImpactDuration = 18;
    private static readonly Color Gold = new(255, 196, 108);
    private bool played;

    public override string Texture => "DrunkenTwinForms/Assets/TigerPunchParticles";

    internal static void Spawn(IEntitySource source, Vector2 center, Vector2 heading, bool terrain)
    {
        if (MartialCombatMath.Authority)
            Projectile.NewProjectile(source, center, heading, ModContent.ProjectileType<ZunTigerImpact>(),
                0, 0f, Main.myPlayer, terrain ? 1f : 0f);
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 4;
        Projectile.timeLeft = ImpactDuration;
        Projectile.friendly = Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.noEnchantmentVisuals = true;
    }

    public override bool ShouldUpdatePosition() => false;

    public override bool? CanDamage() => false;

    public override bool PreDraw(ref Color lightColor)
    {
        float progress = MathHelper.Clamp((ImpactDuration - Projectile.timeLeft) / (float)(ImpactDuration - 1), 0f, 1f);
        float scale = Projectile.ai[0] > 0f ? .86f : .76f;
        PixelFxArt.Draw(PixelFxCue.CriticalHit, Projectile.Center + new Vector2(0f, 2f), progress,
            scale, Projectile.velocity.ToRotation(), Color.Lerp(Gold, Color.White, .38f) * .98f);
        return false;
    }

    public override void AI()
    {
        if (MartialCombatMath.Authority && Projectile.owner != Main.myPlayer)
        {
            Projectile.Kill();
            return;
        }

        if (Main.dedServ || played)
            return;

        played = true;
        Vector2 center = Projectile.Center;
        Vector2 forward = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        bool terrain = Projectile.ai[0] > 0f;
        Vector2 scatter = terrain ? -forward : forward;
        ZunTigerParticle.Emit(ZunTigerParticle.Frame.Flash, center, Vector2.Zero, forward.ToRotation(), Color.White, 1.18f);
        int count = terrain ? 12 : 10;
        for (int i = 0; i < count; i++)
        {
            float turn = MathHelper.Lerp(-1.42f, 1.42f, i / (float)(count - 1));
            Vector2 spray = scatter.RotatedBy(turn) * Main.rand.NextFloat(3.2f, 7.1f);
            var frame = i % 3 == 0 ? ZunTigerParticle.Frame.Spark : ZunTigerParticle.Frame.Ember;
            Color tint = i % 3 == 0 ? Color.Lerp(Gold, Color.White, .25f) : Gold;
            ZunTigerParticle.Emit(frame, center, spray, spray.ToRotation(), tint, Main.rand.NextFloat(.72f, 1.04f));
        }
    }
}
