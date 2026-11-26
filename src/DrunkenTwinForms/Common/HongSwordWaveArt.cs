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
    private const string WavePath = "DrunkenTwinForms/Assets/HongSwordWave";
    private const float FlightScale = 1.32f;
    private static readonly Rectangle CoreFrame = new(0, 0, 64, 64);
    private static readonly Rectangle HaloFrame = new(64, 0, 64, 64);
    private static readonly Vector2 WaveOrigin = new(44f, 32f);
    private static readonly Color Blue = new(108, 172, 244);
    private static readonly Color Silver = new(240, 249, 255);
    private static readonly Rectangle MoteFrame = new(0, 0, 1, 1);

    internal static void DrawFlight(Vector2 position, Vector2 direction, int age, float distance, float range,
        bool distal)
    {
        if (Main.dedServ)
            return;

        float remaining = range > 0f ? MathHelper.Clamp((range - distance) / 64f, .18f, 1f) : 1f;
        float fadeIn = MathHelper.Lerp(.72f, 1f, MathHelper.Clamp(age / 3f, 0f, 1f));
        float fade = remaining * fadeIn;
        float angle = direction.ToRotation();
        Vector2 center = FlightPosition(position, direction);
        float ripple = .5f - .5f * MathF.Cos(age * .43f);
        Vector2 haloScale = new(1f + .12f * ripple, 1.02f + .13f * ripple);

        // The white crescent follows the projectile while the blue envelope stretches back along its wake.
        if (distance >= 36f)
            DrawWave(center - direction * (17f + ripple * 13f), angle, HaloFrame,
                new Vector2(FlightScale * .78f, FlightScale * (.82f - .16f * ripple)),
                Color.White * (fade * (.35f - .20f * ripple)));

        DrawWave(center - direction * (2f + 4f * ripple), angle, HaloFrame, haloScale * FlightScale,
            Color.White * (fade * (.8f + .14f * ripple + (distal ? .06f : 0f))));
        DrawWave(center, angle, CoreFrame, new Vector2(FlightScale), Color.White * fade);
    }

    internal static void DrawCharge(Vector2 guard, float charge, int age, float opacity)
    {
        if (Main.dedServ || opacity <= 0f)
            return;

        float glow = opacity * (.5f + .5f * charge);
        for (int index = 0; index < 18; index++)
        {
            // Recycle each grain only when invisible. All paths end at the current guard position.
            int lifetime = 14 + index % 6 * 3;
            float progress = (age + index * 7) % lifetime / (float)lifetime;
            float remaining = 1f - progress;
            float angle = index * 2.39996f + remaining * .38f;
            float radius = (26f + index % 5 * 4f + charge * 10f) * remaining * (.5f + .5f * remaining);
            float alpha = Math.Min(1f, progress * 6f) * Math.Min(1f, remaining * 5f) * glow;
            Color color = Color.Lerp(HongSwordArt.LightBlue, Silver, progress);
            DrawMote(guard + angle.ToRotationVector2() * radius, 1.3f + index % 3 * .62f, color * alpha);
        }

        DrawMote(guard, 4f + charge * 4f, Blue * (.24f * glow));
        DrawMote(guard, 1.4f + charge * 2.9f, Silver * glow);
    }

    internal static void DrawSwordSlash(Vector2 tip, float angle, float side, float reach, float progress, float opacity)
    {
        const float brightEdgeOffset = 1.6f;
        float arcRadius = reach - 39f;
        // Translate the whole trail so the leading highlight starts at the rendered tip.
        Vector2 center = tip - angle.ToRotationVector2() * (arcRadius + brightEdgeOffset);
        float trail = .27f + .84f * progress;
        const int samples = 19;
        for (int index = samples - 1; index >= 0; index--)
        {
            float lag = index / (samples - 1f);
            Vector2 axis = (angle + lag * trail * side).ToRotationVector2();
            float bow = MathF.Sin(lag * MathHelper.Pi);
            Vector2 point = center + axis * (arcRadius + bow * 25f - lag * 15f);
            float alpha = (.98f - lag * .86f) * opacity;
            float size = 2.5f + 5f * MathF.Sin((1f - lag) * 2.35f);
            DrawMote(point - axis * (4f + 3f * bow), size * .81f, Blue * (alpha * .64f));
            DrawMote(point, size, Blue * alpha);
            DrawMote(point + axis * brightEdgeOffset, size * .58f,
                Color.Lerp(Silver, HongSwordArt.LightBlue, lag) * alpha);
        }

        for (int index = 0; index < 9; index++)
        {
            float lag = (index + 1f) / 10f;
            Vector2 axis = (angle + lag * trail * side).ToRotationVector2();
            Vector2 tangent = new Vector2(-axis.Y, axis.X) * side;
            Vector2 point = center + axis * (reach - 30f + (index % 4 - 1) * 9f)
                + tangent * (MathF.Sin(index * 5.2f) * (4f + 3f * progress));
            DrawMote(point, 1.35f + (index % 3) * .75f, HongSwordArt.LightBlue * (opacity * (.92f - .54f * lag)));
        }
    }

    internal static void DrawRelease(Vector2 position, Vector2 direction, float progress)
    {
        if (Main.dedServ)
            return;

        float phase = MathHelper.Clamp(progress, 0f, 1f);
        if (phase >= 1f)
            return;

        float fade = 1f - phase;
        float angle = direction.ToRotation();
        Vector2 flash = position + direction * (16f + phase * 9f);

        DrawWave(flash, angle, HaloFrame, new Vector2(.54f + .29f * phase), Color.White * fade);
        DrawMote(flash, 4.5f * fade + 1f, Silver * fade);
    }

    internal static void DrawImpact(Vector2 position, Vector2 direction, float progress, bool terrain)
    {
        if (Main.dedServ)
            return;

        float phase = MathHelper.Clamp(progress, 0f, 1f);
        if (phase >= 1f)
            return;

        float angle = direction.ToRotation();
        float fade = 1f - phase;
        Vector2 across = new(-direction.Y, direction.X);

        if (!terrain)
        {
            DrawWave(position, angle, CoreFrame, new Vector2(.4f + .08f * fade), Silver * (.68f * fade));
            DrawBrokenArc(position, angle - 1.18f, 13f + phase * 9f, 1.75f,
                HongSwordArt.LightBlue * (.84f * fade), 2.1f, 4);
            DrawBrokenArc(position, angle + .18f, 9f + phase * 7f, 1.12f,
                Blue * (.64f * fade), 1.45f, 3);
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
            Color color = i % 3 == 0 ? Silver : Blue;
            DustArt.Line(start, end, color * (.88f * fade), i % 3 == 0 ? 2f : 1.45f);
            if (i % 3 == 0)
                DustArt.Line(start + across * 1.5f, end - across * 1.2f,
                    HongSwordArt.LightBlue * (.52f * fade), 1f);
        }

        DrawBrokenArc(position, angle + MathHelper.Pi - .92f, 10f + phase * 10f, 1.85f,
            HongSwordArt.LightBlue * (.7f * fade), 1.65f, 3);
        if (phase < .58f)
            DrawStar(position - direction * 4f, 3.1f * fade, Silver * (.78f * fade));
    }

    internal static void EmitFlightParticles(Vector2 position, Vector2 direction, int age, bool distal)
    {
        if (Main.dedServ)
            return;

        position = FlightPosition(position, direction);
        Lighting.AddLight(position, HongSwordArt.LightBlue.ToVector3() * .28f);
        Vector2 across = new(-direction.Y, direction.X);
        if (age % 2 == 0)
        {
            // The blue flecks peel off alternate tips and slow down behind the moving arc.
            float side = age % 4 == 0 ? -1f : 1f;
            Vector2 offset = -direction * Main.rand.NextFloat(16f, 27f)
                + across * (side * Main.rand.NextFloat(19f, 31f));
            Vector2 velocity = -direction * Main.rand.NextFloat(.6f, 1.8f)
                + across * (side * .45f);
            Dust shard = Dust.NewDustPerfect(position + offset, DustID.Cloud, velocity, 65,
                distal ? Silver : HongSwordArt.LightBlue, Main.rand.NextFloat(.48f, .72f));
            shard.noGravity = true;
        }
    }

    internal static void EmitImpactParticles(Vector2 position, Vector2 direction, bool terrain)
    {
        if (Main.dedServ)
            return;

        float spread = terrain ? 1.35f : 1.05f;
        int count = terrain ? 11 : 7;
        float baseAngle = direction.ToRotation() + (terrain ? MathHelper.Pi : 0f);
        for (int i = 0; i < count; i++)
        {
            float angle = baseAngle + Main.rand.NextFloat(-spread, spread);
            Vector2 velocity = angle.ToRotationVector2() * Main.rand.NextFloat(terrain ? 1.8f : 1.1f,
                terrain ? 5.2f : 3.5f);
            Color color = i % 3 == 0 ? Silver : HongSwordArt.LightBlue;
            Dust shard = Dust.NewDustPerfect(position, DustID.Cloud, velocity, terrain ? 15 : 55, color,
                Main.rand.NextFloat(terrain ? .65f : .52f, terrain ? 1.05f : .88f));
            shard.noGravity = true;
        }
    }

    private static Vector2 FlightPosition(Vector2 position, Vector2 direction) =>
        position - Vector2.UnitY * (MathF.Abs(direction.X) * 12f);

    private static void DrawWave(Vector2 position, float rotation, Rectangle frame, Vector2 scale, Color tint)
    {
        Texture2D texture = ModContent.Request<Texture2D>(WavePath, AssetRequestMode.ImmediateLoad).Value;
        Main.EntitySpriteDraw(texture, position - Main.screenPosition, frame, tint, rotation,
            WaveOrigin, scale, SpriteEffects.None);
    }

    private static void DrawMote(Vector2 position, float size, Color color) =>
        Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, position - Main.screenPosition, MoteFrame, color,
            0f, new Vector2(.5f), size, SpriteEffects.None);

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
}
