using System;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

internal enum YiEffectKind : byte { WindBurst, FanThrow, FanDash, Ribbon, DrumBurst }

public sealed class YiEffect : ModProjectile
{
    private int age;
    private YiEffectKind Kind => (YiEffectKind)(int)Projectile.ai[0];
    private float Radius => Projectile.ai[1];
    private int Duration => Kind switch
    {
        YiEffectKind.FanThrow => 8,
        YiEffectKind.Ribbon => 19,
        _ => 24
    };

    public override string Texture => "Terraria/Images/MagicPixel";
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1600;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 4;
        Projectile.timeLeft = 26;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    internal static void Spawn(IEntitySource source, Player player, YiEffectKind kind, Vector2 center,
        Vector2 direction, float radius) =>
        Projectile.NewProjectile(source, center, direction, ModContent.ProjectileType<YiEffect>(),
            0, 0f, Main.myPlayer, (int)kind, radius, player.whoAmI);

    public override void AI()
    {
        age++;
        if (age > Duration || MartialCombatMath.Authority && Projectile.owner != Main.myPlayer)
        {
            Projectile.Kill();
            return;
        }
        if (Main.dedServ || Kind != YiEffectKind.DrumBurst)
            return;

        Lighting.AddLight(Projectile.Center, new Vector3(.95f, .66f, .13f) * (1f - age / (float)Duration));
        if (age != 1)
            return;

        SoundEngine.PlaySound(SoundID.Item35 with { Pitch = -.35f, Volume = .59f, MaxInstances = 4 }, Projectile.Center);
        for (int i = 0; i < 20; i++)
        {
            Vector2 axis = Main.rand.NextVector2Unit();
            Dust spark = Dust.NewDustPerfect(Projectile.Center + axis * (Radius * .28f),
                DustID.GoldFlame, axis * Main.rand.NextFloat(3f, 8f), newColor: YiArt.Yellow, Scale: 1.05f);
            spark.noGravity = true;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 center = Projectile.Center - Main.screenPosition;
        float time = Math.Clamp(age / (float)Duration, 0f, 1f);
        float opacity = 1f - time;
        switch (Kind)
        {
            case YiEffectKind.WindBurst:
            case YiEffectKind.DrumBurst:
                DrawBurst(center, time, opacity, Kind == YiEffectKind.DrumBurst);
                break;
            case YiEffectKind.FanThrow:
                int type = ModContent.ItemType<YiFan>();
                Main.instance.LoadItem(type);
                var fan = TextureAssets.Item[type].Value;
                Main.EntitySpriteDraw(fan, center + Projectile.velocity * (Radius * time), null,
                    Color.Lerp(YiArt.Pale, Color.White, .7f) * opacity, age * .54f + Projectile.Center.X,
                    fan.Size() * .5f, .65f, Microsoft.Xna.Framework.Graphics.SpriteEffects.None);
                break;
            case YiEffectKind.FanDash:
                YiArt.Line(center, center + Projectile.velocity * Radius, YiArt.Jade * opacity * .55f, 7f);
                YiArt.Line(center, center + Projectile.velocity * Radius, YiArt.Pale * opacity, 2f);
                break;
            case YiEffectKind.Ribbon:
                DrawRibbon(center, Radius * Math.Min(1f, time * 3.8f), opacity);
                break;
        }
        return false;
    }

    private void DrawBurst(Vector2 center, float time, float opacity, bool drum)
    {
        float radius = MathHelper.Lerp(Radius * .16f, Radius, 1f - MathF.Pow(1f - time, 2.4f));
        Color outer = drum ? YiArt.Gold : YiArt.Jade;
        Color core = drum ? YiArt.Yellow : YiArt.Pale;
        YiArt.Ring(center, radius, outer * opacity * .43f, drum ? 15f : 9f);
        YiArt.Ring(center, radius, core * opacity, drum ? 4f : 2f);
        YiArt.Ring(center, radius * .72f, outer * opacity * .75f, 2f);
        if (!drum)
            return;
        for (int i = 0; i < 16; i++)
        {
            Vector2 axis = (i * MathHelper.TwoPi / 16f + .10f).ToRotationVector2();
            Vector2 spark = center + axis * radius * (i % 2 == 0 ? .86f : 1.02f);
            YiArt.Diamond(spark, axis, 3f + opacity * 6f, core * opacity);
        }
    }

    private void DrawRibbon(Vector2 center, float reach, float opacity)
    {
        Vector2 across = Projectile.velocity.RotatedBy(MathHelper.PiOver2);
        Vector2 previous = center;
        for (int i = 1; i <= 18; i++)
        {
            float portion = i / 18f;
            Vector2 point = center + Projectile.velocity * (reach * portion)
                + across * (MathF.Sin(portion * 8f - age * .34f) * MathF.Sin(portion * MathHelper.Pi) * 15f);
            float width = MathHelper.Lerp(8f, 2f, portion);
            YiArt.Line(previous, point, new Color(137, 46, 39) * opacity, width + 3f);
            YiArt.Line(previous, point, new Color(240, 115, 64) * opacity, width);
            YiArt.Line(previous, point, YiArt.Yellow * opacity * .72f, width * .27f);
            previous = point;
        }
    }
}
