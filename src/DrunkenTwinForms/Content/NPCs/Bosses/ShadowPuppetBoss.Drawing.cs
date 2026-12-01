using DrunkenTwinForms.Common.Combat;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.NPCs.Bosses;

public sealed partial class ShadowPuppetBoss
{
    private const int PoseSize = 160;
    private static readonly Vector2 PoseOrigin = new(80, 94);
    private static readonly Color Ink = new(14, 20, 32);
    private static readonly Color NeedleGuide = new(238, 136, 129);
    private static Asset<Texture2D> cueSheet;

    public override void Load()
    {
        if (!Main.dedServ)
            cueSheet = ModContent.Request<Texture2D>("DrunkenTwinForms/Assets/ShadowPuppetCues", AssetRequestMode.ImmediateLoad);
    }

    public override void Unload() => cueSheet = null;

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Beat pose = visualTicks >= 0 ? beat : Beat.Waiting;
        Point cell = SourcePose(pose);
        Vector2 center = NPC.Center - screenPos;
        float fade = MathHelper.Clamp(visualTicks / 8f, 0, 1);
        Texture2D cues = cueSheet.Value;

        if (pose == Beat.Warning)
            DrawRangeCue(spriteBatch, cues, screenPos);
        else if (shape == Shape.Ring && pose is Beat.Impact or Beat.Cancelled)
            DrawRing(spriteBatch, cues, mark - screenPos, pose == Beat.Impact ? 1 : 2, fade);

        if (move == Move.Echoes && pose is Beat.Warning or Beat.Impact)
        {
            int echoFrame = pose == Beat.Warning && visualTicks > 34 ? 0
                : pose == Beat.Impact && visualTicks <= 8 ? 2 : 1;
            DrawEcho(spriteBatch, cues, screenPos, -1, echoFrame, fade, pose);
            DrawEcho(spriteBatch, cues, screenPos, 1, echoFrame, fade, pose);
        }

        Vector2 pivot = TurnedPivot(PoseOrigin, PoseSize, facing);
        Rectangle source = new(cell.X * PoseSize, cell.Y * PoseSize, PoseSize, PoseSize);
        Color puppetLight = Color.Lerp(drawColor, Color.White, 0.64f);
        spriteBatch.Draw(TextureAssets.Npc[Type].Value, center, source, puppetLight, 0, pivot, 1, Flip(facing), 0);

        switch (pose)
        {
            case Beat.Warning when shape is Shape.Needle or Shape.Arc:
                DrawNeedle(spriteBatch, cues, cell, center);
                break;
            case Beat.Cancelled when shape is Shape.Needle or Shape.Arc:
                DrawCue(spriteBatch, cues, origin - screenPos + aim * 70f, new Rectangle(96, 328, 48, 24),
                    new Vector2(24, 12), Color.White * fade, aim.ToRotation());
                break;
            case Beat.Warning when move == Move.Drop && visualTicks <= 15:
                DrawDropWarningAccent(spriteBatch, cues, BladeTip(cell, center));
                break;
            case Beat.Impact:
                DrawImpact(spriteBatch, cues, cell, screenPos, center, fade);
                break;
            case Beat.Exhausted:
            case Beat.Recovery when move == Move.Drop:
                int bracket = pose == Beat.Exhausted ? 1 : 0;
                DrawCue(spriteBatch, cues, center, new Rectangle(bracket * 96, 352, 96, 52),
                    new Vector2(48, 26), Color.White * fade);
                break;
        }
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

    // The sheet faces right. Mirror the art origin and each anchor on the same pixel grid.
    private static SpriteEffects Flip(int direction) =>
        direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

    private static Vector2 TurnedPivot(Vector2 pivot, int width, int direction) =>
        direction < 0 ? new Vector2(width - pivot.X, pivot.Y) : pivot;

    private Vector2 BladeTip(Point cell, Vector2 center)
    {
        // Per-cell anchors follow the shuttle tip after the selected-source arm transform.
        Point tip = (cell.X, cell.Y) switch
        {
            (0, 0) => new Point(121, 42),
            (1, 0) => new Point(133, 78),
            (2, 0) => new Point(120, 109),
            (3, 0) => new Point(132, 65),
            (0, 1) => new Point(107, 32),
            (1, 1) => new Point(131, 90),
            (2, 1) => new Point(111, 34),
            (3, 1) => new Point(123, 105),
            (0, 2) => new Point(101, 29),
            (1, 2) => new Point(110, 117),
            (2, 2) => new Point(129, 94),
            (3, 2) => new Point(132, 65),
            (0, 3) => new Point(132, 65),
            (1, 3) => new Point(121, 42),
            (2, 3) => new Point(103, 30),
            (3, 3) => new Point(133, 78),
            (0, 4) => new Point(118, 39),
            (1, 4) => new Point(132, 65),
            (2, 4) => new Point(133, 78),
            (3, 4) => new Point(127, 98),
            (0, 5) => new Point(101, 29),
            (1, 5) => new Point(110, 117),
            (2, 5) => new Point(111, 34),
            (3, 5) => new Point(133, 78),
            _ => new Point(132, 65)
        };
        Vector2 offset = tip.ToVector2() - PoseOrigin;
        return center + new Vector2(offset.X * facing, offset.Y);
    }

