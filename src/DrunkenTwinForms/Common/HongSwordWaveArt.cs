using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

internal static class HongSwordWaveArt
{
    private const string BladePath = "DrunkenTwinForms/Assets/HongSwordWave";
    private const float FlightBladeScale = 1.53f;
    private static readonly Color Azure = new(70, 215, 235);
    private static readonly Color PaleAzure = new(143, 239, 248);
    private static readonly Color Silver = new(239, 250, 255);
    private static readonly Color Gold = new(255, 218, 139);

    internal static void DrawFlight(Vector2 position, Vector2 direction, int age, float distance, float range,
        bool distal)
    {
        if (Main.dedServ)
            return;

        direction = Normalize(direction);
        float remaining = range > 0f ? MathHelper.Clamp((range - distance) / 64f, .18f, 1f) : 1f;
        float fadeIn = MathHelper.Lerp(.72f, 1f, MathHelper.Clamp(age / 3f, 0f, 1f));
        float fade = remaining * fadeIn;
        float angle = direction.ToRotation();

        Vector2 renderPosition = position - Vector2.UnitY * (MathF.Abs(direction.X) * 20f);

        // Keep the two pale crescents visibly spaced behind a blade nearly two player-heights tall.
        DrawBlade(renderPosition, angle, FlightBladeScale * 1.12f,
            new Color(50, 195, 231) * (fade * .12f));
        if (distance >= 68f)
            DrawBlade(renderPosition - direction * 68f, angle, FlightBladeScale * .62f,
                new Color(104, 220, 239) * (fade * .17f));
        if (distance >= 35f)
            DrawBlade(renderPosition - direction * 35f, angle, FlightBladeScale * .8f,
                new Color(91, 221, 241) * (fade * .3f));
        DrawBlade(renderPosition, angle, FlightBladeScale, Color.White * fade);

        if (age % 7 == 0)
        {
            Vector2 across = new(-direction.Y, direction.X);
            Vector2 glint = renderPosition + direction * 23f + across * ((age / 7 % 2 == 0) ? 21f : -21f);
            DrawStar(glint, 2f, Gold * (.72f * fade));
        }

        if (distal && age % 11 == 0)
            DrawStar(renderPosition + direction * 30f, 3.2f, Silver * (.88f * fade));
    }

    internal static void DrawCharge(Vector2 bladeCenter, Vector2 bladeDirection, float charge, float opacity)
    {
        if (Main.dedServ)
            return;

        float strength = MathHelper.Clamp(charge, 0f, 1f);
        float alpha = MathHelper.Clamp(opacity, 0f, 1f);
        if (alpha <= 0f)
            return;

        Vector2 direction = Normalize(bladeDirection);
        float angle = direction.ToRotation();
        float pulse = .5f + .5f * MathF.Sin((strength * 5.5f + .12f) * MathHelper.TwoPi);
        Vector2 edge = bladeCenter + direction * 17f;

        DrawBlade(bladeCenter + direction * 4f, angle, .43f + .09f * strength,
            new Color(112, 229, 241) * (alpha * (.25f + .32f * strength)));
        DustArt.PartialRing(edge, 3.5f + strength * 5f, 16, 7,
            PaleAzure * (alpha * (.36f + .32f * pulse)), 1.7f, angle - .85f);
        DrawStar(edge, 1.8f + strength * 2.6f,
            Color.Lerp(Gold, Silver, .25f + .65f * strength) * (alpha * (.55f + .35f * pulse)));
    }

    internal static void DrawRelease(Vector2 position, Vector2 direction, float progress)
    {
        if (Main.dedServ)
            return;

        float phase = MathHelper.Clamp(progress, 0f, 1f);
        if (phase >= 1f)
            return;

        direction = Normalize(direction);
        float fade = 1f - phase;
        float angle = direction.ToRotation();
        Vector2 tip = position + direction * (19f + phase * 8f);

        DrawBlade(position, angle, .62f + .32f * phase,
            Color.White * (.72f * fade));
        DrawStar(tip, 6.5f * fade + 1.8f, Silver * fade);
        DustArt.Line(position - direction * 10f, tip + direction * 5f,
            PaleAzure * (.62f * fade), 2.5f + (1f - phase));
        DustArt.Line(tip - direction.RotatedBy(.73f) * (7f * fade),
            tip + direction.RotatedBy(.73f) * (7f * fade), Gold * (.7f * fade), 1.65f);
    }

