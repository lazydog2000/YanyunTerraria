using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

internal enum TechniqueSprite
{
    ZunImpact, ZunSweep,
    DustSweep, DustRope, DustPetals, DustGather, DustWake,
    HongSpearWindup, HongSpearSpin, HongSpearCharge, HongShards, HongSpearRange,
    LinWind, LinPetals,
    YuVortex, YuBlade, YuBlossom, YuBolt,
    YiWind, YiWindRing, YiFanSpin, YiWhip, YiDrumRing, YiCharge, YiSilk
}

internal static class MartialTechniqueSprites
{
    private const int Cell = 128;
    private const int Frames = 4;
    private static readonly Vector2 Center = new(.5f);

    private static (string Asset, int Row) Layout(TechniqueSprite sprite) => sprite switch
    {
        TechniqueSprite.ZunImpact => ("Zun", 0),
        TechniqueSprite.ZunSweep => ("Zun", 1),
        TechniqueSprite.DustSweep => ("Dust", 0),
        TechniqueSprite.DustRope => ("Dust", 1),
        TechniqueSprite.DustPetals => ("Dust", 2),
        TechniqueSprite.DustGather => ("Dust", 3),
        TechniqueSprite.DustWake => ("Dust", 4),
        TechniqueSprite.HongSpearWindup => ("Hong", 0),
        TechniqueSprite.HongSpearSpin => ("Hong", 1),
        TechniqueSprite.HongSpearCharge => ("Hong", 2),
        TechniqueSprite.HongShards => ("Hong", 3),
        TechniqueSprite.HongSpearRange => ("Hong", 4),
        TechniqueSprite.LinWind => ("Lin", 0),
        TechniqueSprite.LinPetals => ("Lin", 1),
        TechniqueSprite.YuVortex => ("Yu", 0),
        TechniqueSprite.YuBlade => ("Yu", 1),
        TechniqueSprite.YuBlossom => ("Yu", 2),
        TechniqueSprite.YuBolt => ("Yu", 3),
        TechniqueSprite.YiWind => ("Yi", 0),
        TechniqueSprite.YiWindRing => ("Yi", 1),
        TechniqueSprite.YiFanSpin => ("Yi", 2),
        TechniqueSprite.YiWhip => ("Yi", 3),
        TechniqueSprite.YiDrumRing => ("Yi", 4),
        TechniqueSprite.YiCharge => ("Yi", 5),
        TechniqueSprite.YiSilk => ("Yi", 6),
        _ => throw new ArgumentOutOfRangeException(nameof(sprite))
    };

    internal static float Loop(int age, int ticksPerFrame) => age / ticksPerFrame % Frames / (float)Frames;

    private static (Texture2D Texture, Rectangle Source) Frame(TechniqueSprite sprite, float progress)
    {
        var (asset, row) = Layout(sprite);
        var texture = ModContent.Request<Texture2D>($"DrunkenTwinForms/Assets/{asset}TechniqueFrames",
            AssetRequestMode.ImmediateLoad).Value;
        int frame = (int)(Math.Clamp(progress, 0f, .999f) * Frames);
        return (texture, new Rectangle(frame * Cell, row * Cell, Cell, Cell));
    }

    internal static void Draw(TechniqueSprite sprite, Vector2 world, float progress, Vector2 size,
        float rotation, Color color, Vector2? anchor = null, bool mirror = false)
    {
        if (Main.dedServ || color.A == 0 || size.X <= 0f || size.Y <= 0f)
            return;

        Main.EntitySpriteDraw(SpriteData(sprite, world, progress, size, rotation, color, anchor, mirror));
    }

    internal static DrawData SpriteData(TechniqueSprite sprite, Vector2 world, float progress, Vector2 size,
        float rotation, Color color, Vector2? anchor = null, bool mirror = false)
    {
        var (texture, source) = Frame(sprite, progress);
        Vector2 pivot = anchor ?? Center;
        if (mirror)
            pivot.Y = 1f - pivot.Y;
        return new DrawData(texture, world - Main.screenPosition, source, color, rotation,
            pivot * Cell, size / Cell, mirror ? SpriteEffects.FlipVertically : SpriteEffects.None);
    }

    internal static void Pulse(TechniqueSprite sprite, Vector2 world, float radius, float progress, float opacity,
        float rotation = 0f, Color? tint = null) =>
        Draw(sprite, world, progress, new Vector2(radius * (64f / 28f)), rotation, (tint ?? Color.White) * opacity);

    internal static DrawData HeldItem(Texture2D texture, Vector2 hand, float aim, bool mirror, Color color)
    {
        var grip = new Vector2(texture.Width * .24f, texture.Height * (mirror ? .24f : .76f));
        return new DrawData(texture, hand - Main.screenPosition, null, color,
            aim + (mirror ? -MathHelper.PiOver4 : MathHelper.PiOver4), grip, .86f,
            mirror ? SpriteEffects.FlipVertically : SpriteEffects.None);
    }

    internal static void DrawHeldItem(Texture2D texture, Vector2 hand, float aim, bool mirror, Color color) =>
        Main.EntitySpriteDraw(HeldItem(texture, hand, aim, mirror, color));

    // The first pixel of the ribbon follows the source. Its painted tip stays at the target end.
    internal static void Whip(Vector2 from, Vector2 to, float width, float progress, float opacity)
    {
        Vector2 span = to - from;
        Draw(TechniqueSprite.YiWhip, from, progress, new Vector2(span.Length() * (64f / 54f), width),
            span.ToRotation(), Color.White * opacity, new Vector2(5f / 64f, .5f));
    }

    // Small material tiles follow the existing geometric rope and waist-ribbon paths.
    internal static void Textile(TechniqueSprite sprite, Vector2 from, Vector2 to, float width,
        float progress, Color color)
    {
        if (Main.dedServ)
            return;

        var draw = TextileData(sprite, from, to, width, progress, color);
        Main.EntitySpriteDraw(draw);
    }

    internal static DrawData TextileData(TechniqueSprite sprite, Vector2 from, Vector2 to, float width,
        float progress, Color color, bool flip = false)
    {
        var (texture, source) = Frame(sprite, progress);
        var tile = new Rectangle(source.X, source.Y + 58, 32, 12);
        Vector2 span = to - from;
        return new DrawData(texture, from - Main.screenPosition, tile, color, span.ToRotation(),
            new Vector2(0f, tile.Height * .5f), new Vector2((span.Length() + .7f) / tile.Width, width / tile.Height),
            flip ? SpriteEffects.FlipVertically : SpriteEffects.None);
    }
}

