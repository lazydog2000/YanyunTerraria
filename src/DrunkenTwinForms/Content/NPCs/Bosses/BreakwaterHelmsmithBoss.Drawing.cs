using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.NPCs.Bosses;

public sealed partial class BreakwaterHelmsmithBoss
{
    private const int PoseWidth = 144, PoseHeight = 112, CueWidth = 128, CueHeight = 80;
    private static readonly Color Red = new(253, 100, 101);
    private static readonly Color Gold = new(255, 209, 105);
    private static readonly Color Steam = new(194, 237, 246);
    private static readonly Color DarkEdge = new(31, 25, 45);
    private static Asset<Texture2D> cues;

    public override void Load()
    {
        if (!Main.dedServ)
            cues = ModContent.Request<Texture2D>(
                "DrunkenTwinForms/Assets/Bosses/breakwater-helmsmith/BreakwaterCues", AssetRequestMode.ImmediateLoad);
    }

    public override void Unload() => cues = null;

    public override bool PreDraw(SpriteBatch batch, Vector2 screenPos, Color drawColor)
    {
        DrawDeck(batch, screenPos);
        int pose = Pose();
        var mirror = facing > 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
        Vector2 wheel = NPC.Bottom.Floor() - screenPos;
        DrawCell(batch, TextureAssets.Npc[Type].Value, pose, PoseWidth, PoseHeight,
            wheel, new Point(65, 89), Color.Lerp(drawColor, Color.White, .55f), mirror);

        if (move is Move.Ram or Move.LowRam or Move.HighRam && beat is Beat.Warning or Beat.Impact or Beat.Cancelled)
            DrawRam(batch, screenPos, pose, mirror);
        if (beat == Beat.Exhausted || beat == Beat.Recover && move == Move.Rush && boilerOpen)
        {
            Vector2 vent = wheel + new Vector2(11 * facing, -34);
            DrawCell(batch, cues.Value, 10, CueWidth, CueHeight, vent, new Point(62, 55), Color.White, mirror);
        }
        return false;
    }

    private int Pose() => beat switch
    {
        Beat.Opening => ticks > 52 ? 8 : ticks > 22 ? 4 : 5,
        Beat.Exhausted => boilerOpen ? 10 : 9,
        Beat.Cancelled => 9,
        Beat.Warning => move switch
        {
            Move.Rush => boilerOpen ? 5 : 8,
            Move.Stoke => 5,
            _ => boilerOpen ? 5 : 1
        },
        Beat.Impact => move == Move.Stoke ? 4 : boilerOpen ? 6 : 2,
        Beat.Recover => move == Move.Rush ? (ticks > 26 ? 8 : boilerOpen ? 10 : 3) : boilerOpen ? 7 : 3,
        _ => boilerOpen ? 11 : 0
    };

    private void DrawRam(SpriteBatch batch, Vector2 screenPos, int pose, SpriteEffects mirror)
    {
        int cell = beat switch
        {
            Beat.Warning when RedRam => ticks > CurrentAttack.Warning / 2 ? 0 : 1,
            Beat.Cancelled => 2,
            Beat.Impact => 3,
            _ => -1
        };
        if (beat != Beat.Cancelled)
            DrawRamBounds(batch, screenPos, beat == Beat.Warning && RedRam ? Red : Steam);
        if (cell < 0)
            return;
        int mouthX = pose switch
        {
            0 => 138, 1 => 130, 2 => 141, 3 => 134,
            4 => 132, 5 => 137, 6 => 141, 7 => 132,
            8 => 130, 9 => 130, 10 => 132, 11 => 134,
            _ => 138
        };
        int mouthY = move == Move.HighRam || pose == 6 ? 58 : 63;
        Point mouth = new(mouthX, mouthY);
        int lead = beat == Beat.Warning ? 7 : 0;
        Vector2 root = ramOrigin.Floor() - screenPos + new Vector2((mouth.X - 65 + lead) * facing, mouth.Y - 89);
        DrawCell(batch, cues.Value, cell, CueWidth, CueHeight, root, new Point(42, 37), Color.White, mirror);
    }

    private void DrawRamBounds(SpriteBatch batch, Vector2 screenPos, Color color)
    {
        Rectangle area = RamBounds;
        area.Offset(-(int)screenPos.X, -(int)screenPos.Y);
        for (int x = area.Left; x < area.Right; x += 14)
        {
            int width = Math.Min(area.Right - x, 8);
            Mark(batch, new Rectangle(x, area.Top, width, 2), color);
            Mark(batch, new Rectangle(x, area.Bottom - 2, width, 2), color);
        }
        Mark(batch, new Rectangle(area.Left, area.Top, 2, 8), color);
        Mark(batch, new Rectangle(area.Right - 2, area.Top, 2, 8), color);
        Mark(batch, new Rectangle(area.Left, area.Bottom - 8, 2, 8), color);
        Mark(batch, new Rectangle(area.Right - 2, area.Bottom - 8, 2, 8), color);
    }

