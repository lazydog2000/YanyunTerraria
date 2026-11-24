using System;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

// Texture frames have a two-screen-pixel grid, like the inventory and player sprites.
public sealed class ZunCombatArt : ModSystem
{
    internal const int ParticleFrameSize = 32;
    private const float ScimitarCombatScale = .85f;
    private static Asset<Texture2D> fist, boot, dao, gourd, slash, falcon, wave, tiger, particles, scimitar;
    private static readonly Color Gold = new(255, 204, 132);
    private static readonly Color Jade = new(160, 231, 211);

    public override void Load()
    {
        if (Main.dedServ) return;
        Asset<Texture2D> Art(string path) => Mod.Assets.Request<Texture2D>(path);
        fist = Art("Content/Projectiles/KnuckleJab");
        slash = Art("Content/Projectiles/CrescentSlash");
        boot = Art("Assets/Boot");
        dao = Art("Assets/Dao");
        gourd = Art("Assets/WineGourd");
        falcon = Art("Assets/Falcon");
        wave = Art("Assets/Wave");
        tiger = Art("Assets/TigerPunch");
        particles = Art("Assets/TigerPunchParticles");
    }

    public override void PostSetupContent()
    {
        if (Main.dedServ)
            return;

        Main.instance.LoadItem(ItemID.DyeTradersScimitar);
        scimitar = TextureAssets.Item[ItemID.DyeTradersScimitar];
    }

    public override void Unload() => fist = boot = dao = gourd = slash = falcon = wave = tiger = particles = scimitar = null;

    internal static void DrawBladePair(Player player, float largeAngle, float smallAngle, Color light,
        float fade, int largeSparkleAge, int smallSparkleAge, bool diving, Vector2 dashDirection)
    {
        if (Main.dedServ || scimitar == null)
            return;

        float gravity = player.gravDir;
        Vector2 largeHand = player.RotatedRelativePoint(player.GetFrontHandPosition(
            Player.CompositeArmStretchAmount.Full, gravity * largeAngle - MathHelper.PiOver2));
        Vector2 smallHand = player.RotatedRelativePoint(player.GetBackHandPosition(
            Player.CompositeArmStretchAmount.ThreeQuarters, gravity * smallAngle - MathHelper.PiOver2));

        SpriteEffects effects = (Facing(player.direction) < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None)
            | (gravity < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None);
        DrawHeldScimitar(largeHand, largeAngle, 1.12f * ScimitarCombatScale,
            Color.Lerp(light, Color.White, .42f) * fade, effects);
        DrawHeldScimitar(smallHand, smallAngle, .82f * ScimitarCombatScale,
            Color.Lerp(light, Jade, .48f) * fade, effects);

        if (largeSparkleAge is >= 0 and < 7)
        {
            Vector2 tip = largeHand + largeAngle.ToRotationVector2() * (27f * ScimitarCombatScale);
            PixelFxArt.Draw(PixelFxCue.HitSpark, tip, largeSparkleAge / 7f,
                .78f * ScimitarCombatScale, largeAngle, Color.Lerp(Gold, Color.White, .4f) * fade);
        }

        if (smallSparkleAge is >= 0 and < 7)
        {
            Vector2 tip = smallHand + smallAngle.ToRotationVector2() * (20f * ScimitarCombatScale);
            PixelFxArt.Draw(PixelFxCue.HitSpark, tip, smallSparkleAge / 7f,
                .58f * ScimitarCombatScale, smallAngle, Color.Lerp(Gold, Color.White, .4f) * fade);
        }

        if (diving)
        {
            Vector2 direction = dashDirection.SafeNormalize(Vector2.UnitX);
            float pulse = (Main.GameUpdateCount % 16UL) / 16f;
            PixelFxArt.Draw(PixelFxCue.IceLance, player.Center - direction * 24f,
                pulse, .68f, direction.ToRotation(), Color.Lerp(Gold, Color.White, .25f) * fade);
        }
    }

