using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common.Growth;

internal sealed class JingyuanUse(Item item)
{
    internal Item Item { get; } = item;
    internal bool Credited;
}

// The owning client evaluates vanilla weapon hits. These hooks award only in single player.
public sealed class JingyuanNativeItem : GlobalItem
{
    public override void UseAnimation(Item item, Player player)
    {
        if (Main.netMode == NetmodeID.SinglePlayer && item.ModItem == null && item.damage > 0)
            player.GetModPlayer<JingyuanPlayer>().NativeUse = new JingyuanUse(item);
    }
}

public sealed class JingyuanNativeProjectile : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    internal JingyuanUse Use { get; private set; }

    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        if (Main.netMode != NetmodeID.SinglePlayer || projectile.hostile || !projectile.friendly
            || projectile.minion || projectile.sentry || ProjectileID.Sets.MinionShot[projectile.type]
            || ProjectileID.Sets.SentryShot[projectile.type])
            return;
        if (source is EntitySource_ItemUse { Entity: Player player } itemUse && player.whoAmI == projectile.owner
            && player.GetModPlayer<JingyuanPlayer>().NativeUse is { } use && ReferenceEquals(use.Item, itemUse.Item))
            Use = use;
    }
}

public sealed class JingyuanNativeRecovery : ModSystem
{
    public override void Load()
    {
        On_Player.QuickHeal += QuickHeal;
        On_Player.Heal += Heal;
    }

    public override void Unload()
    {
        On_Player.QuickHeal -= QuickHeal;
        On_Player.Heal -= Heal;
    }

    private static void QuickHeal(On_Player.orig_QuickHeal original, Player player)
    {
        if (Main.netMode != NetmodeID.SinglePlayer || !MartialCombatMath.Available(player))
        {
            original(player);
            return;
        }

        var state = player.GetModPlayer<JingyuanPlayer>();
        if (state.HealingBefore != 0)
        {
            original(player);
            return;
        }

        state.HealingBefore = player.statLife;
        try
        {
            original(player);
            bool credited = false;
            state.RewardHealing(state.HealingBefore, ref credited);
        }
        finally
        {
            state.HealingBefore = 0;
        }
    }

    private static void Heal(On_Player.orig_Heal original, Player player, int amount)
    {
        int before = player.statLife;
        original(player, amount);
        if (Main.netMode == NetmodeID.SinglePlayer
            && player.GetModPlayer<JingyuanPlayer>() is { HealingBefore: 0 } state)
        {
            bool credited = false;
            state.RewardHealing(before, ref credited);
        }
    }
}
