using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace DrunkenTwinForms.Common;

internal static class DustCombatMath
{
    internal static bool Authority => Main.netMode != NetmodeID.MultiplayerClient;

    internal static bool Finite(Vector2 position) => float.IsFinite(position.X) && float.IsFinite(position.Y);

    internal static bool CanStrike(NPC npc) => npc.active && npc.life > 0 && !npc.friendly && !npc.dontTakeDamage
        && (npc.CanBeChasedBy() || npc.type == NPCID.TargetDummy);

    internal static bool CanControl(NPC npc) => npc.type != NPCID.TargetDummy && !npc.boss
        && npc.realLife < 0 && !NPCID.Sets.ShouldBeCountedAsBoss[npc.type] && npc.knockBackResist > 0f
        && npc.type is not (NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail or NPCID.SkeletronHand
            or NPCID.PrimeCannon or NPCID.PrimeSaw or NPCID.PrimeVice or NPCID.PrimeLaser);

    internal static bool InWorld(Vector2 center) => Finite(center)
        && center.X >= 48f && center.Y >= 48f
        && center.X < Main.maxTilesX * 16f - 48f && center.Y < Main.maxTilesY * 16f - 48f;

    internal static bool Visible(Vector2 origin, NPC target) => InWorld(origin) && InWorld(target.Center)
        && Collision.CanHitLine(origin, 1, 1, target.position, target.width, target.height);

    internal static bool Visible(Vector2 origin, Vector2 target) => InWorld(origin) && InWorld(target)
        && Collision.CanHitLine(origin, 1, 1, target, 1, 1);

    internal static bool InRadius(Vector2 center, float radius, Rectangle target)
    {
        var nearest = new Vector2(MathHelper.Clamp(center.X, target.Left, target.Right),
            MathHelper.Clamp(center.Y, target.Top, target.Bottom));
        return Vector2.DistanceSquared(center, nearest) <= radius * radius;
    }

    internal static bool OpenBox(Vector2 position, int width, int height) => InWorld(position)
        && InWorld(position + new Vector2(width, height)) && !Collision.SolidCollision(position, width, height);

    internal static bool ClearPlayerPath(Player player, Vector2 destinationCenter)
    {
        int width = player.width;
        int height = player.height;
        Vector2 start = player.position;
        Vector2 destination = destinationCenter - new Vector2(width, height) * .5f;
        if (!OpenBox(destination, width, height) || Collision.LavaCollision(destination, width, height)
            || !Collision.CanHitLine(start, width, height, destination, width, height))
            return false;

        Vector2 displacement = destination - start;
        int steps = Math.Max(1, (int)MathF.Ceiling(displacement.Length() / 4f));
        Vector2 step = displacement / steps;
        for (int i = 0; i < steps; i++)
        {
            Vector2 position = start + step * i;
            if (!OpenBox(position + step, width, height)
                || Vector2.DistanceSquared(Collision.TileCollision(position, step, width, height,
                    gravDir: (int)player.gravDir), step) > .01f)
                return false;
        }
        return true;
    }

    internal static void Pull(NPC npc, Vector2 center, float strength)
    {
        if (!npc.active || !CanControl(npc) || !Visible(center, npc))
            return;
        Vector2 toward = center - npc.Center;
        if (toward.LengthSquared() < 24f * 24f)
            return;
        Vector2 impulse = toward.SafeNormalize(Vector2.Zero) * strength * MathHelper.Clamp(npc.knockBackResist, .28f, 1f);
        Vector2 velocity = npc.velocity + impulse;
        npc.velocity = Collision.TileCollision(npc.position, velocity, npc.width, npc.height);
        npc.netUpdate = true;
    }
}

internal readonly record struct DustAttack(int Damage, float Knockback, int Crit)
{
    internal static DustAttack From(Player player, Item item) => new(player.GetWeaponDamage(item),
        player.GetWeaponKnockback(item, item.knockBack), player.GetWeaponCrit(item));
}
