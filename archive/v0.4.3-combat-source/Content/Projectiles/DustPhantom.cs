using System;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class DustPhantom : ModProjectile
{
    public override string Texture => "DrunkenTwinForms/Assets/DustCanopy";
    public int OwnerId => (int)Projectile.ai[0];
    private int age;

    public override void SetDefaults()
    {
        Projectile.width = 42;
        Projectile.height = 42;
        Projectile.timeLeft = 580;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
    }

    public override bool ShouldUpdatePosition() => false;

    internal void MoveTo(Vector2 center)
    {
        Projectile.Center = center;
        Projectile.netUpdate = true;
    }

    public override void AI()
    {
        age++;
        if ((uint)OwnerId >= Main.maxPlayers || !Main.player[OwnerId].active || Main.player[OwnerId].dead
            || (DustCombatMath.Authority && (Projectile.owner != Main.myPlayer || age > Projectile.ai[1]
                || !DustCombatMath.OpenBox(Projectile.Center - new Vector2(7f), 14, 14))))
        {
            Projectile.Kill();
            return;
        }
        if (Main.dedServ)
            return;
        if (age == 1)
            SoundEngine.PlaySound(SoundID.Item29 with { Volume = .46f, Pitch = .65f }, Projectile.Center);
        Lighting.AddLight(Projectile.Center, .13f, .3f, .24f);
        if (age % 9 == 0)
        {
            var dust = Dust.NewDustPerfect(Projectile.Center + new Vector2(0, 15), DustID.Cloud,
                new Vector2(0, -.75f), 145, DustArt.Jade, .75f);
            dust.noGravity = true;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        var texture = TextureAssets.Projectile[Type].Value;
        float angle = age * .024f;
        float beat = .88f + .12f * MathF.Sin(age * .09f);
        DustArt.Ring(Projectile.Center, 31f, 14, DustArt.Jade * (.71f * beat), 1.8f, angle);
        DustArt.Sprite(texture, Projectile.Center, angle, .86f, DustArt.Jade * (.7f * beat));
        DustArt.Line(Projectile.Center - new Vector2(3, 0), Projectile.Center + new Vector2(3, 0), DustArt.Gold, 2);
        DustArt.Line(Projectile.Center - new Vector2(0, 3), Projectile.Center + new Vector2(0, 3), DustArt.Gold, 2);
        return false;
    }
}
