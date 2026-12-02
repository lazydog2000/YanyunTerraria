using System;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public sealed partial class YiCombatPlayer
{
    private void PoseDrumFlight()
    {
        float flutter = MathF.Sin((float)Main.GlobalTimeWrappedHourly * 5f) * .12f;
        float strike = Math.Clamp((beatRecovery - 10f) / 13f, 0f, 1f);
        float front = MathHelper.Lerp(-2.36f + flutter, -.47f, strike) * Player.direction;
        float back = MathHelper.Lerp(2.04f - flutter, .68f, strike) * Player.direction;
        Player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.ThreeQuarters, front);
        Player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, back);
        // Keep the vanilla airborne leg frame while hovering with zero vertical speed.
        Player.legFrame.Y = Player.legFrame.Height * 5;
    }

    public override void ModifyDrawInfo(ref PlayerDrawSet drawInfo)
    {
        if (FlightTicks <= 0 || !HoldingDrum || Player.mount.Active || drawInfo.rotation != 0f)
            return;

        float travel = Math.Clamp(Player.velocity.X / FlightSpeed, -1f, 1f);
        drawInfo.rotationOrigin = Player.Size * .5f + new Vector2(0f, Player.gfxOffY);
        drawInfo.rotation = (.18f * Player.direction + .22f * travel) * Player.gravDir * FlightPoseBlend;
    }
}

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
    public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.WaistAcc);

    public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) =>
        !drawInfo.drawPlayer.dead && !drawInfo.drawPlayer.invis && drawInfo.shadow == 0f
        && (drawInfo.drawPlayer.HeldItem.ModItem is YiDrum
            || drawInfo.drawPlayer.HeldItem.ModItem is YiFan
                && drawInfo.drawPlayer.GetModPlayer<YiCombatPlayer>().CurrentAction
                    is YiAction.FanCharge or YiAction.FanCircle or YiAction.FanGust);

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
            Main.instance.LoadItem(player.HeldItem.type);
            Texture2D fan = TextureAssets.Item[player.HeldItem.type].Value;
            float aim = yi.ActionDirection.ToRotation();
            Vector2 hand = player.RotatedRelativePoint(player.GetFrontHandPosition(
                Player.CompositeArmStretchAmount.Full, aim * gravity - MathHelper.PiOver2)) + drawInfo.Position - player.position;
            bool mirror = facing * gravity < 0;
            if (yi.CurrentAction == YiAction.FanCharge)
            {
                Vector2 rim = hand + yi.ActionDirection * 27f;
                float progress = MartialTechniqueSprites.Loop(yi.ActionAge, 4);
                float strength = MathHelper.Clamp(yi.ActionAge / 18f, .2f, .85f);
                drawInfo.DrawDataCache.Add(MartialTechniqueSprites.SpriteData(TechniqueSprite.YiCharge, rim,
                    progress, new Vector2(32f + strength * 17f), aim, Color.White * (.72f * strength)));
            }
            drawInfo.DrawDataCache.Add(MartialTechniqueSprites.HeldItem(fan, hand, aim, mirror, drawInfo.colorArmorBody));
            return;
        }

        bool flying = yi.FlightTicks > 0;
        Vector2 waist = center + new Vector2(3 * facing, 9 * gravity);
        for (int strand = 0; strand < 2; strand++)
            DrawSilk(ref drawInfo, waist, strand, time, facing, gravity, flying, player.velocity, yi.FlightPoseBlend);

        Texture2D drum = ModContent.Request<Texture2D>("DrunkenTwinForms/Assets/YiWaistDrum").Value;
        SpriteEffects flip = facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        if (gravity < 0)
            flip |= SpriteEffects.FlipVertically;
        float tilt = (yi.ShowingBeat ? -.24f : -.08f) * facing * gravity;
        Color drumColor = yi.ShowingBeat ? Color.Lerp(drawInfo.colorArmorBody, YiArt.Yellow, .45f) : drawInfo.colorArmorBody;
        drawInfo.DrawDataCache.Add(new DrawData(drum, waist - Main.screenPosition, null, drumColor, tilt,
            drum.Size() * .5f, 1f, flip));
    }

    private static void DrawSilk(ref PlayerDrawSet drawInfo, Vector2 waist, int strand, float time, int facing,
        int gravity, bool flying, Vector2 velocity, float opening)
    {
        float light = Math.Max(.34f, drawInfo.colorArmorBody.ToVector3().Length() / 1.73f);
        Color tint = Color.White * light;
        bool flip = facing * gravity > 0;
        if (!flying)
        {
            Vector2 knot = waist + new Vector2(-(6f + strand * 5f) * facing, (2f + strand) * gravity);
            Vector2 fold = knot + new Vector2(-7f * facing, (strand - 1f) * gravity);
            Vector2 end = knot + new Vector2(-(12f + strand * 3f) * facing, (2f + strand) * gravity);
            drawInfo.DrawDataCache.Add(MartialTechniqueSprites.TextileData(TechniqueSprite.YiSilk, knot, fold,
                4.5f, strand * .25f, tint, flip));
            drawInfo.DrawDataCache.Add(MartialTechniqueSprites.TextileData(TechniqueSprite.YiSilk, fold, end,
                3f, strand * .25f + .25f, tint, flip));
            return;
        }

        Vector2 start = waist + new Vector2((strand * 5 - 3) * facing, 0f);
        Vector2 previous = start;
        Vector2 drift = -velocity * new Vector2(2.4f, 2.2f);
        float wave = time * 9f + strand * 1.9f;
        Vector2 spread = new(-facing * (66f + strand * 14f), gravity * (-16f - strand * 23f));
        spread = Vector2.Lerp(new Vector2(-16f * facing, 4f * gravity), spread + drift, opening);
        for (int part = 1; part <= 10; part++)
        {
            float fraction = part / 10f;
            float arch = MathF.Sin(fraction * MathHelper.Pi) * (strand == 0 ? 18f : -22f);
            float flutter = MathF.Sin(wave - fraction * 8f) * fraction;
            Vector2 curve = new(flutter * 6f, (arch + flutter * 13f) * gravity);
            Vector2 next = start + spread * fraction + curve * opening;

            float width = MathHelper.Lerp(8f, 3f, fraction);
            drawInfo.DrawDataCache.Add(MartialTechniqueSprites.TextileData(TechniqueSprite.YiSilk, previous, next,
                width, MartialTechniqueSprites.Loop((int)(time * 30f) + part * 2 + strand, 2), tint, flip));
            previous = next;
        }
    }
}
