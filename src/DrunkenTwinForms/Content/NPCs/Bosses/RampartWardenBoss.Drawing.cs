using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.NPCs.Bosses;

public sealed partial class RampartWardenBoss
{
    private const int CellWidth = 96, CellHeight = 80;
    private static readonly Vector2 FootOrigin = new(47.5f, 64.5f);
    private static readonly Color RedInk = new(243, 92, 100);
    private static readonly Color LaneInk = new(171, 216, 218);
    private static readonly Color GoldInk = new(255, 213, 126);
    private static readonly Color DarkInk = new(25, 24, 35);
    private static Asset<Texture2D> cues;

    private readonly record struct Anchors(Vector2 Face, Vector2 Grip, Vector2 Tip);
    // Native 1× pixels from art/bosses/rampart-warden/anchors.json, in atlas order facing right.
    private static readonly Anchors[] PoseAnchors =
    {
        new(new(51, 17), new(52, 43), new(82, 57)),
        new(new(48, 18), new(52, 39), new(40, 11)),
        new(new(57, 20), new(56, 43), new(89, 49)),
        new(new(52, 20), new(53, 47), new(82, 61)),
        new(new(47, 19), new(46, 42), new(77, 53)),
        new(new(57, 20), new(55, 43), new(89, 52)),
        new(new(49, 18), new(48, 37), new(56, 9)),
        new(new(56, 19), new(56, 39), new(88, 48)),
        new(new(46, 19), new(41, 34), new(68, 10)),
        new(new(59, 22), new(59, 43), new(88, 58)),
        new(new(44, 21), new(45, 43), new(74, 29)),
        new(new(53, 22), new(52, 52), new(81, 64)),
        new(new(53, 21), new(52, 47), new(82, 47)),
        new(new(59, 19), new(59, 39), new(90, 40)),
        new(new(52, 22), new(54, 48), new(84, 58)),
        new(new(47, 22), new(46, 48), new(76, 63)),
        new(new(49, 17), new(47, 35), new(56, 9)),
        new(new(58, 23), new(57, 44), new(68, 71)),
        new(new(48, 21), new(46, 42), new(78, 35)),
        new(new(52, 25), new(51, 49), new(74, 69)),
        new(new(48, 23), new(47, 49), new(82, 49)),
        new(new(49, 17), new(51, 40), new(83, 43)),
        new(new(51, 17), new(52, 43), new(82, 57)),
        new(new(42, 26), new(39, 53), new(69, 65)),
    };

    public override void Load()
    {
        if (!Main.dedServ)
            cues = ModContent.Request<Texture2D>("DrunkenTwinForms/Assets/Bosses/RampartWardenCues");
    }

    public override void Unload() => cues = null;

    private static Vector2 ArtAnchor(Vector2 feet, Vector2 pixel, int direction)
    {
        Vector2 offset = pixel + new Vector2(.5f) - FootOrigin;
        return feet + new Vector2(offset.X * direction, offset.Y);
    }

    private static Rectangle Cell(int index) => new(index % 4 * CellWidth, index / 4 * CellHeight, CellWidth, CellHeight);

    private static SpriteEffects Flip(int direction) => direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

    private int DrawPose(Beat visual) => visual switch
    {
        Beat.Warning => move switch
        {
            Move.Charge => 12,
            Move.Gold => 16,
            _ => CurrentCut.CuePose
        },
        Beat.Impact => move switch
        {
            Move.Charge => 14,
            Move.Gold => 17,
            _ => CurrentCut.HitPose
        },
        Beat.Cancelled => move switch
        {
            Move.Charge => 15,
            Move.Gold => 18,
            _ => 10
        },
        Beat.Recovery => move switch
        {
            Move.RedChain => 11,
            Move.Charge => 14,
            Move.Gold => 19,
            _ => 3
        },
        Beat.Phase => visualTicks > 32 ? 20 : visualTicks > 14 ? 21 : 22,
        Beat.Exhausted => 23,
        Beat.Rush => 13,
        _ => secondAct ? 22 : 0
    };

