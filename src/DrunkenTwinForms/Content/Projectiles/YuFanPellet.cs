using System.IO;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class YuFanPellet : ModProjectile
{
    private const int Lifetime = 48;

    private MartialAttack attack;
    private int age;
    private bool playedLaunch;

    public override string Texture => "DrunkenTwinForms/Assets/Wave";
    private int OwnerId => (int)Projectile.ai[0];
    private int TargetId => (int)Projectile.ai[1] - 1;
    private int Tier => (int)Projectile.ai[2];

    internal void Configure(MartialAttack cast) => attack = cast;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 440;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 18;
        Projectile.timeLeft = Lifetime;
        Projectile.friendly = false;
        Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.noEnchantmentVisuals = true;
    }

    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((byte)age);
        writer.Write(attack.Damage);
        writer.Write(attack.Knockback);
        writer.Write((byte)attack.Crit);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        int replicatedAge = reader.ReadByte();
        int damage = reader.ReadInt32();
        float knockback = reader.ReadSingle();
        int crit = reader.ReadByte();
        if (MartialCombatMath.Authority)
            return;

        age = replicatedAge;
        attack = new MartialAttack(damage, knockback, crit, Tier);
    }

    public override void AI()
    {
        if ((uint)OwnerId >= Main.maxPlayers || !MartialCombatMath.Available(Main.player[OwnerId]))
        {
            Projectile.Kill();
            return;
        }

        if (!Main.dedServ && !playedLaunch)
        {
            playedLaunch = true;
            SoundEngine.PlaySound(SoundID.Item12 with { Volume = .29f, Pitch = -.14f, MaxInstances = 2 }, Projectile.Center);
        }
        NPC target = (uint)TargetId < Main.maxNPCs ? Main.npc[TargetId] : null;
        if (target == null || !MartialCombatMath.CanAutoTarget(target)
            || !MartialCombatMath.Visible(Projectile.Center, target))
        {
            if (MartialCombatMath.Authority)
                target = MartialCombatMath.NearestEnemy(Projectile.Center, 420f, Projectile.Center);
            if (target == null)
            {
                if (age >= Lifetime)
                    Projectile.Kill();
                return;
            }

            if (MartialCombatMath.Authority)
            {
                Projectile.ai[1] = target.whoAmI + 1;
                Projectile.netUpdate = true;
            }
        }

        Vector2 desired = (target.Center - Projectile.Center).SafeNormalize(Projectile.velocity) * 14f;
        Vector2 current = Projectile.velocity.SafeNormalize(desired);
        Projectile.velocity = Vector2.Lerp(current, desired.SafeNormalize(current), .12f)
            .SafeNormalize(desired) * 14f;
        Vector2 start = Projectile.Center;
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 displacement = Collision.TileCollision(Projectile.position, direction * 14f,
            Projectile.width, Projectile.height, fallThrough: true);
        Vector2 end = start + displacement;
        if (MartialCombatMath.Authority && MartialCombatMath.Along(start, end, 22f, target.Hitbox)
            && MartialCombatMath.Strike(Main.player[OwnerId], target, start, attack, .52f, .2f,
                ballistic: true))
        {
            Projectile.Kill();
            return;
        }

        Projectile.Center = end;
        age++;
        if (Vector2.DistanceSquared(displacement, direction * 14f) > .25f || age >= Lifetime)
        {
            Projectile.Kill();
            return;
        }

        if (!Main.dedServ)
            Animate(direction);
    }

    private void Animate(Vector2 direction)
    {
        Lighting.AddLight(Projectile.Center, YuFanVisuals.Glow.ToVector3() * .22f);
        if (age % 3 != 0)
            return;
        Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.Cloud, -direction * 1.3f,
            50, YuFanVisuals.Glow, .62f);
        dust.noGravity = true;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 side = direction.RotatedBy(MathHelper.PiOver2) * 5f;
        DustArt.Line(Projectile.Center - direction * 15f - side, Projectile.Center + direction * 9f,
            YuFanVisuals.Glow * .76f, 3.8f);
        DustArt.Line(Projectile.Center - direction * 15f + side, Projectile.Center + direction * 9f,
            Microsoft.Xna.Framework.Color.White * .82f, 1.8f);
        return false;
    }
}
