using System;
using System.Linq;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using GameMod = DrunkenTwinForms.DrunkenTwinForms;

namespace YanyunVerification;

public sealed class PairedSchoolsVerificationSystem : ModSystem
{
    public override void OnWorldLoad()
    {
        using var arena = new CombatArena();
        InputsAndTiers(arena);
        Ying(arena);
        Ting(arena);
        Wei(arena);
        Jun(arena);
        Feng(arena);
        Yuan(arena);
        Mod.Logger.Info("PAIRED_SCHOOLS_CHECK ALL PASSED");
    }

    private void InputsAndTiers(CombatArena arena)
    {
        var mod = ModContent.GetInstance<GameMod>();
        foreach (Type type in CombatArena.WeaponTypes.Where(type => typeof(PairedWeapon).IsAssignableFrom(type)))
        {
            foreach (int tier in new[] { 0, 2, 6 })
            {
                foreach (PairedInput input in Enum.GetValues<PairedInput>())
                {
                    arena.Reset(tier);
                    int side = tier == 2 ? -1 : 1;
                    NPC target = arena.Enemy(0, new Vector2(42f * side, 2f));
                    Item item = new(mod.Find<ModItem>(type.Name).Type);
                    item.GetGlobalItem<DustTempering>().Tier = tier;
                    arena.Player.inventory[0] = item;
                    arena.Aim(CombatArena.Right * (side * 200f));
                    if (input == PairedInput.Primary)
                        arena.UseItem();
                    else
                        arena.Press(input == PairedInput.Martial ? "Martial" : "Special");
                    Require(arena.WaitFor(() => target.life < CombatArena.EnemyLife, 60) >= 0,
                        $"{type.Name} {input} damage at tier {tier} facing {side}");
                    Require(arena.Attacks<PairedImpact>().Any(), $"{type.Name} {input} emits a contact flash");
                    Require(DustTempering.EffectiveTier(item) == tier, $"{type.Name} reads effective forge tier");
                }
            }

            Require(Language.Exists($"Mods.DrunkenTwinForms.WeaponSkills.{type.Name}.Plantera")
                && Language.Exists($"Mods.DrunkenTwinForms.Hud.Skills.{type.Name}.Special"), $"{type.Name} journal and HUD localization");
        }

        var jab = PairedMotion.For(PairedMove.TingJab);
        Require(jab.EffectiveReach(0, false, PairedMove.TingJab) < jab.EffectiveReach(2, false, PairedMove.TingJab)
            && jab.EffectiveReach(2, false, PairedMove.TingJab) < jab.EffectiveReach(6, false, PairedMove.TingJab),
            "Dungeon and Plantera have increasing reach");
        arena.Reset(0);
        CombatArena.Equip<JunGreatblade>(arena.Player, tier: 6);
        Require(DustTempering.EffectiveTier(arena.Player.HeldItem) == 0, "an old world caps a Plantera item");
        Mod.Logger.Info("PAIRED_SCHOOLS_CHECK 99 native item/key inputs across eleven weapons and three forge tiers; mirrored Dungeon hits");
    }

    private static PairedCombatPlayer State(Player player) => player.GetModPlayer<PairedCombatPlayer>();

