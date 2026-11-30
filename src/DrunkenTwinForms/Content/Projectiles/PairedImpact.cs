using System;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

/// <summary>Pixel contact flash. The technique has already resolved damage before spawning it.</summary>
public sealed class PairedImpact : ModProjectile
{
    private const int Lifetime = 12;

    public override string Texture => "Terraria/Images/Projectile_0";
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.timeLeft = Lifetime;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    internal static void Spawn(Projectile source, PairedSchool school, Vector2 impact, Vector2 direction)
    {
        int slot = Projectile.NewProjectile(source.GetSource_FromThis(), impact, Vector2.Zero,
            ModContent.ProjectileType<PairedImpact>(), 0, 0f, Main.myPlayer, (int)school, direction.ToRotation());
        if ((uint)slot < Main.maxProjectiles)
            Main.projectile[slot].netUpdate = true;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        float progress = MathHelper.Clamp(1f - Projectile.timeLeft / (float)Lifetime, 0f, 1f);
        int frame = Math.Clamp((int)(progress * 4), 0, 3);
        PairedTechniqueArt.Spark((PairedSchool)Projectile.ai[0], frame, Projectile.Center,
            .24f, Projectile.ai[1], Color.White * (1f - progress * .7f));
        return false;
    }
}
