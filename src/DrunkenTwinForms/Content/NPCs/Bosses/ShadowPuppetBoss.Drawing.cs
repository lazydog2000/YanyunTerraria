using System;
using DrunkenTwinForms.Common.Combat;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace DrunkenTwinForms.Content.NPCs.Bosses;

public sealed partial class ShadowPuppetBoss
{
    private static readonly Color Red = new(237, 84, 90);
    private static readonly Color Gold = new(241, 185, 79);
    private static readonly Color Silver = new(169, 193, 188);
    private static readonly Color Jade = new(158, 226, 196);
    private static readonly Color Ink = new(14, 20, 32);

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Beat pose = visualTicks >= 0 ? beat : Beat.Waiting;
        Texture2D sheet = TextureAssets.Npc[Type].Value;
        if (move == Move.Echoes && (pose == Beat.Warning || pose == Beat.Impact))
        {
            foreach (int side in new[] { -1, 1 })
            {
                Vector2 echo = EchoOrigin(side);
                DrawPose(spriteBatch, sheet, echo - screenPos, new Point(0, 0), mark.X < echo.X ? -1 : 1,
                    new Color(96, 156, 154) * 0.72f);
                if (pose == Beat.Warning)
                    DrawAim(spriteBatch, echo, mark, screenPos, Silver * 0.68f);
            }
        }

        DrawPose(spriteBatch, sheet, NPC.Center - screenPos, SourcePose(pose), facing,
            Color.Lerp(drawColor, Color.White, 0.45f));
        if (pose == Beat.Warning)
            DrawWarning(spriteBatch, screenPos);
        else if (pose == Beat.Cancelled)
            DrawBrokenCue(spriteBatch, screenPos);
        else if (pose == Beat.Impact && shape == Shape.Ring)
            DrawRing(spriteBatch, screenPos, Silver * 0.64f, false);
        else if (pose == Beat.Exhausted || pose == Beat.Recovery && move == Move.Drop)
            DrawBrackets(spriteBatch, NPC.Center - screenPos, pose == Beat.Exhausted ? 42 : 36);
        return false;
    }

    private Point SourcePose(Beat pose)
    {
        if (pose == Beat.Exhausted || pose == Beat.Recovery && move == Move.Drop)
            return new Point(3, 2);
        if (pose == Beat.Waiting || pose == Beat.Recovery)
            return new Point(3, 0);
        if (pose == Beat.Cancelled)
            return shape == Shape.Ring ? new Point(2, 2) : new Point(2, 0);

        return move switch
        {
            Move.Reversal => new Point(pose == Beat.Impact ? 1 : 0, 1),
            Move.Drop => new Point(pose == Beat.Impact ? 1 : 0, 2),
            Move.Stitch when pose == Beat.Warning => new Point(segmentIndex, 3),
            Move.Stitch => segmentIndex == 2 ? new Point(3, 3) : new Point(1, 0),
            Move.Fan or Move.Echoes => new Point(pose == Beat.Impact ? 2 : 1, 4),
            Move.RingToNeedle => new Point(segmentIndex * 2 + (pose == Beat.Impact ? 1 : 0), 5),
            _ => new Point(pose == Beat.Impact ? 1 : 0, 0)
        };
    }

    private static void DrawPose(SpriteBatch batch, Texture2D sheet, Vector2 center, Point cell, int direction, Color tint)
    {
        Rectangle source = new(cell.X * 128, cell.Y * 128, 128, 128);
        batch.Draw(sheet, center, source, tint, 0, new Vector2(direction == 1 ? 62 : 66, 70), 1,
            direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally, 0);
    }

    private void DrawWarning(SpriteBatch batch, Vector2 screenPos)
    {
        if (shape == Shape.Ring)
        {
            DrawRing(batch, screenPos, Gold, false);
            return;
        }
        if (shape is Shape.Needle or Shape.Arc)
        {
            Vector2 start = origin - screenPos + aim * 28f;
            Vector2 tip = origin - screenPos + aim * (shape == Shape.Needle ? NeedleReach : 186f);
            Vector2 cross = new(-aim.Y, aim.X);
            Color light = visualTicks < BossPosture.PerfectParryTicks ? new Color(255, 196, 140) : Red;
            Line(batch, start, tip, Ink, 8);
            Line(batch, start, tip, Red, 3);
            Line(batch, tip, tip - aim * 27 + cross * 13, light, 4);
            Line(batch, tip, tip - aim * 27 - cross * 13, light, 4);
            return;
        }
        if (shape == Shape.Fan)
        {
            for (int i = -2; i <= 2; i++)
                DrawAim(batch, origin, origin + aim.RotatedBy(i * 0.19) * 120f, screenPos, Silver * 0.62f);
        }
        else
            DrawAim(batch, origin, mark, screenPos, Silver * 0.68f);
    }

    private void DrawBrokenCue(SpriteBatch batch, Vector2 screenPos)
    {
        if (shape == Shape.Ring)
        {
            DrawRing(batch, screenPos, Gold * 0.7f, true);
            return;
        }
        Vector2 start = origin - screenPos;
        Vector2 split = new(-aim.Y, aim.X);
        Line(batch, start + 46f * aim + 8f * split, start + 75f * aim + 14f * split, Red, 4);
        Line(batch, start + 86f * aim - 7f * split, start + 112f * aim - 17f * split, Red, 4);
    }

    private void DrawRing(SpriteBatch batch, Vector2 screenPos, Color color, bool broken)
    {
        Vector2 center = mark - screenPos;
        const int pieces = 32;
        for (int i = 0; i < pieces; i++)
        {
            if (broken && i % 8 < 3)
                continue;
            Vector2 start = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / pieces);
            Vector2 end = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * (i + 1) / pieces);
            Vector2 radii = new(GoldRadiusX, GoldRadiusY);
            Line(batch, center + start * radii, center + end * radii, Ink, 6);
            Line(batch, center + start * radii, center + end * radii, color, 3);
            if (i % 8 == 0)
                Line(batch, center + start * radii, center + start * (radii - new Vector2(10)), color, 4);
        }
    }

    private static void DrawBrackets(SpriteBatch batch, Vector2 center, int width)
    {
        foreach (int side in new[] { -1, 1 })
        {
            Vector2 top = center + new Vector2(width * side, -22);
            Vector2 bottom = center + new Vector2(width * side, 22);
            Vector2 inset = new(-10 * side, 0);
            Line(batch, top + inset, top, Jade, 3);
            Line(batch, top, bottom, Jade, 3);
            Line(batch, bottom, bottom + inset, Jade, 3);
        }
    }

    private static void DrawAim(SpriteBatch batch, Vector2 start, Vector2 end, Vector2 screenPos, Color color)
    {
        Vector2 along = (end - start).SafeNormalize(Vector2.UnitX);
        Vector2 side = new(-along.Y, along.X);
        Vector2 center = start - screenPos + along * 46;
        Vector2 front = center + along * 9;
        Vector2 rear = center - along * 9;
        Vector2 left = center + side * 4;
        Vector2 right = center - side * 4;
        Line(batch, front, left, color, 2);
        Line(batch, front, right, color, 2);
        Line(batch, rear, left, color, 2);
        Line(batch, rear, right, color, 2);
    }

    private static void Line(SpriteBatch batch, Vector2 start, Vector2 end, Color color, float width)
    {
        Vector2 delta = end - start;
        batch.Draw(TextureAssets.MagicPixel.Value, start, new Rectangle(0, 0, 1, 1), color, delta.ToRotation(),
            new Vector2(0, 0.5f), new Vector2(delta.Length() + 1, width), SpriteEffects.None, 0);
    }
}