    internal static void DrawInventoryBladePair(SpriteBatch spriteBatch, Texture2D texture,
        Vector2 position, Color color, float scale)
    {
        SpriteEffects effects = SpriteEffects.None;
        float largeAngle = -MathHelper.PiOver4;
        float smallAngle = MathHelper.Pi + MathHelper.PiOver4;
        Vector2 largePosition = position + new Vector2(-3f, 2f) * scale;
        Vector2 smallPosition = position + new Vector2(4f, -3f) * scale;
        DrawSpriteBatchScimitar(spriteBatch, texture, smallPosition, smallAngle, .55f * scale,
            Color.Lerp(color, Jade, .24f), effects);
        DrawSpriteBatchScimitar(spriteBatch, texture, largePosition, largeAngle, .82f * scale,
            color, effects);
    }

    private static void DrawHeldScimitar(Vector2 position, float angle, float scale,
        Color color, SpriteEffects effects)
    {
        if (scimitar == null || Main.dedServ)
            return;

        Texture2D texture = scimitar.Value;
        Vector2 origin = ScimitarHandle(texture, effects);
        Vector2 axis = SpriteAxis(effects);
        float rotation = angle - axis.ToRotation();
        Main.EntitySpriteDraw(texture, position - Main.screenPosition, null, color,
            rotation, origin, scale, effects, 0f);
    }

    private static void DrawSpriteBatchScimitar(SpriteBatch spriteBatch, Texture2D texture,
        Vector2 position, float angle, float scale, Color color, SpriteEffects effects)
    {
        Vector2 origin = ScimitarHandle(texture, effects);
        float rotation = angle - SpriteAxis(effects).ToRotation();
        spriteBatch.Draw(texture, position, null, color, rotation, origin, scale, effects, 0f);
    }

    private static Vector2 ScimitarHandle(Texture2D texture, SpriteEffects effects)
    {
        Vector2 origin = new(texture.Width * .18f, texture.Height * .82f);
        if ((effects & SpriteEffects.FlipHorizontally) != 0)
            origin.X = texture.Width - origin.X;
        if ((effects & SpriteEffects.FlipVertically) != 0)
            origin.Y = texture.Height - origin.Y;
        return origin;
    }

    private static Vector2 SpriteAxis(SpriteEffects effects)
    {
        Vector2 axis = new(1f, -1f);
        if ((effects & SpriteEffects.FlipHorizontally) != 0)
            axis.X = -axis.X;
        if ((effects & SpriteEffects.FlipVertically) != 0)
            axis.Y = -axis.Y;
        return axis;
    }

    private static int Facing(int direction) => direction < 0 ? -1 : 1;

