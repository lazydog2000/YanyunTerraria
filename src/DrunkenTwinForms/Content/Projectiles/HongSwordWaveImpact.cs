using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class HongSwordWaveImpact : ModProjectile
{
    private const int ImpactDuration = 14;
    private bool particlesEmitted;

    private bool Terrain => Projectile.ai[0] > 0f;

    public override string Texture => "DrunkenTwinForms/Assets/Wave";

    internal static void Spawn(IEntitySource source, Vector2 center, Vector2 heading, bool terrain)
    {
        if (MartialCombatMath.Authority)
            Projectile.NewProjectile(source, center, heading.SafeNormalize(Vector2.UnitX),
                ModContent.ProjectileType<HongSwordWaveImpact>(), 0, 0f, Main.myPlayer, terrain ? 1f : 0f);
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 4;
        Projectile.timeLeft = ImpactDuration;
        Projectile.friendly = Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.noEnchantmentVisuals = true;
    }

    public override bool ShouldUpdatePosition() => false;

    public override bool? CanDamage() => false;

    public override void AI()
    {
        if (MartialCombatMath.Authority && Projectile.owner != Main.myPlayer)
        {
            Projectile.Kill();
            return;
        }

        if (Main.dedServ || particlesEmitted)
            return;

        particlesEmitted = true;
        HongSwordWaveArt.EmitImpactParticles(Projectile.Center,
            Projectile.velocity.SafeNormalize(Vector2.UnitX), Terrain);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        float progress = MathHelper.Clamp((ImpactDuration - Projectile.timeLeft) / (float)(ImpactDuration - 1), 0f, 1f);
        HongSwordWaveArt.DrawImpact(Projectile.Center, Projectile.velocity.SafeNormalize(Vector2.UnitX), progress, Terrain);
        return false;
    }
}
