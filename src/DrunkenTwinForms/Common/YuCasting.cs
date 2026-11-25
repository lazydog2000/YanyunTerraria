using System;
using Terraria;
using Terraria.ID;

namespace DrunkenTwinForms.Common;

internal enum YuMove : byte { Primary, Martial, Special, FollowUp }

internal static class YuCasting
{
    private const int ManaRegenPause = 45;

    internal static bool CanPay(Player player, int mana) =>
        CanCast(player) && player.CheckMana(player.HeldItem, ManaCost(player, mana), blockQuickMana: true);

    internal static int ManaCost(Player player, int mana) => Math.Max(0, (int)(mana * player.manaCost));

    internal static bool Pay(Player player, int mana, int minimumMana = 0)
    {
        int cost = Math.Max(minimumMana, ManaCost(player, mana));
        if (!CanCast(player) || !player.CheckMana(player.HeldItem, cost, pay: true, blockQuickMana: true))
            return false;

        if (cost > 0)
        {
            PauseRegen(player);
            player.GetModPlayer<MartialCombatPlayer>().SyncYuMana(restored: 0, spent: true);
        }
        return true;
    }

    internal static void Restore(Player player, int mana)
    {
        if (!CanCast(player))
            return;

        int restored = Math.Min(mana, player.statManaMax2 - player.statMana);
        if (restored <= 0)
            return;
        player.statMana += restored;
        if (Main.netMode == NetmodeID.Server)
            player.GetModPlayer<MartialCombatPlayer>().SyncYuMana(restored, spent: false);
        else
            player.ManaEffect(restored);
    }

    internal static void ApplyManaUpdate(Player player, int mana, int restored, bool spent)
    {
        player.statMana = Math.Clamp(mana, 0, player.statManaMax2);
        if (spent)
            PauseRegen(player);
        if (restored > 0)
            player.ManaEffect(restored);
        NetMessage.SendData(MessageID.PlayerMana, number: player.whoAmI);
    }

    private static bool CanCast(Player player) => MartialCombatMath.Authority && MartialCombatMath.Available(player);

    private static void PauseRegen(Player player) =>
        player.manaRegenDelay = Math.Max(player.manaRegenDelay, ManaRegenPause);
}
