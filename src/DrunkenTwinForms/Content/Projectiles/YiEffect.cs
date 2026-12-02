using System;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

internal enum YiEffectKind : byte
{
    WindBurst, FanThrow, FanDash, Ribbon, DrumBurst, RibbonSweep, DerivedDrumBurst, FlightDrumBurst, DerivedBeatCue
}

public sealed class YiEffect : ModProjectile
{
    private static readonly SoundStyle RibbonSound = new("DrunkenTwinForms/Assets/Sounds/YiRibbonSweep")
    {
        Volume = .60f, PitchVariance = .12f, MaxInstances = 4
    };
    private static readonly SoundStyle DerivedBeatSound = new("DrunkenTwinForms/Assets/Sounds/YiDerivedBeat")
    {
        Volume = .70f, PitchVariance = .06f, MaxInstances = 4
    };
    private static readonly SoundStyle FlightBeatSound = new("DrunkenTwinForms/Assets/Sounds/YiFlightBeat")
    {
        Volume = .86f, PitchVariance = .04f, MaxInstances = 4
    };

    private int age;
    private YiEffectKind Kind => (YiEffectKind)(int)Projectile.ai[0];
    private float Radius => Projectile.ai[1];
    private bool IsDrumBurst => Kind is YiEffectKind.DrumBurst or YiEffectKind.DerivedDrumBurst or YiEffectKind.FlightDrumBurst;
    private int Duration => Kind switch
    {
        YiEffectKind.FanThrow => 8,
        YiEffectKind.Ribbon or YiEffectKind.RibbonSweep => 19,
        YiEffectKind.DerivedBeatCue => 6,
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
        if (Main.dedServ)
            return;

        if (IsDrumBurst)
            Lighting.AddLight(Projectile.Center, new Vector3(.95f, .66f, .13f) * (1f - age / (float)Duration));
        if (age != 1)
            return;

        SoundStyle? sound = Kind switch
        {
            YiEffectKind.RibbonSweep => RibbonSound,
            YiEffectKind.DerivedDrumBurst or YiEffectKind.DerivedBeatCue => DerivedBeatSound,
            YiEffectKind.FlightDrumBurst => FlightBeatSound,
            _ => null
        };
        if (sound is SoundStyle cue)
            SoundEngine.PlaySound(cue, Projectile.Center);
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
            case YiEffectKind.DerivedDrumBurst:
            case YiEffectKind.FlightDrumBurst:
                DrawBurst(center, time, opacity, IsDrumBurst);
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
            case YiEffectKind.RibbonSweep:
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
