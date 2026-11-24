using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

internal enum PixelFxCue
{
    HeavyLanding,
    CatchSpark,
    Resonance,
    HitSpark,
    CriticalHit,
    ThrustTip,
    HealRing,
    IceLance,
    FeatherBurst
}

internal static class PixelFxArt
{
    private const string Root = "DrunkenTwinForms/Assets/PixelFx/";

    private readonly record struct Sheet(string Path, int Width, int Height, int AnchorX, int AnchorY, int Frames, int Columns);

    private static Sheet Layout(PixelFxCue cue) => cue switch
    {
        PixelFxCue.HeavyLanding => new(Root + "HeavyLanding", 176, 80, 88, 60, 33, 6),
        PixelFxCue.CatchSpark => new(Root + "CatchSpark", 96, 76, 48, 38, 11, 4),
        PixelFxCue.Resonance => new(Root + "Resonance", 176, 148, 88, 74, 27, 5),
        PixelFxCue.HitSpark => new(Root + "HitSpark", 80, 64, 24, 34, 12, 4),
        PixelFxCue.CriticalHit => new(Root + "CriticalHit", 148, 112, 55, 58, 21, 5),
        PixelFxCue.ThrustTip => new(Root + "ThrustTip", 92, 64, 38, 32, 9, 3),
        PixelFxCue.HealRing => new(Root + "HealRing", 112, 76, 56, 53, 22, 5),
        PixelFxCue.IceLance => new(Root + "IceLance", 128, 48, 112, 24, 16, 4),
        PixelFxCue.FeatherBurst => new(Root + "FeatherBurst", 128, 108, 64, 43, 19, 5),
        _ => throw new System.ArgumentOutOfRangeException(nameof(cue))
    };

    internal static void Draw(PixelFxCue cue, Vector2 center, float progress, float scale = 1f,
        float rotation = 0f, Color? tint = null, bool flipVertical = false)
    {
        if (Main.dedServ || progress < 0f || progress >= 1f || scale <= 0f)
            return;

        Sheet sheet = Layout(cue);
        int frame = (int)(progress * sheet.Frames);
        Rectangle source = new(frame % sheet.Columns * sheet.Width, frame / sheet.Columns * sheet.Height,
            sheet.Width, sheet.Height);
        Vector2 origin = new(sheet.AnchorX, flipVertical ? sheet.Height - sheet.AnchorY : sheet.AnchorY);
        SpriteEffects effects = flipVertical ? SpriteEffects.FlipVertically : SpriteEffects.None;
        Texture2D texture = ModContent.Request<Texture2D>(sheet.Path, AssetRequestMode.ImmediateLoad).Value;
        Main.EntitySpriteDraw(texture, center - Main.screenPosition, source, tint ?? Color.White,
            rotation, origin, scale, effects);
    }
}
