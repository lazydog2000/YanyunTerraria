using System.Collections.Generic;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;

namespace DrunkenTwinForms.Content.Projectiles;

internal static class MartialSupport
{
    internal static void Execute(MartialTechniqueKind kind, Player owner, Vector2 aimDirection, Vector2 aimTarget,
        MartialAttack attack, IEntitySource source)
    {
        if (!MartialCombatMath.Authority || !MartialCombatMath.Available(owner) || attack.Damage <= 0)
            return;

        Vector2 origin = MartialCombatMath.KeepInWorld(owner.MountedCenter);
        switch (kind)
        {
            case MartialTechniqueKind.DustUmbrellaBasic:
                MartialCombatPlayer combat = owner.GetModPlayer<MartialCombatPlayer>();
                bool quickThrow = combat.DustQuickThrowQueued;
                if (MartialUmbrella.Deploy(source, owner, origin, aimDirection, MartialUmbrellaKind.Dust, attack,
                    quickThrow ? DustUmbrellaCast.Quick : DustUmbrellaCast.Basic) && quickThrow)
                    combat.ConsumeDustQuickThrow();
                break;
            case MartialTechniqueKind.DustUmbrellaSpecial:
                MartialUmbrella.Deploy(source, owner, origin, aimDirection, MartialUmbrellaKind.Dust, attack, DustUmbrellaCast.Special);
                break;
            case MartialTechniqueKind.LinFanMartial:
                EmergencyHeal(source, owner, origin, aimDirection, aimTarget, attack);
                break;
            case MartialTechniqueKind.LinFanSpecial:
                MartialSupportEffect.Spawn(source, owner, MartialSupportEffectKind.LinGust, origin,
                    aimDirection * 16f, attack, attack.Plantera ? 1 : 0);
                break;
            case MartialTechniqueKind.LinUmbrellaMartial:
                owner.GetModPlayer<MartialCombatPlayer>().GrantShield();
                MartialSupportEffect.Spawn(source, owner, MartialSupportEffectKind.LinShield, origin, Vector2.Zero, attack);
                break;
            case MartialTechniqueKind.LinUmbrellaSpecial:
                MartialUmbrella.Deploy(source, owner, origin, aimDirection, MartialUmbrellaKind.Lin, attack);
                break;
            case MartialTechniqueKind.YuFanMartial:
                MartialSupportEffect.Spawn(source, owner, MartialSupportEffectKind.YuWindBlade, origin,
                    aimDirection * 22f, attack);
                break;
            case MartialTechniqueKind.YuFanSpecial:
                LaunchHomingBolts(source, owner, origin, aimDirection, aimTarget, attack);
                break;
            case MartialTechniqueKind.YuUmbrellaMartial:
                for (int i = -2; i <= 2; i++)
                    MartialSupportEffect.Spawn(source, owner, MartialSupportEffectKind.YuUmbrellaBolt, origin,
                        aimDirection.RotatedBy(i * .16f) * 16f, attack);
                break;
            case MartialTechniqueKind.YuUmbrellaSpecial:
                MartialUmbrella.Deploy(source, owner, origin, aimDirection, MartialUmbrellaKind.Yu, attack);
                break;
            case MartialTechniqueKind.YiFanMartial:
                owner.GetModPlayer<MartialCombatPlayer>().SetVelocity(new Vector2(owner.velocity.X, -11f * owner.gravDir));
                MartialSupportEffect.Spawn(source, owner, MartialSupportEffectKind.YiLift, origin, Vector2.Zero, attack);
                break;
            case MartialTechniqueKind.YiFanSpecial:
                Vector2 end = WindLaneEnd(origin, aimDirection, attack.Dungeon ? 610f : 420f);
                MartialSupportEffect.Spawn(source, owner, MartialSupportEffectKind.YiWindLane, origin,
                    end - origin, attack, attack.Plantera ? 1 : 0);
                break;
            case MartialTechniqueKind.YiDrumMartial:
                DrumPush(source, owner, origin, attack);
                break;
            case MartialTechniqueKind.YiDrumSpecial:
                DrumHaste(source, owner, origin, attack);
                break;
        }
    }

    internal static void ShowDustCatch(Player owner)
    {
        MartialSupportEffect.Spawn(owner.GetSource_ItemUse(owner.HeldItem), owner, MartialSupportEffectKind.DustCatchFlash,
            MartialCombatMath.KeepInWorld(owner.MountedCenter), Vector2.Zero, MartialAttack.From(owner), 48);
    }