    internal static void DrawImpact(Vector2 position, Vector2 direction, float progress, bool terrain)
    {
        if (Main.dedServ)
            return;

        float phase = MathHelper.Clamp(progress, 0f, 1f);
        if (phase >= 1f)
            return;

        direction = Normalize(direction);
        float angle = direction.ToRotation();
        float fade = 1f - phase;
        Vector2 across = new(-direction.Y, direction.X);

        if (!terrain)
        {
            DrawBlade(position, angle, .4f + .08f * (1f - phase),
                new Color(194, 247, 252) * (.68f * fade));
            DrawBrokenArc(position, angle - 1.18f, 13f + phase * 9f, 1.75f,
                PaleAzure * (.84f * fade), 2.1f, 4);
            DrawBrokenArc(position, angle + .18f, 9f + phase * 7f, 1.12f,
                Gold * (.64f * fade), 1.45f, 3);
            DrawStar(position + direction * (8f + phase * 6f) + across * (2f - phase * 4f),
                2.7f * fade + .7f, Silver * (.9f * fade));
            return;
        }

        // Wall contact breaks into short, outward streaks instead of a large round burst.
        for (int i = 0; i < 11; i++)
        {
            float side = (i - 5) / 5f;
            float spread = side * 1.12f + ((i & 1) == 0 ? .12f : -.12f);
            Vector2 shardDirection = (-direction).RotatedBy(spread);
            Vector2 start = position + shardDirection * (4f + phase * (9f + (i % 3) * 2f));
            float length = (8f - phase * 4.8f) * (i % 3 == 0 ? 1f : .72f);
            Vector2 end = start + shardDirection * length + across * (side * (2f + 3f * phase));
            Color color = i % 4 == 0 ? Gold : i % 3 == 0 ? Silver : Azure;
            DustArt.Line(start, end, color * (.88f * fade), i % 3 == 0 ? 2f : 1.45f);
            if (i % 3 == 0)
                DustArt.Line(start + across * 1.5f, end - across * 1.2f,
                    PaleAzure * (.52f * fade), 1f);
        }

        DrawBrokenArc(position, angle + MathHelper.Pi - .92f, 10f + phase * 10f, 1.85f,
            PaleAzure * (.7f * fade), 1.65f, 3);
        if (phase < .58f)
            DrawStar(position - direction * 4f, 3.1f * fade, Gold * (.78f * fade));
    }

    internal static void EmitFlightParticles(Vector2 position, Vector2 direction, int age, float distance,
        bool distal)
    {
        if (Main.dedServ)
            return;

        direction = Normalize(direction);
        position -= Vector2.UnitY * (MathF.Abs(direction.X) * 20f);
        Vector2 across = new(-direction.Y, direction.X);
        if (age % 2 == 0)
        {
            Vector2 offset = -direction * Main.rand.NextFloat(5f, 18f)
                + across * Main.rand.NextFloat(-36f, 36f);
            Vector2 velocity = -direction * Main.rand.NextFloat(.6f, 1.8f)
                + across * Main.rand.NextFloat(-1.3f, 1.3f);
            Dust shard = Dust.NewDustPerfect(position + offset, DustID.Cloud, velocity, 65,
                distal ? PaleAzure : Azure, Main.rand.NextFloat(.58f, .92f));
            shard.noGravity = true;
        }

        if (age % 5 == 0)
        {
            Vector2 offset = -direction * Main.rand.NextFloat(4f, 14f)
                + across * Main.rand.NextFloat(-34f, 34f);
            Dust spark = Dust.NewDustPerfect(position + offset, DustID.Enchanted_Gold,
                -direction * .45f + across * Main.rand.NextFloat(-.7f, .7f), 75,
                Gold, Main.rand.NextFloat(.55f, .82f));
            spark.noGravity = true;
        }
    }

    internal static void EmitImpactParticles(Vector2 position, Vector2 direction, bool terrain)
    {
        if (Main.dedServ)
            return;

        direction = Normalize(direction);
        float spread = terrain ? 1.35f : 1.05f;
        int count = terrain ? 11 : 7;
        for (int i = 0; i < count; i++)
        {
            float baseAngle = direction.ToRotation() + (terrain ? MathHelper.Pi : 0f);
            float angle = baseAngle + Main.rand.NextFloat(-spread, spread);
            Vector2 velocity = angle.ToRotationVector2() * Main.rand.NextFloat(terrain ? 1.8f : 1.1f,
                terrain ? 5.2f : 3.5f);
            int dustType = terrain && i % 4 == 0 ? DustID.Enchanted_Gold : DustID.Cloud;
            Color color = dustType == DustID.Cloud
                ? (terrain ? Azure : PaleAzure)
                : Gold;
            Dust shard = Dust.NewDustPerfect(position, dustType, velocity, terrain ? 15 : 55,
                color, Main.rand.NextFloat(terrain ? .65f : .52f, terrain ? 1.05f : .88f));
            shard.noGravity = true;
        }
    }

    private static void DrawBlade(Vector2 position, float rotation, float scale, Color tint)
    {
        Texture2D texture = ModContent.Request<Texture2D>(BladePath, AssetRequestMode.ImmediateLoad).Value;
        Main.EntitySpriteDraw(texture, position - Main.screenPosition, null, tint, rotation,
            new Vector2(32f, 32f), scale, SpriteEffects.None);
    }

    private static void DrawStar(Vector2 center, float radius, Color color)
    {
        if (radius <= .2f)
            return;

        Vector2 horizontal = Vector2.UnitX * radius;
        Vector2 vertical = Vector2.UnitY * radius;
        DustArt.Line(center - horizontal, center + horizontal, color, 1.3f);
        DustArt.Line(center - vertical, center + vertical, color, 1.3f);
        if (radius > 2.5f)
        {
            Vector2 diagonal = new Vector2(.68f, .68f) * (radius * .72f);
            DustArt.Line(center - diagonal, center + diagonal, color * .7f, 1f);
        }
    }

    private static void DrawBrokenArc(Vector2 center, float startAngle, float radius, float sweep,
        Color color, float width, int pieces)
    {
        float step = sweep / pieces;
        for (int i = 0; i < pieces; i++)
        {
            float from = startAngle + i * step;
            float to = from + step * .68f;
            Vector2 start = center + from.ToRotationVector2() * radius;
            Vector2 end = center + to.ToRotationVector2() * radius;
            DustArt.Line(start, end, color, width);
        }
    }

    private static Vector2 Normalize(Vector2 direction)
    {
        if (direction.LengthSquared() < .0001f)
            return Vector2.UnitX;
        direction.Normalize();
        return direction;
    }
}
