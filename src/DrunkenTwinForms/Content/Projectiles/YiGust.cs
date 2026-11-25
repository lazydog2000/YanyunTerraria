using System;
using System.Collections.Generic;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Buffs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class YiGust : ModProjectile
{
    private readonly HashSet<int> enemies = new();
    private readonly HashSet<int> players = new();
    private MartialAttack attack;
    private int age;
    private int OwnerId => (int)Projectile.ai[0];
    private float Reach => Projectile.ai[1];
    private bool Arc => Projectile.ai[2] > 0f;
    private Vector2 Heading => Projectile.velocity;
    private int Duration => Arc ? 27 : 15;
    private float Progress => Math.Clamp(age / (float)Duration, 0f, 1f);
    private float Width(float travel) => Arc ? 22f + travel * .41f : 27f + travel * .1f;

    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1600;
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 4;
        Projectile.timeLeft = 30;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
    }

    internal static void Spawn(IEntitySource source, Player player, Vector2 heading, float reach, MartialAttack attack)
    {
        int index = Projectile.NewProjectile(source, player.MountedCenter, heading, ModContent.ProjectileType<YiGust>(),
            0, 0f, Main.myPlayer, player.whoAmI, reach, attack.Dungeon ? 1f : 0f);
        if ((uint)index < Main.maxProjectiles && Main.projectile[index].ModProjectile is YiGust gust)
            gust.attack = attack;
    }

    public override void AI()
    {
        age++;
        if ((uint)OwnerId >= Main.maxPlayers || MartialCombatMath.Authority
            && (Projectile.owner != Main.myPlayer || attack.Damage <= 0))
        {
            Projectile.Kill();
            return;
        }
        Player owner = Main.player[OwnerId];
        if (!MartialCombatMath.Available(owner) || age > Duration)
        {
            Projectile.Kill();
            return;
        }
        if (!MartialCombatMath.Authority)
            return;

        float near = (age - 1) * Reach / Duration;
        float far = Progress * Reach;
        Vector2 origin = Projectile.Center;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc) || !Intersects(npc.Hitbox, near, far)
                || !MartialCombatMath.Visible(origin, npc) || !enemies.Add(MartialCombatMath.Root(npc).whoAmI))
                continue;
            float scale = Arc ? MathHelper.Lerp(1f, .36f, Math.Clamp(Vector2.Distance(npc.Center, origin) / Reach, 0f, 1f)) : 1f;
            YiCombatMath.BuffEnemy<YiInkBuff>(npc, 480);
            if (MartialCombatMath.Strike(owner, npc, origin, attack, .78f * scale, .9f * scale))
                MartialCombatMath.Push(npc, origin, 6.5f * scale);
        }
        foreach (Player target in Main.player)
        {
            if (!MartialCombatMath.Available(target) || (target != owner
                && (!Intersects(target.Hitbox, near, far) || !MartialCombatMath.Visible(origin, target))))
                continue;
            if (MartialCombatMath.Allied(owner, target))
            {
                if (players.Add(target.whoAmI))
                    YiCombatMath.BuffPlayer<YiFavorBuff>(target, 420);
            }
            else if (owner.hostile && target.hostile && players.Add(target.whoAmI))
                YiCombatMath.BuffPlayer<YiInkBuff>(target, 480);
        }
    }

    private bool Intersects(Rectangle hitbox, float near, float far)
    {
        Vector2 delta = hitbox.Center.ToVector2() - Projectile.Center;
        float depth = Vector2.Dot(Heading, delta);
        float margin = Math.Max(hitbox.Width, hitbox.Height) * .5f;
        float lateral = Math.Abs(Vector2.Dot(Heading.RotatedBy(MathHelper.PiOver2), delta));
        if (depth < -6f || lateral > Width(Math.Max(0f, depth)) + margin)
            return false;
        float travel = Arc ? delta.Length() : depth;
        return travel + margin >= near && travel - margin <= far;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        float travel = Math.Max(6f, Progress * Reach);
        float halfWidth = Width(travel);
        Vector2 root = Projectile.Center - Main.screenPosition;
        Vector2 across = Heading.RotatedBy(MathHelper.PiOver2);
        Color color = YiArt.Jade * (1f - Progress * .65f);
        Vector2 previous = Point(-1f);
        for (int i = 1; i <= 16; i++)
        {
            Vector2 next = Point(i / 8f - 1f);
            YiArt.Line(previous, next, color, 4f);
            YiArt.Line(previous - Heading * 4f, next - Heading * 4f, YiArt.Pale * (1f - Progress), 2f);
            previous = next;
        }
        return false;

        Vector2 Point(float side) => root + Heading * (travel - Math.Abs(side * side) * halfWidth * .28f)
            + across * halfWidth * side;
    }
}
