using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Growth;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.NPCs.Bosses;

public sealed partial class ShaleveilWardenBoss
{
    private const string AtlasDirectory = "DrunkenTwinForms/Assets/Bosses/shaleveil-warden/";
    private const int PoseWidth = 160;
    private const int PoseHeight = 96;
    private static readonly Vector2 FootPivot = new(80f, 82f);
    private static readonly Vector2[] BladeTips =
    {
        new(151.5f, 44.5f), new(144.5f, 27.5f), new(151f, 59f), new(149.5f, 37f),
        new(149f, 64f), Vector2.Zero, Vector2.Zero, new(148f, 33f),
        new(151f, 42f), new(143.5f, 26.5f), new(149.5f, 62.5f), new(148.5f, 34.5f)
    };

    private static readonly Color Red = new(246, 90, 116);
    private static readonly Color Gold = new(255, 213, 107);
    private static readonly Color Wake = new(226, 219, 196);
    private static readonly Color Outline = new(35, 27, 38);
    private static Asset<Texture2D> cues;

    public override void Load()
    {
        if (!Main.dedServ)
            cues = ModContent.Request<Texture2D>(AtlasDirectory + "ShaleveilCues", AssetRequestMode.ImmediateLoad);
    }

    public override void Unload() => cues = null;

    public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) =>
        beat == Beat.Hidden ? false : null;

    public override void BossHeadSlot(ref int index)
    {
        if (beat == Beat.Hidden)
            index = -1;
    }

    public override bool PreDraw(SpriteBatch batch, Vector2 screenPos, Color drawColor)
    {
        Vector2 feet = PixelFoot - screenPos;
        if (beat == Beat.Hidden)
        {
            if (ticks > VeilDuration - 46)
                DrawCue(batch, 4, diveOrigin - screenPos, new(55.5f, 75.5f), false,
                    Color.White * ((ticks - VeilDuration + 46) / 46f));
            if (revealed)
            {
                DrawCell(batch, TextureAssets.Npc[Type].Value, 4, PoseWidth, PoseHeight, feet, FootPivot, facing < 0,
                    Color.White * .72f, Vector2.One);
                int remaining = NPC.GetGlobalNPC<WindSenseExposure>().RevealVisualTicks;
                DrawCue(batch, remaining > 140 ? 5 : 6, feet, new(55.5f, 75.5f), false, Color.White);
            }
            return false;
        }

        DrawEffigy(batch, screenPos);
        int pose = Pose();
        bool left = facing < 0;
        DrawCell(batch, TextureAssets.Npc[Type].Value, pose, PoseWidth, PoseHeight, feet, FootPivot, left,
            Color.Lerp(drawColor, Color.White, .46f), Vector2.One);
        if (move != Move.Effigy && beat is Beat.Warning or Beat.Impact or Beat.Cancelled)
            DrawBlade(batch, screenPos, pose, left);
        return false;
    }

    private int Pose()
    {
        if (beat == Beat.Shift)
            return phase == Phase.Veil ? 4 : 8;
        if (beat == Beat.Sink)
            return 4;
        if (beat == Beat.Exhausted)
            return phase == Phase.Effigy ? 11 : 3;
        if (move == Move.Effigy && beat is Beat.Warning or Beat.Impact or Beat.Recover)
            return beat == Beat.Impact ? 10 : beat == Beat.Recover ? 11 : ticks > CurrentAttack.Warning / 2 ? 8 : 9;

        return beat switch
        {
            Beat.Warning when move == Move.Ambush => 7,
            Beat.Warning => 1,
            Beat.Impact when move == Move.Ambush => 7,
            Beat.Impact => 2,
            Beat.Cancelled or Beat.Recover => 3,
            _ => 0
        };
    }

    private void DrawBlade(SpriteBatch batch, Vector2 screenPos, int pose, bool left)
    {
        Vector2 tip = BladeTips[pose] - FootPivot;
        tip.X *= facing;
        tip += bladeOrigin - screenPos;
        bool neutral = move == Move.Cut || beat == Beat.Impact;
        if (beat is Beat.Warning or Beat.Impact)
            DrawBounds(batch, BladeBounds, screenPos, neutral ? Wake : Red);

        if (beat == Beat.Impact)
        {
            bool ambush = move == Move.Ambush;
            DrawCue(batch, ambush ? 7 : 3, tip, ambush ? new(72.5f, 54.5f) : new(75.5f, 42.5f),
                left, Color.White);
        }
        else if (!neutral)
        {
            int cell = beat == Beat.Cancelled ? 2 : ticks > CurrentAttack.Warning / 2 ? 0 : 1;
            DrawCue(batch, cell, tip + new Vector2(7 * facing, 0), new(40.5f, 46.5f), left, Color.White);
        }
    }

    private void DrawEffigy(SpriteBatch batch, Vector2 screenPos)
    {
        if (effigy is not { } field)
            return;
        bool cancelled = beat == Beat.Exhausted && ticks > BossPosture.ExhaustedTicks - 18;
        if (!cancelled && beat is not (Beat.Warning or Beat.Impact))
            return;

        bool early = ticks > CurrentAttack.Warning / 2;
        int figure = cancelled ? 15 : beat == Beat.Warning ? (early ? 12 : 13) : ticks > 9 ? 14 : 15;
        Vector2 ground = field.Ground - screenPos;
        DrawCue(batch, figure, ground, new(55.5f, 78.5f), false, Color.White);
        if (!cancelled)
            DrawBounds(batch, field.Bounds, screenPos, beat == Beat.Warning ? Gold : Wake);
        int marker = cancelled ? 10 : beat == Beat.Warning ? (early ? 8 : 9) : 11;
        DrawCell(batch, cues.Value, marker, 112, 96, ground, new(55.5f, 76.5f), false, Color.White,
            new Vector2(GoldWidth / 103f, 1f));
    }

    private static void DrawBounds(SpriteBatch batch, Rectangle world, Vector2 screen, Color color)
    {
        world.Offset(-(int)screen.X, -(int)screen.Y);
        foreach (int x in new[] { world.Left, world.Right - 7 })
        foreach (int y in new[] { world.Top, world.Bottom - 7 })
        {
            int edge = x == world.Left ? x : x + 5;
            int level = y == world.Top ? y : y + 5;
            batch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(x - 1, level - 1, 9, 4), Outline);
            batch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(edge - 1, y - 1, 4, 9), Outline);
            batch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(x, level, 7, 2), color);
            batch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(edge, y, 2, 7), color);
        }
    }

    private static void DrawCue(SpriteBatch batch, int cell, Vector2 position, Vector2 pivot, bool left, Color color) =>
        DrawCell(batch, cues.Value, cell, 112, 96, position, pivot, left, color, Vector2.One);

    private static void DrawCell(SpriteBatch batch, Texture2D atlas, int cell, int width, int height,
        Vector2 position, Vector2 pivot, bool left, Color color, Vector2 scale)
    {
        Rectangle source = new(cell % 4 * width, cell / 4 * height, width, height);
        if (left)
            pivot.X = width - pivot.X;
        batch.Draw(atlas, position, source, color, 0, pivot, scale,
            left ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }
}
