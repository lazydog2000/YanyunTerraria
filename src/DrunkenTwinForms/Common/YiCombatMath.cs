using System;
using System.Collections.Generic;
using DrunkenTwinForms.Content.Buffs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

internal readonly record struct YiTarget(NPC Entity, ulong Identity)
{
    internal static YiTarget From(NPC npc) => new(npc, npc.GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().EnsureIdentity());
    internal bool IsCurrent => Entity != null && MartialCombatMath.CanStrike(Entity) && Main.npc[Entity.whoAmI] == Entity
        && Entity.GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().EnsureIdentity() == Identity;
}

internal static class YiCombatMath
{
    internal static bool HasInk(NPC npc) => MartialCombatMath.Root(npc).HasBuff(ModContent.BuffType<YiInkBuff>());

    internal static void BuffPlayer<T>(Player player, int ticks) where T : ModBuff
    {
        int type = ModContent.BuffType<T>();
        int index = player.FindBuffIndex(type);
        if (index >= 0 && player.buffTime[index] >= ticks - 30)
            return;
        player.AddBuff(type, ticks);
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.PlayerBuffs, number: player.whoAmI);
    }

    internal static void BuffEnemy<T>(NPC npc, int ticks) where T : ModBuff
    {
        NPC target = MartialCombatMath.Root(npc);
        int type = ModContent.BuffType<T>();
        int index = target.FindBuffIndex(type);
        if (index >= 0 && target.buffTime[index] >= ticks - 24)
            return;
        target.buffImmune[type] = false;
        target.AddBuff(type, ticks);
        target.netUpdate = true;
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.NPCBuffs, number: target.whoAmI);
    }

    internal static void Root(NPC npc, int ticks)
    {
        if (MartialCombatMath.CanImmobilize(npc))
            BuffEnemy<YiRootBuff>(npc, ticks);
    }

    internal static void Lift(NPC npc, int ticks)
    {
        if (!MartialCombatMath.CanControl(npc))
            return;
        YuLinks.ApplyAirborne(npc, ticks);
        npc.velocity.Y = Math.Min(npc.velocity.Y, -5.8f);
        npc.netUpdate = true;
    }

    internal static IEnumerable<NPC> InCircle(Vector2 center, float radius)
    {
        foreach (NPC npc in Main.npc)
            if (MartialCombatMath.CanStrike(npc) && MartialCombatMath.Near(center, radius, npc.Hitbox)
                && MartialCombatMath.Visible(center, npc))
                yield return npc;
    }
}
