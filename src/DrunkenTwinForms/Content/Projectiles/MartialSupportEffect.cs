using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public enum MartialSupportEffectKind : byte
{
    LinMend,
    LinGust,
    LinShield,
    YuWindBlade,
    YuHomingBolt,
    YuSplashBolt,
    YuUmbrellaBolt,
    YuUmbrellaHomingBolt,
    YuSplashFlash,
    YiLift,
    YiWindLane,
    YiDrumPulse,
    YiDrumHaste,
    DustCatchFlash,
    LinHealRing
}

public sealed class MartialSupportEffect : ModProjectile
{
    internal static readonly Color LinColor = new(118, 233, 180);
    internal static readonly Color YuColor = new(185, 157, 255);
    private static readonly Color WindColor = new(139, 215, 255);
    private const float LaneHalfWidth = 36f;
    private const int SplashRadius = 104;

    private readonly HashSet<int> affected = new();
    private readonly Vector2[] homingTrail = new Vector2[8];
    private MartialAttack attack;
    private int age;
    private int homingTrailLength;

    public override string Texture => "DrunkenTwinForms/Assets/Wave";
    public int OwnerId => (int)Projectile.ai[0];
    public MartialSupportEffectKind Kind => (MartialSupportEffectKind)Projectile.ai[1];
    private int Data => (int)Projectile.ai[2];
    private bool Homing => Kind is MartialSupportEffectKind.YuHomingBolt or MartialSupportEffectKind.YuSplashBolt
        or MartialSupportEffectKind.YuUmbrellaHomingBolt;

    private int Duration => Kind switch
    {
        MartialSupportEffectKind.LinGust => 32,
        MartialSupportEffectKind.LinShield => 28,
        MartialSupportEffectKind.YuWindBlade => 31,
        MartialSupportEffectKind.YuHomingBolt or MartialSupportEffectKind.YuSplashBolt => 44,
        MartialSupportEffectKind.YuUmbrellaBolt or MartialSupportEffectKind.YuUmbrellaHomingBolt => 34,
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
            case MartialSupportEffectKind.YuWindBlade:
            case MartialSupportEffectKind.YuHomingBolt:
            case MartialSupportEffectKind.YuSplashBolt:
            case MartialSupportEffectKind.YuUmbrellaBolt:
            case MartialSupportEffectKind.YuUmbrellaHomingBolt:
                Fly(owner, authority);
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

    private void Fly(Player owner, bool authority)
    {
        if (Projectile.velocity == Vector2.Zero)
            return;
        if (Homing)
            Guide(authority);

        Vector2 start = Projectile.Center;
        if (Homing)
            RecordHomingTrail(start);
        Vector2 step = Collision.TileCollision(start - new Vector2(4f), Projectile.velocity, 8, 8, fallThrough: true);
        Vector2 end = MartialCombatMath.KeepInWorld(start + step);
        bool blocked = Vector2.DistanceSquared(end - start, Projectile.velocity) > .01f;
        Projectile.Center = end;

        if (authority)
        {
            if (Kind == MartialSupportEffectKind.LinGust)
                HealAlong(owner, start, end);
            else if (Kind == MartialSupportEffectKind.YuWindBlade)
                PierceAlong(owner, start, end);
            else
                HitWithBolt(owner, start, end);

            if (Projectile.active && blocked)
                Finish(owner, authority: true);
        }
        else if (blocked)
            Projectile.velocity = Vector2.Zero;
    }

    private void Guide(bool authority)
    {
        int index = Data - 1;
        NPC target = (uint)index < Main.maxNPCs ? Main.npc[index] : null;
        if (target != null && (!MartialCombatMath.CanAutoTarget(target) || !MartialCombatMath.Visible(Projectile.Center, target)))
            target = null;

        if (target == null && authority && (age - 1) % 6 == 0)
        {
            target = MartialCombatMath.NearestEnemy(Projectile.Center, 370f, Projectile.Center);
            int next = target == null ? 0 : target.whoAmI + 1;
            if (next != Data)
            {
                Projectile.ai[2] = next;
                Projectile.netUpdate = true;
            }
        }

        if (target != null)
        {
            Vector2 current = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            Vector2 desired = (target.Center - Projectile.Center).SafeNormalize(current);
            float turn = MathHelper.WrapAngle(desired.ToRotation() - current.ToRotation());
            Projectile.velocity = current.RotatedBy(MathHelper.Clamp(turn, -.19f, .19f)) * 16f;
            if (authority && age % 12 == 0)
                Projectile.netUpdate = true;
        }
    }

    private void RecordHomingTrail(Vector2 position)
    {
        for (int i = homingTrail.Length - 1; i > 0; i--)
            homingTrail[i] = homingTrail[i - 1];
        homingTrail[0] = position;
        homingTrailLength = Math.Min(homingTrailLength + 1, homingTrail.Length);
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

    private void PierceAlong(Player owner, Vector2 start, Vector2 end)
    {
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (MartialCombatMath.CanStrike(npc) && Touches(start, end, 34f, npc))
                MartialSupport.StrikeOnce(owner, npc, start, attack, 1.18f, .65f, affected);
        }
    }

    private void HitWithBolt(Player owner, Vector2 start, Vector2 end)
    {
        NPC closest = null;
        float closestDistance = float.PositiveInfinity;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc) || !Touches(start, end, 19f, npc))
                continue;

