using System;
using System.Collections.Generic;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class HeavyLandingImpact : ModProjectile
{
    private const int AnimationTicks = 60;
    private const int HitFrame = 4;
    private const float HitRadius = 100f;
    private const float HitPower = 1f;
    private const float HitKnockback = .85f;
    private const int MightyPostureDamage = 35;
    private const int WaveFrameWidth = 200;
    private const int WaveFrameHeight = 48;

    private readonly HashSet<int> hitRoots = new();
    private int age;
    private bool attackResolved;
    private bool impactCuePlayed;

    internal int Age => age;
    private int OwnerPlayer => (int)Projectile.ai[0];
    private bool FlippedForGravity => Projectile.ai[1] > 0f;
    private SwallowStepTier Tier => (SwallowStepTier)(int)Projectile.ai[2];

    public override string Texture => "Terraria/Images/Projectile_1";

    public override void SetDefaults()
    {
        Projectile.width = 176;
        Projectile.height = 80;
        Projectile.timeLeft = AnimationTicks;
        Projectile.friendly = false;
        Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
    }

    public override bool ShouldUpdatePosition() => false;

    public override bool? CanDamage() => false;

    public override void AI()
    {
        age = (int)Projectile.localAI[0] + 1;
        Projectile.localAI[0] = age;

        if (age == HitFrame && MartialCombatMath.Authority && !attackResolved)
        {
            attackResolved = true;
            StrikeNearbyEnemies();
        }

        if (age == HitFrame && !Main.dedServ && !impactCuePlayed)
        {
            impactCuePlayed = true;
            if (Tier < SwallowStepTier.Cloud)
                EmitImpactParticles();
            SoundEngine.PlaySound(SoundID.Item14 with { Volume = .42f, Pitch = -.48f }, Projectile.Center);
        }
    }

    public override void SendExtraAI(System.IO.BinaryWriter writer) => writer.Write((byte)age);

    public override void ReceiveExtraAI(System.IO.BinaryReader reader)
    {
        int receivedAge = reader.ReadByte();
        if (!MartialCombatMath.Authority)
        {
            age = receivedAge;
            Projectile.localAI[0] = receivedAge;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Tier >= SwallowStepTier.Cloud)
        {
            if (age > 20)
                return false;
            int frame = Math.Clamp((age - 1) / 5, 0, 3);
            var source = new Rectangle(0, frame * WaveFrameHeight, WaveFrameWidth, WaveFrameHeight);
            var flip = FlippedForGravity ? SpriteEffects.FlipVertically : SpriteEffects.None;
            var texture = ModContent.Request<Texture2D>("DrunkenTwinForms/Content/Projectiles/MightyLandingWave").Value;
            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, source, Color.White, 0f,
                new Vector2(WaveFrameWidth / 2f, WaveFrameHeight / 2f), 1f, flip);
            return false;
        }
        float progress = MathHelper.Clamp(age / (float)AnimationTicks, 0f, 1f);
        PixelFxArt.Draw(PixelFxCue.HeavyLanding, Projectile.Center, progress,
            scale: 1f, tint: new Color(220, 179, 104), flipVertical: FlippedForGravity);
        return false;
    }

    private void StrikeNearbyEnemies()
    {
        if (Projectile.owner != Main.myPlayer || (uint)OwnerPlayer >= Main.maxPlayers)
            return;

        Player owner = Main.player[OwnerPlayer];
        if (!MartialCombatMath.Available(owner) || Projectile.damage <= 0)
            return;

        Item source = ContentSamples.ItemsByType[ModContent.ItemType<ThousandJinCharm>()];
        var attack = new MartialAttack(Projectile.damage, Projectile.knockBack, owner.GetWeaponCrit(source), 0);
        Vector2 lineOfSightOrigin = Projectile.Center + new Vector2(0f, FlippedForGravity ? 24f : -24f);

        bool hitEnemy = false;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc) || !MartialCombatMath.Near(Projectile.Center, HitRadius, npc.Hitbox)
                || !MartialCombatMath.Visible(lineOfSightOrigin, npc))
                continue;

            NPC root = MartialCombatMath.Root(npc);
            if (!MartialSupport.StrikeOnce(owner, npc, Projectile.Center, attack, HitPower, HitKnockback, hitRoots)
                || Tier < SwallowStepTier.Cloud || root.type == NPCID.TargetDummy)
                continue;
            hitEnemy = true;
            BossPostureSystem.TryApplyMysticPressure(owner, root, MightyPostureDamage);
        }
        if (hitEnemy)
            owner.GetModPlayer<SwallowStepPlayer>().RewardLandingHit(Tier);
    }

    private void EmitImpactParticles()
    {
        Color[] colors = { new(243, 222, 158), new(223, 167, 86), new(174, 121, 65) };
        float gravityDirection = FlippedForGravity ? -1f : 1f;
        for (int i = 0; i < 26; i++)
        {
            float angle = MathHelper.TwoPi * i / 26f;
            Vector2 offset = new(MathF.Cos(angle) * 28f, MathF.Sin(angle) * 7f * gravityDirection);
            Vector2 velocity = new(MathF.Cos(angle) * Main.rand.NextFloat(1.8f, 4.2f),
                -gravityDirection * Main.rand.NextFloat(1.4f, 3.8f));
            Dust particle = Dust.NewDustPerfect(Projectile.Center + offset, DustID.Cloud, velocity, 70,
                colors[i % colors.Length], Main.rand.NextFloat(.8f, 1.25f));
            particle.noGravity = true;
        }
    }
}
