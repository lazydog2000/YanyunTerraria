using System;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

internal static class PairedTechniqueArt
{
    private const int Cell = 128;
    private const int Frames = 4;
    private static readonly Vector2 Center = new(64f);
    private static readonly Vector2 LineStart = new(8f, 64f);

    internal static void Draw(PairedWeapon weapon, PairedMotion motion, int age, int facing,
        float angle, Vector2 aim, Vector2 hand, Vector2 impact, MartialHitPath path, bool target, bool powered,
        Color light)
    {
        var held = Asset(weapon.Name + "Held");
        var atlas = Asset(weapon.School + "TechniqueFrames");
        int relative = age - motion.Windup;
        int hit = Math.Clamp((relative + motion.Interval / 2) / motion.Interval, 0, motion.Hits - 1);
        int elapsed = relative - hit * motion.Interval;
        int frame = elapsed < -3 ? 0 : elapsed < 0 ? 1 : elapsed < 4 ? 2 : 3;
        float opacity = elapsed < 0 ? (motion.Charged ? .9f : .55f)
            : MathHelper.Clamp(1f - Math.Max(0, elapsed - 4) / (float)Math.Max(6, motion.Recovery), 0f, 1f);
        Color color = Color.White * opacity;
        Vector2 reach = path.End - path.Origin;
        float rotation = aim.ToRotation();
        bool dart = weapon.Form == PairedWeaponForm.Dart;

        if (motion.Shape == PairedShape.Rope)
        {
            float extension = relative < 0 ? Utils.GetLerpValue(-motion.Windup + 2, 0, relative, true)
                : 1f - Utils.GetLerpValue(1, motion.Recovery - 1, relative, true);
            Vector2 cord = reach * extension;
            var strip = new Rectangle(0, (int)PairedShape.Rope * Cell + 120, 32, 8);
            Sprite(atlas, path.Origin, strip, new Vector2(0f, 4f),
                new Vector2(cord.Length() / 32f, 1f), rotation, Color.White);
            Vector2 tip = path.Origin + cord;
            Hold(held, tip, rotation, facing, light, 1f);
            Frame(atlas, PairedShape.Rope, frame, tip, Center, Vector2.One * .42f, rotation, color);
            return;
        }

        if (dart)
            Hold(held, hand, angle, facing, light, .82f);
        else
        {
            if (weapon.Form == PairedWeaponForm.Blades)
                Hold(held, hand - aim * 6f + new Vector2(0f, 6f), angle - .64f * facing, facing, light, .72f);
            Hold(held, hand, angle, facing, light, 1f);
        }

        switch (motion.Shape)
        {
            case PairedShape.Sweep:
                float length = Math.Max(reach.Length(), (path.EarlierEnd - path.Origin).Length());
                Frame(atlas, motion.Shape, frame, path.Origin, LineStart,
                    new Vector2(length / 108f), rotation, color, ((hit & 1) == 0) == (facing < 0));
                break;
            case PairedShape.Burst:
                Frame(atlas, motion.Shape, frame, impact, Center, new Vector2(path.Width / 57f), 0f, color);
                break;
            case PairedShape.Companion when target:
                float travel = Utils.GetLerpValue(-motion.Windup + 2, 0, relative, true);
                Vector2 destination = Vector2.Lerp(hand, path.Origin, travel);
                Vector2 flight = path.Origin - hand;
                Frame(atlas, motion.Shape, frame, destination, Center,
                    Vector2.One * (motion.Width / 38f), flight.ToRotation(), color, flight.X < 0);
                if (relative >= 0)
                    Frame(atlas, PairedShape.Burst, frame, path.Origin, Center, new Vector2(motion.Width / 57f), 0f, color);
                break;
            default:
                if (motion.Shape == PairedShape.Guard && relative < 0)
                {
                    Frame(atlas, PairedShape.Guard, frame, hand, Center,
                        new Vector2((weapon.School == PairedSchool.Wei ? 60f : 47f) / 57f), rotation, color);
                    break;
                }
                Frame(atlas, PairedShape.Thrust, frame, path.Origin, LineStart,
                    new Vector2(reach.Length() / 110f, (path.Width + 10f) / 42f), rotation, color);
                break;
        }

        if (powered && elapsed >= -3 && elapsed < 8 && motion.Shape != PairedShape.Companion)
        {
            Vector2 end = motion.Shape == PairedShape.Burst ? impact + aim * path.Width * .66f
                : motion.Shape == PairedShape.Sweep ? Vector2.Lerp(path.End, path.EarlierEnd, .5f) : path.End;
            Frame(atlas, PairedShape.Rope, frame, end, Center, new Vector2(.55f), rotation, color);
        }
    }

    internal static void Spark(PairedSchool school, int frame, Vector2 location, float scale, float angle, Color color) =>
        Frame(Asset(school + "TechniqueFrames"), PairedShape.Rope, frame, location, Center, new Vector2(scale), angle, color);

    private static Texture2D Asset(string asset) =>
        ModContent.Request<Texture2D>("DrunkenTwinForms/Assets/Paired/" + asset, AssetRequestMode.ImmediateLoad).Value;

    private static void Hold(Texture2D texture, Vector2 hand, float rotation, int facing, Color color, float scale)
    {
        var pivot = new Vector2(16f, texture.Height / 2f);
        Main.EntitySpriteDraw(texture, hand - Main.screenPosition, null, color, rotation, pivot, scale,
            facing < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None);
    }

    private static void Frame(Texture2D texture, PairedShape row, int frame, Vector2 location, Vector2 pivot,
        Vector2 scale, float rotation, Color color, bool flip = false) =>
        Sprite(texture, location, new Rectangle(frame * Cell, (int)row * Cell, Cell, row == PairedShape.Rope ? 120 : Cell),
            pivot, scale, rotation, color, flip);

    private static void Sprite(Texture2D texture, Vector2 location, Rectangle source, Vector2 pivot,
        Vector2 scale, float rotation, Color color, bool flip = false)
    {
        if (scale.X <= 0f || scale.Y <= 0f || color.A == 0)
            return;

        Main.EntitySpriteDraw(texture, location - Main.screenPosition, source, color, rotation,
            pivot, scale, flip ? SpriteEffects.FlipVertically : SpriteEffects.None);
    }
}
