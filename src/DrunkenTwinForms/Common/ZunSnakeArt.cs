using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace DrunkenTwinForms.Common;

internal static class ZunSnakeArt
{
    private static readonly Color Body = new(190, 241, 228);
    private static readonly Color Edge = new(120, 187, 178);
    private static readonly Color Eye = new(255, 193, 103);

    internal static void DrawMark(Vector2 center, int age, float opacity)
    {
        float rotation = age * .035f;
        const int segments = 9;
        for (int i = 0; i < segments; i++)
        {
            float t = i / (float)(segments - 1);
            float angle = rotation + t * MathHelper.TwoPi * .76f;
            float radius = 7f - t * 1.3f;
            Vector2 point = center + angle.ToRotationVector2() * radius;
            float size = 3.2f - t * .7f;
            DrawPixel(point + new Vector2(1f, 1f), new Vector2(size, size), Edge * opacity * .70f);
            DrawPixel(point, new Vector2(size - .4f, size - .4f), Body * opacity * .96f);
        }

        Vector2 head = center + (rotation + MathHelper.PiOver2).ToRotationVector2() * 6.6f;
        Vector2 facing = (rotation + MathHelper.PiOver2).ToRotationVector2();
        DrawPixel(head, new Vector2(6f, 4.5f), Body * opacity);
        DrawPixel(head + facing * 3f, new Vector2(3f, 2f), Body * opacity);
        DrawPixel(head + facing.RotatedBy(MathHelper.PiOver2) * 1.4f,
            new Vector2(1.5f, 1.5f), Eye * opacity);
    }

    internal static void DrawFlyingSnake(Vector2 center, Vector2 direction, int age, bool shortSnake, float opacity)
    {
        direction = direction.SafeNormalize(Vector2.UnitX);
        Vector2 side = direction.RotatedBy(MathHelper.PiOver2);
        float size = shortSnake ? .76f : 1f;
        Vector2? previous = null;
        for (int i = 8; i >= 0; i--)
        {
            float t = i / 8f;
            Vector2 point = center - direction * (i * 3.1f * size)
                + side * MathF.Sin(age * .42f - i * .62f) * (2.8f - t * .7f) * size;
            float taper = MathHelper.Lerp(.42f, 1f, t);
            if (previous is Vector2 previousPoint)
                DrawSegment(previousPoint, point, Edge * opacity * .84f, 3.1f * taper * size);
            DrawPixel(point + new Vector2(1f, 1f), new Vector2(3f, 3f) * taper * size,
                Edge * opacity * .66f);
            DrawPixel(point, new Vector2(2.3f, 2.3f) * taper * size,
                Color.Lerp(Edge, Body, t) * opacity);
            previous = point;
        }

        DrawPixel(center + new Vector2(1f, 1f), new Vector2(8.5f, 7f) * size, Edge * opacity * .76f);
        DrawPixel(center, new Vector2(7f, 5.8f) * size, Body * opacity);
        DrawPixel(center + direction * (4f * size), new Vector2(4f, 2.8f) * size,
            Color.Lerp(Body, Color.White, .18f) * opacity);
        DrawPixel(center - side * (1.8f * size), new Vector2(2f, 2f) * size, Eye * opacity);
    }

    private static void DrawSegment(Vector2 start, Vector2 end, Color color, float width)
    {
        if (color.A == 0 || Main.dedServ)
            return;

        Vector2 delta = end - start;
        Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, start - Main.screenPosition,
            new Rectangle(0, 0, 1, 1), color, delta.ToRotation(), new Vector2(0f, .5f),
            new Vector2(delta.Length(), width), SpriteEffects.None);
    }

    private static void DrawPixel(Vector2 center, Vector2 size, Color color)
    {
        if (color.A == 0 || Main.dedServ)
            return;

        Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, center - Main.screenPosition,
            new Rectangle(0, 0, 1, 1), color, 0f, new Vector2(.5f), size, SpriteEffects.None);
    }
}
