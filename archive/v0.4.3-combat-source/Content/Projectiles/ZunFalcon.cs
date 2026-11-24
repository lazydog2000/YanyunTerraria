using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class ZunFalcon : ModProjectile
{
    public override string Texture => "DrunkenTwinForms/Assets/Falcon";

    public override void SetDefaults()
    {
        Projectile.width = 18;
        Projectile.height = 16;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.MeleeNoSpeed;
        Projectile.penetrate = 1;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = 36;
    }

    public override void AI()
    {
        if (!ZunWave.OwnerAlive(Projectile))
        {
            Projectile.Kill();
            return;
        }

        int index = (int)Projectile.ai[0] - 1;
        if (index >= 0 && index < Main.maxNPCs && CanSeek(Main.npc[index]))
        {
            Vector2 direction = (Main.npc[index].Center - Projectile.Center).SafeNormalize(Projectile.velocity);
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, direction * 10.8f, 0.24f);
        }

        Projectile.rotation = Projectile.velocity.ToRotation();
        if (++Projectile.frameCounter >= 4)
        {
            Projectile.frame = (Projectile.frame + 1) % 4;
            Projectile.frameCounter = 0;
        }
    }

    internal static bool IsCombatTarget(NPC npc) => npc.type == NPCID.TargetDummy
        || (!npc.friendly && !npc.dontTakeDamage && !npc.immortal);

    internal static bool CanSeek(NPC npc) => npc != null && npc.active && IsCombatTarget(npc);

    public override bool? Colliding(Rectangle projectileHitbox, Rectangle targetHitbox) =>
        projectileHitbox.Intersects(targetHitbox) && Collision.CanHitLine(Projectile.Center, 1, 1,
            targetHitbox.TopLeft(), targetHitbox.Width, targetHitbox.Height);

    public override bool PreDraw(ref Color lightColor)
    {
        ZunCombatArt.DrawFalcon(Projectile);
        return false;
    }
}
