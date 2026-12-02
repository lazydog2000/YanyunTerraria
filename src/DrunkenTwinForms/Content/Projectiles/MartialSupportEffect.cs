using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public enum MartialSupportEffectKind : byte
{
    LinMend,
    LinGust,
    LinShield,
    YiLift = 9,
    YiWindLane,
    YiDrumPulse,
    YiDrumHaste,
    DustCatchFlash,
    LinHealRing,
    YuCannonBloom
}

public sealed class MartialSupportEffect : ModProjectile
{
    internal static readonly Color LinColor = new(118, 233, 180);
    internal static readonly Color YuColor = new(185, 157, 255);
    private static readonly Color WindColor = new(139, 215, 255);
    private const float LaneHalfWidth = 36f;

    private readonly HashSet<int> affected = new();
    private MartialAttack attack;
    private int age;
    private bool playedCannonBloom;

    public override string Texture => "DrunkenTwinForms/Assets/Wave";
    public int OwnerId => (int)Projectile.ai[0];
    public MartialSupportEffectKind Kind => (MartialSupportEffectKind)Projectile.ai[1];
    private int Data => (int)Projectile.ai[2];

    private int Duration => Kind switch
    {
        MartialSupportEffectKind.LinGust => 32,
        MartialSupportEffectKind.LinShield => 28,
        MartialSupportEffectKind.YiWindLane => 240,
        MartialSupportEffectKind.LinHealRing => 22,
        MartialSupportEffectKind.DustCatchFlash => 26,
        _ => 20
    };

    internal static void Spawn(IEntitySource source, Player owner, MartialSupportEffectKind kind, Vector2 position,
        Vector2 velocity, MartialAttack attack, int data = 0)
    {
        if (!MartialCombatMath.Authority)
            return;

        int index = Projectile.NewProjectile(source, position, velocity, ModContent.ProjectileType<MartialSupportEffect>(),
            0, 0f, Main.myPlayer, owner.whoAmI, (int)kind, data);
        if ((uint)index < Main.maxProjectiles && Main.projectile[index].ModProjectile is MartialSupportEffect effect)
            effect.attack = attack;
    }