    public static void Draw(Player player, ZunMove move, int tick, int duration, int variant,
        float angle, int punchAge, Vector2 punchOrigin, bool blades, float tigerScale = 0f)
    {
        if (Main.dedServ || fist == null) return;
        int side = MathF.Cos(angle) >= 0f ? 1 : -1;
        float gravity = player.gravDir;
        var hand = player.MountedCenter - Vector2.UnitY * (3f * gravity);
        var forward = angle.ToRotationVector2();
        float time = Math.Clamp(tick / (float)Math.Max(1, duration), 0f, 1f);
        var light = Lighting.GetColor((int)hand.X / 16, (int)hand.Y / 16);
        var glow = Color.Lerp(light, Gold, 0.80f);
        var steel = Color.Lerp(light, Jade, 0.40f);
        var mirror = (side < 0) != (gravity < 0) ? SpriteEffects.FlipVertically : SpriteEffects.None;

        void DrawAt(Asset<Texture2D> sprite, Vector2 pos, Vector2 origin, float rotation,
            Color tint, float size, SpriteEffects fx) => Main.EntitySpriteDraw(sprite.Value,
                pos - Main.screenPosition, null, tint, rotation, origin, size, fx);
        void Arc(Vector2 pos, float a, float size, Color color)
            => DrawAt(slash, pos, new Vector2(slash.Value.Width, slash.Value.Height) * .5f, a, color, size, mirror);
        void Knife(Vector2 pos, float a, Color color, float size = .85f)
            => DrawAt(dao, pos, new Vector2(10, 16), a, color, size, mirror);
        void Punch(Vector2 pos, float a, Color color, float size = 1f)
            => DrawAt(fist, pos, new Vector2(8, 12), a, color, size, mirror);
        void Kick(Vector2 pos, float a, Color color)
            => DrawAt(boot, pos, new Vector2(4, 8), a, color, 1f, mirror);

        float swing = MathF.Sin(time * MathF.PI);
        float flick = MathF.Abs(MathF.Sin(tick * .29f));
        switch (move)
        {
            case ZunMove.Drink:
            case ZunMove.QuickDrink:
                var mouth = hand + new Vector2(side * (8 + 3 * swing), -8 * gravity);
                DrawAt(gourd, mouth, new Vector2(12, 3), -side * gravity * (1.58f + .52f * swing),
                    Color.Lerp(light, Gold, .40f), .78f, SpriteEffects.None);
                break;
            case ZunMove.Parry:
                if (blades)
                    Punch(hand + forward * 9, angle - .55f * side, steel, .88f);
                if (time < .65f) Arc(hand, angle, 1.08f, Jade * (.55f * (1 - time)));
                break;
            case ZunMove.LieDown:
                Kick(player.Center + new Vector2(5 * side, 7 * gravity), angle - .18f * side, light);
                DrawAt(gourd, player.Center + new Vector2(-9 * side, 6 * gravity), new Vector2(11, 18),
                    side * 1.20f, glow, .58f, SpriteEffects.None);
                break;
            case ZunMove.FloorKicks:
            case ZunMove.Kicks:
            case ZunMove.DrunkKicks:
                var foot = player.Center + new Vector2(0, gravity * (move == ZunMove.FloorKicks ? 10 : 4));
                Kick(foot + forward * (12 + 13 * flick), angle - .26f * side * flick, light);
                if (move != ZunMove.Kicks) Kick(foot + forward * (23 - 12*flick), angle + .19f * side, glow * .68f);
                break;
            case ZunMove.Point:
                if (swing > .4f)
                    DrawAt(wave, hand + forward * (31 + swing * 12), new Vector2(17, 39),
                        angle, Gold * swing, .42f, mirror);
                break;
            case ZunMove.FistLight:
            case ZunMove.DrunkLight:
            case ZunMove.Shoulder:
            case ZunMove.DrunkShoulder:
            case ZunMove.Dragon:
                float beat = move == ZunMove.Dragon ? flick : swing;
                float tilt = angle + ((variant & 1) == 0 ? -.16f : .18f) * side;
                if (move is ZunMove.Dragon or ZunMove.DrunkLight or ZunMove.DrunkShoulder)
                {
                    if (beat > .58f) Arc(hand + forward * 8, tilt, move == ZunMove.Dragon ? 1.45f : .72f, Gold * (.52f * beat));
                }
                break;
            default:
                bool flurry = move is ZunMove.BladeHeavy or ZunMove.DrunkBladeHeavy or ZunMove.Finisher;
                float phase = flurry ? MathF.Sin(tick * (move == ZunMove.DrunkBladeHeavy ? .62f : .45f)) : 2 * time - 1;
                float sweep = move is ZunMove.Rush or ZunMove.Advance ? .18f : 1.08f;
                float rotation = angle + side * (variant % 2 == 0 ? 1 : -1) * phase * sweep;
                if (move == ZunMove.Rise) rotation = angle + (1.15f - 2.4f * time) * side * gravity;
                if (move == ZunMove.Slam) rotation = angle + (.38f + .94f * time) * side * gravity;
                Color edge = move == ZunMove.Finisher ? Gold : Jade;
                Knife(hand + new Vector2(-4*side, -3*gravity), angle - side*phase*.75f, steel * .8f, .74f);
                if (flurry || swing > .55f)
                    Arc(hand, rotation, move == ZunMove.Finisher ? 1.95f : 1.54f, edge * (.27f + .38f * swing));
                Knife(hand + forward * (7 + 5*swing), rotation, steel);
                break;
        }

        int remainingActionTicks = Math.Max(1, duration - tick + punchAge);
        int tigerDuration = Math.Min(move == ZunMove.Dragon ? 13 : 10, remainingActionTicks);
        bool empoweredTigerPunch = move == ZunMove.DrunkLight && tigerScale > 0f;
        int punchStep = Math.Clamp(variant, 0, 2);
        if (particles != null && punchAge >= 0 && punchAge <= (empoweredTigerPunch ? 6 : 5)
            && move is ZunMove.FistLight or ZunMove.DrunkLight)
        {
            float sparkProgress = empoweredTigerPunch ? punchAge / 7f : punchAge / 5f;
            float sparkScale = empoweredTigerPunch
                ? .72f + punchStep * .24f
                : .29f + punchStep * .045f;
            Vector2 sparkPosition = punchOrigin + forward * (empoweredTigerPunch ? 19f : 17f)
                - Vector2.UnitY * (2f * gravity);
            Color sparkColor = empoweredTigerPunch
                ? Color.Lerp(Gold, Color.White, .68f) * .98f
                : Color.Lerp(light, Color.White, .55f) * .76f;
            PixelFxArt.Draw(PixelFxCue.HitSpark, sparkPosition, sparkProgress, sparkScale,
                angle, sparkColor);
        }

        if (tiger != null && (move is ZunMove.FistLight or ZunMove.DrunkLight or ZunMove.Dragon)
            && punchAge >= 0 && punchAge < tigerDuration)
        {
            float progress = tigerDuration > 1 ? punchAge / (float)(tigerDuration - 1) : 1f;
            float opacity = 0.88f * (1f - Math.Clamp((progress - 0.28f) / 0.72f, 0f, 1f));
            if (empoweredTigerPunch)
                opacity = .96f - .10f * progress;
            (float tigerAngle, SpriteEffects tigerEffects) = TigerPose(angle, side < 0, gravity < 0f);

            float tigerSize = tigerScale > 0f ? tigerScale : move == ZunMove.Dragon ? .78f : .72f;
            float reach = 22f + 24f * progress;
            if (empoweredTigerPunch)
                reach += (tigerSize - .72f) * 18f;
            Vector2 tigerPosition = punchOrigin + forward * reach - Vector2.UnitY * (2f * gravity);
            Vector2 up = new Vector2(-forward.Y, forward.X) * (-side * gravity);
            Color tigerLight = Lighting.GetColor((int)tigerPosition.X / 16, (int)tigerPosition.Y / 16);
            Color particleColor = empoweredTigerPunch
                ? Color.Lerp(Color.White, Gold, .24f)
                : Color.Lerp(tigerLight, Gold, 0.86f);

            if (particles != null)
            {
                DrawTigerParticle(2, tigerPosition - forward * (22f + 5f * progress), tigerAngle,
                    particleColor * (opacity * (empoweredTigerPunch ? .84f : .52f)),
                    empoweredTigerPunch ? 1.00f + punchStep * .10f : .64f, tigerEffects);
            }

            if (empoweredTigerPunch)
                DrawTigerHead(tigerPosition, tigerAngle, Gold * (opacity * .36f), tigerSize * 1.08f, tigerEffects);
            Color headColor = empoweredTigerPunch
                ? Color.Lerp(Gold, Color.White, .28f)
                : Color.Lerp(tigerLight, Gold, .82f);
            DrawTigerHead(tigerPosition, tigerAngle, headColor * opacity, tigerSize, tigerEffects);

            if (particles != null)
            {
                float flashOpacity = empoweredTigerPunch
                    ? .96f * Math.Clamp(1f - progress / .78f, 0f, 1f)
                    : .72f * Math.Clamp(1f - progress / 0.34f, 0f, 1f);
                if (flashOpacity > 0f)
                {
                    Color flashColor = (empoweredTigerPunch
                        ? Color.Lerp(Color.White, Gold, .16f)
                        : Color.Lerp(tigerLight, Color.White, 0.72f)) * flashOpacity;
                    Vector2 mainFlash = punchOrigin + up * 3f;
                    Vector2 offsetFlash = punchOrigin + forward * 9f - up * 7f;
                    DrawTigerParticle(0, mainFlash, tigerAngle, flashColor,
                        empoweredTigerPunch ? .62f + punchStep * .08f : .32f, tigerEffects);
                    DrawTigerParticle(0, offsetFlash, tigerAngle, flashColor * 0.68f,
                        empoweredTigerPunch ? .46f + punchStep * .06f : .23f, tigerEffects);
                }

                float sparkOpacity = opacity * (empoweredTigerPunch ? .94f : .68f);
                Vector2 upperSpark = tigerPosition + forward * (20f + 11f * progress) + up * (13f + 7f * progress);
                Vector2 lowerSpark = tigerPosition + forward * (18f + 14f * progress) - up * (12f + 8f * progress);
                Vector2 leadingEmber = tigerPosition + forward * (29f + 13f * progress);
                float sparkSize = empoweredTigerPunch ? .58f + punchStep * .11f : .33f;
                DrawTigerParticle(1, upperSpark, tigerAngle, particleColor * sparkOpacity,
                    sparkSize, tigerEffects);
                DrawTigerParticle(1, lowerSpark, tigerAngle, particleColor * sparkOpacity,
                    empoweredTigerPunch ? sparkSize * .91f : .30f, tigerEffects);
                DrawTigerParticle(3, leadingEmber, tigerAngle,
                    particleColor * (sparkOpacity * (empoweredTigerPunch ? .92f : .86f)),
                    empoweredTigerPunch ? .78f + punchStep * .10f : .42f, tigerEffects);
            }
        }
    }

