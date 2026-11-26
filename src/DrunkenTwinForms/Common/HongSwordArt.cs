using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

internal static class HongSwordArt
{
    private const string DrawnTexture = "DrunkenTwinForms/Assets/HongSwordDrawn";
    private const string ScabbardTexture = "DrunkenTwinForms/Assets/HongSwordScabbard";
    private const float DrawnScale = .83f;
    private const float GuardX = 23f;
    private const float TipX = 64f;

    internal static readonly Color LightBlue = new(170, 217, 255);
    private static readonly Vector2 Grip = new(11f, 13f);
    private static readonly Vector2 ScabbardLoop = new(27f, 13f);

    internal static (Vector2 Guard, Vector2 Tip) DrawSword(Vector2 hand, float angle, int facing, float gravity,
        Color light, float opacity)
    {
        Texture2D sword = ModContent.Request<Texture2D>(DrawnTexture, AssetRequestMode.ImmediateLoad).Value;
        Main.EntitySpriteDraw(sword, hand - Main.screenPosition, null, Color.Lerp(light, Color.White, .4f) * opacity,
            angle, Grip, DrawnScale, Flip(facing, gravity));
        Vector2 bladeAxis = angle.ToRotationVector2() * DrawnScale;
        return (hand + bladeAxis * (GuardX - Grip.X), hand + bladeAxis * (TipX - Grip.X));
    }

    internal static DrawData Scabbard(PlayerDrawSet drawInfo)
    {
        Player player = drawInfo.drawPlayer;
        float gravity = player.gravDir;
        int facing = player.direction;
        Vector2 hip = drawInfo.Position + player.Size * .5f
            + new Vector2(-4f * facing, player.gfxOffY + 6f * gravity);
        float sway = MathHelper.Clamp(player.velocity.X * facing * .018f, -.12f, .12f);
        Vector2 axis = new(-facing, (.42f - sway) * gravity);
        Texture2D scabbard = ModContent.Request<Texture2D>(ScabbardTexture, AssetRequestMode.ImmediateLoad).Value;
        // The scabbard's axis points back, so its local vertical flip is opposite the drawn blade's.
        return new DrawData(scabbard, hip - Main.screenPosition, null, drawInfo.colorArmorBody,
            axis.ToRotation(), ScabbardLoop, .83f, Flip(-facing, gravity));
    }

    private static SpriteEffects Flip(int facing, float gravity) =>
        facing * gravity < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
}

public sealed class HongSwordScabbardLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.WaistAcc);

    public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) =>
        !drawInfo.drawPlayer.dead && !drawInfo.drawPlayer.invis && drawInfo.shadow == 0f
        && drawInfo.drawPlayer.HeldItem.ModItem is HongSword;

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        // Techniques are server-owned in multiplayer. Use their credited player ID.
        int player = drawInfo.drawPlayer.whoAmI;
        foreach (Projectile projectile in Main.ActiveProjectiles)
            if (projectile.ModProjectile is MartialTechnique technique && technique.OwnerId == player
                && technique.ShowsHongSword)
                return;

        drawInfo.DrawDataCache.Add(HongSwordArt.Scabbard(drawInfo));
    }
}
