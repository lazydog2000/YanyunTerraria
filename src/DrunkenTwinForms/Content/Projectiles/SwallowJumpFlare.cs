using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class SwallowJumpFlare : ModProjectile
{
    private const int FrameWidth = 52;
    private const int FrameHeight = 24;
    private const int TicksPerFrame = 4;
    private const int Lifetime = 4 * TicksPerFrame;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.timeLeft = Lifetime;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    public override bool PreDraw(ref Color lightColor)
    {
        int frame = (Lifetime - Projectile.timeLeft) / TicksPerFrame;
        var source = new Rectangle(0, frame * FrameHeight, FrameWidth, FrameHeight);
        var flip = Projectile.ai[0] < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
        Color color = Projectile.ai[1] == 2f ? Color.White : new Color(177, 229, 242);
        Main.EntitySpriteDraw(TextureAssets.Projectile[Type].Value, Projectile.Center - Main.screenPosition,
            source, color, 0f, new Vector2(FrameWidth / 2f, FrameHeight / 2f), 1f, flip);
        return false;
    }
}