    private static (float Rotation, SpriteEffects Effects) TigerPose(float angle, bool left, bool inverted)
    {
        SpriteEffects effects = inverted ? SpriteEffects.FlipVertically : SpriteEffects.None;
        return left ? (angle - MathHelper.Pi, effects | SpriteEffects.FlipHorizontally) : (angle, effects);
    }

    private static void DrawTigerHead(Vector2 position, float rotation, Color color, float scale, SpriteEffects effects)
    {
        Texture2D texture = tiger.Value;
        Main.EntitySpriteDraw(texture, position - Main.screenPosition, null, color, rotation,
            new Vector2(texture.Width, texture.Height) * .5f, scale, effects);
    }

    internal static void DrawTigerRelease(Vector2 fistPosition, Vector2 direction, int age)
    {
        if (age is < 0 or > 5)
            return;

        float fade = .98f * (1f - age / 7f);
        float angle = direction.ToRotation();
        PixelFxArt.Draw(PixelFxCue.HitSpark, fistPosition + direction * 14f,
            age / 6f, 1.08f, angle, Color.Lerp(Color.White, Gold, .24f) * fade);
        DrawTigerParticle(0, fistPosition + direction * 4f, angle, Color.White * fade,
            1.02f + age * .035f, SpriteEffects.None);
        DrawTigerParticle(2, fistPosition - direction * 9f, angle, Gold * (.96f * fade),
            1.02f + age * .035f, SpriteEffects.None);
    }

