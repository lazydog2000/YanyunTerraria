using System;
using System.IO;
using DrunkenTwinForms.Content.Buffs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Common;

internal static class YuLinks
{
    internal const int BoneDuration = 240;
    internal const int PlanteraBoneDuration = 360;
    internal const int AirborneDuration = 150;
    internal const int ChainDuration = 300;
    internal const int SilenceDuration = 180;

    private const float BoneProjectileMultiplier = 1.15f;
    private const float AirborneProjectileMultiplier = 1.15f;
    private const float ChainProjectileMultiplier = 1.20f;
    internal const float PlanteraUniversalMultiplier = BoneProjectileMultiplier;

    private static int BoneBuff => ModContent.BuffType<YuBoneBuff>();
    private static int AirborneBuff => ModContent.BuffType<YuAirborneBuff>();
    private static int ChainBuff => ModContent.BuffType<YuChainBuff>();
    private static int SilenceBuff => ModContent.BuffType<YuSilenceBuff>();

    internal static void ApplyBone(NPC npc, int tier)
    {
        NPC target = GetTarget(npc);
        if (target == null)
            return;

        bool plantera = tier >= DustTempering.PlanteraTier;
        SetLink(target, BoneBuff, plantera ? PlanteraBoneDuration : BoneDuration);
        if (plantera)
        {
            target.GetGlobalNPC<YuLinkGlobalNPC>().ExtendPlanteraBone(PlanteraBoneDuration);
        }
    }

    internal static void ApplyAirborne(NPC npc, int duration = AirborneDuration) => Apply(npc, AirborneBuff, duration);

    internal static void ApplyChain(NPC npc) => Apply(npc, ChainBuff, ChainDuration);

    internal static void ApplySilence(NPC npc, int duration = SilenceDuration) => Apply(npc, SilenceBuff, duration);

    internal static bool HasBone(NPC npc) => HasBuff(npc, BoneBuff);

    internal static bool HasAirborne(NPC npc) => HasBuff(npc, AirborneBuff);

    internal static bool HasChain(NPC npc) => HasBuff(npc, ChainBuff);

    internal static bool HasSilence(NPC npc) => HasBuff(npc, SilenceBuff);

    internal static bool CanPursue(NPC npc) => HasAirborne(npc) || HasBone(npc);

    internal static bool IsBlockableHostile(Projectile projectile)
    {
        return projectile is { active: true, hostile: true, friendly: false, damage: > 0 }
            && ProjectileCanMove(projectile) && !IsContinuousBeam(projectile.type);
    }

    internal static void BlockHostile(Projectile projectile)
    {
        if (!IsBlockableHostile(projectile))
            return;

        ShowBlockedProjectile(projectile);
        if (MartialCombatMath.Authority)
            projectile.Kill();
    }

    internal static float ProjectileDamageMultiplier(NPC npc)
    {
        float multiplier = 1f;
        if (HasBone(npc))
            multiplier = BoneProjectileMultiplier;
        if (HasAirborne(npc))
            multiplier = Math.Max(multiplier, AirborneProjectileMultiplier);
        if (HasChain(npc))
            multiplier = Math.Max(multiplier, ChainProjectileMultiplier);

        return multiplier;
    }

    private static void Apply(NPC npc, int buffType, int duration)
    {
        NPC target = GetTarget(npc);
        if (target == null)
            return;

        SetLink(target, buffType, duration);
    }

