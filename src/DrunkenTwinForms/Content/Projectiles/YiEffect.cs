using System;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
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
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 center = Projectile.Center;
        float time = Math.Clamp(age / (float)Duration, 0f, 1f);
        float opacity = 1f - time;
        switch (Kind)
        {
            case YiEffectKind.WindBurst:
            case YiEffectKind.DrumBurst:
                DrawBurst(center, time, opacity, Kind == YiEffectKind.DrumBurst);
                break;
            case YiEffectKind.FanThrow:
                MartialTechniqueSprites.Draw(TechniqueSprite.YiFanSpin, center + Projectile.velocity * (Radius * time),
                    time, new Vector2(54f), Projectile.velocity.ToRotation(), Color.White * (.56f + .30f * opacity));
                break;
            case YiEffectKind.FanDash:
                MartialTechniqueSprites.Draw(TechniqueSprite.YiWind, center + Projectile.velocity * Radius,
                    time, new Vector2(Radius * (64f / 54f), 30f), Projectile.velocity.ToRotation(),
                    Color.White * (opacity * .66f), new Vector2(46f / 64f, .5f));
                break;
            case YiEffectKind.Ribbon:
                MartialTechniqueSprites.Whip(center, center + Projectile.velocity * (Radius * Math.Min(1f, time * 3.8f)),
                    70f, time, opacity);
                break;
        }
        return false;
    }

    private void DrawBurst(Vector2 center, float time, float opacity, bool drum)
    {
        float radius = MathHelper.Lerp(Radius * .16f, Radius, 1f - MathF.Pow(1f - time, 2.4f));
        MartialTechniqueSprites.Pulse(drum ? TechniqueSprite.YiDrumRing : TechniqueSprite.YiWindRing,
            center, radius, time, Math.Min(1f, opacity * 1.5f));
    }
}
