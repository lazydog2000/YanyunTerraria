using System;
using System.Collections.Generic;
using System.Linq;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Buffs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class YiField : ModProjectile
{
    private readonly int[] dwell = new int[Main.maxPlayers];
    private readonly Player[] visitors = new Player[Main.maxPlayers];
    private readonly HashSet<int> warded = new();
    private readonly HashSet<int> shielded = new();
    private MartialAttack attack;
    private int age;

    public bool Drum => Projectile.ai[2] >= 10f;
    internal bool ProvidesLeech => Drum && Tier >= DustTempering.PlanteraTier;
    internal int OwnerId => (int)Projectile.ai[0];
    internal float Radius => Projectile.ai[1];
    private int Tier => (int)Projectile.ai[2] % 10;
    private int Duration => Drum ? 360 : 480;

    public override string Texture => "Terraria/Images/MagicPixel";
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 4;
        Projectile.timeLeft = 480;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
    }

    internal static void Spawn(IEntitySource source, Player owner, Vector2 center, float radius,
        MartialAttack attack, bool drum)
    {
        int index = Projectile.NewProjectile(source, center, Vector2.Zero, ModContent.ProjectileType<YiField>(),
            0, 0f, Main.myPlayer, owner.whoAmI, radius, attack.Tier + (drum ? 10 : 0));
        if ((uint)index < Main.maxProjectiles && Main.projectile[index].ModProjectile is YiField field)
        {
            field.attack = attack;
            field.Projectile.timeLeft = field.Duration;
        }
    }

    internal bool Contains(Entity entity) =>
        MartialCombatMath.Near(Projectile.Center, Radius, entity.Hitbox)
        && MartialCombatMath.Visible(Projectile.Center, entity);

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

        if (Drum)
            UpdateDrum(owner);
        else
            UpdateFan(owner);
    }

    private void UpdateFan(Player owner)
    {
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player ally = Main.player[i];
            if (visitors[i] != ally)
            {
                visitors[i] = ally;
                dwell[i] = 0;
                warded.Remove(i);
                shielded.Remove(i);
            }
            if (!MartialCombatMath.Allied(owner, ally) || !Contains(ally))
            {
                dwell[i] = 0;
                continue;
            }

            var yi = ally.GetModPlayer<YiCombatPlayer>();
            bool entering = dwell[i] == 0;
            dwell[i]++;
            yi.GrantFlow(yi.HasFavor, dwell[i] % 44 == 0);
            if (attack.Hardmode && yi.FlowStacks == 5 && shielded.Add(i))
                yi.GrantFieldShield();
            if (attack.Plantera && entering && yi.HasFavor && warded.Add(i))
            {
                yi.Protect(54);
                yi.SendState();
            }
        }

        if (!attack.Hardmode)
            return;
        Vector2 center = Projectile.Center;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc) || !Contains(npc))
                continue;
            if (attack.Plantera)
                YiCombatMath.BuffEnemy<YiWindburnBuff>(npc, 155);
            if (!MartialCombatMath.CanControl(npc))
                continue;

            Vector2 previous = npc.oldPosition + npc.Size * .5f;
            if (Vector2.DistanceSquared(previous, center) >= Radius * Radius
                && Vector2.DistanceSquared(npc.Center, center) < Radius * Radius && npc.oldPosition != Vector2.Zero)
            {
                Vector2 outside = center + (npc.Center - center).SafeNormalize(Vector2.UnitX) * (Radius + 4f);
                MartialCombatMath.Pull(npc, outside);
                MartialCombatMath.Push(npc, center, 6.5f);
            }
            else if (Vector2.DistanceSquared(npc.Center, center) >= (Radius - 12f) * (Radius - 12f)
                && Vector2.Dot(npc.velocity, npc.Center - center) < 0f)
                MartialCombatMath.Push(npc, center, 6.5f);
        }
    }

    private void UpdateDrum(Player owner)
    {
        if (age % 18 == 1)
        {
            foreach (Player ally in MartialCombatMath.Allies(owner))
                if (Contains(ally))
                    YiCombatMath.BuffPlayer<YiSongBuff>(ally, 80);
        }
        if (!attack.Plantera || age % 48 != 14)
            return;

        Vector2 center = Projectile.Center;
        NPC target = YiCombatMath.InCircle(center, Radius + 62f).Where(MartialCombatMath.CanImmobilize)
            .OrderBy(npc => Vector2.DistanceSquared(npc.Center, center)).FirstOrDefault();
        if (target == null)
            return;
        Vector2 hit = target.Center;
        Vector2 path = hit - center;
        YiEffect.Spawn(Projectile.GetSource_FromAI(), owner, YiEffectKind.RibbonSweep, center,
            path.SafeNormalize(Vector2.UnitX), path.Length());
        YiEffect.Spawn(Projectile.GetSource_FromAI(), owner, YiEffectKind.DrumBurst, hit, Vector2.Zero, 64f);
        var roots = new HashSet<int>();
        foreach (NPC npc in YiCombatMath.InCircle(hit, 64f).Where(MartialCombatMath.CanImmobilize))
        {
            if (!roots.Add(MartialCombatMath.Root(npc).whoAmI) || !MartialCombatMath.Strike(owner, npc, hit, attack, .8f, 1f))
                continue;
            MartialCombatMath.Push(npc, hit, 7f);
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 center = Projectile.Center - Main.screenPosition;
        float opacity = Math.Min(1f, (Duration - age) / 32f);
        Color color = Drum ? YiArt.Gold : YiArt.Jade;
        YiArt.Ring(center, Radius, color * opacity * .78f, 2f);
        YiArt.Ring(center, Radius - 6f, color * opacity * .43f, 1f);
        for (int i = 0; i < 8; i++)
        {
            float angle = MathHelper.TwoPi * i / 8f + (Drum ? -.002f : .002f) * age;
            Vector2 axis = angle.ToRotationVector2();
            Vector2 marker = center + axis * (Radius - 12f);
            YiArt.Diamond(marker, axis, i % 2 == 0 ? 10f : 6f, color * opacity);
        }
        return false;
    }
}
