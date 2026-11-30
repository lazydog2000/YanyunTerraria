using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class TaijiReturn : ModProjectile
{
    public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.SkeletonBone}";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 14;
        Projectile.friendly = true;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 60;
    }

    public override bool CanHitPvp(Player target) => false;

    public override void AI() => Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;

    public override bool PreDraw(ref Color lightColor)
    {
        int texture = Projectile.ai[0] == 1 ? ProjectileID.JavelinHostile : ProjectileID.SkeletonBone;
        Main.instance.LoadProjectile(texture);
        var art = TextureAssets.Projectile[texture].Value;
        Main.EntitySpriteDraw(art, Projectile.Center - Main.screenPosition, null, lightColor,
            Projectile.rotation, art.Size() * .5f, 1f, Microsoft.Xna.Framework.Graphics.SpriteEffects.None);
        return false;
    }
}