    private static void SetLink(NPC target, int buffType, int duration)
    {
        // The statuses also mark bosses. Physical crowd control remains checked by the skill.
        target.buffImmune[buffType] = false;
        target.AddBuff(buffType, duration);
        target.netUpdate = true;
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.NPCBuffs, number: target.whoAmI);
    }

    private static bool HasBuff(NPC npc, int buffType)
    {
        if (npc == null || !npc.active)
            return false;

        NPC target = MartialCombatMath.Root(npc);
        return target.active && target.HasBuff(buffType);
    }

    private static NPC GetTarget(NPC npc)
    {
        if (!MartialCombatMath.Authority || npc == null || !MartialCombatMath.CanStrike(npc))
            return null;

        return MartialCombatMath.Root(npc);
    }

    private static bool ProjectileCanMove(Projectile projectile) => projectile.velocity.LengthSquared() >= .36f;

    private static bool IsContinuousBeam(int type) => type is
        ProjectileID.PhantasmalDeathray or
        ProjectileID.CultistBossLightningOrbArc or
        ProjectileID.DeathLaser or
        ProjectileID.PinkLaser or
        ProjectileID.EyeLaser or
        ProjectileID.VortexLaser or
        ProjectileID.NebulaLaser or
        ProjectileID.LastPrismLaser or
        ProjectileID.MoonlordTurretLaser or
        ProjectileID.ChargedBlasterLaser or
        ProjectileID.StardustSoldierLaser;

    private static void ShowBlockedProjectile(Projectile projectile)
    {
        if (Main.dedServ)
            return;

        for (int index = 0; index < 5; index++)
        {
            Vector2 velocity = Main.rand.NextVector2Circular(2.4f, 2.4f);
            Dust shard = Dust.NewDustPerfect(projectile.Center, DustID.PurpleTorch, velocity, 80,
                new Color(194, 173, 255), Main.rand.NextFloat(.5f, .84f));
            shard.noGravity = true;
        }
    }
}

public sealed class YuLinkGlobalNPC : GlobalNPC
{
    private int planteraBoneTicks;

    public override bool InstancePerEntity => true;

    public override void OnSpawn(NPC npc, IEntitySource source) => planteraBoneTicks = 0;

    public override void PostAI(NPC npc)
    {
        if (planteraBoneTicks <= 0)
            return;

        if (!YuLinks.HasBone(npc) || --planteraBoneTicks <= 0)
        {
            planteraBoneTicks = 0;
            npc.netUpdate = true;
        }
    }

    public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
    {
        float multiplier = UniversalMultiplier(npc);
        if (modifiers.DamageType is YuBallisticDamage)
            multiplier = Math.Max(multiplier, YuLinks.ProjectileDamageMultiplier(npc));
        if (multiplier > 1f)
            modifiers.FinalDamage *= multiplier;
    }

    public override void ModifyHitByProjectile(NPC npc, Projectile projectile, ref NPC.HitModifiers modifiers)
    {
        if (!projectile.friendly || projectile.DamageType is YuBallisticDamage || !IsBallistic(projectile))
            return;

        float total = YuLinks.ProjectileDamageMultiplier(npc);
        float universal = UniversalMultiplier(npc);
        if (total > universal)
            modifiers.FinalDamage *= total / universal;
    }

    public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter binaryWriter) =>
        binaryWriter.Write((ushort)planteraBoneTicks);

    public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader binaryReader) =>
        planteraBoneTicks = binaryReader.ReadUInt16();

    internal void ExtendPlanteraBone(int ticks) => planteraBoneTicks = Math.Max(planteraBoneTicks, ticks);

    private static float UniversalMultiplier(NPC npc)
    {
        NPC target = MartialCombatMath.Root(npc);
        return target.GetGlobalNPC<YuLinkGlobalNPC>().planteraBoneTicks > 0 && YuLinks.HasBone(target)
            ? YuLinks.PlanteraUniversalMultiplier : 1f;
    }

    private static bool IsBallistic(Projectile projectile) => projectile.DamageType.CountsAsClass(DamageClass.Magic)
        || projectile.DamageType.CountsAsClass(DamageClass.Ranged);
}

public sealed class YuLinkGlobalProjectile : GlobalProjectile
{
    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        if (!MartialCombatMath.Authority || !YuLinks.IsBlockableHostile(projectile)
            || source is not EntitySource_Parent { Entity: NPC shooter }
            || !YuLinks.HasSilence(shooter))
            return;

        YuLinks.BlockHostile(projectile);
    }
}
