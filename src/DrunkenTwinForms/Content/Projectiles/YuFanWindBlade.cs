using System;
using System.IO;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class YuFanWindBlade : ModProjectile
{
    private const int Lifetime = 44;

    private readonly System.Collections.Generic.HashSet<int> struck = new();
    private MartialAttack attack;
    private int age;

    public override string Texture => "DrunkenTwinForms/Assets/Wave";
    private int OwnerId => (int)Projectile.ai[0];
    private int TargetId => (int)Projectile.ai[1] - 1;
    private int Tier => (int)Projectile.ai[2];
    private bool Homing => Tier >= DustTempering.HardmodeTier;

    internal void Configure(MartialAttack cast) => attack = cast;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 560;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 20;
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

        if (Homing)
            Guide();

        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 start = Projectile.Center;
        Vector2 desired = direction * (Homing ? 18f : 21f);
        Vector2 safe = Collision.TileCollision(Projectile.position, desired, Projectile.width, Projectile.height,
            fallThrough: true);
        Vector2 end = start + safe;
        if (MartialCombatMath.Authority && safe.LengthSquared() > .01f)
            StrikeAlong(Main.player[OwnerId], start, end);

        if (!Projectile.active)
            return;

        Projectile.Center = end;
        age++;
        if (Vector2.DistanceSquared(safe, desired) > .25f || age >= Lifetime)
        {
            Projectile.Kill();
            return;
        }

        if (!Main.dedServ)
            Animate(direction);
    }

    private void Guide()
    {
        NPC target = (uint)TargetId < Main.maxNPCs ? Main.npc[TargetId] : null;
        if (target == null || !MartialCombatMath.CanAutoTarget(target)
            || !MartialCombatMath.Visible(Projectile.Center, target))
        {
            if (!MartialCombatMath.Authority || age % 7 != 0)
                return;
            target = MartialCombatMath.NearestEnemy(Projectile.Center, 500f, Projectile.Center);
            int nextId = target?.whoAmI ?? -1;
            if (nextId + 1 != (int)Projectile.ai[1])
            {
                Projectile.ai[1] = nextId + 1;
                Projectile.netUpdate = true;
            }
        }

        if (target == null)
            return;

        Vector2 desired = (target.Center - Projectile.Center).SafeNormalize(Projectile.velocity);
        Vector2 current = Projectile.velocity.SafeNormalize(desired);
        Vector2 steered = Vector2.Lerp(current, desired, .105f).SafeNormalize(desired);
        Projectile.velocity = steered * 18f;
    }

    private void StrikeAlong(Player owner, Vector2 start, Vector2 end)
    {
        MartialHitPath path = MartialHitPath.Line(start, end, 26f);
        path.CutTiles();
        foreach (NPC npc in Main.ActiveNPCs)
        {
            int rootId = MartialCombatMath.Root(npc).whoAmI;
            if (struck.Contains(rootId) || !MartialCombatMath.CanStrike(npc)
                || !path.Intersects(npc.Hitbox)
                || !MartialCombatMath.Visible(start, npc))
                continue;

            if (!MartialCombatMath.Strike(owner, npc, start, attack, .62f, .1f, ballistic: true))
                continue;
            struck.Add(rootId);
            YuLinks.ApplyBone(npc, Tier);
            Projectile.Kill();
            return;
        }
    }

    private void Animate(Vector2 direction)
    {
        Color color = YuFanVisuals.Glow;
        Lighting.AddLight(Projectile.Center, color.ToVector3() * .3f);
        if (age % 3 != 0)
            return;

        Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.Cloud,
            -direction * 1.1f + direction.RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-.75f, .75f),
            50, color, .7f);
        dust.noGravity = true;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 back = Projectile.Center - direction * 22f;
        Vector2 wing = direction.RotatedBy(MathHelper.PiOver2) * (4f + MathF.Sin(age * .35f) * 2f);
        DustArt.Line(back - wing, Projectile.Center, YuFanVisuals.Glow * .7f, 4f);
        DustArt.Line(back + wing, Projectile.Center, Color.Lerp(YuFanVisuals.Glow, Color.White, .48f), 2.1f);
        return false;
    }
}
