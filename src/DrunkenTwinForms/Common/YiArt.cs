using System;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

internal static class YiArt
{
    internal static readonly Color Gold = new(255, 187, 45);
    internal static readonly Color Yellow = new(255, 238, 121);
    internal static readonly Color Jade = new(111, 209, 179);
    internal static readonly Color Pale = new(224, 255, 222);

    internal static void Line(Vector2 start, Vector2 end, Color color, float width)
    {
        Vector2 span = end - start;
        Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, start, new Rectangle(0, 0, 1, 1), color,
            span.ToRotation(), new Vector2(0f, .5f), new Vector2(span.Length() + 1f, width), SpriteEffects.None, 0f);
    }

    internal static void Ring(Vector2 center, float radius, Color color, float width)
    {
        int sides = Math.Clamp((int)(radius / 3f), 20, 88);
        Vector2 previous = center + Vector2.UnitX * radius;
        for (int index = 1; index <= sides; index++)
        {
            Vector2 next = center + (index * MathHelper.TwoPi / sides).ToRotationVector2() * radius;
            Line(previous, next, color, width);
            previous = next;
        }
    }

    internal static void Diamond(Vector2 center, Vector2 axis, float size, Color color)
    {
        Vector2 across = axis.RotatedBy(MathHelper.PiOver2) * (size * .48f);
        Vector2 tip = axis * size;
        Line(center - tip, center + across, color, 2f);
        Line(center + across, center + tip, color, 2f);
        Line(center + tip, center - across, color, 2f);
        Line(center - across, center - tip, color, 2f);
    }
}

public sealed class YiWeaponDrawLayer : PlayerDrawLayer
{
    private static readonly Color SilkEdge = new(91, 40, 36);
    private static readonly Color Silk = new(210, 75, 56);
    private static readonly Color SilkLight = new(255, 183, 76);

    public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.WaistAcc);

    public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) =>
        !drawInfo.drawPlayer.dead && !drawInfo.drawPlayer.invis && drawInfo.shadow == 0f
        && (drawInfo.drawPlayer.HeldItem.ModItem is YiDrum
            || drawInfo.drawPlayer.HeldItem.ModItem is YiFan
                && drawInfo.drawPlayer.GetModPlayer<YiCombatPlayer>().CurrentAction == YiAction.FanCharge);

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        Player player = drawInfo.drawPlayer;
        var yi = player.GetModPlayer<YiCombatPlayer>();
        Vector2 center = drawInfo.Position + player.Size * .5f + Vector2.UnitY * player.gfxOffY;
        float time = (float)Main.GlobalTimeWrappedHourly;
        int facing = player.direction;
        int gravity = player.gravDir < 0f ? -1 : 1;

        if (player.HeldItem.ModItem is YiFan)
        {
            Texture2D fan = TextureAssets.Item[player.HeldItem.type].Value;
            Vector2 hand = center + yi.ActionDirection * 19f - Vector2.UnitY * (5f * gravity);
            drawInfo.DrawDataCache.Add(new DrawData(fan, hand - Main.screenPosition, null, drawInfo.colorArmorBody,
                yi.ActionDirection.ToRotation() + .5f, fan.Size() * .5f, .82f, SpriteEffects.None));
            return;
        }

        bool flying = yi.FlightTicks > 0;
        bool whipping = yi.CurrentAction is YiAction.DrumCharge or YiAction.DrumWhips or YiAction.DrumWindup;
        Vector2 waist = center + new Vector2(3 * facing, 9 * gravity);
        foreach (int strand in new[] { 0, 1 })
            DrawSilk(ref drawInfo, waist + new Vector2((strand * 5 - 3) * facing, 0f), strand, time,
                facing, gravity, flying, whipping, player.velocity, yi.ActionAge, yi.ActionDirection);

        Texture2D drum = ModContent.Request<Texture2D>("DrunkenTwinForms/Assets/YiWaistDrum").Value;
        SpriteEffects flip = facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        if (gravity < 0)
            flip |= SpriteEffects.FlipVertically;
        float tilt = (yi.ShowingBeat ? -.24f : -.08f) * facing * gravity;
        Color drumColor = yi.ShowingBeat ? Color.Lerp(drawInfo.colorArmorBody, YiArt.Yellow, .45f) : drawInfo.colorArmorBody;
        drawInfo.DrawDataCache.Add(new DrawData(drum, waist - Main.screenPosition, null, drumColor, tilt,
            drum.Size() * .5f, 1f, flip));
    }

    private static void DrawSilk(ref PlayerDrawSet drawInfo, Vector2 start, int strand, float time, int facing,
        int gravity, bool flying, bool whipping, Vector2 velocity, int age, Vector2 aim)
    {
        Vector2 previous = start;
        float drift = Math.Clamp(-velocity.X * 4f, -36f, 36f);
        float wave = time * (flying ? 12f : 7f) + strand * 1.8f;
        float light = Math.Max(.34f, drawInfo.colorArmorBody.ToVector3().Length() / 1.73f);
        for (int part = 1; part <= 14; part++)
        {
            float fraction = part / 14f;
            float flutter = MathF.Sin(wave - fraction * 7f) * fraction;
            Vector2 spread = new Vector2(-facing * (flying ? 68f : 32f) + drift - strand * facing * 10f,
                gravity * (flying ? -13f - strand * 18f : 33f - strand * 7f));
            if (flying)
                spread.Y -= Math.Clamp(velocity.Y * 3.5f, -26f, 26f);
            if (whipping)
                spread = Vector2.Lerp(spread, aim.RotatedBy(MathF.Sin(age * .22f) * .62f) * (63f - strand * 17f), .82f);

            Vector2 next = start + spread * fraction
                + new Vector2(flutter * (flying ? 11f : 5f), flutter * (flying ? 19f : 7f) * gravity);
            if (!flying && next.Y != previous.Y)
                next = previous + Collision.TileCollision(previous - Vector2.One, next - previous, 2, 2,
                    fallThrough: true, gravDir: gravity);

            float width = MathHelper.Lerp(7f, 2f, fraction);
            Line(ref drawInfo, previous, next, SilkEdge * light, width + 2f);
            Line(ref drawInfo, previous, next, Silk * light, width);
            Line(ref drawInfo, previous - Vector2.UnitY, next - Vector2.UnitY, SilkLight * light, width * .27f);
            previous = next;
        }
    }

    private static void Line(ref PlayerDrawSet drawInfo, Vector2 from, Vector2 to, Color color, float width)
    {
        Vector2 span = to - from;
        drawInfo.DrawDataCache.Add(new DrawData(TextureAssets.MagicPixel.Value, from - Main.screenPosition,
            new Rectangle(0, 0, 1, 1), color, span.ToRotation(), new Vector2(0f, .5f),
            new Vector2(span.Length() + 1f, width), SpriteEffects.None));
    }
}
