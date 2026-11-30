using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common.Growth;

public sealed class CombatMysticCue : ModProjectile
{
    internal const int FrameWidth = 160;
    internal const int FrameHeight = 78;
    private bool played;

    public override string Texture => Mod.Name + "/Assets/CombatMysticsFx";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 12;
        Projectile.penetrate = -1;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    internal static void Spawn(Player player, CombatMystic art, int phase, Vector2 center, int direction)
    {
        if (!MartialCombatMath.Authority)
            return;
        Projectile.NewProjectile(player.GetSource_Misc("CombatMystic"), center, Vector2.Zero,
            ModContent.ProjectileType<CombatMysticCue>(), 0, 0f, Main.myPlayer, (int)art, phase, direction);
    }

    public override void AI()
    {
        if (Main.dedServ || played || Projectile.ai[1] != 1)
            return;
        played = true;
        var sound = (CombatMystic)Projectile.ai[0] switch
        {
            CombatMystic.ToadLeap => SoundID.Item14,
            CombatMystic.VoidFinger => SoundID.Item1,
            CombatMystic.WineFlame => SoundID.Item34,
            CombatMystic.DrunkenMoon => SoundID.Item71,
            CombatMystic.LionRoar => SoundID.Item35,
            _ => SoundID.Item29
        };
        SoundEngine.PlaySound(sound with { Volume = .42f }, Projectile.Center);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        int row = (int)Projectile.ai[0] - 1;
        int phase = (int)Projectile.ai[1];
        if ((uint)row >= 6 || (uint)phase > 3 || (phase == 3 && row != (int)CombatMystic.WineFlame - 1))
            return false;
        var source = new Rectangle(phase * FrameWidth, row * FrameHeight, FrameWidth, FrameHeight);
        bool left = Projectile.ai[2] < 0;
        bool forward = phase != 3 && (CombatMystic)(row + 1)
            is CombatMystic.WineFlame or CombatMystic.DrunkenMoon or CombatMystic.LionRoar;
        float x = forward ? 18 : FrameWidth / 2f;
        float y = row == (int)CombatMystic.ToadLeap - 1 ? 56 : FrameHeight / 2f;
        Main.EntitySpriteDraw(TextureAssets.Projectile[Type].Value, Projectile.Center - Main.screenPosition, source,
            Color.White * MathHelper.Clamp(Projectile.timeLeft / 5f, 0f, 1f), 0f,
            new Vector2(left ? FrameWidth - x : x, y), 1f, left ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
        return false;
    }
}