    private void Ying(CombatArena arena)
    {
        arena.Reset(6);
        CombatArena.Equip<YingSword>(arena.Player, tier: 6);
        CombatArena.PutWeapon<YingSpear>(arena.Player, 1, 6);
        NPC root = arena.Enemy(0, new Vector2(40f, 1f));
        NPC segment = arena.Enemy(1, new Vector2(50f, 2f));
        segment.realLife = 0;
        var state = State(arena.Player);
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Ying sword sequence starts");
        arena.Tick(8);
        var cast = arena.Attacks<PairedTechnique>().Single().Projectile;
        string phase = $"move={(PairedMove)cast.ai[0]}, tier={cast.ai[2]}, left={cast.timeLeft}, effective={DustTempering.EffectiveTier(arena.Player.HeldItem)}";
        int firstStacks = state.BleedStacks(root);
        int firstLife = root.life;
        arena.Tick(22);
        Require(state.BleedStacks(root) == 3 && state.BleedStacks(segment) == 3 && State(arena.Ally).BleedStacks(root) == 0,
            $"Ying stacks apply once per phase and stay owner-scoped (root={state.BleedStacks(root)}, segment={state.BleedStacks(segment)}, ally={State(arena.Ally).BleedStacks(root)}, life={root.life}/{segment.life}, first={firstStacks}/{firstLife}; {phase})");
        int afterDirect = root.life;
        arena.Tick(60);
        Require(root.life < afterDirect, "Ying stacks deal periodic damage");
        arena.Player.selectedItem = 1;
        arena.Tick(180);
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Ying spear refresh starts");
        arena.Tick(110);
        Require(state.BleedStacks(root) == 3, "Ying spear refreshes the sword's bleed without adding copies");
        arena.Player.selectedItem = 0;
        Require(arena.Combat.TryUseSpecial(CombatArena.Right), "Ying sword cash-out starts");
        arena.Tick(25);
        Require(state.BleedStacks(root) == 0, "Ying sword cash-out removes only its owner's mark");
        Mod.Logger.Info("PAIRED_SCHOOLS_CHECK Ying owner-scoped segmented bleed, periodic damage, spear refresh and sword cash-out");
    }

    private void Ting(CombatArena arena)
    {
        arena.Reset(2);
        CombatArena.Equip<TingSpear>(arena.Player, tier: 2);
        NPC target = arena.Enemy(0, new Vector2(48f, 1f));
        var state = State(arena.Player);
        Require(arena.Combat.TryUsePrimary(CombatArena.Right), "Ting light primary starts");
        arena.Tick(20);
        Require(state.Count(PairedSchool.Ting) == 1, "Ting light hit builds one Momentum");

        int previousOwner = Main.myPlayer;
        try
        {
            Main.myPlayer = arena.Player.whoAmI;
            var weapon = (TingSpear)arena.Player.HeldItem.ModItem;
            arena.Player.altFunctionUse = 2;
            Require(weapon.AltFunctionUse(arena.Player) && weapon.CanUseItem(arena.Player), "Ting accepts native alternate use");
            weapon.Shoot(arena.Player, null, arena.Player.Center, CombatArena.Right, 0, 0, 0f);
        }
        finally
        {
            arena.Player.altFunctionUse = 0;
            Main.myPlayer = previousOwner;
        }
        Require(state.HeavyStance && state.EdgeTicks > 0 && state.Count(PairedSchool.Ting) == 0,
            "Ting switches the same item and Dungeon spends one Momentum for Edge");
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Ting heavy X starts");
        Require(Math.Abs(Incoming(arena.Player, target) - 30f) < .01f && state.Count(PairedSchool.Ting) == 2,
            "Ting heavy X braces an enemy blow and recovers Momentum");
        Require(Incoming(arena.Player, target) == 100f, "Ting guard only works once");
        int before = target.life;
        arena.Tick(33);
        Require(target.life < before && state.EdgeTicks == 0, "Ting heavy counter releases Edge");
        CombatArena.Wall(164, true);
        NPC distant = arena.Enemy(1, new Vector2(118f, 0));
        Require(arena.Combat.TryChangeTingStance(CombatArena.Right), "Ting can return to light stance");
        Require(arena.Combat.TryUseSpecial(CombatArena.Right), "Ting light C starts against a wall");
        arena.Tick(32);
        Require(distant.life == CombatArena.EnemyLife, "Ting attacks cannot reach through stone");
        Mod.Logger.Info("PAIRED_SCHOOLS_CHECK Ting alternate use on the same spear, shared Momentum, Edge, one-use guard and wall blocking");
    }

