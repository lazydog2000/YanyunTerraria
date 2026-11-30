using System;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.NPCs.Bosses;
using DrunkenTwinForms.Content.Projectiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common.Growth;

public sealed partial class InnerWayPlayer
{
    private const ulong CombatGrace = 360;
    private const ulong StackInterval = 20;
    private const ulong SeasonTime = 240;
    private const ulong SeasonInterval = 180;
    private ulong combatUntil, unhurtSince, stackUntil, nextStack, parryUntil, nextExhaustedHeal;
    private ulong seasonUntil, nextSeason, nextRecovery;
    private int stacks, season, previousWeapon;
    private bool inCombat;
    internal bool DirectHit { get; set; }

    public override void ModifyWeaponDamage(Item item, ref StatModifier damage)
    {
        if (item.ModItem is not MartialWeapon weapon)
            return;
        var combat = Player.GetModPlayer<MartialCombatPlayer>();
        switch (weapon.Kind)
        {
            case MartialWeaponKind.ZunKnuckles or MartialWeaponKind.ZunBlades:
                damage *= 1f + Bonus(InnerWay.YizuiQianqiu, combat.ZunEmpowerTicks > 0 ? .06f : .03f, .01f);
                break;
            case MartialWeaponKind.HongSword or MartialWeaponKind.HongSpear:
                damage *= 1f + Bonus(InnerWay.WumingXinfa, combat.NamelessShieldTicks > 0 ? .06f : .03f, .01f);
                break;
            case MartialWeaponKind.YuFan or MartialWeaponKind.YuUmbrella:
                damage *= 1f + Bonus(InnerWay.HuashangYueling,
                    combat.DeployedUmbrella is { Kind: MartialUmbrellaKind.Yu } ? .06f : .03f, .01f);
                break;
        }
    }

    public override void ModifyWeaponKnockback(Item item, ref StatModifier knockback)
    {
        if (item.ModItem is MartialWeapon { Kind: MartialWeaponKind.DustUmbrella or MartialWeaponKind.DustDart })
            knockback *= 1f + Bonus(InnerWay.QianyingYihu, .15f, .03f);
    }

    public override void ModifyWeaponCrit(Item item, ref float crit)
    {
        if (item.ModItem is MartialWeapon { Kind: MartialWeaponKind.YiFan or MartialWeaponKind.YiDrum })
            crit += Bonus(InnerWay.XiangheGe, 3f, 1f);
        if (ActiveSeason(3))
            crit += Bonus(InnerWay.SishiWuchang, 5f, 1f);
    }

    public override void PostUpdateEquips()
    {
        if (ActiveSeason(1))
            Player.moveSpeed += Bonus(InnerWay.SishiWuchang, .12f, .02f);
        if (ActiveSeason(4))
            Player.endurance += Bonus(InnerWay.SishiWuchang, .06f, .01f);
    }

    public override void UpdateLifeRegen()
    {
        if (Player.HeldItem.ModItem is MartialWeapon { Kind: MartialWeaponKind.LinFan or MartialWeaponKind.LinUmbrella })
            Player.lifeRegen += (int)Bonus(InnerWay.JunchenYao, 2, 1);
    }

    public override void GetHealLife(Item item, bool quickHeal, ref int healValue) =>
        healValue = ScaleHealing(healValue);

    public override bool PreItemCheck()
    {
        itemLifeBefore = Player.HeldItem.healLife > 0 ? Player.statLife : 0;
        return true;
    }

    public override void PostItemCheck()
    {
        RecordHealing(itemLifeBefore);
        itemLifeBefore = 0;
    }