    private void DrawRangeCue(SpriteBatch batch, Texture2D cues, Vector2 screenPos)
    {
        Vector2 start = origin - screenPos;
        switch (shape)
        {
            case Shape.Ring:
                DrawRing(batch, cues, mark - screenPos, 0, 1);
                break;
            case Shape.Needle:
            case Shape.Arc:
                // Keep the guide on the actual attack axis while the bright needle follows the blade.
                float reach = shape == Shape.Needle ? NeedleReach : ArcReach;
                Vector2 end = start + aim * reach;
                Line(batch, start, end, Ink * 0.75f, 3);
                Line(batch, start, end, NeedleGuide * 0.64f, 1);
                DrawCue(batch, cues, end, new Rectangle(144, 328, 24, 24), new Vector2(12), Color.White, aim.ToRotation());
                break;
            case Shape.Fan:
                for (int i = -2; i <= 2; i++)
                    DrawAim(batch, cues, start, aim.RotatedBy(i * 0.19));
                break;
            case Shape.Echoes:
                DrawAim(batch, cues, start, (mark - origin).SafeNormalize(aim));
                break;
        }
    }

    private void DrawNeedle(SpriteBatch batch, Texture2D cues, Point cell, Vector2 center)
    {
        int frame = visualTicks < BossPosture.PerfectParryTicks ? 1 : 0;
        DrawCue(batch, cues, BladeTip(cell, center), new Rectangle(frame * 48, 328, 48, 24),
            new Vector2(2, 12), Color.White, aim.ToRotation());
    }

    private void DrawDropWarningAccent(SpriteBatch batch, Texture2D cues, Vector2 bladeTip)
    {
        float strength = 1f - MathHelper.Clamp((visualTicks - 1f) / 14f, 0f, 1f);
        Color gold = new(255, 226, 143);
        Vector2 shortAxis = new(facing, 0f);
        Line(batch, bladeTip - shortAxis * 4f, bladeTip + shortAxis * 3f,
            new Color(190, 125, 48) * (.72f * strength), 2f);
        DrawCue(batch, cues, bladeTip, new Rectangle(124, 52, 16, 16), new Vector2(8), gold * strength);
    }

    private void DrawImpact(SpriteBatch batch, Texture2D cues, Point cell, Vector2 screenPos, Vector2 center, float fade)
    {
        int frame = visualTicks > 16 ? 0 : visualTicks > 8 ? 1 : 2;
        if (shape == Shape.Ring)
        {
            Vector2 ground = mark - screenPos + new Vector2(0, NPC.height / 2f - RingCenterLift);
            DrawCue(batch, cues, ground, new Rectangle(frame * 160, 120, 160, 48),
                new Vector2(80, 36), Color.White * fade);
        }
        else if (shape is Shape.Needle or Shape.Arc)
        {
            Rectangle source = shape == Shape.Arc
                ? new Rectangle(frame * 104, 168, 104, 64)
                : new Rectangle(192 + frame * 48, 328, 48, 24);
            Vector2 tip = shape == Shape.Arc ? new Vector2(64, 20) : new Vector2(8, 12);
            DrawCue(batch, cues, BladeTip(cell, center), source, TurnedPivot(tip, source.Width, facing),
                Color.White * fade, MathHelper.WrapAngle(aim.ToRotation() - (facing < 0 ? MathHelper.Pi : 0)), facing);
        }
    }

    private static void DrawRing(SpriteBatch batch, Texture2D cues, Vector2 center, int frame, float fade)
    {
        // Every frame uses the same world-space ellipse and the committed landing mark.
        DrawCue(batch, cues, center, new Rectangle(frame * 264, 0, 264, 120),
            new Vector2(132, 60), Color.White * fade);
    }

    private void DrawEcho(SpriteBatch batch, Texture2D cues, Vector2 screenPos, int side, int frame, float fade, Beat pose)
    {
        Vector2 echo = EchoOrigin(side);
        int direction = mark.X < echo.X ? -1 : 1;
        Vector2 center = echo - screenPos;
        DrawCue(batch, cues, center, new Rectangle(frame * 96, 232, 96, 96),
            TurnedPivot(new Vector2(48, 56), 96, direction), Color.White * fade, direction: direction);
        if (pose == Beat.Warning)
            DrawAim(batch, cues, center, (mark - echo).SafeNormalize(aim));
    }

    private static void DrawAim(SpriteBatch batch, Texture2D cues, Vector2 start, Vector2 direction) =>
        DrawCue(batch, cues, start + direction * 46, new Rectangle(168, 328, 24, 24),
            new Vector2(12), Color.White, direction.ToRotation());

    private static void DrawCue(SpriteBatch batch, Texture2D texture, Vector2 position, Rectangle source,
        Vector2 pivot, Color tint, float rotation = 0f, int direction = 1) =>
        batch.Draw(texture, position, source, tint, rotation, pivot, 1, Flip(direction), 0);

    private static void Line(SpriteBatch batch, Vector2 start, Vector2 end, Color color, float width)
    {
        Vector2 delta = end - start;
        batch.Draw(TextureAssets.MagicPixel.Value, start, new Rectangle(0, 0, 1, 1), color, delta.ToRotation(),
            new Vector2(0, 0.5f), new Vector2(delta.Length(), width), SpriteEffects.None, 0);
    }
}