    internal static void DrawFlyingTiger(Vector2 position, Vector2 direction, float scale, float distance,
        float range, bool inverted)
    {
        if (Main.dedServ || tiger == null)
            return;

        (float angle, SpriteEffects effects) = TigerPose(direction.ToRotation(), direction.X < 0f, inverted);
        float opacity = Math.Clamp((range - distance) / 39f, .24f, 1f);
        float windPhase = (float)(Main.GameUpdateCount % 48UL) / 48f;
        PixelFxArt.Draw(PixelFxCue.IceLance, position - direction * 31f, windPhase,
            .72f, direction.ToRotation(), Color.Lerp(Gold, Color.White, .24f) * (.88f * opacity));
        if (distance > 14f)
        {
            DrawTigerHead(position - direction * Math.Min(distance, 24f), angle,
                Color.Lerp(Gold, Color.White, .22f) * (opacity * .42f), scale, effects);
            DrawTigerParticle(2, position - direction * Math.Min(distance, 35f), direction.ToRotation(),
                Color.Lerp(Gold, Color.White, .18f) * (opacity * .90f), 1.25f, SpriteEffects.None);
        }
        DrawTigerHead(position, angle, Color.Lerp(Gold, Color.White, .28f) * opacity, scale, effects);
    }

    internal static void DrawTigerParticle(int frame, Vector2 position, float rotation,
        Color color, float scale, SpriteEffects effects)
    {
        if (Main.dedServ || particles == null)
            return;

        Texture2D texture = particles.Value;
        var source = new Rectangle(frame % 2 * ParticleFrameSize, frame / 2 * ParticleFrameSize,
            ParticleFrameSize, ParticleFrameSize);
        Main.EntitySpriteDraw(texture, position - Main.screenPosition, source, color, rotation,
            new Vector2(ParticleFrameSize * 0.5f), scale, effects, 0f);
    }

