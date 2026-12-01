using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

internal static class DustArt
{
    internal const string PaperCanopyTexture = "DrunkenTwinForms/Assets/DustPaperCanopy";
    internal static readonly Color Jade = new(134, 224, 191);
    internal static readonly Color Gold = new(255, 209, 128);
    internal static readonly Color Violet = new(177, 130, 247);

    internal static void PetalRing(Vector2 center, float radius, float progress, float opacity, float angle,
        Color? tint = null) =>
        MartialTechniqueSprites.Pulse(TechniqueSprite.DustPetals, center, radius, progress, opacity, angle, tint);

    internal static void Sprite(Texture2D texture, Vector2 world, float angle, float scale, Color color,
        Rectangle? source = null) =>
        Main.EntitySpriteDraw(texture, world - Main.screenPosition, source, color, angle,
            new Vector2(source?.Width ?? texture.Width, source?.Height ?? texture.Height) * .5f,
            scale, SpriteEffects.None);

    internal static void Line(Vector2 start, Vector2 end, Color color, float width)
    {
        Vector2 difference = end - start;
        Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, start - Main.screenPosition,
            new Rectangle(0, 0, 1, 1), color, difference.ToRotation(), new Vector2(0, .5f),
            new Vector2(difference.Length(), width), SpriteEffects.None);
    }

    internal static void Ring(Vector2 center, float radius, int segments, Color color, float width, float angle) =>
        PartialRing(center, radius, segments, segments, color, width, angle);

    internal static void PartialRing(Vector2 center, float radius, int segments, int length, Color color, float width, float angle)
    {
        float step = MathHelper.TwoPi / segments;
        for (int i = 0; i < length; i++)
        {
            float current = angle + i * step;
            Vector2 start = center + current.ToRotationVector2() * radius;
            Vector2 end = center + (current + step * .69f).ToRotationVector2() * radius;
            Line(start, end, color, width);
        }
    }
}
