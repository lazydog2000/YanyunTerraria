using System;
using System.Collections.Generic;
using System.Linq;
using DrunkenTwinForms.Content.Buffs;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.Utilities;
using GameMod = DrunkenTwinForms.DrunkenTwinForms;

namespace YanyunVerification;

public sealed class SixSchoolsVerificationSystem : ModSystem
{
    private static MartialCombatPlayer Combat(Player player) => player.GetModPlayer<MartialCombatPlayer>();

    public override void PostAddRecipes()
    {
        var game = ModContent.GetInstance<GameMod>();
        var types = CombatArena.WeaponTypes.Select(type => game.Find<ModItem>(type.Name).Type)
            .Append(ModContent.ItemType<DustCodex>());
        foreach (int type in types)
            Require(Main.recipe.Take(Recipe.numRecipes).Any(recipe => recipe.createItem.type == type
                && recipe.requiredItem.Count != 0 && recipe.requiredTile.Count != 0), "normal crafting recipe for item " + type);
        Require(Language.Exists("Mods.DrunkenTwinForms.Dust.Title"), "journal localization is loaded");
        Mod.Logger.Info("SIX_SCHOOLS_CHECK all twelve native crafting recipes and the journal recipe");
    }

    public override void OnWorldLoad()
    {
        using var arena = new CombatArena();
        Lin(arena);
        Yu(arena);
        Yi(arena);
        Hong(arena);
        SharedDefense(arena);
        UmbrellaReplacement(arena);
        Mod.Logger.Info("SIX_SCHOOLS_CHECK ALL PASSED");
    }

    private void Lin(CombatArena arena)
    {
        void Wound()
        {
            arena.Player.statLife = 155;
            arena.Ally.statLife = 120;
            arena.Outsider.statLife = 75;
        }

        CombatArena.Equip<LinFan>(arena.Player);
        Wound();
        Require(arena.Combat.TryUseMartial(Vector2.UnitX * 100), "Lin fan's X starts directed emergency healing");
        Require(arena.WaitFor(() => arena.Ally.statLife > 120, 25) >= 0 && arena.Player.statLife == 155
            && arena.Outsider.statLife == 75, "Lin fan heals the pointed teammate only");
        var healRings = arena.Attacks<MartialSupportEffect>().Where(effect => effect.Kind == MartialSupportEffectKind.LinHealRing).ToArray();
        Require(healRings.Length == 1 && healRings[0].OwnerId == arena.Ally.whoAmI
            && Vector2.Distance(healRings[0].Projectile.Center, arena.Ally.Bottom) < .01f,
            "healing creates one visible ring at the injured teammate's feet");

        arena.Reset();
        Require(arena.Combat.TryUseMartial(Vector2.UnitX * 100), "Lin fan can target a full-health teammate");
        arena.Tick(25);
        Require(!arena.Attacks<MartialSupportEffect>().Any(effect => effect.Kind == MartialSupportEffectKind.LinHealRing),
            "a heal cast at full health does not display a healing ring");

        arena.Reset();
        Wound();
        Require(arena.Combat.TryUseMartial(-CombatArena.Right), "Lin fan's X starts when facing away from teammates");
        Require(arena.WaitFor(() => arena.Player.statLife > 155, 25) >= 0 && arena.Ally.statLife == 120,
            "Lin fan defaults to self-heal with no aimed teammate");

        arena.Reset(2);
        CombatArena.Equip<LinFan>(arena.Player, tier: 2);
        Wound();
        arena.Ally.Center = CombatArena.Origin + new Vector2(490, 0);
        Require(arena.Combat.TryUseMartial(new Vector2(490, 0)) && arena.WaitFor(() => arena.Ally.statLife > 120, 30) >= 0,
            "Dungeon Lin fan reaches a teammate beyond the standard distance");

        arena.Reset(6);
        CombatArena.Equip<LinFan>(arena.Player, tier: 6);
        arena.Ally.statLifeMax2 = 200;
        arena.Player.statLife = 120;
        arena.Ally.statLife = 80;
        arena.Outsider.statLife = 50;
        Require(arena.Combat.TryUseSpecial(CombatArena.Right), "Lin fan C sends a healing wind");
        Require(arena.WaitFor(() => arena.Attacks<MartialSupportEffect>().Any(effect => effect.Kind == MartialSupportEffectKind.LinGust), 30) >= 0,
            "one C deploys the traveling gust");
        arena.Tick(55);
        Require(arena.Player.statLife > 120 && arena.Ally.statLife > 80 && arena.Outsider.statLife == 50,
            "the gust heals its caster and teammate while excluding outsiders");
        Require(arena.Player.statLife - 120 > arena.Ally.statLife - 80, "Plantera gust adds healing for the lowest life percentage");

        arena.Reset();
        CombatArena.Equip<LinUmbrella>(arena.Player);
        Wound();
        Require(arena.Combat.TryUseMartial(CombatArena.Right) && arena.WaitFor(() => arena.Combat.ShieldTicks > 0, 25) >= 0,
            "Lin umbrella's X grants the next-contact shield");
        var shield = IncomingHit(arena.Player);
        Require(shield.Damage < 65f && shield.Damage > 40f && arena.Combat.ShieldTicks == 0
            && IncomingHit(arena.Player).Damage == 100f, "the shield reduces one hit then expires");

        arena.Tick(35);
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && WaitUmbrella(arena, MartialUmbrellaKind.Lin),
            "one Lin umbrella C begins sustained following");
        Require(arena.WaitFor(() => arena.Ally.statLife > 120 && arena.Player.statLife > 155, 90) >= 0
            && arena.Outsider.statLife == 75, "the umbrella periodically heals its caster and teammates");
        var deployed = arena.Combat.DeployedUmbrella;
        arena.Player.Center += new Vector2(170, -30);
        arena.Tick(28);
        Require(deployed.Projectile.active && Vector2.Distance(deployed.Projectile.Center, arena.Player.Center) < 100,
            "the active Lin umbrella follows a moving owner");

