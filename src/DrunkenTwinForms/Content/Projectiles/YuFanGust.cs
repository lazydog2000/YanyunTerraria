using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class YuFanGust : ModProjectile
{
    private const float Speed = 18f;
    private const float HalfWidth = 42f;
    private const float LaunchContactRadius = 12f;
    private const int Lifetime = 40;

    private readonly HashSet<int> struck = new();
    private MartialAttack attack;
    private Vector2 launchOrigin;
    private int age;

    public override string Texture => "DrunkenTwinForms/Assets/Wave";
    private int OwnerId => (int)Projectile.ai[0];
    private int Tier => (int)Projectile.ai[1];

    internal static int Spawn(IEntitySource source, Player owner, Vector2 position, Vector2 direction,
        MartialAttack attack)
    {
        int index = Projectile.NewProjectile(source, position, direction.SafeNormalize(Vector2.UnitX) * Speed,
            ModContent.ProjectileType<YuFanGust>(), 0, 0f, Main.myPlayer, owner.whoAmI, attack.Tier);
        if ((uint)index < Main.maxProjectiles && Main.projectile[index].ModProjectile is YuFanGust gust)
        {
            gust.attack = attack;
            gust.launchOrigin = owner.MountedCenter;
            Main.projectile[index].netUpdate = true;
            return index;
        }
        return -1;
    }

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 720;

    public override void SetDefaults()
    {
        // The tornado can sweep a wide area while its center follows the clear flight path.
        Projectile.width = Projectile.height = 14;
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

        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 start = Projectile.Center;
        Vector2 desired = direction * Speed;
        Vector2 safe = Collision.TileCollision(Projectile.position, desired,
            Projectile.width, Projectile.height, fallThrough: true);
        Vector2 end = start + safe;

        if (MartialCombatMath.Authority && (age == 0 || safe.LengthSquared() > .01f))
        {
            // The shot starts ahead of the fan visually. Its first hit check starts at the caster.
            bool firstStep = age == 0;
            StrikeAlong(Main.player[OwnerId], firstStep ? launchOrigin : start, end, firstStep);
        }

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

    private void StrikeAlong(Player owner, Vector2 start, Vector2 end, bool includeLaunchContact)
    {
        MartialHitPath path = MartialHitPath.Line(start, end, HalfWidth * 2f,
            includeLaunchContact ? LaunchContactRadius : 0f);
        path.CutTiles();
        foreach (NPC npc in Main.ActiveNPCs)
        {
            int rootId = MartialCombatMath.Root(npc).whoAmI;
            if (struck.Contains(rootId) || !MartialCombatMath.CanStrike(npc) || !path.Intersects(npc.Hitbox))
                continue;

            if (!MartialCombatMath.Visible(start, npc)
                || !MartialCombatMath.Strike(owner, npc, start, attack, .76f, .22f, ballistic: true))
                continue;
            struck.Add(rootId);
            YuLinks.ApplyBone(npc, Tier);
            AddHitParticles(npc.Center, Projectile.velocity);
        }
    }

    private void Animate(Vector2 direction)
    {
        Color color = YuFanVisuals.Glow;
        Lighting.AddLight(Projectile.Center, color.ToVector3() * .32f);
        if (age % 4 != 0)
            return;

        Vector2 perpendicular = direction.RotatedBy(MathHelper.PiOver2);
        Vector2 offset = perpendicular * Main.rand.NextFloat(-HalfWidth, HalfWidth);
        Dust dust = Dust.NewDustPerfect(Projectile.Center + offset, DustID.Cloud,
            -direction * Main.rand.NextFloat(.6f, 1.8f), 70, color, Main.rand.NextFloat(.62f, .88f));
        dust.noGravity = true;
    }

    private static void AddHitParticles(Vector2 center, Vector2 direction)
    {
        Vector2 perpendicular = direction.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
        for (int i = -1; i <= 1; i++)
        {
            Dust dust = Dust.NewDustPerfect(center + perpendicular * (i * 3f), DustID.Cloud,
                -direction.SafeNormalize(Vector2.UnitX) * 1.2f
                    + perpendicular * Main.rand.NextFloat(-1.1f, 1.1f), 35,
                YuFanVisuals.Glow, .70f);
            dust.noGravity = true;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        float fade = MathHelper.Clamp(Projectile.timeLeft / 6f, 0f, 1f);
        MartialTechniqueSprites.Draw(TechniqueSprite.YuVortex, Projectile.Center,
            MartialTechniqueSprites.Loop(age, 3), new Vector2(68f, 58f), direction.ToRotation(),
            Color.White * (fade * .82f));
        return false;
    }
}