    internal static bool StrikeOnce(Player owner, NPC npc, Vector2 origin, MartialAttack attack, float power,
        float knockback, HashSet<int> hitRoots)
    {
        int root = MartialCombatMath.Root(npc).whoAmI;
        if (hitRoots.Contains(root) || !MartialCombatMath.Strike(owner, npc, origin, attack, power, knockback))
            return false;

        hitRoots.Add(root);
        return true;
    }

    private static void EmergencyHeal(IEntitySource source, Player owner, Vector2 origin, Vector2 direction,
        Vector2 aim, MartialAttack attack)
    {
        float reach = attack.Dungeon ? 560f : 400f;
        Vector2 end = MartialCombatMath.KeepInWorld(origin + direction * reach);
        Player target = owner;
        float closestToAim = float.PositiveInfinity;
        foreach (Player ally in MartialCombatMath.Allies(owner))
        {
            if (ally == owner || Vector2.Dot(ally.Center - origin, direction) <= 0f
                || !MartialCombatMath.Near(origin, reach, ally.Hitbox) || !MartialCombatMath.Along(origin, end, 46f, ally.Hitbox)
                || !MartialCombatMath.Visible(origin, ally))
                continue;

            float distance = Vector2.DistanceSquared(aim, ally.Center);
            if (distance < closestToAim)
            {
                target = ally;
                closestToAim = distance;
            }
        }

        target.GetModPlayer<MartialCombatPlayer>().Heal(28);
        MartialSupportEffect.Spawn(source, owner, MartialSupportEffectKind.LinMend, origin, target.MountedCenter - origin, attack);
    }

    private static void LaunchHomingBolts(IEntitySource source, Player owner, Vector2 origin, Vector2 direction,
        Vector2 aim, MartialAttack attack)
    {
        NPC target = MartialCombatMath.NearestEnemy(origin, 620f, aim, 280f)
            ?? MartialCombatMath.NearestEnemy(origin, 480f, origin);
        int count = attack.Dungeon ? 5 : 4;
        for (int i = 0; i < count; i++)
        {
            MartialSupportEffectKind kind = attack.Plantera && i == count - 1
                ? MartialSupportEffectKind.YuSplashBolt : MartialSupportEffectKind.YuHomingBolt;
            Vector2 velocity = direction.RotatedBy((i - (count - 1) * .5f) * .18f) * 16f;
            MartialSupportEffect.Spawn(source, owner, kind, origin, velocity, attack, target == null ? 0 : target.whoAmI + 1);
        }
    }

    private static Vector2 WindLaneEnd(Vector2 origin, Vector2 direction, float length)
    {
        Vector2 end = MartialCombatMath.KeepInWorld(origin + direction * length);
        if (Collision.CanHitLine(origin, 1, 1, end, 1, 1))
            return end;

        Vector2 clear = origin;
        for (int i = 0; i < 8; i++)
        {
            Vector2 middle = (clear + end) * .5f;
            if (Collision.CanHitLine(origin, 1, 1, middle, 1, 1))
                clear = middle;
            else
                end = middle;
        }
        return clear;
    }

    private static void DrumPush(IEntitySource source, Player owner, Vector2 center, MartialAttack attack)
    {
        const int radius = 164;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (MartialCombatMath.Near(center, radius, npc.Hitbox) && MartialCombatMath.Visible(center, npc))
                MartialCombatMath.Push(npc, center, 11f);
        }
        MartialSupportEffect.Spawn(source, owner, MartialSupportEffectKind.YiDrumPulse, center, Vector2.Zero, attack, radius);
    }

    private static void DrumHaste(IEntitySource source, Player owner, Vector2 center, MartialAttack attack)
    {
        int radius = attack.Dungeon ? 385 : 270;
        foreach (Player ally in MartialCombatMath.Allies(owner))
        {
            if (MartialCombatMath.Near(center, radius, ally.Hitbox))
                ally.GetModPlayer<MartialCombatPlayer>().GrantDrumHaste(attack.Plantera);
        }
        MartialSupportEffect.Spawn(source, owner, MartialSupportEffectKind.YiDrumHaste, center, Vector2.Zero, attack, radius);
    }
}
