using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.NPCs.Bosses;

public sealed partial class RimeArbiterBoss
{
    private static readonly Color Edge = new(25, 36, 55);
    private static readonly Color Red = new(248, 93, 104);
    private static readonly Color Gold = new(255, 213, 98);
    private static readonly Color Ice = new(148, 229, 247);
    private const string CuesTexture = "DrunkenTwinForms/Assets/Bosses/RimeArbiterCues";
    private static Asset<Texture2D> cueSheet;

    public override void Load()
    {
        if (!Main.dedServ)
            cueSheet = ModContent.Request<Texture2D>(CuesTexture, AssetRequestMode.ImmediateLoad);
    }

    public override void Unload() => cueSheet = null;

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Texture2D cues = cueSheet.Value;
        DrawGroundCues(spriteBatch, cues, screenPos);
        SpriteEffects mirror = facing > 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
        // At least part of the pose remains readable under both dark and bright snow lighting.
        DrawCell(spriteBatch, TextureAssets.Npc[Type].Value, Pose(), NPC.Bottom - screenPos,
            new(facing > 0 ? 47 : 48, 64), Color.Lerp(drawColor, Color.White, .45f), mirror);

        if (move is Move.Plain or Move.LowHook or Move.HighHook && beat is Beat.Warning or Beat.Impact or Beat.Cancelled)
        {
            if (beat != Beat.Cancelled)
                DrawBounds(spriteBatch, screenPos, HookBounds, IsRed && beat == Beat.Warning ? Red : Ice, closed: false);
            DrawBlade(spriteBatch, cues, screenPos, mirror);
        }
        if (beat == Beat.Shift && ticks is <= 52 and > 16)
            DrawCell(spriteBatch, cues, 7, NPC.Bottom - screenPos - new Vector2(0, 37), new(47, 40), Color.White);
        return false;
    }

    private int Pose()
    {
        int idle = rimeAspect ? 19 : 0;
        int red = rimeAspect ? 8 : 4;
        return beat switch
        {
            Beat.Shift => ticks > 54 ? 16 : ticks > 33 ? 17 : ticks > 14 ? 18 : 19,
            Beat.Exhausted => rimeAspect ? 27 : 3,
            Beat.Cancelled => rimeAspect ? 25 : 24,
            Beat.Warning => move switch
            {
                Move.LowHook => red,
                Move.HighHook => red + 2,
                Move.Gold => rimeAspect ? 20 : 1,
                Move.Frost => 12,
                _ => 1
            },
            Beat.Impact => move switch
            {
                Move.LowHook => red + 1,
                Move.HighHook => red + 3,
                Move.Gold => rimeAspect ? 21 : 2,
                Move.Frost => ticks > 8 ? 13 : 14,
                _ => 2
            },
            Beat.Recover when ticks > 16 => move switch
            {
                Move.Gold => rimeAspect ? 23 : 3,
                Move.Frost => 15,
                Move.Plain => 3,
                _ => 26
            },
            _ => idle
        };
    }

    private void DrawBlade(SpriteBatch batch, Texture2D cues, Vector2 screenPos, SpriteEffects mirror)
    {
        Point tip;
        Point cueOrigin;
        int cue;
        if (beat == Beat.Cancelled)
            (tip, cueOrigin, cue) = (new(72, 29), new(48, 40), 1);
        else if (beat == Beat.Warning && IsRed)
            (tip, cueOrigin, cue) = (move == Move.LowHook ? new(80, 48) : new(61, 10), new(48, 40), 0);
        else if (beat == Beat.Impact)
            (tip, cueOrigin, cue) = move switch
            {
                Move.LowHook => (new Point(89, 46), new Point(73, 40), 2),
                Move.HighHook => (new Point(89, 29), new Point(81, 43), 3),
                _ => (new Point(91, 40), new Point(73, 40), 2)
            };
        else
            return;
        Vector2 tipPosition = hookOrigin + new Vector2((tip.X - 47) * facing, tip.Y - 64);
        Vector2 origin = new(facing > 0 ? cueOrigin.X : 95 - cueOrigin.X, cueOrigin.Y);
        DrawCell(batch, cues, cue, tipPosition - screenPos, origin, Color.White, mirror);
    }

    private void DrawFrost(SpriteBatch batch, Texture2D cues, Vector2 screenPos)
    {
        if (frostTicks == 0)
            return;
        int activeTime = frostTicks - FrostFade;
        int cue = activeTime > FrostDuration ? 4 : activeTime > 0 ? 5 : 6;
        float opacity = cue == 6 ? frostTicks / (float)FrostFade : 1f;
        DrawCell(batch, cues, cue, frostGround - screenPos, new(47, 64), Color.White * opacity);
        if (cue != 6)
            DrawBounds(batch, screenPos, FrostBounds, Ice * (cue == 4 ? .62f : .93f), closed: false);
    }

    private void DrawGroundCues(SpriteBatch batch, Texture2D cues, Vector2 screenPos)
    {
        DrawFrost(batch, cues, screenPos);
        if (move != Move.Gold)
            return;
        if (beat is Beat.Warning or Beat.Impact)
        {
            DrawBounds(batch, screenPos, GoldBounds, beat == Beat.Warning ? Gold : Ice, closed: true);
            DrawCell(batch, cues, beat == Beat.Warning ? 8 : 9, goldGround - screenPos, new(47, 64), Color.White);
        }
        else if (beat == Beat.Shift && ticks > ShiftDuration - 12)
            DrawCell(batch, cues, 10, goldGround - screenPos, new(47, 64), Color.White);
    }

    private static void DrawCell(SpriteBatch batch, Texture2D texture, int cell, Vector2 position, Vector2 origin,
        Color color, SpriteEffects mirror = SpriteEffects.None) =>
        batch.Draw(texture, position.Floor(), new Rectangle(cell % 4 * 96, cell / 4 * 80, 96, 80),
            color, 0f, origin, 1f, mirror, 0f);

    private static void DrawBounds(SpriteBatch batch, Vector2 screenPos, Rectangle bounds, Color color, bool closed)
    {
        bounds.Offset(-(int)screenPos.X, -(int)screenPos.Y);
        int x = bounds.X, y = bounds.Y, right = bounds.Right, bottom = bounds.Bottom;
        int dash = closed ? bounds.Width : 12;
        for (int left = x; left < right; left += closed ? bounds.Width : 23)
        {
            int width = Math.Min(dash, right - left);
            DrawEdge(batch, new Rectangle(left, bottom - 2, width, 2), color);
            DrawEdge(batch, new Rectangle(left, y, width, 2), color);
        }
        int height = closed ? bounds.Height : 12;
        DrawEdge(batch, new Rectangle(x, y, 2, height), color);
        DrawEdge(batch, new Rectangle(right - 2, y, 2, height), color);
        if (!closed)
        {
            DrawEdge(batch, new Rectangle(x, bottom - height, 2, height), color);
            DrawEdge(batch, new Rectangle(right - 2, bottom - height, 2, height), color);
        }
    }

    private static void DrawEdge(SpriteBatch batch, Rectangle edge, Color color)
    {
        var outline = edge;
        outline.Inflate(1, 1);
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        batch.Draw(pixel, outline, Edge);
        batch.Draw(pixel, edge, color);
    }
}
