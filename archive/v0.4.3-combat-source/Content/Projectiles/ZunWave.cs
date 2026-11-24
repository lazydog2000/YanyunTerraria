using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class ZunWave : ModProjectile
{
    public override string Texture => "DrunkenTwinForms/Assets/Wave";

    public override void SetDefaults()
    {
        Projectile.width = 36;
        Projectile.height = 28;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.MeleeNoSpeed;
        Projectile.penetrate = 2;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = 32;
    }

    public override void AI()
    {
        if (!OwnerAlive(Projectile))
        {
            Projectile.Kill();
            return;
        }

        int part = (int)Projectile.ai[1];
        float curl = (ZunMove)Projectile.ai[0] == ZunMove.Finisher ? 0.022f : 0.009f;
        Projectile.velocity = Projectile.velocity.RotatedBy((part & 1) == 0 ? curl : -curl);
        Projectile.rotation = Projectile.velocity.ToRotation();
    }

    internal static bool OwnerAlive(Projectile projectile) => projectile.owner >= 0 && projectile.owner < Main.maxPlayers
        && Main.player[projectile.owner].active && !Main.player[projectile.owner].dead;

    public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough, ref Vector2 hitboxCenterFrac)
    {
        width = 16;
        height = 14;
        fallThrough = true;
        return true;
    }

    public override bool? Colliding(Rectangle projectileHitbox, Rectangle targetHitbox) =>
        projectileHitbox.Intersects(targetHitbox) && Collision.CanHitLine(Projectile.Center, 1, 1,
            targetHitbox.TopLeft(), targetHitbox.Width, targetHitbox.Height);

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Projectile.owner == Main.myPlayer && damageDone > 0 && ZunFalcon.IsCombatTarget(target))
            ZunMarks.RecordEnhanced(target, Projectile.owner, damageDone);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        ZunCombatArt.DrawWave(Projectile);
        return false;
    }
}