            float distance = Vector2.DistanceSquared(start, npc.Center);
            if (distance < closestDistance)
            {
                closest = npc;
                closestDistance = distance;
            }
        }

        if (closest == null || !MartialSupport.StrikeOnce(owner, closest, start, attack, .86f, .46f, affected))
            return;

        if (Kind == MartialSupportEffectKind.YuSplashBolt)
        {
            Vector2 impact = closest.Center;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (MartialCombatMath.CanStrike(npc) && MartialCombatMath.Near(impact, SplashRadius, npc.Hitbox)
                    && MartialCombatMath.Visible(impact, npc))
                    MartialSupport.StrikeOnce(owner, npc, impact, attack, .54f, .32f, affected);
            }
            Spawn(Projectile.GetSource_FromAI(), owner, MartialSupportEffectKind.YuSplashFlash,
                MartialCombatMath.KeepInWorld(impact), Vector2.Zero, attack, SplashRadius);
        }
        Projectile.Kill();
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
        MartialSupportEffectKind.YuWindBlade or MartialSupportEffectKind.YuHomingBolt
            or MartialSupportEffectKind.YuUmbrellaBolt or MartialSupportEffectKind.YuUmbrellaHomingBolt => YuColor,
        MartialSupportEffectKind.YuSplashBolt or MartialSupportEffectKind.YuSplashFlash => new Color(233, 159, 255),
        MartialSupportEffectKind.DustCatchFlash => DustArt.Gold,
        _ => WindColor
    };

    private void Animate()
    {
        if (age == 1 && !Homing && Kind is not (MartialSupportEffectKind.YuUmbrellaBolt
            or MartialSupportEffectKind.LinHealRing))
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
            case MartialSupportEffectKind.YuWindBlade:
                var texture = TextureAssets.Projectile[Type].Value;
                float scale = Kind == MartialSupportEffectKind.LinGust ? 1.45f : 1.03f;
                DustArt.Sprite(texture, center - direction * 13f, direction.ToRotation(), scale * 1.1f, color * (.45f * fade));
                DustArt.Sprite(texture, center, direction.ToRotation(), scale, Color.Lerp(color, Color.White, .29f) * fade);
                break;
            case MartialSupportEffectKind.YuHomingBolt:
            case MartialSupportEffectKind.YuSplashBolt:
            case MartialSupportEffectKind.YuUmbrellaBolt:
            case MartialSupportEffectKind.YuUmbrellaHomingBolt:
                if (Homing)
                    DrawHomingRibbon(center, color, fade);
                else
                {
                    DustArt.Line(center - direction * 20f, center + direction * 6f, color * (.65f * fade), 5f);
                    DustArt.Line(center - direction * 9f, center + direction * 8f, Color.Lerp(color, Color.White, .45f) * fade, 2f);
                }
                break;
            case MartialSupportEffectKind.LinMend:
                Vector2 target = center + Projectile.velocity;
                if (Projectile.velocity.LengthSquared() > 4f)
                    DustArt.Line(center, target, color * (.57f * fade), 3f);
                DustArt.Ring(target, 12f + age * .8f, 14, color * (.8f * fade), 2f, age * .075f);
                break;
            case MartialSupportEffectKind.LinShield:
            case MartialSupportEffectKind.YiLift:
                DustArt.Ring(center, 23f + age * .4f, 16, color * (.78f * fade), 2f, age * .095f);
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
                DustArt.Ring(hand, catchRadius, 14, DustArt.Gold * (.39f * (1f - catchProgress)),
                    1.5f, age * .12f);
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
        for (int i = 0; i < 12; i++)
        {
            float along = (i + drift) / 12f;
            Vector2 tip = center + path * along + up * MathF.Sin(along * 21f + age * .1f) * 13f;
            if (along > .05f)
            {
                DustArt.Line(tip - direction * 13f + up * 5f, tip, color * (.66f * fade), 2f);
                DustArt.Line(tip - direction * 13f - up * 5f, tip, color * (.66f * fade), 2f);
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

    private void DrawHomingRibbon(Vector2 center, Color color, float fade)
    {
        Vector2 previous = center;
        int count = Math.Min(homingTrailLength, homingTrail.Length);
        for (int i = 0; i < count; i++)
        {
            Vector2 past = homingTrail[i];
            Vector2 segment = past - previous;
            if (segment.LengthSquared() > 1f)
            {
                Vector2 normal = segment.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
                float wave = MathF.Sin(age * .48f + i * .87f) * 4f;
                Vector2 knot = Vector2.Lerp(previous, past, .5f) + normal * wave;
                float opacity = .67f * (1f - i / (float)homingTrail.Length) * fade;
                DustArt.Line(previous, knot, color * opacity, 2.4f);
                DustArt.Line(knot, past, Color.Lerp(color, Color.White, .28f) * opacity, 1.8f);
            }
            previous = past;
        }
    }
}
