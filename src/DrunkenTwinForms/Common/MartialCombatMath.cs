using System;
using System.Collections.Generic;
using DrunkenTwinForms.Common.Growth;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

internal readonly record struct MartialAttack(int Damage, float Knockback, int Crit, int Tier)
{
    internal JingyuanPrimaryCredit PrimaryCredit { get; init; }
    internal bool Dungeon => Tier >= DustTempering.DungeonTier;
    internal bool Hardmode => Tier >= DustTempering.HardmodeTier;
    internal bool Plantera => Tier >= DustTempering.PlanteraTier;

    internal static MartialAttack From(Player player, bool primary = false)
    {
        Item item = player.HeldItem;
        return new MartialAttack(player.GetWeaponDamage(item), player.GetWeaponKnockback(item, item.knockBack),
            player.GetWeaponCrit(item), DustTempering.EffectiveTier(item))
        {
            PrimaryCredit = primary ? player.GetModPlayer<JingyuanPlayer>().BeginPrimary() : null
        };
    }
}

internal static class MartialCombatMath
{
    internal static bool Authority => Main.netMode != NetmodeID.MultiplayerClient;
    internal static bool Finite(Vector2 vector) => float.IsFinite(vector.X) && float.IsFinite(vector.Y);

    internal static bool Available(Player player) => player.active && !player.dead && !player.ghost;

    internal static bool Allied(Player caster, Player target) => Available(target)
        && (target == caster || (caster.team != 0 && caster.team == target.team));

    internal static IEnumerable<Player> Allies(Player caster)
    {
        for (int index = 0; index < Main.maxPlayers; index++)
        {
            Player player = Main.player[index];
            if (Allied(caster, player))
                yield return player;
        }
    }

    internal static bool CanStrike(NPC npc) => npc.active && npc.life > 0 && !npc.friendly && !npc.dontTakeDamage
        && (npc.type == NPCID.TargetDummy || (!npc.immortal && npc.CanBeChasedBy()));

    internal static bool CanAutoTarget(NPC npc) => npc.type != NPCID.TargetDummy && CanStrike(npc);

    internal static bool CanControl(NPC npc) => CanImmobilize(npc) && npc.knockBackResist > 0f;

    internal static bool CanImmobilize(NPC npc) => CanStrike(npc) && npc.type != NPCID.TargetDummy
        && !npc.boss && npc.realLife < 0 && !NPCID.Sets.ShouldBeCountedAsBoss[npc.type]
        && npc.type is not (NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail or NPCID.SkeletronHand
            or NPCID.PrimeCannon or NPCID.PrimeSaw or NPCID.PrimeVice or NPCID.PrimeLaser);

    internal static NPC Root(NPC npc) => (uint)npc.realLife < Main.maxNPCs && Main.npc[npc.realLife].active
        ? Main.npc[npc.realLife] : npc;

    internal static bool Strike(Player owner, NPC npc, Vector2 origin, MartialAttack attack, float power,
        float knockback, bool ballistic = false)
    {
        if (!Authority || !Available(owner) || !CanStrike(npc) || attack.Damage <= 0)
            return false;

        NPC root = Root(npc);
        int before = root.life;
        int damage = Math.Max(1, (int)MathF.Round(attack.Damage * power));
        bool crit = Main.rand.Next(100) < attack.Crit;
        int side = npc.Center.X >= origin.X ? 1 : -1;
        npc.PlayerInteraction(owner.whoAmI);
        if (root != npc)
            root.PlayerInteraction(owner.whoAmI);
        owner.ApplyDamageToNPC(npc, damage, attack.Knockback * knockback, side, crit,
            ballistic ? ModContent.GetInstance<YuBallisticDamage>() : DamageClass.MeleeNoSpeed, damageVariation: true);
        int damageDone = before - Math.Max(0, root.life);
        attack.PrimaryCredit?.Reward(owner, npc, damageDone);
        return damageDone > 0 || !root.active || npc.type == NPCID.TargetDummy;
    }

    internal static bool Near(Vector2 center, float radius, Rectangle rectangle)
    {
        Vector2 nearest = Vector2.Clamp(center, rectangle.TopLeft(), rectangle.BottomRight());
        return Vector2.DistanceSquared(center, nearest) <= radius * radius;
    }

    internal static bool Along(Vector2 start, Vector2 end, float width, Rectangle rectangle)
    {
        float collision = 0f;
        return Collision.CheckAABBvLineCollision(rectangle.TopLeft(), rectangle.Size(), start, end, width, ref collision);
    }

    internal static bool Visible(Vector2 origin, Entity target) => Collision.CanHitLine(origin, 1, 1,
        target.position, target.width, target.height);

    internal static Vector2 KeepInWorld(Vector2 point, float pad = 36f) => Vector2.Clamp(point,
        new Vector2(Main.leftWorld + pad, Main.topWorld + pad), new Vector2(Main.rightWorld - pad, Main.bottomWorld - pad));

    internal static NPC NearestEnemy(Vector2 from, float reach, Vector2 priority, float aimRadius = float.PositiveInfinity)
    {
        NPC best = null;
        float bestDistance = aimRadius * aimRadius;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!CanAutoTarget(npc) || Vector2.DistanceSquared(from, npc.Center) > reach * reach)
                continue;
            float distance = Vector2.DistanceSquared(priority, npc.Center);
            if (distance <= bestDistance && Visible(from, npc))
            {
                best = npc;
                bestDistance = distance;
            }
        }
        return best;
    }

    internal static Player MostWounded(Player caster, Vector2 center, float radius)
    {
        Player best = null;
        float lowestFraction = 1f;
        foreach (Player player in Allies(caster))
        {
            if (player.statLifeMax2 <= 0 || !Near(center, radius, player.Hitbox))
                continue;
            float fraction = player.statLife / (float)player.statLifeMax2;
            if (fraction < lowestFraction)
            {
                best = player;
                lowestFraction = fraction;
            }
        }
        return best;
    }

    internal static void Pull(NPC npc, Vector2 destination)
    {
        if (!CanControl(npc))
            return;
        Vector2 displacement = destination - npc.Center;
        int steps = Math.Min(80, (int)MathF.Ceiling(displacement.Length() / 5f));
        if (steps == 0)
            return;

        Vector2 step = displacement / steps;
        for (int i = 0; i < steps; i++)
        {
            Vector2 next = npc.position + step;
            if (KeepInWorld(next) != next || KeepInWorld(next + npc.Size) != next + npc.Size
                || Collision.SolidCollision(next, npc.width, npc.height)
                || Vector2.DistanceSquared(Collision.TileCollision(npc.position, step, npc.width, npc.height), step) > .01f)
                break;
            npc.position = next;
        }
        npc.velocity = Vector2.Zero;
        npc.netUpdate = true;
    }

    internal static void Push(NPC npc, Vector2 from, float strength)
    {
        if (!CanControl(npc))
            return;
        Vector2 direction = (npc.Center - from).SafeNormalize(Vector2.UnitX);
        Vector2 velocity = direction * (strength * MathHelper.Clamp(npc.knockBackResist, .4f, 1f));
        if (!npc.noGravity)
            velocity.Y = Math.Min(velocity.Y, -2f);
        npc.velocity = Collision.TileCollision(npc.position, velocity, npc.width, npc.height);
        npc.netUpdate = true;
    }
}