    public static void DrawFalcon(Projectile p, float distance, float range)
    {
        if (Main.dedServ || falcon == null) return;
        var texture = falcon.Value;
        int frameWidth = texture.Width / 4;
        int frame = (int)((Main.GameUpdateCount / 4 + (uint)p.identity) % 4);
        bool left = p.velocity.X < 0;
        float tilt = Math.Clamp(MathF.Atan2(p.velocity.Y, Math.Abs(p.velocity.X)) * .55f, -.85f, .85f);
        float featherProgress = range > 0f ? Math.Clamp(distance / range, 0f, 1f) : 0f;
        Vector2 direction = p.velocity.SafeNormalize(Vector2.UnitX);
        PixelFxArt.Draw(PixelFxCue.FeatherBurst, p.Center - direction * 10f, featherProgress,
            .40f, direction.ToRotation(), new Color(255, 231, 180) * .32f);
        var rect = new Rectangle(frame * frameWidth, 0, frameWidth, texture.Height);
        Main.EntitySpriteDraw(texture, p.Center - Main.screenPosition, rect,
            Color.Lerp(Lighting.GetColor(p.Center.ToTileCoordinates()), Gold, .54f), left ? -tilt : tilt,
            new Vector2(frameWidth/2f, texture.Height/2f), .8f, left ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
    }

    public static void DrawWave(Projectile p)
    {
        if (Main.dedServ || wave == null) return;
        var texture = wave.Value;
        var origin = new Vector2(texture.Width / 2f, texture.Height / 2f);
        var direction = p.velocity.SafeNormalize(Vector2.UnitX);
        float opacity = Math.Clamp(p.timeLeft / 6f, 0f, 1f);
        var position = p.Center - Main.screenPosition;
        Main.EntitySpriteDraw(texture, position-direction*9, null, Jade * (.36f*opacity),
            direction.ToRotation(), origin, .80f*p.scale, SpriteEffects.None);
        Main.EntitySpriteDraw(texture, position, null, Color.White * opacity, direction.ToRotation(),
            origin, .93f*p.scale, SpriteEffects.None);
    }
}