    public override bool PreDraw(SpriteBatch batch, Vector2 screenPos, Color lighting)
    {
        Beat visual = visualTicks > 0 ? beat : Beat.Wait;
        Vector2 feet = NPC.Bottom - screenPos;
        int pose = DrawPose(visual);
        float fade = MathHelper.Clamp(visualTicks / 10f, 0f, 1f);

        if (move == Move.Gold && visual is Beat.Warning or Beat.Cancelled or Beat.Impact)
            DrawGold(batch, screenPos, visual, fade);
        if (move == Move.Charge && visual is Beat.Warning or Beat.Cancelled)
            DrawLane(batch, screenPos, visual, fade);
        if (move == Move.RedChain && visual == Beat.Warning)
        {
            Vector2 source = origin - screenPos;
            Cut cut = CurrentCut;
            Vector2 grip = ArtAnchor(source, PoseAnchors[cut.HitPose].Grip, facing);
            Vector2 tip = ArtAnchor(source, PoseAnchors[cut.HitPose].Tip, facing);
            Vector2 drawnBack = ArtAnchor(source, PoseAnchors[cut.CuePose].Tip, facing);
            Line(batch, grip, tip, RedInk * .26f, BladeWidth);
            Line(batch, drawnBack, tip, RedInk * .26f, BladeWidth);
            Line(batch, drawnBack, tip, RedInk * .82f, 1f);
        }

        Vector2 pivot = facing < 0 ? new Vector2(CellWidth - FootOrigin.X, FootOrigin.Y) : FootOrigin;
        Color bodyLight = Color.Lerp(lighting, Color.White, .62f);
        if (NPC.justHit)
            bodyLight = Color.Lerp(bodyLight, new Color(255, 210, 185), .28f);
        batch.Draw(TextureAssets.Npc[Type].Value, feet, Cell(pose), bodyLight, 0f, pivot, 1f, Flip(facing), 0f);

        Vector2 blade = ArtAnchor(feet, PoseAnchors[pose].Tip, facing);
        if (move == Move.RedChain && visual == Beat.Warning)
            Cue(batch, 0, blade, new Vector2(48, 40), facing);
        if (move == Move.RedChain && visual == Beat.Cancelled)
            Cue(batch, 1, blade, new Vector2(48, 40), facing, fade);
        if (move is Move.Plain or Move.RedChain && visual == Beat.Impact)
        {
            bool heavy = move == Move.RedChain && cutIndex == 2;
            Cue(batch, heavy ? 3 : 2, blade, heavy ? new Vector2(81, 50) : new Vector2(76, 47), facing, fade);
        }
        if (visual == Beat.Rush)
            Cue(batch, 5, feet - new Vector2(0, 18), new Vector2(47, 46), facing);
        if (visual is Beat.Phase or Beat.Exhausted)
        {
            Vector2 face = ArtAnchor(feet, PoseAnchors[pose].Face, facing);
            Cue(batch, 7, face + new Vector2(0, 13), new Vector2(47, 40), facing, fade);
        }
        return false;
    }

    private void DrawGold(SpriteBatch batch, Vector2 screenPos, Beat visual, float fade)
    {
        Vector2 center = mark - screenPos;
        Vector2 left = center - new Vector2(GoldHalfWidth, 0);
        Vector2 right = center + new Vector2(GoldHalfWidth, 0);
        if (visual == Beat.Warning)
        {
            Vector2 height = new(0, GoldHeight);
            Line(batch, left, right, DarkInk, 4);
            Line(batch, left, right, GoldInk, 2);
            Line(batch, left, left - height, GoldInk, 2);
            Line(batch, right, right - height, GoldInk, 2);
            Line(batch, left - height, right - height, GoldInk * .66f, 1);
        }
        int frame = visual == Beat.Warning ? 8 : visual == Beat.Impact ? 9 : 10;
        // The bright shape stretches to the same two ends as the authoritative area.
        batch.Draw(cues.Value, center, Cell(frame), Color.White * fade, 0, new Vector2(47, 64),
            new Vector2(GoldHalfWidth * 2 / 80f, 1f), SpriteEffects.None, 0);
    }

    private void DrawLane(SpriteBatch batch, Vector2 screenPos, Beat visual, float fade)
    {
        Vector2 start = origin - screenPos, end = mark - screenPos;
        if (visual == Beat.Warning)
        {
            Vector2 near = start - new Vector2(facing * BodyWidth / 2f, 0);
            Vector2 far = end + new Vector2(facing * BodyWidth / 2f, 0);
            Vector2 ceiling = new(0, BodyHeight);
            Line(batch, near, far, LaneInk, 2);
            Line(batch, near - ceiling, far - ceiling, LaneInk * .70f, 1);
            Line(batch, far, far - ceiling, LaneInk, 2);
        }
        for (float offset = 36; offset < Math.Abs(end.X - start.X); offset += 58)
        {
            Cue(batch, visual == Beat.Warning ? 4 : 6, start + new Vector2(facing * offset, 0),
                new Vector2(47, 64), facing, fade);
        }
    }

    private static void Cue(SpriteBatch batch, int frame, Vector2 position, Vector2 pivot, int direction, float fade = 1f)
    {
        if (direction < 0)
            pivot.X = CellWidth - pivot.X;
        batch.Draw(cues.Value, position, Cell(frame), Color.White * fade, 0, pivot, 1f, Flip(direction), 0);
    }

    private static void Line(SpriteBatch batch, Vector2 start, Vector2 end, Color color, float width)
    {
        Vector2 delta = end - start;
        batch.Draw(TextureAssets.MagicPixel.Value, start, new Rectangle(0, 0, 1, 1), color,
            delta.ToRotation(), new Vector2(0, .5f), new Vector2(delta.Length(), width), SpriteEffects.None, 0);
    }

    private void PlayBeatSound()
    {
        if (beat == Beat.Warning && move == Move.RedChain)
            SoundEngine.PlaySound(SoundID.Item37, NPC.Center);
        else if (beat == Beat.Warning && move is Move.Gold or Move.Charge)
            SoundEngine.PlaySound(SoundID.Item14 with { Volume = .36f }, NPC.Center);
        else if (beat == Beat.Impact && move == Move.Gold)
            SoundEngine.PlaySound(SoundID.Item14, mark);
    }
}
