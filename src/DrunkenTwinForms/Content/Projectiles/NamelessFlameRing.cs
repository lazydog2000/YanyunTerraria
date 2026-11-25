using System.Collections.Generic;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class NamelessFlameRing : ModProjectile
{
    private readonly HashSet<int> struck = new();
    private MartialAttack attack;
    private int age;

    private int OwnerId => (int)Projectile.ai[0];
    private bool FollowsOwner => Projectile.ai[2] != 0f;
    private float Radius => attack.Plantera ? 128f : 96f;

    internal static void Spawn(IEntitySource source, Player owner, Vector2 center, MartialAttack attack)
    {
        if (!MartialCombatMath.Authority || attack.Damage <= 0)
            return;

        bool followsOwner = !attack.Plantera;
        int index = Projectile.NewProjectile(source, center, Vector2.Zero,
            ModContent.ProjectileType<NamelessFlameRing>(), 0, 0f, Main.myPlayer,
            owner.whoAmI, attack.Tier, followsOwner ? 1f : 0f);
        if ((uint)index >= Main.maxProjectiles || Main.projectile[index].ModProjectile is not NamelessFlameRing ring)
            return;

        ring.attack = attack;
        ring.Projectile.timeLeft = attack.Plantera ? 360 : 180;
    }

    public override string Texture => "DrunkenTwinForms/Assets/Wave";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.timeLeft = 180;
        Projectile.friendly = Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.hide = true;
        Projectile.noEnchantmentVisuals = true;
    }

    public override bool ShouldUpdatePosition() => false;

    public override bool? CanDamage() => false;

    public override void AI()
    {
        if ((uint)OwnerId >= Main.maxPlayers || !MartialCombatMath.Available(Main.player[OwnerId]))
        {
            Projectile.Kill();
            return;
        }

        Player owner = Main.player[OwnerId];
        if (FollowsOwner)
            Projectile.Center = owner.MountedCenter;

        age++;
        if (MartialCombatMath.Authority && age % 20 == 0)
            Pulse(owner);
        if (!Main.dedServ && age % 4 == 0)
            EmitRingDust();
    }

    private void Pulse(Player owner)
    {
        struck.Clear();
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc)
                || !MartialCombatMath.Near(Projectile.Center, Radius, npc.Hitbox))
                continue;

            int rootId = MartialCombatMath.Root(npc).whoAmI;
            if (struck.Contains(rootId))
                continue;

            if (!MartialCombatMath.Strike(owner, npc, Projectile.Center, attack, .32f, .08f))
                continue;

            struck.Add(rootId);
            npc.AddBuff(BuffID.OnFire, 90);
        }
    }

    private void EmitRingDust()
    {
        for (int index = 0; index < 6; index++)
        {
            float angle = Main.rand.NextFloat(MathHelper.TwoPi);
            Vector2 direction = angle.ToRotationVector2();
            Vector2 position = Projectile.Center + direction * Radius;
            Dust flame = Dust.NewDustPerfect(position, DustID.FireworkFountain_Red,
                direction * Main.rand.NextFloat(.4f, 1.3f), 70,
                new Color(255, 112, 62), Main.rand.NextFloat(.65f, 1.05f));
            flame.noGravity = true;
        }
    }
}