    private int itemLifeBefore;

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (!DirectHit)
            modifiers.FinalDamage *= DamageMultiplier(target);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!DirectHit)
            RecordHit(target, damageDone);
    }

    public override void OnHurt(Player.HurtInfo info)
    {
        if (info.Damage > 0)
            unhurtSince = Main.GameUpdateCount;
    }

    public override void UpdateDead() => ResetCombatBenefits();

    internal float DamageMultiplier(NPC target)
    {
        if (!Enemy(target) || !MartialCombatMath.Available(Player))
            return 1f;
        NPC root = MartialCombatMath.Root(target);
        float bonus = root.lifeMax > 0 && (long)root.life * 4 <= root.lifeMax
            ? Bonus(InnerWay.MinghuiTongchen, .09f, .02f) : 0f;
        if (Main.GameUpdateCount < parryUntil)
            bonus += Bonus(InnerWay.ChangshengWuxiang, .18f, .03f);
        if (ActiveSeason(2))
            bonus += Bonus(InnerWay.SishiWuchang, .10f, .02f);
        bonus += CurrentStacks * Bonus(InnerWay.YishuiGe, .018f, .004f);
        if (inCombat && Main.GameUpdateCount < combatUntil)
        {
            int unhurtSteps = (int)Math.Min(3UL, (Main.GameUpdateCount - unhurtSince) / 60);
            bonus += unhurtSteps * Bonus(InnerWay.ZhengrenGui, .05f, .01f);
        }
        return 1f + bonus;
    }

    internal void RecordHit(NPC target, int damageDone)
    {
        if (!Enemy(target) || damageDone <= 0 || !MartialCombatMath.Available(Player))
            return;
        ulong now = Main.GameUpdateCount;
        if (!inCombat || now >= combatUntil)
        {
            inCombat = true;
            unhurtSince = now;
            nextRecovery = now + 120;
        }
        combatUntil = now + CombatGrace;
        if (now < parryUntil)
            parryUntil = 0;
        AddHealingStack();
        if (target.ModNPC is ShadowPuppetBoss { IsExhausted: true })
            RewardExhaustedHit();
    }

    internal int ScaleHealing(int amount)
    {
        float increase = CurrentStacks * Bonus(InnerWay.YishuiGe, .03f, .005f);
        return increase > 0f && amount > 0 ? amount + Math.Max(1, (int)(amount * increase)) : amount;
    }

    internal void RecordHealing(int lifeBefore)
    {
        if (lifeBefore > 0 && Math.Min(Player.statLife, Player.statLifeMax2) > lifeBefore)
            AddHealingStack();
    }

    private int CurrentStacks => Main.GameUpdateCount < stackUntil ? stacks : 0;

    private void AddHealingStack()
    {
        ulong now = Main.GameUpdateCount;
        if (ActiveRank(InnerWay.YishuiGe) < 0 || now < nextStack)
            return;
        stacks = Math.Min(4, CurrentStacks + 1);
        stackUntil = now + CombatGrace;
        nextStack = now + StackInterval;
    }

    internal void RewardParry()
    {
        if (MartialCombatMath.Authority && MartialCombatMath.Available(Player)
            && ActiveRank(InnerWay.ChangshengWuxiang) >= 0)
            parryUntil = Main.GameUpdateCount + 240;
    }

    /// <summary>Call after a validated hit on an exhausted boss, at most once per hit.</summary>
    public void RewardExhaustedHit()
    {
        ulong now = Main.GameUpdateCount;
        int rank = ActiveRank(InnerWay.GuiyanJing);
        if (rank < 0 || now < nextExhaustedHeal || !MartialCombatMath.Authority
            || !MartialCombatMath.Available(Player) || Player.statLife >= Player.statLifeMax2)
            return;
        nextExhaustedHeal = now + 60;
        Player.GetModPlayer<MartialCombatPlayer>().Heal(3 + rank);
    }

    /// <summary>Call once on authority after the boss applies its validated execution hit.</summary>
    public void RewardExecution()
    {
        int rank = ActiveRank(InnerWay.GuiyanJing);
        if (rank >= 0 && MartialCombatMath.Authority)
            Player.GetModPlayer<MartialCombatPlayer>().Heal(14 + 3 * rank);
    }

    /// <summary>Call once after an eligible mystic skill commits and spends Jingyuan.</summary>
    public int RefundMysticCast(int spent)
    {
        int rank = ActiveRank(InnerWay.NuzhanMa);
        if (rank < 0 || spent < 2 || !MartialCombatMath.Authority)
            return 0;
        int refund = (int)Math.Clamp((long)spent * (10 + 2 * rank) / 100, 1, spent - 1);
        return Player.GetModPlayer<JingyuanPlayer>().Restore(refund);
    }

    private void UpdateCombatBenefits()
    {
        if (!IsReady || !MartialCombatMath.Available(Player))
            return;
        ulong now = Main.GameUpdateCount;
        Item held = Player.HeldItem;
        if (held.damage > 0 && !held.consumable && held.pick == 0 && held.axe == 0 && held.hammer == 0
            && held.type != previousWeapon)
        {
            if (previousWeapon != 0 && now >= nextSeason && ActiveRank(InnerWay.SishiWuchang) >= 0)
            {
                season = season % 4 + 1;
                nextSeason = now + SeasonInterval;
                seasonUntil = now + SeasonTime;
            }
            previousWeapon = held.type;
        }

        if (MartialCombatMath.Authority && inCombat && now < combatUntil && now >= nextRecovery
            && ActiveRank(InnerWay.NuzhanMa) is >= 0 and int rank)
        {
            nextRecovery = now + 120;
            Player.GetModPlayer<JingyuanPlayer>().Restore(2 + rank);
        }
    }

    private bool ActiveSeason(int value) => season == value && Main.GameUpdateCount < seasonUntil
        && ActiveRank(InnerWay.SishiWuchang) >= 0;

    private float Bonus(InnerWay way, float baseline, float perRank)
    {
        int rank = ActiveRank(way);
        return rank < 0 ? 0f : baseline + rank * perRank;
    }

    private static bool Enemy(NPC target) => !target.friendly && !target.immortal && target.type != NPCID.TargetDummy;

    private void ClearSlottedBenefit(InnerWay way)
    {
        switch (way)
        {
            case InnerWay.ChangshengWuxiang: parryUntil = 0; break;
            case InnerWay.YishuiGe: stackUntil = 0; break;
            case InnerWay.SishiWuchang: seasonUntil = 0; break;
            case InnerWay.ZhengrenGui: unhurtSince = Main.GameUpdateCount; break;
            case InnerWay.NuzhanMa: nextRecovery = Main.GameUpdateCount + 120; break;
        }
    }

    private void ResetCombatBenefits()
    {
        combatUntil = unhurtSince = stackUntil = nextStack = parryUntil = nextExhaustedHeal = 0;
        seasonUntil = nextSeason = nextRecovery = 0;
        stacks = season = previousWeapon = itemLifeBefore = 0;
        inCombat = DirectHit = false;
    }
}