    private void Wei(CombatArena arena)
    {
        arena.Reset(6);
        CombatArena.Equip<WeiSpear>(arena.Player, tier: 6);
        CombatArena.PutWeapon<WeiGreatblade>(arena.Player, 1, 6);
        NPC boss = arena.Enemy(0, new Vector2(93f, 0f), NPCID.EyeofCthulhu);
        boss.target = 1;
        var state = State(arena.Player);
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Wei shout starts");
        state.PostUpdateEquips();
        Require(arena.Player.aggro >= 450 && state.ChallengeTicks == 360 && boss.target == 1,
            "Wei raises vanilla aggro for six seconds without forcing boss target changes");
        arena.Tick(27);
        Require(state.Count(PairedSchool.Wei) == 2, "Wei spear brings two Resolve into the sabre");
        arena.Player.selectedItem = 1;
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Wei guard starts");
        Require(Incoming(arena.Player, boss, pvp: true) == 100f && state.GuardTicks > 0, "Wei guard excludes PvP");
        Require(Math.Abs(Incoming(arena.Player, boss) - 40f) < .01f && state.Count(PairedSchool.Wei) == 4,
            "Wei Plantera guard absorbs 60 percent and awards two Resolve");
        arena.Tick(28);
        Require(arena.Combat.TryUseSpecial(CombatArena.Right), "Wei charged reprisal starts");
        arena.Tick(41);
        Require(state.Count(PairedSchool.Wei) == 2 && boss.life < CombatArena.EnemyLife,
            "Wei charged reprisal spends the shared Resolve at impact");
        Mod.Logger.Info("PAIRED_SCHOOLS_CHECK Wei native aggro, boss target retention, guarded PvE hit and shared Resolve reprisal");
    }

    private void Jun(CombatArena arena)
    {
        arena.Reset(6);
        CombatArena.Equip<JunSabre>(arena.Player, tier: 6);
        CombatArena.PutWeapon<JunGreatblade>(arena.Player, 1, 6);
        NPC target = arena.Enemy(0, new Vector2(84f, 8f));
        var state = State(arena.Player);
        Require(arena.Combat.TryUseParry(CombatArena.Right), "Jun V starts");
        Require(arena.Player.velocity.X > 0f && Math.Abs(Incoming(arena.Player, target) - 30f) < .01f
            && state.Count(PairedSchool.Jun) == 3, "Jun V sidesteps and rewards a successful parry");
        arena.Player.selectedItem = 1;
        Require(arena.Combat.TryUseSpecial(CombatArena.Right), "Jun charged cleave starts");
        arena.Tick(30);
        Require(state.Count(PairedSchool.Jun) == 3, "Jun keeps Blade Momentum during preparation");
        arena.Tick(2);
        Require(state.Count(PairedSchool.Jun) == 0 && target.life < CombatArena.EnemyLife,
            "Jun Plantera cleave spends three Blade Momentum to extend the hit");
        arena.Reset(2);
        CombatArena.Equip<JunGreatblade>(arena.Player, tier: 2);
        target = arena.Enemy(0, new Vector2(55f, 1f));
        state.Gain(PairedSchool.Jun, 2);
        Require(arena.Combat.TryUseSpecial(CombatArena.Right), "Jun begins an interruptible charge");
        arena.Player.position.X += 40f;
        arena.Tick(52);
        Require(state.Count(PairedSchool.Jun) == 2 && target.life == CombatArena.EnemyLife,
            "moving away interrupts Jun charge without spending Blade Momentum");
        Mod.Logger.Info("PAIRED_SCHOOLS_CHECK Jun sidestep, confirmed parry, shared Blade Momentum, Plantera cleave and interrupted charge");
    }

