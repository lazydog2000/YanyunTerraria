using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

internal static class HongSpearArt
{
    private const string DrawnTexture = "DrunkenTwinForms/Assets/HongSpearDrawn";
    private const string FlameTexture = "DrunkenTwinForms/Assets/HongSpearFlame";
    private const string WindTexture = "DrunkenTwinForms/Assets/HongSpearWind";
    private const float HeldScale = .94f;
    private const float TipReach = (107f - 48f) * HeldScale;
    private static readonly Vector2 Grip = new(48f, 11f);
    private static readonly Color Silver = new(228, 239, 250);
    private static readonly Color Steel = new(170, 194, 219);

    internal static void DrawHeld(Vector2 hand, float angle, float side, Color light, float opacity)
    {
        Texture2D texture = ModContent.Request<Texture2D>(DrawnTexture, AssetRequestMode.ImmediateLoad).Value;
        SpriteEffects flip = side < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
        Main.EntitySpriteDraw(texture, hand - Main.screenPosition, null,
            Color.Lerp(light, Color.White, .4f) * opacity, angle, Grip, HeldScale, flip);
    }

    internal static void DrawCharge(Vector2 hand, float angle, float progress, int age, float opacity)
    {
        Vector2 tip = hand + angle.ToRotationVector2() * TipReach;
        for (int index = 0; index < 9; index++)
        {
            float remaining = 1f - ((age + 5 * index) % 24) / 24f;
            float radius = remaining * (7f + 13f * progress);
            float orbit = index * 2.4f - remaining * .48f;
            Vector2 position = tip + orbit.ToRotationVector2() * radius;
            float alpha = MathF.Sin(remaining * MathHelper.Pi) * progress * opacity;
            DustArt.Line(position, Vector2.Lerp(position, tip, .16f), Silver * alpha, 1.5f);
        }
    }

    internal static void DrawSpin(Vector2 hand, float angle, float angularStep, int age, float opacity)
    {
        Vector2 tip = hand + angle.ToRotationVector2() * TipReach;
        const int segments = 14;
        float sweep = Math.Min(age, 5) * angularStep;
        for (int index = segments - 1; index >= 0; index--)
        {
            float progress = index / (float)segments;
            float alpha = 1f - progress;
            Vector2 start = hand + (angle - sweep * (index + 1) / segments).ToRotationVector2() * TipReach;
            Vector2 end = hand + (angle - sweep * progress).ToRotationVector2() * TipReach;
            DustArt.Line(start, end, Steel * (alpha * .52f * opacity), 1.6f + 4.2f * alpha);
            DustArt.Line(start, end, Silver * (alpha * opacity), .9f + 1.3f * alpha);
        }

        Texture2D flame = ModContent.Request<Texture2D>(FlameTexture, AssetRequestMode.ImmediateLoad).Value;
        float backward = angle - Math.Sign(angularStep) * 1.88f;
        DrawFlame(flame, tip, backward, .9f, age / 3, opacity);
        Lighting.AddLight(tip, .5f, .19f, .08f);
    }

    internal static void DrawFlameRing(Vector2 center, float radius, int age, float opacity)
    {
        Texture2D flame = ModContent.Request<Texture2D>(FlameTexture, AssetRequestMode.ImmediateLoad).Value;
        DustArt.Ring(center, radius, 65, new Color(215, 62, 39) * (.62f * opacity), 3.4f, age * .01f);
        int tongues = (int)(radius / 4f);
        for (int index = 0; index < tongues; index++)
        {
            float wave = MathF.Sin(index * 2.08f + age * .13f);
            float angle = index * MathHelper.TwoPi / tongues + age * .007f + wave * .018f;
            Vector2 position = center + angle.ToRotationVector2() * (radius + wave * 1.5f);
            DrawFlame(flame, position, angle + wave * .45f, .74f + wave * .17f, age / 4 + index, opacity);
        }
    }

    private static void DrawFlame(Texture2D texture, Vector2 root, float angle, float scale, int frame, float opacity)
    {
        Rectangle source = new(frame % 6 * 24, 0, 24, 16);
        Main.EntitySpriteDraw(texture, root - Main.screenPosition, source, Color.White * opacity,
            angle, new Vector2(4f, 8f), scale, SpriteEffects.None);
    }

    internal static void DrawWind(Vector2 center, Vector2 direction, float distance, float range)
    {
        Texture2D texture = ModContent.Request<Texture2D>(WindTexture, AssetRequestMode.ImmediateLoad).Value;
        float opacity = MathHelper.Clamp((range - distance) / 44f, .14f, 1f);
        Main.EntitySpriteDraw(texture, center - Main.screenPosition, null, Color.White * opacity,
            direction.ToRotation(), new Vector2(87f, 12f), 1.06f, SpriteEffects.None);
    }

    internal static void EmitWindFragments(Vector2 center, Vector2 direction)
    {
        Lighting.AddLight(center, .26f, .3f, .35f);
        Vector2 across = new(-direction.Y, direction.X);
        for (int index = 0; index < 2; index++)
        {
            float spread = Main.rand.NextFloat(-7f, 7f);
            Vector2 position = center - direction * Main.rand.NextFloat(20f, 65f) + across * spread;
            Vector2 velocity = -direction * Main.rand.NextFloat(.45f, 1.3f) + across * (spread * .16f);
            Dust.NewDustPerfect(position, DustID.Silver, velocity, 35, Silver, Main.rand.NextFloat(.64f, 1.24f));
        }
    }
}
