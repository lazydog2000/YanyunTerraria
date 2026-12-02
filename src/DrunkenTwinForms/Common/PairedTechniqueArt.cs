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
    private const float GripX = 16f;
    private const int FengRopeSignalRow = 6;
    private const int FengDartContactRow = 7;
    private const int TingLightXRow = 6;
    private const int TingHeavyXRow = 7;
    private static readonly Vector2 Center = new(64f);
    private static readonly Vector2 LineStart = new(8f, 64f);

    internal static void Draw(Player owner, PairedWeapon weapon, PairedMove move, PairedMotion motion, int age, int facing,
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
        float weaponScale = WeaponScale(weapon.Kind);

        if (motion.Shape == PairedShape.Rope)
        {
            DrawRope(atlas, held, weaponScale, move, motion, path.Origin, aim, reach.Length(), relative,
                frame, facing, light, color);
            return;
        }

        if (move is PairedMove.TingPursuit or PairedMove.TingGuard)
        {
            DrawTingX(atlas, held, weaponScale, move, frame, elapsed, hand, angle, aim, path, color, powered);
            DrawHeld(owner, weapon, held, hand, angle, facing, light);
            return;
        }

        switch (motion.Shape)
        {
            case PairedShape.Sweep:
                float length = Math.Max(reach.Length(), (path.EarlierEnd - path.Origin).Length());
                Frame(atlas, motion.Shape, frame, path.Origin, LineStart,
                    new Vector2(length / 108f, .52f), rotation, color * .72f,
                    ((hit & 1) == 0) == (facing < 0));
                Vector2 edge = HeldTip(weapon.Kind, held, hand, angle, facing, weaponScale);
                if (elapsed is >= 0 and < 4 && Vector2.DistanceSquared(path.Origin, edge) <= length * length
                    && Collision.CanHitLine(path.Origin, 1, 1, edge, 1, 1))
                    Frame(atlas, PairedShape.Rope, frame, edge, Center, new Vector2(.15f), angle, color * .78f);
                break;
            case PairedShape.Burst:
                Frame(atlas, motion.Shape, frame, impact, Center, new Vector2(path.Width / 57f), 0f, color * .70f);
                break;
            case PairedShape.Companion when target:
                float travel = Utils.GetLerpValue(-motion.Windup + 2, 0, relative, true);
                Vector2 destination = Vector2.Lerp(hand, path.Origin, travel);
                Vector2 flight = path.Origin - hand;
                Frame(atlas, motion.Shape, frame, destination, Center,
                    Vector2.One * (motion.Width / 38f * .82f), flight.ToRotation(), color * .86f, flight.X < 0);
                if (relative >= 0)
                    Frame(atlas, PairedShape.Burst, frame, path.Origin, Center,
                        new Vector2(motion.Width / 57f * .76f), 0f, color * .82f);
                break;
            default:
                if (motion.Shape == PairedShape.Guard && relative < 0)
                {
                    Frame(atlas, PairedShape.Guard, frame, hand, Center,
                        new Vector2((weapon.School == PairedSchool.Wei ? 60f : 47f) / 57f * .82f),
                        rotation, color * .88f);
                    break;
                }
                Frame(atlas, PairedShape.Thrust, frame, path.Origin, LineStart,
                    new Vector2(reach.Length() / 110f, (path.Width + 10f) / 42f * .74f), rotation, color * .88f);
                break;
        }

        if (powered && elapsed is >= 0 and < 4
            && motion.Shape is not (PairedShape.Companion or PairedShape.Sweep))
        {
            Vector2 end = motion.Shape == PairedShape.Burst ? impact + aim * path.Width * .66f : path.End;
            Frame(atlas, PairedShape.Rope, frame, end, Center, new Vector2(.28f), rotation, color * .72f);
        }

        DrawHeld(owner, weapon, held, hand, angle, facing, light);
    }

    private static void DrawRope(Texture2D atlas, Texture2D held, float weaponScale, PairedMove move,
        PairedMotion motion, Vector2 hand, Vector2 aim, float reach, int relative, int frame, int facing,
        Color light, Color color)
    {
        float extension = relative < 0 ? Utils.GetLerpValue(-motion.Windup + 2, 0, relative, true)
            : 1f - Utils.GetLerpValue(1, motion.Recovery - 1, relative, true);

        const float eyeX = 10f;
        float tipX = held.Width - 4f;
        float shaft = (tipX - eyeX) * weaponScale;
        float tipDistance = MathHelper.Lerp(Math.Min(shaft, reach), reach, extension);
        float ropeLength = tipDistance - shaft;
        float rotation = aim.ToRotation();
        Vector2 tip = hand + aim * tipDistance;
        int stripY = (int)PairedShape.Rope * Cell + 120;
        bool feng = move is PairedMove.FengThrow or PairedMove.FengMark;
        float windupProgress = relative < 0
            ? Utils.GetLerpValue(-motion.Windup + 2, 0, relative, true)
            : 1f;
        float returnProgress = relative > 1
            ? Utils.GetLerpValue(1, motion.Recovery - 1, relative, true)
            : 0f;
        windupProgress = windupProgress * windupProgress * (3f - 2f * windupProgress);
        returnProgress = returnProgress * returnProgress * (3f - 2f * returnProgress);
        float bendSide = relative < 0
            ? MathHelper.Lerp(-.55f, 1f, windupProgress)
            : MathHelper.Lerp(1f, -.65f, returnProgress);
        float bend = feng ? (move == PairedMove.FengMark ? 10f : 8f) * bendSide : 0f;
        Vector2 ropeEnd = hand + aim * ropeLength;
        Vector2 ropeNormal = aim.RotatedBy(MathHelper.PiOver2) * facing;
        Vector2 control = Vector2.Lerp(hand, ropeEnd, .5f) + ropeNormal * bend;
        float normalizedLength = Math.Max(ropeLength, 1f);

        if (feng)
        {
            for (float offset = 0f; offset < ropeLength; offset += 32f)
            {
                float fromT = offset / normalizedLength;
                float toT = Math.Min(1f, (offset + 32f) / normalizedLength);
                Vector2 from = RopePoint(hand, control, ropeEnd, fromT);
                Vector2 span = RopePoint(hand, control, ropeEnd, toT) - from;
                float segment = span.Length();
                int width = Math.Max(1, (int)MathF.Ceiling(segment));
                Sprite(atlas, from, new Rectangle(0, stripY, width, 8), new Vector2(0f, 4f),
                    new Vector2(segment / width, .58f), span.ToRotation(), Color.White * .74f);
            }
        }
        else
        {
            for (int offset = 0; offset < ropeLength; offset += 32)
            {
                float segment = Math.Min(32f, ropeLength - offset);
                int width = (int)MathF.Ceiling(segment);
                Sprite(atlas, hand + aim * offset, new Rectangle(0, stripY, width, 8), new Vector2(0f, 4f),
                    new Vector2(segment / width, .58f), rotation, Color.White * .74f);
            }
        }

        if (move == PairedMove.FengMark && ropeLength > 12f)
        {
            float signalT = MathHelper.Lerp(.32f, .60f, MathHelper.Clamp(extension, 0f, 1f));
            Vector2 signal = RopePoint(hand, control, ropeEnd, signalT);
            Tile(atlas, FengRopeSignalRow, frame, signal, Center, Vector2.One * .48f,
                RopeTangent(hand, control, ropeEnd, signalT, aim).ToRotation(), color);
        }

        if (move == PairedMove.FengMark)
            Tile(atlas, FengDartContactRow, frame, tip, Center, Vector2.One * .42f, rotation, color * .82f);
        else
            Frame(atlas, PairedShape.Rope, frame, tip, Center, Vector2.One * .25f, rotation, color * .82f);

        Vector2 bladePoint = new(tipX, GripY(held, facing));
        Main.EntitySpriteDraw(held, tip - Main.screenPosition, null, light, rotation, bladePoint, weaponScale,
            facing < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None);
    }

    private static Vector2 RopePoint(Vector2 start, Vector2 control, Vector2 end, float t)
    {
        float inverse = 1f - t;
        return start * (inverse * inverse) + control * (2f * inverse * t) + end * (t * t);
    }

    private static Vector2 RopeTangent(Vector2 start, Vector2 control, Vector2 end, float t, Vector2 fallback)
    {
        float before = Math.Max(0f, t - .02f);
        float after = Math.Min(1f, t + .02f);
        return (RopePoint(start, control, end, after) - RopePoint(start, control, end, before)).SafeNormalize(fallback);
    }

    private static void DrawTingX(Texture2D atlas, Texture2D held, float weaponScale, PairedMove move,
        int frame, int elapsed, Vector2 hand, float weaponAngle, Vector2 aim, MartialHitPath path,
        Color color, bool powered)
    {
        float rotation = aim.ToRotation();
        float length = Vector2.Distance(path.Origin, path.End);
        if (move == PairedMove.TingGuard)
        {
            if (elapsed < 0)
                Frame(atlas, PairedShape.Guard, frame, hand, Center, new Vector2(47f / 57f * .82f),
                    rotation, color * .88f);
            else
                Tile(atlas, TingHeavyXRow, frame, path.End, new Vector2(112f, 64f),
                    new Vector2(Math.Min(.82f, length / 54f * .82f), .42f), rotation,
                    color * (powered ? .82f : .72f));
            return;
        }

        Vector2 tip = HeldTip(MartialWeaponKind.TingSpear, held, hand, weaponAngle,
            aim.X < 0f ? -1 : 1, weaponScale);
        float tipDistance = Vector2.Dot(tip - path.Origin, aim);
        float forwardSpace = length - tipDistance;
        if (tipDistance >= 0f && forwardSpace >= 6f)
            Tile(atlas, TingLightXRow, frame, tip, new Vector2(40f, 64f),
                new Vector2(forwardSpace / 80f, powered ? .54f : .43f), rotation,
                color * (powered ? .82f : .72f));
    }

    private static Vector2 HeldTip(MartialWeaponKind weapon, Texture2D held, Vector2 hand, float angle,
        int facing, float scale)
    {
        // Coordinates on the 2× held sprites, relative to the horizontal grip centerline.
        Vector2 point = weapon switch
        {
            MartialWeaponKind.YingSword => new Vector2(80f, -2f),
            MartialWeaponKind.JunSabre => new Vector2(held.Width - 1f, -1f),
            MartialWeaponKind.WeiGreatblade => new Vector2(held.Width - 1f, -2f),
            MartialWeaponKind.JunGreatblade => new Vector2(held.Width - 1f, -4f),
            MartialWeaponKind.FengBlades => new Vector2(56f, -12f),
            _ => new Vector2(held.Width - 4f, 0f)
        };
        return hand + new Vector2((point.X - GripXFor(weapon)) * scale,
            point.Y * facing * scale * HeldYScale(weapon)).RotatedBy(angle);
    }

    private static float GripY(Texture2D texture, int facing)
    {
        float centerline = (texture.Height - 2f) * .5f;
        return facing < 0 ? texture.Height - centerline : centerline;
    }

    internal static void Spark(PairedSchool school, int frame, Vector2 location, float scale, float angle, Color color) =>
        Frame(Asset(school + "TechniqueFrames"), PairedShape.Rope, frame, location, Center, new Vector2(scale), angle, color);

    private static void DrawHeld(Player owner, PairedWeapon weapon, Texture2D held, Vector2 hand,
        float angle, int facing, Color color)
    {
        float scale = WeaponScale(weapon.Kind);
        float yScale = HeldYScale(weapon.Kind);
        Vector2 heldScale = new(scale, scale * yScale);
        if (weapon.Form == PairedWeaponForm.Blades)
        {
            float rearAngle = angle - .64f * facing * owner.gravDir;
            Vector2 rearHand = owner.RotatedRelativePoint(owner.GetBackHandPosition(
                Player.CompositeArmStretchAmount.ThreeQuarters, rearAngle * owner.gravDir - MathHelper.PiOver2));
            Hold(weapon.Kind, held, rearHand, rearAngle, facing, color,
                new Vector2(.72f * scale, .72f * scale * yScale));
        }

        int gripFacing = weapon.Kind == MartialWeaponKind.YuanGauntlets && owner.gravDir < 0f ? -facing : facing;
        Hold(weapon.Kind, held, hand, angle, gripFacing, color, heldScale);
    }

    private static float GripXFor(MartialWeaponKind weapon) => weapon switch
    {
        MartialWeaponKind.JunSabre => 12f,
        MartialWeaponKind.WeiGreatblade => 31f,
        MartialWeaponKind.JunGreatblade => 31f,
        MartialWeaponKind.YuanGauntlets => 20f,
        _ => GripX
    };

    private static float GripYFor(MartialWeaponKind weapon, Texture2D texture, int facing)
    {
        float centerline = weapon is MartialWeaponKind.JunSabre or MartialWeaponKind.WeiGreatblade
            or MartialWeaponKind.JunGreatblade
            ? texture.Height * .5f
            : (texture.Height - 2f) * .5f;
        return facing < 0 ? texture.Height - centerline : centerline;
    }

    private static float HeldYScale(MartialWeaponKind weapon) => weapon switch
    {
        MartialWeaponKind.YingSword => .75f,
        MartialWeaponKind.TingSpear => .75f,
        MartialWeaponKind.YingSpear or MartialWeaponKind.WeiSpear => .82f,
        _ => 1f
    };

    private static float WeaponScale(MartialWeaponKind weapon) => weapon switch
    {
        MartialWeaponKind.YingSword => .90f,
        MartialWeaponKind.YingSpear => .77f,
        MartialWeaponKind.TingSpear => .89f,
        MartialWeaponKind.WeiGreatblade => 1f,
        MartialWeaponKind.WeiSpear => .81f,
        MartialWeaponKind.JunSabre => 1f,
        MartialWeaponKind.JunGreatblade => 1f,
        MartialWeaponKind.FengBlades => .95f,
        MartialWeaponKind.FengDart => .62f,
        MartialWeaponKind.YuanGauntlets => .71f,
        MartialWeaponKind.YuanDart => .56f,
        _ => 1f
    };

    private static Texture2D Asset(string asset) =>
        ModContent.Request<Texture2D>("DrunkenTwinForms/Assets/Paired/" + asset, AssetRequestMode.ImmediateLoad).Value;

    private static void Hold(MartialWeaponKind weapon, Texture2D texture, Vector2 hand, float rotation,
        int facing, Color color, Vector2 scale)
    {
        var pivot = new Vector2(GripXFor(weapon), GripYFor(weapon, texture, facing));
        Main.EntitySpriteDraw(texture, hand - Main.screenPosition, null, color, rotation, pivot, scale,
            facing < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None);
    }

    private static void Frame(Texture2D texture, PairedShape row, int frame, Vector2 location, Vector2 pivot,
        Vector2 scale, float rotation, Color color, bool flip = false) =>
        Sprite(texture, location, new Rectangle(frame * Cell, (int)row * Cell, Cell, row == PairedShape.Rope ? 120 : Cell),
            pivot, scale, rotation, color, flip);

    private static void Tile(Texture2D texture, int row, int frame, Vector2 location, Vector2 pivot,
        Vector2 scale, float rotation, Color color) =>
        Sprite(texture, location, new Rectangle(frame * Cell, row * Cell, Cell, Cell), pivot, scale, rotation, color);

    private static void Sprite(Texture2D texture, Vector2 location, Rectangle source, Vector2 pivot,
        Vector2 scale, float rotation, Color color, bool flip = false)
    {
        if (scale.X <= 0f || scale.Y <= 0f || color.A == 0)
            return;

        Main.EntitySpriteDraw(texture, location - Main.screenPosition, source, color, rotation,
            pivot, scale, flip ? SpriteEffects.FlipVertically : SpriteEffects.None);
    }
}