    internal static void ShowHealing(Player player)
    {
        Vector2 foot = player.Center + Vector2.UnitY * (player.height * .5f * player.gravDir);
        Spawn(player.GetSource_Misc("MartialSupportHealing"), player, MartialSupportEffectKind.LinHealRing,
            foot, new Vector2(0f, player.gravDir), default);
    }

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 650;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 18;
        Projectile.timeLeft = 300;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.noEnchantmentVisuals = true;
    }

    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    public override void AI()
    {
        bool authority = MartialCombatMath.Authority;
        if ((uint)OwnerId >= Main.maxPlayers || (authority && (Projectile.owner != Main.myPlayer
            || attack.Damage <= 0 && Kind != MartialSupportEffectKind.LinHealRing)))
        {
            Projectile.Kill();
            return;
        }

        Player owner = Main.player[OwnerId];
        if (!MartialCombatMath.Available(owner))
        {
            if (authority)
                Projectile.Kill();
            return;
        }

        age++;
        switch (Kind)
        {
            case MartialSupportEffectKind.LinGust:
                AdvanceGust(owner, authority);
                break;
            case MartialSupportEffectKind.YiWindLane when authority && (age - 1) % 6 == 0:
                RefreshWindHaste(owner);
                break;
            case MartialSupportEffectKind.LinShield:
            case MartialSupportEffectKind.YiLift:
                Projectile.Center = MartialCombatMath.KeepInWorld(owner.MountedCenter);
                break;
        }

        if (!Projectile.active)
            return;
        if (age >= Duration)
            Finish(owner, authority);
        else if (!Main.dedServ)
            Animate();
    }

    private void AdvanceGust(Player owner, bool authority)
    {
        if (Projectile.velocity == Vector2.Zero)
            return;
        Vector2 start = Projectile.Center;
        Vector2 step = Collision.TileCollision(start - new Vector2(4f), Projectile.velocity, 8, 8, fallThrough: true);
        Vector2 end = MartialCombatMath.KeepInWorld(start + step);
        bool blocked = Vector2.DistanceSquared(end - start, Projectile.velocity) > .01f;
        Projectile.Center = end;

        if (authority)
        {
            HealAlong(owner, start, end);
            if (blocked)
                Finish(owner, authority: true);
        }
        else if (blocked)
            Projectile.velocity = Vector2.Zero;
    }

    private static bool Touches(Vector2 start, Vector2 end, float width, Entity target) =>
        (MartialCombatMath.Near(start, width * .5f, target.Hitbox) || MartialCombatMath.Along(start, end, width, target.Hitbox))
        && MartialCombatMath.Visible(start, target);

    private void HealAlong(Player owner, Vector2 start, Vector2 end)
    {
        foreach (Player ally in MartialCombatMath.Allies(owner))
        {
            if (Touches(start, end, 66f, ally) && affected.Add(ally.whoAmI))
                ally.GetModPlayer<MartialCombatPlayer>().Heal(16);
        }
    }

    private void RefreshWindHaste(Player owner)
    {
        Vector2 direction = Projectile.velocity;
        float lengthSquared = direction.LengthSquared();
        foreach (Player ally in MartialCombatMath.Allies(owner))
        {
            float portion = lengthSquared > 0f
                ? MathHelper.Clamp(Vector2.Dot(ally.Center - Projectile.Center, direction) / lengthSquared, 0f, 1f) : 0f;
            Vector2 passage = Projectile.Center + direction * portion;
            if (MartialCombatMath.Near(passage, LaneHalfWidth, ally.Hitbox) && MartialCombatMath.Visible(passage, ally))
                ally.GetModPlayer<MartialCombatPlayer>().GrantWindHaste(Data != 0 ? 95 : 16);
        }
    }

    private void Finish(Player owner, bool authority)
    {
        if (authority && Kind == MartialSupportEffectKind.LinGust && Data != 0)
        {
            Player target = null;
            float lowest = 1f;
            foreach (Player ally in MartialCombatMath.Allies(owner))
            {
                if (!affected.Contains(ally.whoAmI) || ally.statLifeMax2 <= 0)
                    continue;

                float fraction = ally.statLife / (float)ally.statLifeMax2;
                if (fraction < lowest)
                {
                    target = ally;
                    lowest = fraction;
                }
            }
            target?.GetModPlayer<MartialCombatPlayer>().Heal(20);
        }
        Projectile.Kill();
    }

    public override void SendExtraAI(BinaryWriter writer) => writer.Write(age);
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        int replicatedAge = reader.ReadInt32();
        if (!MartialCombatMath.Authority)
            age = replicatedAge;
    }

    private Color EffectColor => Kind switch
    {
        MartialSupportEffectKind.LinMend or MartialSupportEffectKind.LinGust or MartialSupportEffectKind.LinShield
            or MartialSupportEffectKind.LinHealRing => LinColor,
        MartialSupportEffectKind.DustCatchFlash => DustArt.Gold,
        _ => WindColor
    };

    private void Animate()
    {
        if (Kind == MartialSupportEffectKind.YuCannonBloom)
        {
            if (!playedCannonBloom)
            {
                playedCannonBloom = true;
                SoundEngine.PlaySound(SoundID.Item14 with { Volume = .54f, Pitch = .27f, MaxInstances = 2 }, Projectile.Center);
            }
            return;
        }

        if (age == 1 && Kind != MartialSupportEffectKind.LinHealRing)
        {
            var cue = Kind is MartialSupportEffectKind.YiDrumPulse or MartialSupportEffectKind.YiDrumHaste
                ? SoundID.Item41 : SoundID.Item29;
            SoundEngine.PlaySound(cue with { Volume = .42f, Pitch = .24f }, Projectile.Center);
        }

        Color color = EffectColor;
        Lighting.AddLight(Projectile.Center, color.ToVector3() * .28f);
        if (age % 5 != 0)
            return;

        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 position = Projectile.Center;
        if (Kind == MartialSupportEffectKind.YiWindLane)
            position += Projectile.velocity * (age % 45 / 45f);

        Dust particle = Dust.NewDustPerfect(position, DustID.Cloud, direction * 1.2f, 125, color, .72f);
        particle.noGravity = true;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Color color = EffectColor;
        float fade = MathHelper.Clamp((Duration - age) / 9f, 0f, 1f);
        Vector2 center = Projectile.Center;
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        switch (Kind)
        {
            case MartialSupportEffectKind.LinGust:
                MartialTechniqueSprites.Draw(TechniqueSprite.LinWind, center,
                    MartialTechniqueSprites.Loop(age, 3), new Vector2(76f, 64f), direction.ToRotation(),
                    Color.White * (.80f * fade), new Vector2(46f / 64f, .5f));
                break;
            case MartialSupportEffectKind.LinMend:
                Vector2 target = center + Projectile.velocity;
                if (Projectile.velocity.LengthSquared() > 4f)
                {
                    Vector2 link = Projectile.velocity;
                    MartialTechniqueSprites.Draw(TechniqueSprite.LinWind, target, age / (float)Duration,
                        new Vector2(link.Length() * (64f / 44f), 26f), link.ToRotation(),
                        Color.White * (.64f * fade), new Vector2(46f / 64f, .5f));
                }
                MartialTechniqueSprites.Pulse(TechniqueSprite.LinPetals, target, 12f + age * .8f,
                    age / (float)Duration, fade);
                break;
            case MartialSupportEffectKind.LinShield:
                MartialTechniqueSprites.Pulse(TechniqueSprite.LinPetals, center, 23f + age * .4f,
                    MartialTechniqueSprites.Loop(age, 6), fade);
                break;
            case MartialSupportEffectKind.YiLift:
                DustArt.Ring(center, 23f + age * .4f, 16, color * (.78f * fade), 2f, age * .095f);
                break;
            case MartialSupportEffectKind.YuCannonBloom:
                float bloom = age / (float)Duration;
                MartialTechniqueSprites.Pulse(TechniqueSprite.YuBlossom, center,
                    MathHelper.Lerp(16f, Math.Max(18, Data), MathF.Sqrt(bloom)), bloom, fade);
                break;
            case MartialSupportEffectKind.YiWindLane:
                DrawWindLane(color, fade);
                break;
            case MartialSupportEffectKind.DustCatchFlash:
                Vector2 hand = center;
                if ((uint)OwnerId < Main.maxPlayers && Main.player[OwnerId].active)
                {
                    Player owner = Main.player[OwnerId];
                    hand += new Vector2(owner.direction * 12f, -4f * owner.gravDir);
                }
                float catchProgress = MathHelper.Clamp((age - 1f) / (Duration - 2f), 0f, .999f);
                PixelFxArt.Draw(PixelFxCue.CatchSpark, hand, catchProgress, .88f, tint: DustArt.Gold);
                float catchRadius = MathHelper.Lerp(12f, Data, catchProgress);
                DustArt.PetalRing(hand, catchRadius, catchProgress, .58f * (1f - catchProgress),
                    age * .12f, DustArt.Gold);
                break;
            case MartialSupportEffectKind.LinHealRing:
                float healProgress = MathHelper.Clamp((age - 1f) / (Duration - 2f), 0f, .999f);
                PixelFxArt.Draw(PixelFxCue.HealRing, center, healProgress, .82f,
                    tint: Color.White * .88f, flipVertical: Projectile.velocity.Y < 0f);
                break;
            default:
                float radius = MathHelper.Lerp(24f, Data, age / (float)Duration);
                DustArt.Ring(center, radius, 26, color * (.65f * fade), 2.5f, age * .03f);
                break;
        }
        return false;
    }

    private void DrawWindLane(Color color, float fade)
    {
        Vector2 center = Projectile.Center;
        Vector2 path = Projectile.velocity;
        if (path.LengthSquared() < 1f)
            return;

        Vector2 direction = path.SafeNormalize(Vector2.UnitX);
        Vector2 up = direction.RotatedBy(MathHelper.PiOver2);
        DustArt.Line(center - up * LaneHalfWidth, center + path - up * LaneHalfWidth, color * (.27f * fade), 2f);
        DustArt.Line(center + up * LaneHalfWidth, center + path + up * LaneHalfWidth, color * (.27f * fade), 2f);

        float drift = (age % 16) / 16f;
        for (int i = 0; i < 7; i++)
        {
            float along = (i + drift) / 7f;
            Vector2 tip = center + path * along + up * MathF.Sin(along * 14f + age * .1f) * 11f;
            if (along > .05f)
            {
                DustArt.Line(tip - direction * 9f + up * 4f, tip, color * (.52f * fade), 1.7f);
                DustArt.Line(tip - direction * 9f - up * 4f, tip, color * (.52f * fade), 1.7f);
            }
        }

        float leafDrift = (age % 40) / 40f;
        for (int i = 0; i < 3; i++)
        {
            float along = (i + leafDrift) / 3f;
            Vector2 leaf = center + path * along
                + up * MathF.Sin(along * 19f + age * .09f) * 16f;
            float angle = direction.ToRotation() + MathF.Sin(age * .11f + i * 1.7f) * .8f;
            Vector2 vein = angle.ToRotationVector2();
            Vector2 leafTip = leaf + vein * 5f;
            Color leafColor = Color.Lerp(LinColor, WindColor, .28f) * (.72f * fade);
            DustArt.Line(leaf - vein * 4f, leafTip, leafColor, 2.3f);
            DustArt.Line(leaf, leafTip + vein.RotatedBy(.82f) * 3.5f, leafColor, 1.8f);
            DustArt.Line(leaf, leafTip + vein.RotatedBy(-.82f) * 3.5f, leafColor * .82f, 1.8f);
        }
    }

}
