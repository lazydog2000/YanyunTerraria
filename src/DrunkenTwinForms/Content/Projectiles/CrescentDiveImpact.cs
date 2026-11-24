using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class CrescentDiveImpact : ModProjectile
{
    private const int Duration = 30;
    private const int StrikeAge = 2;
    private const float Radius = 82f;
    private const float HitPower = 1.38f;
    private const float HitKnockback = 1.16f;

    private readonly HashSet<int> struckRoots = new();
    private int age;

    private int OwnerPlayer => (int)Projectile.ai[0];
    private bool FlippedForGravity => Projectile.ai[1] > 0f;

    public override string Texture => "Terraria/Images/Projectile_1";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 4;
        Projectile.timeLeft = Duration;
        Projectile.friendly = Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
    }

    public override bool ShouldUpdatePosition() => false;

    public override bool? CanDamage() => false;

    public override void SendExtraAI(BinaryWriter writer) => writer.Write((byte)age);

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        int receivedAge = reader.ReadByte();
        if (!MartialCombatMath.Authority)
            age = receivedAge;
    }

    public override void AI()
    {
        if (MartialCombatMath.Authority && Projectile.owner != Main.myPlayer)
        {
            Projectile.Kill();
            return;
        }

        age++;
        if (age != StrikeAge)
            return;

        if (MartialCombatMath.Authority)
            StrikeNearbyEnemies();

        if (Main.dedServ)
            return;

        EmitImpactParticles();
        SoundEngine.PlaySound(SoundID.Item14 with { Volume = .45f, Pitch = -.38f }, Projectile.Center);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        float progress = MathHelper.Clamp((age - 1f) / (Duration - 1f), 0f, 1f);
        PixelFxArt.Draw(PixelFxCue.HeavyLanding, Projectile.Center, progress,
            scale: .86f, tint: new Color(236, 193, 111), flipVertical: FlippedForGravity);
        return false;
    }

    private void StrikeNearbyEnemies()
    {
        if (Projectile.owner != Main.myPlayer || (uint)OwnerPlayer >= Main.maxPlayers || Projectile.damage <= 0)
            return;

        Player owner = Main.player[OwnerPlayer];
        if (!MartialCombatMath.Available(owner))
            return;

        var attack = new MartialAttack(Projectile.damage, Projectile.knockBack,
            (int)Projectile.ai[2], 0);

        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc)
                || !MartialCombatMath.Near(Projectile.Center, Radius, npc.Hitbox)
                || !MartialCombatMath.Visible(Projectile.Center, npc))
                continue;

            int root = MartialCombatMath.Root(npc).whoAmI;
            if (struckRoots.Contains(root)
                || !MartialCombatMath.Strike(owner, npc, Projectile.Center, attack, HitPower, HitKnockback))
                continue;

            struckRoots.Add(root);
            MartialCombatMath.Push(npc, Projectile.Center, 9f);
            MartialCombatPlayer combat = owner.GetModPlayer<MartialCombatPlayer>();
            if (combat.TryConsumeZunSnakeMark(npc, out NPC markedTarget, out ulong markToken))
                ZunSnakeStrike.Spawn(Projectile.GetSource_FromThis(), owner, markedTarget, markToken, attack);
        }
    }

    private void EmitImpactParticles()
    {
        float gravityDirection = FlippedForGravity ? -1f : 1f;
        for (int i = 0; i < 22; i++)
        {
            float angle = MathHelper.TwoPi * i / 22f;
            Vector2 velocity = new(MathF.Cos(angle) * Main.rand.NextFloat(1.7f, 4.2f),
                -gravityDirection * Main.rand.NextFloat(1.3f, 3.5f));
            Color color = i % 3 == 0 ? new Color(255, 241, 198) : new Color(224, 177, 102);
            ZunTigerParticle.Emit(i % 3 == 0 ? ZunTigerParticle.Frame.Spark : ZunTigerParticle.Frame.Ember,
                Projectile.Center, velocity, velocity.ToRotation(), color,
                Main.rand.NextFloat(.58f, 1.04f));
        }

        ZunTigerParticle.Emit(ZunTigerParticle.Frame.Flash, Projectile.Center,
            Vector2.Zero, Projectile.velocity.ToRotation(), Color.White, 1.08f);
    }
}