        arena.Reset(6);
        CombatArena.Equip<LinUmbrella>(arena.Player, tier: 6);
        Wound();
        arena.Ally.Center = CombatArena.Origin + new Vector2(191, 0);
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && WaitUmbrella(arena, MartialUmbrellaKind.Lin),
            "Plantera Lin umbrella deploys");
        arena.Tick(355);
        Require(arena.Ally.statLife > 120, "the Dungeon upgrade reaches teammates farther from the umbrella");
        arena.Ally.statLifeMax2 = 200;
        arena.Ally.statLife = 80;
        arena.Player.statLife = 120;
        arena.Tick(10);
        Require(arena.Combat.DeployedUmbrella == null && arena.Player.statLife > 120 && arena.Ally.statLife == 80,
            "natural expiration heals the ally with the lowest life percentage");
        Mod.Logger.Info("SIX_SCHOOLS_CHECK Lin emergency target selection, gust aid, shield, extended umbrella healing and expiration aid");
    }

    private void Yu(CombatArena arena)
    {
        arena.Reset();
        arena.Player.statMana = arena.Player.statManaMax2 = 200;
        CombatArena.Equip<YuFan>(arena.Player);
        int floorY = (int)(CombatArena.Origin.Y / 16f) + 2;
        int tileX = (int)(CombatArena.Origin.X / 16f);
        for (int x = tileX - 3; x <= tileX + 28; x++)
        {
            Tile tile = Main.tile[x, floorY];
            tile.HasTile = true;
            tile.TileType = TileID.Stone;
        }
        arena.Player.Bottom = new Vector2(CombatArena.Origin.X, floorY * 16f);
        float height = arena.Player.MountedCenter.Y - CombatArena.Origin.Y;
        NPC near = arena.Enemy(0, new Vector2(90, height));
        NPC far = arena.Enemy(1, new Vector2(185, height));
        int mana = arena.Player.statMana;
        Require(arena.Combat.TryUsePrimary(CombatArena.Right), "Yu fan's charged left click starts");
        Require(arena.WaitFor(() => arena.Attacks<YuFanGust>().Any(), 18) == 12,
            "the fan gust releases after its short charge");
        Require(arena.Player.statMana == mana - 22,
            "the charged shot consumes mana once, when it releases");
        Require(arena.WaitFor(() => near.life < CombatArena.EnemyLife && HasBone(near)
            && far.life < CombatArena.EnemyLife && HasBone(far), 22) >= 0,
            "the straight gust clears the floor, damaging aligned enemies and marking each hit with bone");

        CheckBallisticLinks(arena, near);

        arena.Reset();
        arena.Player.statMana = 200;
        CombatArena.Equip<YuFan>(arena.Player);
        NPC beforeWall = arena.Enemy(0, new Vector2(58, 0));
        NPC behindWall = arena.Enemy(1, new Vector2(172, 0));
        CombatArena.Wall(168, active: true);
        Require(arena.Combat.TryUsePrimary(CombatArena.Right)
            && arena.WaitFor(() => arena.Attacks<YuFanGust>().Any(), 18) >= 0,
            "the charged gust can be fired at a solid wall");
        Require(arena.WaitFor(() => beforeWall.life < CombatArena.EnemyLife, 8) >= 0
            && behindWall.life == CombatArena.EnemyLife,
            "the gust damages before stone and stops without passing through it");

        arena.Reset();
        CombatArena.Equip<YuFan>(arena.Player);
        arena.Enemy(0, new Vector2(218, -48));
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Yu fan X starts its wind wall and blades");
        Require(arena.WaitFor(() => arena.Attacks<YuFanWindWall>().Any()
            && arena.Attacks<YuFanWindBlade>().Any(), 16) == 9,
            "X releases the wall and wind blade together");
        YuFanWindWall wall = arena.Attacks<YuFanWindWall>().Single();
        Projectile arrow = arena.HostileProjectile(ProjectileID.WoodenArrowHostile,
            wall.Projectile.Center + new Vector2(0, -85), Vector2.UnitY * 8f);
        arena.Tick();
        Require(!arrow.active, "the wind wall blocks a moving hostile arrow");
        Projectile laser = arena.HostileProjectile(ProjectileID.DeathLaser, wall.Projectile.Center,
            Vector2.UnitX * 8f);
        Projectile stationary = arena.HostileProjectile(ProjectileID.WoodenArrowHostile,
            wall.Projectile.Center, Vector2.Zero);
        Projectile allied = arena.HostileProjectile(ProjectileID.WoodenArrowFriendly,
            wall.Projectile.Center, Vector2.UnitY * 8f);
        allied.hostile = false;
        allied.friendly = true;
        Projectile playerOwned = arena.HostileProjectile(ProjectileID.WoodenArrowHostile,
            wall.Projectile.Center + new Vector2(1, 0), Vector2.UnitY * 8f);
        playerOwned.owner = arena.Outsider.whoAmI;
        Projectile moonLordEye = arena.HostileProjectile(ProjectileID.PhantasmalSphere,
            wall.Projectile.Center + new Vector2(0, 85), -Vector2.UnitY * 8f);
        arena.Tick();
        Require(laser.active && stationary.active && allied.active
            && !playerOwned.active && !moonLordEye.active,
            "the wall leaves lasers, stationary and allied projectiles intact while blocking hostile arrows and Moon Lord eyes");

        int BladeCount(int tier, int targetCount)
        {
            arena.Reset(tier);
            arena.Player.statMana = 200;
            CombatArena.Equip<YuFan>(arena.Player, tier: tier);
            NPC[] targets = Enumerable.Range(0, targetCount)
                .Select(index => arena.Enemy(index, new Vector2(230 + index * 48, 68 - index * 34)))
                .ToArray();
            Require(arena.Combat.TryUseMartial(CombatArena.Right)
                && arena.WaitFor(() => arena.Attacks<YuFanWindBlade>().Any(), 16) >= 0,
                "Yu fan X sends a wind blade at tier " + tier);
            int actual = arena.Attacks<YuFanWindBlade>().Count();
            int effectiveTier = DustTempering.EffectiveTier(arena.Player.HeldItem);
            string targetState = string.Join("; ", targets.Select(target =>
                $"{target.whoAmI}:chaseable={target.CanBeChasedBy()}, visible={Collision.CanHitLine(arena.Player.MountedCenter, 1, 1, target.position, target.width, target.height)}"));
            int expected = tier >= DustTempering.DungeonTier ? 3 : 1;
            Require(actual == expected,
                $"Yu fan tier {tier} sends {expected} visible blades, actual={actual}, effectiveTier={effectiveTier}, targets=[{targetState}]");
            return actual;
        }

        Require(BladeCount(0, 3) == 1 && BladeCount(2, 3) == 3,
            "Dungeon upgrades X to cover up to three visible enemy directions");

        arena.Reset(3);
        arena.Player.statMana = 200;
        CombatArena.Equip<YuFan>(arena.Player, tier: 3);
        NPC tracked = arena.Enemy(0, new Vector2(210, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => arena.Attacks<YuFanWindBlade>().Any(), 16) >= 0,
            "Hardmode X launches a wind blade");
        YuFanWindBlade guided = arena.Attacks<YuFanWindBlade>().Single();
        tracked.Center += new Vector2(0, 120);
        arena.Tick(8);
        Require(guided.Projectile.velocity.Y > .3f,
            "a Hardmode wind blade turns toward its target after it moves");

        arena.Reset();
        arena.Player.statMana = 200;
        CombatArena.Equip<YuFan>(arena.Player);
        NPC inLane = arena.Enemy(0, new Vector2(38, 0));
        NPC pastStone = arena.Enemy(1, new Vector2(126, 0));
        CombatArena.Wall(165, active: true);
        int manaBefore = arena.Player.statMana;
        Require(arena.Combat.TryUseSpecial(CombatArena.Right), "Yu fan C starts a forward dash");
        Require(arena.WaitFor(() => HasBone(inLane), 10, simulatePlayerMovement: true) >= 0
            && HasSilence(inLane) && inLane.life == CombatArena.EnemyLife,
            "C applies bone and silence along the unobstructed dash path without direct damage");
        Require(pastStone.life == CombatArena.EnemyLife && !HasSilence(pastStone) && !HasBone(pastStone)
            && arena.Player.Center.X < 165 * 16 + 4f,
            "C's dash ends at stone and does not affect enemies behind it");
        Require(manaBefore == arena.Player.statMana, "Yu fan C does not spend mana");

        arena.Reset();
        arena.Player.statMana = 200;
        CombatArena.Equip<YuFan>(arena.Player);
        int followMana = arena.Player.statMana;
        Require(!arena.Combat.TryUseYuFollowUp(CombatArena.Right)
            && arena.Player.statMana == followMana,
            "the derived move cannot start or spend mana without an airborne or bone target");

        arena.Reset();
        arena.Player.statMana = 200;
        CombatArena.Equip<YuFan>(arena.Ally);
        CombatArena.Equip<YuFan>(arena.Player);
        NPC allyTarget = arena.Enemy(0, new Vector2(118, 0));
        Require(Combat(arena.Ally).TryUseSpecial(CombatArena.Right),
            "a teammate can initiate the fan's pursuit setup");
        Require(arena.WaitFor(() => HasSilence(allyTarget), 24) >= 0
            && HasBone(allyTarget), "the teammate's Yu fan C makes a valid follow-up target");
        arena.Tick(36);

        arena.Reset();
        arena.Player.statMana = 200;
        CombatArena.Equip<YiFan>(arena.Ally);
        CombatArena.Equip<YuFan>(arena.Player);
        NPC lifted = arena.Enemy(0, new Vector2(100, 0));
        Require(Combat(arena.Ally).TryUseMartial(CombatArena.Right),
            "a teammate can lift an enemy with Yu fan's follow-up setup");
        Require(arena.WaitFor(() => HasAirborne(lifted), 24) >= 0 && lifted.velocity.Y < 0f,
            "the ally's Yi fan X really lifts and marks the enemy");
        Vector2 start = arena.Player.Center;
        int followStartMana = arena.Player.statMana;
        Require(arena.Combat.TryUseYuFollowUp(new Vector2(100, 0)),
            "Yu fan follows up on a teammate's airborne mark");
        Require(arena.WaitFor(() => lifted.life < CombatArena.EnemyLife, 32) >= 0
            && Vector2.DistanceSquared(start, arena.Player.Center) > 0f
            && arena.Combat.YuInvulnerabilityTicks > 0,
            "the follow-up pursues, deals ballistic damage and grants brief invulnerability");
        Require(arena.Player.statMana == followStartMana - 18,
            "the ordinary follow-up spends its displayed mana cost");

        arena.Reset(6);
        arena.Player.statMana = 80;
        CombatArena.Equip<YuFan>(arena.Player, tier: 6);
        NPC planteraPrimary = arena.Enemy(0, new Vector2(82, 0));
        NPC[] marked = Enumerable.Range(1, 10).Select(index =>
            arena.Enemy(index, new Vector2(116 + index * 8, index % 2 == 0 ? 20 : -20))).ToArray();
        Require(arena.Combat.TryUsePrimary(CombatArena.Right)
            && arena.WaitFor(() => marked.All(HasBone) && HasBone(planteraPrimary), 40) >= 0,
            "the Plantera gust applies real universal bone marks before the follow-up");
        int primaryBeforeFollowUp = planteraPrimary.life;
        int[] markedLifeBeforeFollowUp = marked.Select(target => target.life).ToArray();
        arena.Player.statMana = 5;
        int manaAtCast = arena.Player.statMana;
        Require(arena.Combat.TryUseYuFollowUp(new Vector2(82, 0)) && arena.Player.statMana == manaAtCast,
            "Plantera follow-up needs no mana even when the bar is nearly empty");
        Require(arena.WaitFor(() => planteraPrimary.life < primaryBeforeFollowUp, 32) >= 0,
            "Plantera follow-up reaches its primary marked target");
        Require(marked.Where((target, index) => target.life < markedLifeBeforeFollowUp[index]).Count() == 9,
            "Plantera follow-up strikes up to ten marked enemies including its primary");

        arena.Reset(6);
        arena.Player.statMana = 100;
        CombatArena.Equip<YuFan>(arena.Player, tier: 6);
        arena.Combat.TryUseMartial(CombatArena.Right);
        Require(arena.WaitFor(() => arena.Player.statMana > 100, 18) >= 0
            && arena.Combat.YuInvulnerabilityTicks > 0, "Plantera X restores mana and grants brief invulnerability");

        YuUmbrella(arena);
        Mod.Logger.Info("SIX_SCHOOLS_CHECK Yu mana, ballistic tags, wind wall filtering, three-way X, dash, allied follow-up, and Plantera cap");
    }

    private static bool HasBone(NPC npc) => npc.HasBuff(ModContent.BuffType<YuBoneBuff>());
    private static bool HasAirborne(NPC npc) => npc.HasBuff(ModContent.BuffType<YuAirborneBuff>());
    private static bool HasSilence(NPC npc) => npc.HasBuff(ModContent.BuffType<YuSilenceBuff>());
    private static bool HasChain(NPC npc) => npc.HasBuff(ModContent.BuffType<YuChainBuff>());

    private static IEnumerable<YuUmbrellaAttack> YuUmbrellaAttacks(CombatArena arena, int kind) =>
        arena.Attacks<YuUmbrellaAttack>().Where(attack => (int)attack.Projectile.ai[1] == kind);

    private static void CheckBallisticLinks(CombatArena arena, NPC target)
    {
        var arrow = new Projectile();
        arrow.SetDefaults(ProjectileID.WoodenArrowFriendly);
        var ranged = new NPC.HitModifiers { FinalDamage = StatModifier.Default };
        target.GetGlobalNPC<YuLinkGlobalNPC>().ModifyHitByProjectile(target, arrow, ref ranged);
        Require(Math.Abs(ranged.FinalDamage.ApplyTo(100f) - 115f) < .01f,
            "ordinary bone raises a native arrow's ranged damage by fifteen percent");

        var bowless = new Projectile();
        bowless.SetDefaults(ProjectileID.MagicMissile);
        var magic = new NPC.HitModifiers { FinalDamage = StatModifier.Default };
        target.GetGlobalNPC<YuLinkGlobalNPC>().ModifyHitByProjectile(target, bowless, ref magic);
        Require(Math.Abs(magic.FinalDamage.ApplyTo(100f) - 115f) < .01f,
            "ordinary bone also raises a native magic projectile's damage by fifteen percent");

        var melee = new NPC.HitModifiers { FinalDamage = StatModifier.Default };
        target.GetGlobalNPC<YuLinkGlobalNPC>().ModifyIncomingHit(target, ref melee);
        Require(melee.FinalDamage.ApplyTo(100f) == 100f,
            "ordinary bone does not amplify a normal melee strike");

        arena.Reset(6);
        CombatArena.Equip<YuFan>(arena.Player, tier: 6);
        target = arena.Enemy(0, new Vector2(75, 0));
        Require(arena.Combat.TryUsePrimary(CombatArena.Right)
            && arena.WaitFor(() => target.life < CombatArena.EnemyLife && HasBone(target), 24) >= 0,
            "Plantera fan tags a target for universal damage");
        var universal = new NPC.HitModifiers { FinalDamage = StatModifier.Default };
        target.GetGlobalNPC<YuLinkGlobalNPC>().ModifyIncomingHit(target, ref universal);
        Require(Math.Abs(universal.FinalDamage.ApplyTo(100f) - 115f) < .01f,
            "Plantera bone raises every damage type by fifteen percent");
        var planteraArrow = new NPC.HitModifiers { FinalDamage = StatModifier.Default };
        target.GetGlobalNPC<YuLinkGlobalNPC>().ModifyIncomingHit(target, ref planteraArrow);
        target.GetGlobalNPC<YuLinkGlobalNPC>().ModifyHitByProjectile(target, arrow, ref planteraArrow);
        Require(Math.Abs(planteraArrow.FinalDamage.ApplyTo(100f) - 115f) < .01f,
            "Plantera projectile damage reaches its stronger, nonstacking fifteen percent bonus");
    }

    private void YuUmbrella(CombatArena arena)
    {
        void ClearInventory()
        {
            foreach (Item item in arena.Player.inventory)
                item.TurnToAir();
        }

        arena.Reset();
        ClearInventory();
        arena.Player.statMana = 200;
        CombatArena.Equip<YuUmbrella>(arena.Player);
        NPC missed = arena.Enemy(0, new Vector2(130, -130));
        int mana = arena.Player.statMana;
        Require(arena.Combat.TryUsePrimary(CombatArena.Right), "Yu umbrella's charged left click starts");
        Require(arena.Player.statMana == mana - 8 && YuUmbrellaAttacks(arena, 0).Any(),
            "left click consumes mana and begins its visible charge");
        Require(arena.WaitFor(() => arena.Player.velocity.Y < 0f && YuUmbrellaAttacks(arena, 1).Any(), 16) >= 0,
            "the full charge launches its fast volley as the player jumps");
        arena.Tick(48);
        Require(missed.life == CombatArena.EnemyLife && arena.Player.GetModPlayer<YuUmbrellaPlayer>().Blossom == 0,
            "left click grants no blossom when its darts miss");

        arena.Reset();
        ClearInventory();
        arena.Player.statMana = 200;
        CombatArena.Equip<YuUmbrella>(arena.Player);
        NPC primaryTarget = arena.Enemy(0, new Vector2(155, 0));
        Require(arena.Combat.TryUsePrimary(CombatArena.Right), "Yu umbrella launches its aimed short volley");
        Require(arena.WaitFor(() => primaryTarget.life < CombatArena.EnemyLife, 42) >= 0
            && arena.Player.GetModPlayer<YuUmbrellaPlayer>().Blossom > 0
            && arena.Player.GetModPlayer<YuUmbrellaPlayer>().Blossom <= 15,
            "only hits from the five fast darts add small amounts of blossom");

        void GrantCannonBlossom(int tier, int count)
        {
            arena.Reset(tier);
            ClearInventory();
            arena.Player.statMana = 200;
            CombatArena.Equip<YuUmbrella>(arena.Player, tier: tier);
            NPC[] targets = Enumerable.Range(0, count)
                .Select(index => arena.Enemy(index, new Vector2(132 + index * 42, index % 2 == 0 ? 0 : 16)))
                .ToArray();
            int manaBefore = arena.Player.statMana;
            Require(arena.Combat.TryUseMartial(CombatArena.Right),
                "Yu umbrella X starts its cannon at tier " + tier);
            if (tier >= DustTempering.PlanteraTier)
                Require(YuUmbrellaAttacks(arena, 2).Count() == 3,
                    "Plantera Yu umbrella X emits three tracking cannonballs before impact");
            Require(arena.Player.statMana == manaBefore - 24
                && arena.WaitFor(() => targets.All(HasChain), 36) >= 0,
                "X's cannon blasts its target area and applies chain at tier " + tier);
            Require(arena.Player.GetModPlayer<YuUmbrellaPlayer>().Blossom == 120,
                "one cannon cast grants blossom once even when several targets are hit");
            if (tier >= DustTempering.PlanteraTier)
                Require(arena.Combat.YuInvulnerabilityTicks > 0,
                    "a Plantera cannon hit starts the upgraded invulnerability window");
        }

        GrantCannonBlossom(0, 1);

        arena.Reset();
        ClearInventory();
        arena.Player.statMana = 200;
        CombatArena.Equip<YuUmbrella>(arena.Player, tier: 0);
        NPC occluded = arena.Enemy(0, new Vector2(155, 0));
        CombatArena.Wall(166, active: true);
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "an occluded Yu umbrella cannon can be cast");
        arena.Tick(30);
        Require(!HasChain(occluded) && arena.Player.GetModPlayer<YuUmbrellaPlayer>().Blossom == 0,
            "a cannon that misses through stone does not grant chain or blossom");

        arena.Reset();
        ClearInventory();
        arena.Player.statMana = 200;
        CombatArena.Equip<YuUmbrella>(arena.Player, slot: 0);
        CombatArena.PutWeapon<YuFan>(arena.Player, slot: 1);
        NPC hoverTarget = arena.Enemy(0, new Vector2(180, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => HasChain(hoverTarget), 30) >= 0,
            "a target hit by Yu umbrella X receives the tag used by hovering bolts");
        arena.Tick(15);
        YuUmbrellaPlayer state = arena.Player.GetModPlayer<YuUmbrellaPlayer>();
        Require(state.Blossom == 120, "cannon fills 120 of the 300 point blossom resource");
        mana = arena.Player.statMana;
        Require(arena.Combat.TryUseSpecial(CombatArena.Right)
            && arena.Player.statMana == mana - 14
            && arena.WaitFor(() => state.HasDeployedUmbrella, 3) >= 0,
            "C spends mana and 35 blossom to deploy the hovering umbrella");
        Require(state.Blossom == 85 && arena.Combat.DeployedUmbrella?.Kind == MartialUmbrellaKind.Yu
            && arena.Player.selectedItem == 1 && !state.UsingBorrowedShortsword,
            "the deployed umbrella shares the slot and automatically selects the carried fan");
        arena.Tick(15);
        arena.Player.selectedItem = 0;
        Require(!arena.Combat.TryUseSpecial(CombatArena.Right)
            && state.HasDeployedUmbrella && arena.Attacks<MartialUmbrella>().Count() == 1,
            "the owner cannot deploy a second umbrella while one is still hovering");
        arena.Player.selectedItem = 1;
        Require(arena.WaitFor(() => YuUmbrellaAttacks(arena, 3).Any(), 45) >= 0,
            "the hovering umbrella autonomously fires pink homing darts at nearby enemies");
        int maxBlossom = state.Blossom;
        arena.Tick(30);
        Require(state.Blossom < maxBlossom && state.Blossom <= YuUmbrellaPlayer.MaxBlossom,
            "the hovering umbrella spends blossom to stay deployed and cannot exceed its cap");

        var woodSword = new Item();
        woodSword.SetDefaults(ItemID.WoodenSword);
        Require(!state.CanUseItem(woodSword) && state.CanUseItem(arena.Player.inventory[1]),
            "before Hardmode the deployed umbrella allows its chosen fan and rejects other weapons");

        hoverTarget.active = false;
        arena.Tick(190);
        Require(state.Blossom == 0 && !state.HasDeployedUmbrella
            && arena.Player.selectedItem == 0 && arena.Combat.DeployedUmbrella == null,
            "blossom exhaustion naturally returns the original Yu umbrella to its inventory slot");

        arena.Reset(3);
        ClearInventory();
        arena.Player.statMana = 200;
        CombatArena.Equip<YuUmbrella>(arena.Player, slot: 0, tier: 3);
        arena.Player.inventory[1] = woodSword;
        NPC hardmodeTarget = arena.Enemy(0, new Vector2(130, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => HasChain(hardmodeTarget), 30) >= 0
            && arena.Player.GetModPlayer<YuUmbrellaPlayer>().Blossom == 120,
            "a fresh Hardmode Yu umbrella instance earns blossom from a cannon hit");
        arena.Tick(14);
        state = arena.Player.GetModPlayer<YuUmbrellaPlayer>();
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && WaitUmbrella(arena, MartialUmbrellaKind.Yu),
            "the fresh Hardmode Yu umbrella spends blossom to deploy");
        arena.Player.selectedItem = 1;
        Require(state.CanUseItem(woodSword),
            "a truly Hardmode tempered umbrella allows switching to any carried weapon");

        arena.Reset();
        ClearInventory();
        arena.Player.statMana = 200;
        CombatArena.Equip<YuUmbrella>(arena.Player, slot: 0);
        var copper = new Item();
        copper.SetDefaults(ItemID.CopperShortsword);
        arena.Player.inventory[1] = copper;
        NPC copperTarget = arena.Enemy(0, new Vector2(130, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => HasChain(copperTarget), 28) >= 0,
            "cannon hits can charge blossom before selecting a fallback weapon");
        arena.Tick(14);
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && WaitUmbrella(arena, MartialUmbrellaKind.Yu)
            && arena.Player.selectedItem == 1 && !arena.Player.GetModPlayer<YuUmbrellaPlayer>().UsingBorrowedShortsword,
            "a real Copper Shortsword is selected when no fan is carried");

        arena.Reset();
        ClearInventory();
        arena.Player.statMana = 200;
        CombatArena.Equip<YuUmbrella>(arena.Player);
        NPC proxyTarget = arena.Enemy(0, new Vector2(130, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => HasChain(proxyTarget), 28) >= 0,
            "cannon hits charge blossom when no replacement weapon is available");
        arena.Tick(14);
        state = arena.Player.GetModPlayer<YuUmbrellaPlayer>();
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && WaitUmbrella(arena, MartialUmbrellaKind.Yu)
            && state.UsingBorrowedShortsword && arena.Player.selectedItem == 0,
            "the Yu umbrella supplies a temporary shortsword grip with no carried sword or fan");
        arena.Tick(14);
        Require(arena.Combat.TryUsePrimary(CombatArena.Right)
            && arena.WaitFor(() => YuUmbrellaAttacks(arena, 4).Any(), 4) >= 0,
            "the borrowed shortsword plays its proxy stab instead of firing umbrella darts");

        GrantCannonBlossom(6, 3);
        arena.Reset(6);
        ClearInventory();
        arena.Player.statManaMax2 = 200;
        arena.Player.statMana = 200;
        CombatArena.Equip<YuUmbrella>(arena.Player, tier: 6);
        NPC healingTarget = arena.Enemy(0, new Vector2(180, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => HasChain(healingTarget), 36) >= 0,
            "a Plantera cannon marks the target for the hovering bolt");
        arena.Tick(14);
        state = arena.Player.GetModPlayer<YuUmbrellaPlayer>();
        Require(state.Blossom == 120 && arena.Combat.TryUseSpecial(CombatArena.Right)
            && WaitUmbrella(arena, MartialUmbrellaKind.Yu),
            "Plantera spends cannon-earned blossom to deploy the real hovering umbrella");
        arena.Tick(15);
        arena.Player.statLife = 350;
        arena.Player.statMana = 0;
        int lifeBeforeHoverHit = healingTarget.life;
        Require(arena.WaitFor(() => healingTarget.life < lifeBeforeHoverHit, 70) >= 0,
            "a Plantera hovering pink bolt really hits the chained enemy");
        Require(arena.Player.statMana >= 3 && arena.Player.statLife >= 352,
            "a real Plantera hover hit restores mana and steals life");
        Mod.Logger.Info("SIX_SCHOOLS_CHECK Yu umbrella mana, hit-earned blossom, cannon marks, hover spending, weapon switching, return and Plantera volley");
    }

    private void Yi(CombatArena arena)
    {
        arena.Reset();
        CombatArena.Equip<YiFan>(arena.Player);
        Require(arena.Combat.TryUseMartial(CombatArena.Right) && arena.WaitFor(() => arena.Player.velocity.Y < -5f, 25) >= 0,
            "Yi fan X lifts its player");

        int LaneReach(int tier, int targetDistance)
        {
            arena.Reset(tier);
            CombatArena.Equip<YiFan>(arena.Player, tier: tier);
            arena.Ally.Center = CombatArena.Origin + new Vector2(targetDistance, 0);
            Require(arena.Combat.TryUseSpecial(CombatArena.Right), "Yi fan C starts a wind lane");
            arena.Tick(35);
            Require(Combat(arena.Outsider).WindHasteTicks == 0, "another team cannot gain wind-lane haste");
            int duration = Combat(arena.Ally).WindHasteTicks;
            if (duration > 0)
            {
                arena.Ally.maxRunSpeed = arena.Ally.accRunSpeed = 4f;
                arena.Ally.runAcceleration = 1f;
                Combat(arena.Ally).PostUpdateRunSpeeds();
                Require(arena.Ally.maxRunSpeed > 4f && arena.Ally.runAcceleration > 1f, "the wind lane modifies actual run speeds");
            }
            arena.Ally.Center += new Vector2(0, 200);
            arena.Tick(24);
            return Combat(arena.Ally).WindHasteTicks;
        }

        Require(LaneReach(0, 500) == 0 && LaneReach(2, 500) == 0 && LaneReach(6, 500) > 45,
            "Plantera's stronger wind continues after leaving the extended lane");
        arena.Reset(2);
        CombatArena.Equip<YiFan>(arena.Player, tier: 2);
        arena.Ally.Center = CombatArena.Origin + new Vector2(500, 0);
        Require(arena.Combat.TryUseSpecial(CombatArena.Right)
            && arena.WaitFor(() => Combat(arena.Ally).WindHasteTicks > 0, 28) >= 0, "Dungeon extends the wind lane's reach");

        arena.Reset(6);
        CombatArena.Equip<YiDrum>(arena.Player, tier: 6);
        NPC ordinary = arena.Enemy(0, new Vector2(80, 0));
        NPC boss = arena.Enemy(1, new Vector2(0, -112), NPCID.KingSlime);
        Require(arena.Combat.TryUseMartial(CombatArena.Right) && arena.WaitFor(() => ordinary.velocity.X > 0f, 24) >= 0
            && boss.velocity == Vector2.Zero, "Yi drum pushes normal enemies and excludes bosses");
        arena.Tick(30);
        arena.Ally.Center = CombatArena.Origin + new Vector2(335, 0);
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && arena.WaitFor(() => Combat(arena.Ally).DrumHasteTicks > 0, 26) >= 0
            && Combat(arena.Outsider).DrumHasteTicks == 0, "the forged drum helps farther teammates and excludes outsiders");
        var first = IncomingHit(arena.Ally);
        var second = IncomingHit(arena.Ally);
        Require(first.Damage == 100f && first.Knockback < .5f && second.Knockback == 1f
            && Combat(arena.Ally).DrumHasteTicks > 0, "Plantera reduces first-hit knockback without ending the haste");
        Mod.Logger.Info("SIX_SCHOOLS_CHECK Yi lift, extended team lane with linger, normal-enemy drum push and one-hit guard");
    }

    private void Hong(CombatArena arena)
    {
        arena.Reset();
        CombatArena.Equip<HongSword>(arena.Player);
        NPC raised = arena.Enemy(0, new Vector2(45, -27));
        Require(arena.Combat.TryUseMartial(CombatArena.Right) && arena.WaitFor(() => raised.life < CombatArena.EnemyLife, 26) >= 0,
            "Hong sword X strikes diagonally upward");

        int CheckWaveHit(NPC target, string label)
        {
            int hits = 0;
            int CountStrike(On_NPC.orig_StrikeNPC_HitInfo_bool_bool orig, NPC npc,
                NPC.HitInfo hit, bool fromNet, bool noPlayerInteraction)
            {
                if (ReferenceEquals(npc, target) && hit.Damage > 0)
                    hits++;
                return orig(npc, hit, fromNet, noPlayerInteraction);
            }

            On_NPC.StrikeNPC_HitInfo_bool_bool += CountStrike;
            try
            {
                Require(arena.WaitFor(() => target.life < CombatArena.EnemyLife, 32) >= 0,
                    "Hong sword wave reaches " + label);
                int after = target.life;
                Require(arena.Attacks<HongSwordWaveImpact>().Count(effect => effect.Projectile.ai[0] == 0f
                    && effect.Projectile.owner == Main.myPlayer && effect.Projectile.damage == 0
                    && !effect.Projectile.friendly && !effect.Projectile.hostile
                    && Vector2.DistanceSquared(effect.Projectile.Center, target.Center) <= 52f * 52f) == 1,
                    "Hong sword wave creates one harmless contact effect at " + label);
                arena.Tick(3);
                Require(hits == 1 && target.life == after, "Hong sword wave hits " + label + " exactly once");
                return after;
            }
            finally
            {
                On_NPC.StrikeNPC_HitInfo_bool_bool -= CountStrike;
            }
        }

        int SwordWave(int tier)
        {
            arena.Reset(tier);
            CombatArena.Equip<HongSword>(arena.Player, tier: tier);
            NPC near = arena.Enemy(0, new Vector2(115, 0));
            NPC middle = arena.Enemy(1, new Vector2(245, 0));
            NPC far = arena.Enemy(2, new Vector2(450, 0));
            NPC offAxis = arena.Enemy(3, new Vector2(110, 115));
            arena.Aim(new Vector2(130, 0));
            arena.Press("Special");
            arena.Aim(new Vector2(0, 150));
            arena.Tick(7);
            Require(!arena.Attacks<MartialTrail>().Any(), "Hong sword charges before firing");
            Require(arena.WaitFor(() => arena.Attacks<MartialTrail>().Any(trail => trail.Kind == MartialTrailKind.HongSwordWave), 22) >= 0,
                "one C automatically ends charge and sends the wave");
            MartialTrail wave = arena.Attacks<MartialTrail>().Single(trail => trail.Kind == MartialTrailKind.HongSwordWave);
            Require(wave.Projectile.owner == Main.myPlayer && wave.Projectile.damage == 0
                && Math.Abs(Vector2.Dot(wave.Projectile.velocity.SafeNormalize(Vector2.UnitX), Vector2.UnitX) - 1f) < .001f,
                "one C creates one harmless wave in its locked direction");
            int nearLife = CheckWaveHit(near, "near target");
            int middleLife = CheckWaveHit(middle, "middle target");
            int farLife = far.life;
            if (tier >= DustTempering.DungeonTier)
                farLife = CheckWaveHit(far, "far target");
            arena.Tick(45);
            Require(near.life == nearLife && middle.life == middleLife && far.life == farLife
                && offAxis.life == CombatArena.EnemyLife,
                "Hong sword wave maintains its original aim, pierces each aligned target once, and misses off-axis targets");
            return CombatArena.EnemyLife - far.life;
        }

        Require(SwordWave(0) == 0 && SwordWave(2) > 0, "Dungeon forging extends the sword wave's range");

        void DiagonalSwordWave(Vector2 direction, string label)
        {
            arena.Reset();
            CombatArena.Equip<HongSword>(arena.Player);
            NPC target = arena.Enemy(0, arena.Player.MountedCenter + direction * 205f - CombatArena.Origin);
            arena.Aim(direction * 150f);
            arena.Press("Special");
            arena.Aim(new Vector2(-direction.Y, direction.X) * 150f);
            arena.Tick(7);
            Require(!arena.Attacks<MartialTrail>().Any(), "Hong sword " + label + " shot charges before firing");
            Require(arena.WaitFor(() => arena.Attacks<MartialTrail>().Any(trail => trail.Kind == MartialTrailKind.HongSwordWave), 22) >= 0,
                "Hong sword " + label + " shot releases from one C");
            MartialTrail wave = arena.Attacks<MartialTrail>().Single(trail => trail.Kind == MartialTrailKind.HongSwordWave);
            Require(wave.Projectile.owner == Main.myPlayer && wave.Projectile.damage == 0
                && Vector2.Dot(wave.Projectile.velocity.SafeNormalize(Vector2.UnitX), direction) > .995f,
                "Hong sword " + label + " shot follows its locked diagonal aim");
            int after = CheckWaveHit(target, label + " target");
            arena.Tick(40);
            Require(target.life == after, "Hong sword " + label + " target takes only one wave hit");
        }

        DiagonalSwordWave(new Vector2(1f, -.6f).SafeNormalize(Vector2.UnitX), "upward");
        DiagonalSwordWave(new Vector2(1f, .6f).SafeNormalize(Vector2.UnitX), "downward");

        arena.Reset(2);
        CombatArena.Equip<HongSword>(arena.Player, tier: 2);
        CombatArena.Wall(170, active: true);
        NPC behindWall = arena.Enemy(0, new Vector2(230, 0));
        arena.Aim(new Vector2(130, 0));
        arena.Press("Special");
        arena.Aim(new Vector2(0, 150));
        Require(arena.WaitFor(() => arena.Attacks<MartialTrail>().Any(trail => trail.Kind == MartialTrailKind.HongSwordWave), 22) >= 0,
            "Hong sword wave is active before reaching a stone wall");
        Require(arena.Attacks<MartialTrail>().Count(trail => trail.Kind == MartialTrailKind.HongSwordWave) == 1,
            "one C creates one wave before a stone wall");
        Require(arena.WaitFor(() => arena.Attacks<HongSwordWaveImpact>().Any(effect => effect.Projectile.ai[0] == 1f), 36) >= 0,
            "Hong sword wave creates a terrain contact effect at a stone wall");
        HongSwordWaveImpact wallImpact = arena.Attacks<HongSwordWaveImpact>().Single(effect => effect.Projectile.ai[0] == 1f);
        Require(wallImpact.Projectile.owner == Main.myPlayer && wallImpact.Projectile.damage == 0
            && !wallImpact.Projectile.friendly && !wallImpact.Projectile.hostile
            && Vector2.Distance(wallImpact.Projectile.Center, new Vector2(170 * 16f, CombatArena.Origin.Y)) <= 52f,
            "Hong sword wall impact is harmless and located at the contacted stone");
        arena.Tick(10);
        Require(behindWall.life == CombatArena.EnemyLife,
            "Hong sword wave does not pass through stone to hit a standard enemy");
        CombatArena.Wall(170, active: false);

        arena.Reset();
        CombatArena.Equip<HongSword>(arena.Player);
        arena.Aim(new Vector2(130, 0));
        arena.Press("Special");
        Require(arena.WaitFor(() => arena.Attacks<MartialTrail>().Any(trail => trail.Kind == MartialTrailKind.HongSwordWave), 22) >= 0,
            "Hong sword range check launches a real wave");
        MartialTrail rangeWave = arena.Attacks<MartialTrail>().Single(trail => trail.Kind == MartialTrailKind.HongSwordWave);
        Require(arena.WaitFor(() => !rangeWave.Projectile.active, 40) >= 0,
            "Hong sword wave terminates when it reaches maximum range");
        Require(rangeWave.Distance >= rangeWave.MaximumDistance - .01f
            && !arena.Attacks<HongSwordWaveImpact>().Any(),
            "maximum range does not create a false terrain impact");
        int PlanteraWaveDamage(int distance)
        {
            arena.Reset(6);
            CombatArena.Equip<HongSword>(arena.Player, tier: 6);
            NPC target = arena.Enemy(0, new Vector2(distance, 0));
            var originalRandom = Main.rand;
            try
            {
                Main.rand = new UnifiedRandom(7421);
                Require(arena.Combat.TryUseSpecial(CombatArena.Right)
                    && arena.WaitFor(() => target.life < CombatArena.EnemyLife, 67) >= 0, "Plantera wave damages at " + distance);
                return CombatArena.EnemyLife - target.life;
            }
            finally
            {
                Main.rand = originalRandom;
            }
        }

        Require(PlanteraWaveDamage(450) > PlanteraWaveDamage(140), "the Plantera wave deals more damage at the far end");

        float SpearRetreat(int tier)
        {
            arena.Reset(tier);
            CombatArena.Equip<HongSpear>(arena.Player, tier: tier);
            NPC enemy = arena.Enemy(0, new Vector2(92, 0));
            Require(arena.Combat.TryUseSpecial(CombatArena.Right), "Hong spear C starts its retreating sweep");
            float movement = 0f;
            for (int i = 0; i < 23; i++)
            {
                arena.Tick();
                movement += Math.Max(0f, -arena.Player.velocity.X);
            }
            Require(enemy.life < CombatArena.EnemyLife && enemy.velocity.X > 0f,
                "Hong spear C sweeps and pushes a normal enemy");
            return movement;
        }

        Require(SpearRetreat(2) > SpearRetreat(0), "Dungeon forging extends the retreating spear movement");

        arena.Reset(6);
        CombatArena.Equip<HongSpear>(arena.Player, tier: 6);
        NPC spearTarget = arena.Enemy(0, new Vector2(108, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right) && arena.WaitFor(() => spearTarget.life < CombatArena.EnemyLife, 25) >= 0,
            "Hong spear X thrust reaches a target beyond short melee");
        arena.Tick(25);
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && arena.WaitFor(() => arena.Player.velocity.X < -2f, 26) >= 0,
            "Hong spear C retreats opposite the target before the sweep");
        Require(arena.WaitFor(() => arena.Attacks<MartialTrail>().Any(trail => trail.Kind == MartialTrailKind.HongSpearWind), 38) >= 0,
            "Plantera Hong spear emits its follow-up spear wind");
        Mod.Logger.Info("SIX_SCHOOLS_CHECK Hong diagonal launches, single piercing hits, harmless contact and wall effects, stone blocking and maximum-range expiry, long spear thrust and retreat wind");
    }

    private void SharedDefense(CombatArena arena)
    {
        arena.Reset();
        CombatArena.Equip<YiFan>(arena.Player);
        CombatArena.PutWeapon<HongSword>(arena.Player, 1);
        arena.Aim(new Vector2(130, 0));
        arena.Press("Parry");
        Require(arena.Combat.ParryWindowTicks > 0, "one V opens the shared parry while holding a support weapon");
        arena.Player.selectedItem = 1;
        var playerAttack = IncomingHit(arena.Player, pvp: true);
        Require(playerAttack.Damage == 100f && arena.Combat.ParryWindowTicks > 0, "PvP damage does not consume the PvE parry window");
        var guarded = IncomingHit(arena.Player);
        var exposed = IncomingHit(arena.Player);
        Require(guarded.Damage > 15f && guarded.Damage < 45f && guarded.Knockback == 0f && exposed.Damage == 100f
            && exposed.Knockback == 1f && arena.Combat.ParryCooldownTicks > 0, "V mitigates one strike and the cooldown remains across switches");
        arena.Tick(220);
        arena.Press("Parry", justPressed: false);
        Require(arena.Combat.ParryCooldownTicks == 0 && arena.Combat.ParryWindowTicks == 0, "holding V does not reopen its window");
        Mod.Logger.Info("SIX_SCHOOLS_CHECK shared V parry, one-hit consumption and press-only behavior");
    }

    private void UmbrellaReplacement(CombatArena arena)
    {
        arena.Reset(6);
        arena.Player.statManaMax2 = arena.Player.statMana = 200;
        CombatArena.Equip<LinUmbrella>(arena.Player, tier: 6);
        CombatArena.PutWeapon<YuUmbrella>(arena.Player, 1, tier: 6);
        CombatArena.PutWeapon<SpringUmbrella>(arena.Player, 2, tier: 6);
        arena.Player.selectedItem = 1;
        NPC yuTarget = arena.Enemy(0, new Vector2(132, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right) && arena.WaitFor(() => HasChain(yuTarget), 30) >= 0,
            "a Yu umbrella X hit prepares blossom for the shared-slot replacement");
        Require(arena.Player.GetModPlayer<YuUmbrellaPlayer>().Blossom == 120,
            "the Yu umbrella has enough earned blossom before either umbrella is deployed");
        arena.Tick(15);
        yuTarget.active = false;
        arena.Player.selectedItem = 0;
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && WaitUmbrella(arena, MartialUmbrellaKind.Lin),
            "the Lin umbrella occupies the shared owner slot after Yu earns blossom");
        arena.Ally.statLife = 44;
        arena.Tick(24);
        arena.Player.selectedItem = 1;
        Require(arena.Combat.DeployedUmbrella is { Kind: MartialUmbrellaKind.Lin },
            "switching to Yu alone leaves the Lin umbrella deployed");
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && WaitUmbrella(arena, MartialUmbrellaKind.Yu),
            "deploying the charged Yu umbrella replaces Lin");
        Require(arena.Attacks<MartialUmbrella>().Count() == 1 && arena.Ally.statLife == 44,
            "replacing Lin's umbrella does not trigger the natural-expiration heal");
        arena.Tick(24);
        arena.Player.selectedItem = 2;
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && WaitUmbrella(arena, MartialUmbrellaKind.Dust)
            && arena.Attacks<MartialUmbrella>().Count() == 1 && !YuUmbrellaAttacks(arena, 3).Any(),
            "replacing Yu with Dust does not trigger the expiration volley");
        Mod.Logger.Info("SIX_SCHOOLS_CHECK a shared umbrella slot, hotbar switching, and replacement without expiration effects");
    }

    private static (float Damage, float Knockback) IncomingHit(Player player, bool pvp = false)
    {
        var modifiers = new Player.HurtModifiers { DamageSource = PlayerDeathReason.ByOther(0), PvP = pvp,
            FinalDamage = StatModifier.Default, Knockback = StatModifier.Default };
        PlayerLoader.ModifyHurt(player, ref modifiers);
        return (modifiers.FinalDamage.ApplyTo(100f), modifiers.Knockback.ApplyTo(1f));
    }

    private static bool WaitUmbrella(CombatArena arena, MartialUmbrellaKind kind) =>
        arena.WaitFor(() => arena.Combat.DeployedUmbrella?.Kind == kind, 36) >= 0;

    private static void Require(bool condition, string label)
    {
        if (!condition)
            throw new InvalidOperationException("SIX_SCHOOLS_CHECK FAIL " + label);
    }
}