    private void Feng(CombatArena arena)
    {
        arena.Reset(6);
        CombatArena.Equip<FengDart>(arena.Player, tier: 6);
        CombatArena.PutWeapon<FengBlades>(arena.Player, 1, 6);
        NPC farther = arena.Enemy(0, new Vector2(118f, 1f));
        NPC target = arena.Enemy(1, new Vector2(58f, 1f));
        var state = State(arena.Player);
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Feng dart tag starts");
        arena.Tick(26);
        Require(state.IsWindTarget(target) && state.ShowsMark(PairedSchool.Feng, target)
            && !State(arena.Ally).IsWindTarget(target)
            && state.Count(PairedSchool.Feng) == 1 && farther.life == CombatArena.EnemyLife,
            "Feng dart marks the nearest target only and grants one owner-scoped Fury");
        Require(arena.Combat.TryUseSpecial(CombatArena.Right), "Feng rat release starts");
        arena.Tick(26);
        Require(state.Count(PairedSchool.Feng) == 3, "Feng rat pursuit grants two Fury from the mark");
        arena.Player.selectedItem = 1;
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && state.FervorTicks == 360
            && state.Count(PairedSchool.Feng) == 0, "Feng blades spend the shared Fury to enter Plantera Fervor");
        int before = target.life;
        arena.Tick(7);
        int first = target.life;
        arena.Tick(5);
        int second = target.life;
        arena.Tick(6);
        Require(before > first && first > second && second > target.life, "Feng empowered flurry hits three distinct times");
        Mod.Logger.Info("PAIRED_SCHOOLS_CHECK Feng owner-scoped dart mark, rat pursuit, shared Fury and three-hit Plantera flurry");
    }

    private void Yuan(CombatArena arena)
    {
        arena.Reset(6);
        CombatArena.Equip<YuanDart>(arena.Player, tier: 6);
        CombatArena.PutWeapon<YuanGauntlets>(arena.Player, 1, 6);
        NPC target = arena.Enemy(0, new Vector2(149f, 0f));
        var state = State(arena.Player);
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Yuan tether starts");
        arena.Tick(27);
        Require(target.Center.X < CombatArena.Origin.X + 80f && state.IsHawkTarget(target)
            && state.ShowsMark(PairedSchool.Yuan, target),
            "Yuan tether pulls a movable enemy and marks it");
        Require(arena.Combat.TryUseSpecial(CombatArena.Right), "Yuan hawk attack starts");
        arena.Tick(30);
        arena.Player.selectedItem = 1;
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Yuan switches to the gauntlet's hawk assist");
        arena.Tick(25);
        Require(state.Count(PairedSchool.Yuan) == 3 && arena.Player.velocity.X > 0f,
            "Yuan hawk assists the gauntlet without losing shared Mandate");
        Require(arena.Combat.TryUsePrimary(CombatArena.Right), "Yuan primary starts");
        arena.Tick(17);
        Require(state.Count(PairedSchool.Yuan) == 4, "a punch fills the last Mandate pip");
        Require(arena.Combat.TryUseSpecial(CombatArena.Right), "Yuan full Mandate punch starts");
        arena.Tick(45);
        Require(state.Count(PairedSchool.Yuan) == 0, "Yuan ground punch spends four Mandate");
        arena.Reset(2);
        CombatArena.Equip<YuanDart>(arena.Player, tier: 2);
        NPC boss = arena.Enemy(0, new Vector2(144f, 0f), NPCID.EyeofCthulhu);
        Vector2 before = boss.Center;
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Yuan tether targets a boss");
        arena.Tick(13);
        Require(boss.Center == before && arena.Player.velocity.X > 0f,
            "Yuan tether leaves a boss in place and moves the player instead");
        Mod.Logger.Info("PAIRED_SCHOOLS_CHECK Yuan tether pulls ordinary targets, approaches bosses, hawk assist and full Mandate punch");
    }

    private static float Incoming(Player player, NPC enemy, bool pvp = false)
    {
        var modifiers = new Player.HurtModifiers
        {
            DamageSource = PlayerDeathReason.ByNPC(enemy.whoAmI), PvP = pvp,
            FinalDamage = StatModifier.Default, Knockback = StatModifier.Default
        };
        PlayerLoader.ModifyHurt(player, ref modifiers);
        return modifiers.FinalDamage.ApplyTo(100f);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("PAIRED_SCHOOLS_CHECK FAIL " + message);
    }
}