    private void DrawDeck(SpriteBatch batch, Vector2 screenPos)
    {
        if (deck == null)
            return;
        for (int i = 0; i < BreakwaterDeck.StripCount; i++)
        {
            if (fireTicks > 0 && deck.TryStrip(i, BreakwaterDeck.FireHeight, out var fire))
                DrawFireStrip(batch, screenPos, i, fire);
            if (move == Move.Rush && beat is Beat.Warning or Beat.Impact
                && deck.TryRushStrip(i, rushStart, rushEnd, out var rush))
            {
                rush.Offset(-(int)screenPos.X, -(int)screenPos.Y);
                Color color = beat == Beat.Warning ? Gold : Steam;
                Mark(batch, new Rectangle(rush.X, rush.Y, rush.Width, 2), color);
                Mark(batch, new Rectangle(rush.X, rush.Bottom - 2, rush.Width, 2), color);
                if (rush.Width != BreakwaterDeck.StripWidth
                    || i == ((int)Math.Min(rushStart, rushEnd) - 28 - deck.Left) / BreakwaterDeck.StripWidth
                    || i == ((int)Math.Max(rushStart, rushEnd) + 27 - deck.Left) / BreakwaterDeck.StripWidth)
                {
                    int edge = rush.Center.X < (rushStart + rushEnd) / 2 - screenPos.X ? rush.Left : rush.Right - 2;
                    Mark(batch, new Rectangle(edge, rush.Top, Math.Min(rush.Width, 2), rush.Height), color);
                }
            }
        }
    }

    private void DrawFireStrip(SpriteBatch batch, Vector2 screenPos, int i, Rectangle area)
    {
        bool hot = IsHot(i);
        bool warning = fireTicks > FireDuration + FireFade;
        bool fading = fireTicks <= FireFade;
        if (!hot && fading)
            return;
        int cell = hot
            ? warning ? 4 : fading ? (fireCancelled ? 11 : 7) : fireTicks > FireDuration + FireFade - 12 ? 5 : 6
            : warning ? 8 : 9;
        int strip = i % BreakwaterDeck.StripsPerSector;
        int x = cell % 4 * CueWidth + 16 + strip * BreakwaterDeck.StripWidth;
        var slice = new Rectangle(x, cell / 4 * CueHeight + 13, BreakwaterDeck.StripWidth, area.Height);
        Vector2 position = area.Location.ToVector2() - screenPos;
        batch.Draw(cues.Value, position, slice, Color.White * (fading ? fireTicks / (float)FireFade : 1f));
        if (hot && !fading)
        {
            var edge = new Rectangle((int)position.X, (int)position.Y, area.Width, 2);
            Mark(batch, edge, Gold * (warning ? .68f : 1f));
            bool start = strip == 0 || !deck.TryStrip(i - 1, BreakwaterDeck.FireHeight, out _);
            bool end = strip + 1 == BreakwaterDeck.StripsPerSector || !deck.TryStrip(i + 1, BreakwaterDeck.FireHeight, out _);
            if (start)
                Mark(batch, new Rectangle(edge.X, edge.Y, 2, area.Height), Gold);
            if (end)
                Mark(batch, new Rectangle(edge.Right - 2, edge.Y, 2, area.Height), Gold);
        }
    }

    private static void DrawCell(SpriteBatch batch, Texture2D sheet, int cell, int width, int height,
        Vector2 location, Point anchor, Color color, SpriteEffects mirror)
    {
        int x = mirror == SpriteEffects.None ? anchor.X : width - 1 - anchor.X;
        var source = new Rectangle(cell % 4 * width, cell / 4 * height, width, height);
        batch.Draw(sheet, location, source, color, 0f, new Vector2(x + .5f, anchor.Y + .5f), 1f, mirror, 0f);
    }

    private static void Mark(SpriteBatch batch, Rectangle bounds, Color color)
    {
        var edge = bounds;
        edge.Inflate(1, 1);
        batch.Draw(TextureAssets.MagicPixel.Value, edge, DarkEdge);
        batch.Draw(TextureAssets.MagicPixel.Value, bounds, color);
    }
}