public sealed class InnerWayCombatHooks : ModSystem
{
    public override void Load()
    {
        On_Player.ApplyDamageToNPC += ApplyDamage;
        On_Player.Heal += Heal;
        On_Player.QuickHeal += QuickHeal;
    }

    public override void Unload()
    {
        On_Player.ApplyDamageToNPC -= ApplyDamage;
        On_Player.Heal -= Heal;
        On_Player.QuickHeal -= QuickHeal;
    }

    private static void ApplyDamage(On_Player.orig_ApplyDamageToNPC original, Player player, NPC target,
        int damage, float knockback, int direction, bool crit, DamageClass damageClass, bool variation)
    {
        var ways = player.GetModPlayer<InnerWayPlayer>();
        NPC root = MartialCombatMath.Root(target);
        int before = root.life;
        bool wasActive = root.active;
        bool previous = ways.DirectHit;
        ways.DirectHit = true;
        try
        {
            int adjusted = damage > 0 ? (int)Math.Min(int.MaxValue, Math.Round(damage * (double)ways.DamageMultiplier(target))) : damage;
            original(player, target, adjusted, knockback, direction, crit, damageClass, variation);
        }
        finally
        {
            ways.DirectHit = previous;
        }
        int dealt = wasActive && !root.active ? before : before - root.life;
        ways.RecordHit(target, dealt);
    }

    private static void Heal(On_Player.orig_Heal original, Player player, int amount)
    {
        var ways = player.GetModPlayer<InnerWayPlayer>();
        int before = player.statLife;
        original(player, ways.ScaleHealing(amount));
        ways.RecordHealing(before);
    }

    private static void QuickHeal(On_Player.orig_QuickHeal original, Player player)
    {
        int before = player.statLife;
        original(player);
        player.GetModPlayer<InnerWayPlayer>().RecordHealing(before);
    }
}
