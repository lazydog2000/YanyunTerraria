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
    private const string MartialSweepTexture = "DrunkenTwinForms/Assets/HongSpearMartialSweep";
    private const string SpecialThrustTexture = "DrunkenTwinForms/Assets/HongSpearSpecialThrust";
    private const float HeldScale = .94f;
    private const float TipReach = (107f - 48f) * HeldScale;
    private static readonly Vector2 Grip = new(48f, 11f);
    private static readonly Color Silver = new(228, 239, 250);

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
        MartialTechniqueSprites.Draw(TechniqueSprite.HongSpearCharge, tip, MartialTechniqueSprites.Loop(age, 3),
            new Vector2(MathHelper.Lerp(77f, 50f, progress)), angle - age * .045f,
            Color.White * (opacity * (.34f + progress * .66f)));
    }

    internal static void DrawSpinRange(Vector2 center, float radius, int age, float opacity) =>
        MartialTechniqueSprites.Pulse(TechniqueSprite.HongSpearRange, center, radius, MartialTechniqueSprites.Loop(age, 5),
            .32f * opacity, tint: Silver);

    internal static void DrawSpin(Vector2 hand, float angle, float angularStep, int age, float opacity)
    {
        Vector2 tip = hand + angle.ToRotationVector2() * TipReach;
        bool windingUp = age <= 4;
        TechniqueSprite arc = windingUp ? TechniqueSprite.HongSpearWindup : TechniqueSprite.HongSpearSpin;
        float progress = windingUp ? (age - 1) / 4f : MartialTechniqueSprites.Loop(age - 5, 3);
        // The painted edge is 24 source pixels from the grip and points to local +X.
        MartialTechniqueSprites.Draw(arc, hand, progress, new Vector2(TipReach * (64f / 24f)), angle,
            Color.White * opacity, mirror: angularStep < 0f);

        Texture2D flame = ModContent.Request<Texture2D>(FlameTexture, AssetRequestMode.ImmediateLoad).Value;
        float backward = angle - Math.Sign(angularStep) * 1.88f;
        DrawFlame(flame, tip, backward, .9f, age / 3, opacity);
        Lighting.AddLight(tip, .5f, .19f, .08f);
    }

    internal static void DrawMartialStrike(Vector2 hand, float angle, MartialHitPath path, float progress,
        int age, float opacity)
    {
        Texture2D sweep = ModContent.Request<Texture2D>(MartialSweepTexture, AssetRequestMode.ImmediateLoad).Value;
        Vector2 direction = angle.ToRotationVector2();
        Vector2 tip = hand + direction * TipReach;
        Vector2 destination = path.Radial ? tip + direction * 56f : path.End;
        float remaining = 1f - progress;
        float advance = 1f - remaining * remaining;
        Vector2 leadingEdge = Vector2.Lerp(tip, destination, advance * .83f);
        Vector2 sweepScale = new(.62f + .45f * advance, .59f + .35f * advance);
        Vector2 brightEdge = new(73f, 46f);
        Main.EntitySpriteDraw(sweep, leadingEdge - Main.screenPosition, null, Color.White * (opacity * remaining),
            angle, brightEdge, sweepScale, SpriteEffects.None);

        if (!path.Radial)
            return;

        Texture2D flame = ModContent.Request<Texture2D>(FlameTexture, AssetRequestMode.ImmediateLoad).Value;
        const int spokes = 10;
        float radius = MathHelper.Lerp(50f, path.Width - 12f, advance);
        Vector2 burstScale = new(.33f + progress * .23f, .43f + progress * .24f);
        for (int index = 0; index < spokes; index++)
        {
            float heading = angle + (index + .5f) * MathHelper.TwoPi / spokes;
            Vector2 axis = heading.ToRotationVector2();
            Vector2 edge = path.Origin + axis * (radius + 5f * MathF.Sin(index * 2.4f));
            float strength = opacity * remaining * (.63f + .11f * MathF.Sin(index * 1.6f));
            Main.EntitySpriteDraw(sweep, edge - Main.screenPosition, null, Color.White * strength,
                heading, brightEdge, burstScale, SpriteEffects.None);
            DrawFlame(flame, edge - axis * 6f, heading, .65f, age / 2 + index, strength);
        }
    }

    internal static void DrawSpecialThrust(Vector2 hand, float angle, Vector2 direction, int age, float strength,
        float opacity)
    {
        Texture2D thrust = ModContent.Request<Texture2D>(SpecialThrustTexture, AssetRequestMode.ImmediateLoad).Value;
        Vector2 tip = hand + angle.ToRotationVector2() * TipReach;
        float heading = direction.ToRotation();
        float alpha = opacity * strength;
        Vector2 scale = new(.43f + .53f * strength, .56f + .33f * strength);
        Vector2 origin = new(48f, 22f);
        Main.EntitySpriteDraw(thrust, tip - Main.screenPosition, null, Color.White * alpha,
            heading, origin, scale, SpriteEffects.None);

        float fragments = MartialTechniqueSprites.Loop(age, 3);
        MartialTechniqueSprites.Draw(TechniqueSprite.HongShards, tip, fragments, new Vector2(108f, 88f),
            heading, Color.White * (.84f * alpha));
        MartialTechniqueSprites.Draw(TechniqueSprite.HongShards, tip - direction * 18f, fragments,
            new Vector2(101f, 80f), heading + MathHelper.Pi, Silver * (.52f * alpha));
    }

    internal static void DrawFlameRing(Vector2 center, float radius, int age, float opacity)
    {
        Texture2D flame = ModContent.Request<Texture2D>(FlameTexture, AssetRequestMode.ImmediateLoad).Value;
        Color ember = new(255, 149, 81);
        MartialTechniqueSprites.Pulse(TechniqueSprite.HongSpearRange, center, radius,
            MartialTechniqueSprites.Loop(age, 4), .72f * opacity, age * .007f, ember);

        int tongues = (int)(radius / 3f);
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
