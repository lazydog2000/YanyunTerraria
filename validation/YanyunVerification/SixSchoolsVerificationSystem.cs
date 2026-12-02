using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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

public sealed partial class SixSchoolsVerificationSystem : ModSystem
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
        Mod.Logger.Info("SIX_SCHOOLS_CHECK all 23 native crafting recipes and the journal recipe");
    }

    public override void OnWorldLoad()
    {
        using var arena = new CombatArena();
        RecoveryPrimary(arena);
        WeaponTileCutting(arena);
        WeaponReachBoundaries(arena);
        FanPrimaryContact(arena);
        Lin(arena);
        Yu(arena);
        Yi(arena);
        Hong(arena);
        NamelessPrimaryAndStatus(arena);
        SharedDefense(arena);
        UmbrellaReplacement(arena);
        Mod.Logger.Info("SIX_SCHOOLS_CHECK ALL PASSED");
    }

    private void FanPrimaryContact(CombatArena arena)
    {
        var failures = new List<string>();

        void CheckFan<T>(float alignedDistance) where T : MartialWeapon
        {
            foreach (int side in new[] { -1, 1 })
            {
                arena.Reset();
                CombatArena.Equip<T>(arena.Player);
                arena.Player.statMana = arena.Player.statManaMax2 = 20;
                Vector2 pivot = arena.Player.MountedCenter - CombatArena.Origin;

                NPC SmallTarget(int index, Vector2 offset)
                {
                    NPC npc = arena.Enemy(index, Vector2.Zero);
                    npc.width = npc.height = 12;
                    npc.Center = CombatArena.Origin + pivot + offset;
                    return npc;
                }

                NPC overlapping = SmallTarget(0, new Vector2(-8f * side, 4f));
                NPC touching = SmallTarget(1, new Vector2(15f * side, 2f));
                NPC aligned = SmallTarget(2, new Vector2(alignedDistance * side, 0f));
                NPC behind = SmallTarget(3, new Vector2(-46f * side, 0f));
                arena.Aim(new Vector2(100f * side, 0f));
                arena.UseItem();
                int contactWait = typeof(T) == typeof(YuFan) ? YuFanTechnique.PrimaryWindup + 6 : 18;
                if (arena.WaitFor(() => overlapping.life < CombatArena.EnemyLife
                    && touching.life < CombatArena.EnemyLife, contactWait) < 0)
                    failures.Add($"{typeof(T).Name} side {side}: overlap damage {CombatArena.EnemyLife - overlapping.life}, contact damage {CombatArena.EnemyLife - touching.life}");

                int overlapLife = overlapping.life;
                int touchingLife = touching.life;
                Require(arena.WaitFor(() => aligned.life < CombatArena.EnemyLife, 24) >= 0,
                    $"{typeof(T).Name} still hits along its original range");
                int alignedLife = aligned.life;
                arena.Tick(24);
                Require(behind.life == CombatArena.EnemyLife,
                    $"{typeof(T).Name} leaves an enemy behind the swing unharmed");
                Require(overlapping.life == overlapLife && touching.life == touchingLife && aligned.life == alignedLife,
                    $"{typeof(T).Name} deals at most one hit per target per swing");
                if (typeof(T) == typeof(YuFan) && overlapLife < CombatArena.EnemyLife && touchingLife < CombatArena.EnemyLife)
                    Require(HasBone(overlapping) && HasBone(touching) && arena.Player.statMana == 14,
                        "the Yu fan's contact hits apply Bone and cost mana once per cast");
            }
        }

        int originalOwner = Main.myPlayer;
        try
        {
            // Resolve native item input with the same projectile owner on each engine tick.
            Main.myPlayer = arena.Player.whoAmI;
            CheckFan<LinFan>(65f);
            CheckFan<YuFan>(185f);

            arena.Reset();
            CombatArena.Equip<YuFan>(arena.Player);
            arena.Player.statMana = arena.Player.statManaMax2 = 20;
            arena.Player.Center -= Vector2.UnitX * 11f;
            CombatArena.Wall((int)(CombatArena.Origin.X / 16f), active: true);
            NPC wallContact = arena.Enemy(0, Vector2.Zero);
            wallContact.width = wallContact.height = 10;
            wallContact.Center = arena.Player.MountedCenter + Vector2.UnitX * 5f;
            NPC throughWall = arena.Enemy(1, new Vector2(40f, 0f));
            arena.Aim(Vector2.UnitX * 100f);
            arena.UseItem();
            Require(arena.WaitFor(() => arena.Attacks<YuFanGust>().Any(), YuFanTechnique.PrimaryWindup + 6) >= 0
                && arena.Attacks<YuFanGust>().Single().Projectile.Center.X < CombatArena.Origin.X,
                "Yu fan's launch position stays on the caster's side of a one-tile wall");
            Require(arena.WaitFor(() => wallContact.life < CombatArena.EnemyLife && HasBone(wallContact), 18) >= 0,
                "Yu fan's launch contact hits an enemy on the caster's side even when the wall stops the gust");
            arena.Tick(40);
            Require(throughWall.life == CombatArena.EnemyLife && !HasBone(throughWall),
                "Yu fan's first sweep cannot hit or mark enemies across a solid wall");
        }
        finally
        {
            Main.myPlayer = originalOwner;
        }
        Require(failures.Count == 0, "three fans hit overlapping and touching targets on both sides: "
            + string.Join(" / ", failures));
        Mod.Logger.Info("SIX_SCHOOLS_CHECK fan contact on both sides, one hit per target, and Yu fan launch contact, mana, Bone and wall collision");
        arena.Reset();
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
        LogVanillaMagicWeaponReference();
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
        Require(arena.WaitFor(() => arena.Attacks<YuFanGust>().Any(), YuFanTechnique.PrimaryWindup + 6)
            == YuFanTechnique.PrimaryWindup, "the fan gust releases at the end of its 42-tick charge");
        Require(arena.Player.statMana == mana - 6,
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
            && arena.WaitFor(() => arena.Attacks<YuFanGust>().Any(), YuFanTechnique.PrimaryWindup + 6) >= 0,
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
        NPC lifted = arena.Enemy(0, new Vector2(160, 0));
        Require(Combat(arena.Ally).TryUsePrimary(CombatArena.Right),
            "an allied Yi fan can start a lift for Yu fan's follow-up");
        Require(arena.WaitFor(() => HasAirborne(lifted), 34) >= 0 && lifted.velocity.Y < 0f,
            "the ally's Yi fan rush lifts and marks the enemy");
        Vector2 start = arena.Player.Center;
        int followStartMana = arena.Player.statMana;
        int liftedLife = lifted.life;
        Require(arena.Combat.TryUseYuFollowUp(new Vector2(160, 0)),
            "Yu fan follows up on a teammate's airborne mark");
        Require(arena.WaitFor(() => lifted.life < liftedLife && arena.Combat.YuInvulnerabilityTicks > 0, 32) >= 0
            && Vector2.DistanceSquared(start, arena.Player.Center) > 0f
            && arena.Combat.YuInvulnerabilityTicks > 0,
            "the follow-up pursues, deals ballistic damage and grants brief invulnerability");
        Require(arena.Player.statMana == followStartMana - 8,
            "the ordinary follow-up spends its displayed mana cost");

        arena.Reset(6);
        arena.Player.statMana = 80;
        CombatArena.Equip<YuFan>(arena.Player, tier: 6);
        NPC planteraPrimary = arena.Enemy(0, new Vector2(82, 0));
        NPC[] marked = Enumerable.Range(1, 10).Select(index =>
            arena.Enemy(index, new Vector2(116 + index * 8, index % 2 == 0 ? 20 : -20))).ToArray();
        Require(arena.Combat.TryUsePrimary(CombatArena.Right)
            && arena.WaitFor(() => marked.All(HasBone) && HasBone(planteraPrimary), YuFanTechnique.PrimaryWindup + 28) >= 0,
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

        YuStarterManaProgression(arena);

        YuUmbrella(arena);
        Mod.Logger.Info("SIX_SCHOOLS_CHECK Yu mana, ballistic tags, wind wall filtering, three-way X, dash, allied follow-up, and Plantera cap");
    }

    private void YuStarterManaProgression(CombatArena arena)
    {
        const int minimumBlossom = 30;
        foreach (Player player in new[] { arena.Player, arena.Ally, arena.Outsider })
            foreach (Item item in player.inventory)
                item.TurnToAir();

        arena.Reset();
        arena.Player.statManaMax2 = arena.Player.statMana = 20;
        CombatArena.Equip<YuUmbrella>(arena.Player);
        CombatArena.PutWeapon<YuFan>(arena.Player, slot: 1);
        NPC target = arena.Enemy(0, new Vector2(155, 0));
        YuUmbrellaPlayer state = arena.Player.GetModPlayer<YuUmbrellaPlayer>();

        Require(!arena.Combat.TryUsePrimary(CombatArena.Right) && arena.Player.statMana == 20
            && !YuUmbrellaAttacks(arena, 0).Any(),
            "an unheld Yu umbrella primary is rejected without spending mana");
        arena.Player.controlUseItem = true;
        Require(arena.Player.statManaMax2 == 20 && arena.Combat.TryUsePrimary(CombatArena.Right)
            && arena.Player.statMana == 16 && YuUmbrellaAttacks(arena, 0).Any(),
            "a fresh 20-mana character starts the Yu umbrella's 4-mana primary");
        arena.Tick(YuUmbrellaAttack.PrimaryFirstVolleyEnd);
        Require(target.life < CombatArena.EnemyLife && state.Blossom > 0 && arena.Player.statMana == 16,
            "the held first volley earns blossom from a real hit without charging for another volley");
        arena.ReleasePrimary();
        arena.Tick();
        Require(state.ActivePrimary is { Channeling: false } && !arena.Combat.CanUsePrimary
            && arena.Player.statMana == 16,
            "releasing the first volley begins its descent without a second mana charge");
        arena.Tick(YuUmbrellaAttack.PrimaryDescentTicks - 1);
        Require(state.ActivePrimary != null && !arena.Combat.CanUsePrimary,
            "the Yu umbrella remains locked through the first 17 descent ticks");
        arena.Tick();
        Require(state.ActivePrimary == null && arena.Combat.CanUsePrimary && arena.Player.statMana == 16,
            "the 18-tick descent ends the primary lock without an extra volley charge");
        Require(arena.WaitFor(() => arena.Combat.CanUsePrimary, 20) >= 0
            && arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.Player.statMana == 6,
            "the starter character can use Yu umbrella X for 10 more mana");
        Require(arena.WaitFor(() => HasChain(target) && state.Blossom >= minimumBlossom, 36) >= 0,
            "the real X hit marks its target and earns enough blossom to deploy");
        int blossomsBeforeDeployment = state.Blossom;
        Require(arena.WaitFor(() => arena.Combat.CanUsePrimary, 20) >= 0
            && arena.Combat.TryUseSpecial(CombatArena.Right)
            && arena.Player.statMana == 0 && state.HasDeployedUmbrella
            && state.Blossom == blossomsBeforeDeployment
            && arena.Player.selectedItem == 1,
            "a 20-mana starter can spend its final 6 mana on C, retain its blossom, and switch to the carried fan");

        arena.Reset();
        arena.Player.statManaMax2 = arena.Player.statMana = 20;
        CombatArena.Equip<YuUmbrella>(arena.Player);
        YuUmbrellaPlayer thresholdState = arena.Player.GetModPlayer<YuUmbrellaPlayer>();
        NPC hoverTarget = arena.Enemy(0, new Vector2(140, 0));
        SetBlossomForVerification(thresholdState, 29);
        Require(!arena.Combat.TryUseSpecial(CombatArena.Right) && arena.Player.statMana == 20,
            "Yu umbrella C rejects 29 blossom without consuming mana");
        SetBlossomForVerification(thresholdState, minimumBlossom);
        Require(arena.Combat.TryUseSpecial(CombatArena.Right)
            && arena.Player.statMana == 14 && thresholdState.Blossom == minimumBlossom
            && thresholdState.HasDeployedUmbrella,
            "exactly 30 blossom starts C, preserves the resource at deployment, and spends 6 mana");
        Require(arena.WaitFor(() => hoverTarget.life < CombatArena.EnemyLife, 59) >= 0
            && thresholdState.HasDeployedUmbrella,
            "a minimum-resource umbrella survives long enough for its first bolt to hit");
        Require(arena.WaitFor(() => !thresholdState.HasDeployedUmbrella, 20) >= 0
            && thresholdState.Blossom == 0 && arena.Player.selectedItem == 0,
            "a minimum-resource umbrella returns to hand when its blossom runs out");

        arena.Reset();
        arena.Player.statManaMax2 = arena.Player.statMana = 20;
        CombatArena.Equip<YuFan>(arena.Player);
        NPC fanTarget = arena.Enemy(0, new Vector2(115, 0));
        Require(arena.Combat.TryUsePrimary(CombatArena.Right)
            && arena.WaitFor(() => fanTarget.life < CombatArena.EnemyLife && HasBone(fanTarget), YuFanTechnique.PrimaryWindup + 18) >= 0
            && arena.Player.statMana == 14,
            "a fresh 20-mana character casts and hits a real target with the 6-mana Yu fan gust");
        int lifeBeforeFollowUp = fanTarget.life;
        Require(arena.WaitFor(() => arena.Combat.CanUsePrimary, 20) >= 0
            && arena.Combat.TryUseYuFollowUp(new Vector2(115, 0))
            && arena.Player.statMana == 6
            && arena.WaitFor(() => fanTarget.life < lifeBeforeFollowUp, 32) >= 0,
            "the 8-mana starter follow-up strikes the marked enemy, leaving 6 mana");

        arena.Reset(2);
        arena.Player.statManaMax2 = arena.Player.statMana = 20;
        CombatArena.Equip<YuFan>(arena.Player, tier: 2);
        NPC dungeonTarget = arena.Enemy(0, new Vector2(92, 0));
        Require(arena.Combat.TryUsePrimary(CombatArena.Right)
            && arena.WaitFor(() => dungeonTarget.life < CombatArena.EnemyLife && HasBone(dungeonTarget), YuFanTechnique.PrimaryWindup + 12) >= 0
            && arena.Player.statMana == 14,
            "the Dungeon Yu fan gust retains its 6-mana cost");
        Require(arena.WaitFor(() => arena.Combat.CanUsePrimary, 20) >= 0
            && arena.Combat.TryUseYuFollowUp(new Vector2(92, 0)) && arena.Player.statMana == 9,
            "the Dungeon follow-up spends 5 mana after the 6-mana primary");
        Mod.Logger.Info("SIX_SCHOOLS_CHECK Yu 20-mana starter chains, real hit-earned blossom, and first umbrella attack at the 30-blossom threshold");
    }

    private static void SetBlossomForVerification(YuUmbrellaPlayer state, int value)
    {
        FieldInfo field = typeof(YuUmbrellaPlayer).GetField("blossom", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Could not locate the Yu umbrella blossom state for verification.");
        field.SetValue(state, value);
    }

    private void LogVanillaMagicWeaponReference()
    {
        (string Name, int Type)[] weapons =
        {
            ("Wand of Sparking", ItemID.WandofSparking),
            ("Amethyst Staff", ItemID.AmethystStaff),
            ("Thunder Zapper", ItemID.ThunderStaff),
            ("Vilethorn", ItemID.Vilethorn)
        };
        foreach ((string name, int type) in weapons)
        {
            var item = new Item();
            item.SetDefaults(type);
            Mod.Logger.Info($"VANILLA_MAGIC_REFERENCE {name}: damage={item.damage}, mana={item.mana}, useTime={item.useTime}");
        }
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
            && arena.WaitFor(() => target.life < CombatArena.EnemyLife && HasBone(target), YuFanTechnique.PrimaryWindup + 12) >= 0,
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
        arena.Player.statManaMax2 = arena.Player.statMana = 200;
        CombatArena.Equip<YuUmbrella>(arena.Player);
        NPC missed = arena.Enemy(0, new Vector2(130, -130));
        int mana = arena.Player.statMana;
        arena.Player.controlUseItem = true;
        Require(arena.Combat.TryUsePrimary(CombatArena.Right), "Yu umbrella's charged left click starts");
        Require(arena.Player.statMana == mana - 4 && YuUmbrellaAttacks(arena, 0).Any(),
            "left click consumes mana and begins its visible charge");
        int firstDartTick = arena.WaitFor(() => arena.Player.velocity.Y < 0f && YuUmbrellaAttacks(arena, 1).Any(),
            YuUmbrellaAttack.PrimaryWindupTicks);
        Require(firstDartTick == YuUmbrellaAttack.PrimaryWindupTicks,
            "the first fast dart releases after the 18-tick ascent begins");
        arena.Tick(YuUmbrellaAttack.PrimaryFirstVolleyEnd - firstDartTick);
        Require(arena.Player.statMana == mana - 4,
            "holding through all five darts does not charge for a second volley before tick 48");
        YuUmbrellaPlayer missState = arena.Player.GetModPlayer<YuUmbrellaPlayer>();
        arena.ReleasePrimary();
        arena.Tick();
        Require(missState.ActivePrimary is { Channeling: false }, "releasing the left click starts the descent");
        arena.Tick(YuUmbrellaAttack.PrimaryDescentTicks - 1);
        Require(missState.ActivePrimary != null, "the primary stays active for the first 17 descent ticks");
        arena.Tick();
        Require(missState.ActivePrimary == null, "the primary ends after 18 descent ticks");
        arena.Tick(48);
        Require(missed.life == CombatArena.EnemyLife && missState.Blossom == 0
            && arena.Player.statMana == mana - 4,
            "missed darts grant no blossom and never charge for an unfired second volley");

        arena.Reset();
        ClearInventory();
        arena.Player.statMana = 200;
        CombatArena.Equip<YuUmbrella>(arena.Player);
        NPC primaryTarget = arena.Enemy(0, new Vector2(550, 0));
        arena.Player.controlUseItem = true;
        mana = arena.Player.statMana;
        Require(arena.Combat.TryUsePrimary(CombatArena.Right), "Yu umbrella launches its aimed short volley");
        YuUmbrellaPlayer primaryState = arena.Player.GetModPlayer<YuUmbrellaPlayer>();
        arena.Tick(YuUmbrellaAttack.PrimaryFirstVolleyEnd);
        Require(primaryTarget.life == CombatArena.EnemyLife && primaryState.Blossom == 0
            && arena.Player.statMana == mana - 4,
            "the launched darts grant no blossom before they reach a real enemy");
        arena.ReleasePrimary();
        arena.Tick();
        arena.Tick(YuUmbrellaAttack.PrimaryDescentTicks);
        arena.Tick(16);
        Require(primaryTarget.life < CombatArena.EnemyLife && primaryState.Blossom > 0
            && primaryState.Blossom <= YuUmbrellaAttack.PrimaryShots * 3
            && arena.Player.statMana == mana - 4,
            "only real hits from the five-dart volley add up to 15 blossom without repeat charging");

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
            Require(arena.Player.statMana == manaBefore - 10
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
            && arena.Player.statMana == mana - 6
            && arena.WaitFor(() => state.HasDeployedUmbrella, 3) >= 0,
            "C spends mana and deploys the hovering umbrella when enough blossom is available");
        Require(state.Blossom == 120 && arena.Combat.DeployedUmbrella?.Kind == MartialUmbrellaKind.Yu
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
            "Plantera deploys the real hovering umbrella without an upfront blossom cost");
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
        var yi = arena.Player.GetModPlayer<YiCombatPlayer>();
        var ally = arena.Ally.GetModPlayer<YiCombatPlayer>();
        NPC chargeTarget = arena.Enemy(0, new Vector2(144f, 0f));
        arena.Aim(CombatArena.Right * 144f);
        arena.UseItem();
        Require(arena.WaitFor(() => chargeTarget.life < CombatArena.EnemyLife, 33) >= 0
            && yi.ImmuneTo(default, 0, true), "native Yi fan primary charges, hits and opens an immune rush");
        int rushLife = chargeTarget.life;
        arena.Tick(14);
        Require(chargeTarget.life < rushLife && HasAirborne(chargeTarget), "Yi fan rush hits twice and deals Airborne");

        arena.Reset(3);
        CombatArena.Equip<YiFan>(arena.Player, tier: 3);
        NPC[] inked = Enumerable.Range(0, 6).Select(i => arena.Enemy(i, new Vector2(81 + 24 * i, 0))).ToArray();
        NPC outside = arena.Enemy(6, new Vector2(440f, 300f));
        arena.Player.hostile = arena.Outsider.hostile = true;
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && arena.Player.statMana == 190
            && arena.Player.velocity.X < 0 && yi.ImmuneTo(default, 0, true), "Yi fan C spends mana, retreats and grants Dungeon immunity");
        arena.Tick(48);
        Require(inked.All(npc => npc.HasBuff(ModContent.BuffType<YiInkBuff>()))
            && !outside.HasBuff(ModContent.BuffType<YiInkBuff>())
            && arena.Ally.HasBuff(ModContent.BuffType<YiFavorBuff>()) && !arena.Outsider.HasBuff(ModContent.BuffType<YiFavorBuff>()),
            "three gusts mark targets and only buff the caster and eligible teammates");
        Require(arena.Outsider.HasBuff(ModContent.BuffType<YiInkBuff>()) && !arena.Ally.HasBuff(ModContent.BuffType<YiInkBuff>()),
            "opposing players can receive Ink only with PvP enabled on both sides");
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Yi fan X opens its wind field");
        arena.Tick(25);
        Require(arena.Attacks<YiField>().Count(field => !field.Drum) == 1
            && yi.FlowStacks == 5 && ally.FlowStacks == 5 && ally.HasFlowShield,
            "one field grants full Flow and a Hardmode shield to Favored allies");
        Vector2 origin = arena.Player.position;
        Require(YiAlternate(arena, CombatArena.Right) && yi.FlowStacks == 0, "native Yi fan alternate use spends five Flow");
        arena.Tick(38);
        Require(arena.Player.position == origin && inked.Count(HasAirborne) == 5,
            "Yi pursuit affects at most five marked targets, then returns to its origin");
        arena.Tick(630);
        Require(yi.WindCharges == 3, "Hardmode C saves up to three charges");
        arena.Player.statMana = 0;
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && yi.WindCharges == 2 && arena.Player.statMana == 0,
            "a stored gust works with no mana");

        arena.Reset(6);
        CombatArena.Equip<YiFan>(arena.Player, tier: 6);
        arena.Player.statLife = 200;
        NPC healedOnHit = arena.Enemy(0, new Vector2(156, 0));
        arena.Aim(CombatArena.Right * 150f);
        arena.UseItem(releaseAfter: false);
        arena.Tick(20);
        Require(arena.Player.statMana < 199 && yi.ImmuneTo(default, 0, true),
            "Plantera fan continuously spends mana and is immune while charging");
        arena.ReleasePrimary();
        Require(arena.WaitFor(() => healedOnHit.life < CombatArena.EnemyLife && arena.Player.statLife > 200, 24) >= 0,
            "Plantera fan rush heals on impact");
        arena.Tick(16);
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Plantera fan X opens after the rush");
        arena.Tick(17);
        Require(healedOnHit.HasBuff(ModContent.BuffType<YiWindburnBuff>())
            && yi.ImmuneTo(default, 0, true), "Plantera wind field grants entry immunity and applies damage over time");

        VerifyYiDrum(arena, yi, ally);
        Mod.Logger.Info("SIX_SCHOOLS_CHECK Yi fan charge, two-part rush, Airborne, gust, Ink, Favor, Flow, shield, capped pursuit, stored mana-free gust and Plantera upgrades");
    }

    private void VerifyYiDrum(CombatArena arena, YiCombatPlayer yi, YiCombatPlayer ally)
    {
        int Effects(YiEffectKind kind) => arena.Attacks<YiEffect>()
            .Count(effect => effect.Projectile.ai[0] == (float)kind);

        arena.Reset(6);
        CombatArena.Equip<YiDrum>(arena.Player, tier: 6);
        NPC[] enemies = Enumerable.Range(0, 5).Select(i => arena.Enemy(i, new Vector2(52f + 9f * i, -26f + i * 13f))).ToArray();
        NPC boss = arena.Enemy(5, new Vector2(-100f, 0), NPCID.KingSlime);
        Require(!arena.Combat.TryUseSpecial(CombatArena.Right), "flight requires full Rhythm");
        arena.Aim(CombatArena.Right * 150f);
        arena.UseItem();
        arena.Tick(8);
        Require(Effects(YiEffectKind.RibbonSweep) == 1, "the first tap lash sends a ribbon sound effect");
        arena.Tick(34);
        Require(yi.HasOrdinaryBeat && enemies[2].HasBuff(ModContent.BuffType<YuSilenceBuff>())
            && Vector2.Distance(enemies[2].Center, arena.Player.Center) < 45f, "three tap lashes end in a silencing pull");
        Require(YiAlternate(arena, CombatArena.Right) && yi.Rhythm == 40 && HasAirborne(enemies[2])
            && yi.ImmuneTo(default, 0, true), "ordinary beat lifts, grants immunity and caps Rhythm at 40");
        Require(Effects(YiEffectKind.DerivedDrumBurst) == 1, "the ordinary beat sends the derived drum sound effect");
        arena.Tick(20);
        Require(arena.Combat.TryUseMartial(CombatArena.Right) && yi.HasMartialBinding
            && enemies[2].HasBuff(ModContent.BuffType<YiRibbonBuff>()) && !boss.HasBuff(ModContent.BuffType<YiRibbonBuff>()),
            "drum X roots and silences ordinary enemies while leaving bosses mobile");
        Require(Effects(YiEffectKind.RibbonSweep) == 1 && Effects(YiEffectKind.Ribbon) > 0,
            "multi-target binding sends one ribbon sound effect and several ribbons");
        int mana = arena.Player.statMana;
        arena.Tick(17);
        Require(arena.Combat.TryUseMartial(CombatArena.Right) && !yi.HasMartialBinding
            && yi.Rhythm == 100 && arena.Player.statMana == mana && !enemies[2].HasBuff(ModContent.BuffType<YiRibbonBuff>()),
            "drum X recast releases ribbons and detonates markers with a 60-point cap");
        Require(Effects(YiEffectKind.DerivedBeatCue) == 1, "detonating several ribbons sends one derived beat sound effect");
        arena.Tick(18);

        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && yi.FlightBeatsLeft == 5 && ally.YiShield == 200
            && arena.Outsider.GetModPlayer<YiCombatPlayer>().YiShield == 0,
            "Plantera opens five beats and only shields nearby teammates");
        Vector2 takeoff = arena.Player.Center;
        arena.Player.controlUp = true;
        arena.Tick(2, simulatePlayerMovement: true);
        float climbing = arena.Player.velocity.Y;
        Require(climbing < 0f && climbing > -4f && yi.ImmuneTo(default, 0, true),
            "flight accelerates upward gradually and is immune at Plantera tier");
        arena.Tick(10, simulatePlayerMovement: true);
        float topSpeed = arena.Player.velocity.Length();
        Require(topSpeed > 7f, "held flight input reaches cruising speed");
        arena.Player.controlUp = false;
        arena.Player.controlRight = arena.Player.controlJump = true;
        arena.Tick(15, simulatePlayerMovement: true);
        Vector2 diagonal = arena.Player.velocity;
        Require(diagonal.X > 0f && diagonal.Y < 0f && Math.Abs(diagonal.Length() - topSpeed) < .01f,
            "jump steers upward and diagonal flight uses the same speed cap");
        arena.Player.controlRight = arena.Player.controlJump = false;
        arena.Tick(1, simulatePlayerMovement: true);
        float gliding = arena.Player.velocity.Length();
        Require(gliding > 0f && gliding < topSpeed, "releasing movement keeps some momentum");
        arena.Tick(13, simulatePlayerMovement: true);
        Require(arena.Player.velocity == Vector2.Zero, "flight settles into a stationary hover");
        arena.Player.Center = takeoff;
        Require(arena.Combat.TryUsePrimary(CombatArena.Right) && yi.FlightBeatsLeft == 4
            && arena.Attacks<YiField>().Any(field => field.Drum), "a flight beat leaves a golden field");
        Require(Effects(YiEffectKind.FlightDrumBurst) == 1, "a manual flight beat sends the flight drum sound effect");
        arena.Player.statLife = 200;
        int priorLife = arena.Player.statLife;
        arena.Tick(28);
        Require(arena.Ally.HasBuff(ModContent.BuffType<YiSongBuff>())
            && !arena.Outsider.HasBuff(ModContent.BuffType<YiSongBuff>()) && arena.Player.statLife > priorLife,
            "the drum field buffs allies and its Plantera explosions trigger lifesteal for its caster");
        Require(YiAlternate(arena, CombatArena.Right) && yi.Rhythm == 60 && yi.FlightTicks == 0,
            "alternate use cancels the flight with sixty Rhythm retained");
        arena.Tick(25);

        Require(YiAlternate(arena, CombatArena.Right) && yi.HasFollowUpBinding,
            "the special alternate binds previously Airborne targets");
        arena.Tick(17);
        Require(YiAlternate(arena, CombatArena.Right) && yi.Rhythm == 90,
            "special alternate detonation awards at most thirty Rhythm");
        arena.Tick(18);
        arena.Aim(CombatArena.Right * 150f);
        arena.UseItem(releaseAfter: false);
        arena.Tick(24, simulatePlayerMovement: true);
        var braced = IncomingHit(arena.Player);
        Require(arena.Player.velocity.X > 0 && braced.Damage < 100f && braced.Knockback == 0f,
            "charged lash advances with reduction and knockback protection");
        arena.ReleasePrimary();
        arena.Tick(2);
        Require(YiAlternate(arena, CombatArena.Right) && yi.Rhythm == 100, "charged lash also arms the ordinary beat");
        arena.Tick(20);
        arena.Player.statMana = 200;
        Require(arena.Combat.TryUseSpecial(CombatArena.Right), "second flight starts at full Rhythm");
        arena.Tick(1199);
        Require(yi.FlightTicks == 1 && !arena.Attacks<YiField>().Any(field => field.Drum),
            "idle flight waits for the full twenty-second limit");
        arena.Tick();
        Require(yi.FlightTicks == 0 && yi.Rhythm == 0 && arena.Attacks<YiField>().Count(field => field.Drum) == 1
            && Effects(YiEffectKind.FlightDrumBurst) == 1,
            "timeout with zero manual beats produces exactly one automatic final beat");

        arena.Reset(3);
        CombatArena.Equip<YiDrum>(arena.Player, tier: 3);
        for (int i = 0; i < 4; i++)
            arena.Enemy(i, new Vector2(50f + 10f * i, 0f));
        Require(arena.Combat.TryUsePrimary(CombatArena.Right), "Hardmode drum starts its tap sequence");
        arena.Tick(42);
        Require(YiAlternate(arena, CombatArena.Right) && yi.Rhythm == 40, "Hardmode ordinary beat earns Rhythm");
        arena.Tick(20);
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Hardmode martial bind starts");
        arena.Tick(17);
        Require(arena.Combat.TryUseMartial(CombatArena.Right) && yi.Rhythm == 100, "Hardmode ignition fills Rhythm");
        arena.Tick(18);
        arena.Ally.statLife = 250;
        arena.Ally.AddBuff(ModContent.BuffType<YiInkBuff>(), 700);
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && yi.FlightBeatsLeft == 3 && ally.YiShield == 250,
            "Hardmode flight starts with three beats and an Inked ally receives current life as shield");
        for (int i = 0; i < 4; i++)
            Main.npc[i].active = false;
        int previousOwner = Main.myPlayer;
        try
        {
            Main.myPlayer = arena.Player.whoAmI;
            for (int remaining = 2; remaining >= 0; remaining--)
            {
                arena.Aim(CombatArena.Right * 150f);
                arena.UseItem();
                Require(yi.FlightBeatsLeft == remaining, "one native left click spends one airborne beat");
                arena.Tick(28);
            }
            Require(yi.FlightTicks == 0 && yi.Rhythm == 0 && arena.Attacks<YiField>().Count(field => field.Drum) == 3,
                "three manual beats land and end a Hardmode flight");
        }
        finally
        {
            Main.myPlayer = previousOwner;
        }
        Mod.Logger.Info("SIX_SCHOOLS_CHECK Yi drum tap and charge, distinct sound cues, team shielding, root and silence, two detonation caps, flight acceleration, glide, hover, stop and timeout");
    }

    private static bool YiAlternate(CombatArena arena, Vector2 aim)
    {
        int previousOwner = Main.myPlayer;
        try
        {
            Player player = arena.Player;
            Main.myPlayer = player.whoAmI;
            var weapon = (MartialWeapon)player.HeldItem.ModItem;
            if (!weapon.AltFunctionUse(player))
                return false;
            player.altFunctionUse = 2;
            if (!weapon.CanUseItem(player))
                return false;
            weapon.Shoot(player, null, player.Center, aim, 0, 0, 0f);
            return true;
        }
        finally
        {
            arena.Player.altFunctionUse = 0;
            Main.myPlayer = previousOwner;
        }
    }

    private void Hong(CombatArena arena)
    {
        arena.Reset();
        CombatArena.Equip<HongSword>(arena.Player);
        NPC raised = arena.Enemy(0, new Vector2(45, -27));
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Hong sword X starts the horizontal dash");
        MartialTechnique dash = arena.Attacks<MartialTechnique>().Single();
        arena.Tick(dash.Duration + 1);
        Require(raised.life == CombatArena.EnemyLife
            && arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => raised.life < CombatArena.EnemyLife, 14) >= 0,
            "a second X reaches the raised target from above during its first cut");

        int CheckWaveHit(NPC target, string label, float? minimumKnockback = null)
        {
            int hits = 0;
            int CountStrike(On_NPC.orig_StrikeNPC_HitInfo_bool_bool orig, NPC npc,
                NPC.HitInfo hit, bool fromNet, bool noPlayerInteraction)
            {
                if (ReferenceEquals(npc, target) && hit.Damage > 0)
                {
                    hits++;
                    if (minimumKnockback is float minimum)
                        Require(hit.Knockback >= minimum, $"Hong sword wave knockback at {label}: {hit.Knockback:F2}");
                }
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
            near.knockBackResist = 1f;
            far.knockBackResist = 0f;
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
            int nearLife = CheckWaveHit(near, "near target", tier >= DustTempering.HardmodeTier ? 3.1f : 1.7f);
            Require(near.velocity.X > 0f, "the sword wave pushes susceptible enemies away");
            int middleLife = CheckWaveHit(middle, "middle target");
            int farLife = far.life;
            if (tier >= DustTempering.DungeonTier)
            {
                farLife = CheckWaveHit(far, "far target");
                Require(far.velocity == Vector2.Zero, "the sword wave respects knockback immunity");
            }
            arena.Tick(45);
            Require(near.life == nearLife && middle.life == middleLife && far.life == farLife
                && offAxis.life == CombatArena.EnemyLife,
                "Hong sword wave maintains its original aim, pierces each aligned target once, and misses off-axis targets");
            return CombatArena.EnemyLife - far.life;
        }

        Require(SwordWave(0) == 0 && SwordWave(2) > 0 && SwordWave(3) > 0,
            "Dungeon forging extends the sword wave's range and Hardmode waves keep that range");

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

        float SpearDash(int tier)
        {
            arena.Reset(tier);
            CombatArena.Equip<HongSpear>(arena.Player, tier: tier);
            NPC enemy = arena.Enemy(0, new Vector2(92, 0));
            Require(arena.Combat.TryUseSpecial(CombatArena.Right), "Hong spear C starts its aimed dash");
            float movement = 0f;
            for (int i = 0; i < 20; i++)
            {
                arena.Tick();
                movement += Math.Max(0f, arena.Player.velocity.X);
            }
            Require(enemy.life < CombatArena.EnemyLife
                && enemy.GetGlobalNPC<NamelessCombatGlobalNPC>().SnareTicks > 0,
                "Hong spear C damages and slows a struck normal enemy");
            return movement;
        }

        Require(SpearDash(0) > 0f && SpearDash(2) > 0f, "Hong spear C dashes forward at base and Dungeon tiers");

        arena.Reset(6);
        CombatArena.Equip<HongSpear>(arena.Player, tier: 6);
        NPC spearTarget = arena.Enemy(0, new Vector2(108, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right) && arena.WaitFor(() => spearTarget.life < CombatArena.EnemyLife, 25) >= 0,
            "Hong spear X reaches an enemy in front");
        arena.Tick(25);
        Require(arena.Combat.TryUseSpecial(CombatArena.Right)
            && arena.WaitFor(() => arena.Player.velocity.X > 2f, 22) >= 0,
            "Plantera Hong spear C dashes toward the aimed direction");
        Require(arena.WaitFor(() => Combat(arena.Player).NamelessShield > 0
            && arena.Player.HasBuff(ModContent.BuffType<NamelessFlowBuff>()), 35) >= 0,
            "Plantera spear C grants a damage-based shield and shared Flowing Cloud");
        Mod.Logger.Info("SIX_SCHOOLS_CHECK Nameless Sword wave knockback and immunity, Sword and Spear C hits, terrain and tier range");
    }

    private void NamelessPrimaryAndStatus(CombatArena arena)
    {
        NamelessSwordInput(arena);
        NamelessSwordMartialCombo(arena);

        int SwordCharge(int tier, bool flow, bool endurance)
        {
            arena.Reset(tier);
            CombatArena.Equip<HongSword>(arena.Player, tier: tier);
            int flowBuff = ModContent.BuffType<NamelessFlowBuff>();
            int flowIndex;
            while ((flowIndex = arena.Player.FindBuffIndex(flowBuff)) >= 0)
                arena.Player.DelBuff(flowIndex);
            int enduranceIndex;
            while ((enduranceIndex = arena.Player.FindBuffIndex(BuffID.Endurance)) >= 0)
                arena.Player.DelBuff(enduranceIndex);
            if (flow)
                arena.Player.AddBuff(ModContent.BuffType<NamelessFlowBuff>(), 300);
            if (endurance)
                arena.Player.AddBuff(BuffID.Endurance, 300);

            int chargeTicks = tier >= DustTempering.PlanteraTier ? 24
                : tier >= DustTempering.HardmodeTier ? 48 : 72;
            arena.Player.controlUseItem = true;
            Require(arena.Combat.TryUsePrimary(CombatArena.Right), "Nameless Sword starts a held charge at tier " + tier);
            arena.Tick(chargeTicks - 1);
            Require(!arena.Attacks<MartialTrail>().Any(trail => trail.Kind == MartialTrailKind.HongSwordWave),
                "Nameless Sword waits for its tier's charge threshold");
            arena.Tick();
            int RepeatWaveCount() => arena.Attacks<MartialTrail>()
                .Count(trail => trail.Kind == MartialTrailKind.HongSwordWave);
            Require(RepeatWaveCount() == 1, "only the first wave is fired at the charge threshold");
            int count = 1;
            if (flow || endurance)
            {
                // Releasing the button after the first wave still completes the committed volley.
                arena.ReleasePrimary();
                for (int wave = 2; wave <= 3; wave++)
                {
                    arena.Tick(4);
                    Require(RepeatWaveCount() == wave - 1, "an empowered wave waits out its interval");
                    arena.Tick();
                    Require(RepeatWaveCount() == wave && arena.Attacks<MartialTrail>()
                        .Where(trail => trail.Kind == MartialTrailKind.HongSwordWave)
                        .All(trail => Vector2.Dot(trail.Projectile.velocity, CombatArena.Right) > 17.99f),
                        "empowered waves leave five ticks apart along the locked aim");
                }
                count = RepeatWaveCount();
            }
            if (tier >= DustTempering.PlanteraTier)
            {
                bool IsNewWave(MartialTrail trail) => trail.Kind == MartialTrailKind.HongSwordWave
                    && trail.Distance == 0f && trail.Projectile.timeLeft == 66;
                arena.Tick(chargeTicks - 1);
                Require(!arena.Attacks<MartialTrail>().Any(IsNewWave),
                    "the held Plantera sword waits for its next charge threshold");
                arena.Tick();
                Require(arena.Attacks<MartialTrail>().Count(IsNewWave) == 1,
                    "the held Plantera sword fires a fresh wave every 24 ticks");
            }
            arena.ReleasePrimary();
            arena.Tick();
            return count;
        }

        Require(SwordCharge(0, flow: false, endurance: false) == 1
            && SwordCharge(2, flow: false, endurance: false) == 1
            && SwordCharge(3, flow: false, endurance: false) == 1
            && SwordCharge(6, flow: false, endurance: false) == 1,
            "base, Dungeon, Hardmode, and Plantera charge thresholds are 72, 72, 48, and 24 ticks");
        Require(SwordCharge(0, flow: true, endurance: false) == 3
            && SwordCharge(0, flow: false, endurance: true) == 3,
            "the shared buff and damage-reduction buff empower the staggered sword volley");

        (int Crit, int Defense) SwordCritChance(int defense)
        {
            arena.Reset(2);
            CombatArena.Equip<HongSword>(arena.Player, tier: 2);
            int flowIndex = arena.Player.FindBuffIndex(ModContent.BuffType<NamelessFlowBuff>());
            if (flowIndex >= 0)
                arena.Player.DelBuff(flowIndex);
            int enduranceIndex = arena.Player.FindBuffIndex(BuffID.Endurance);
            if (enduranceIndex >= 0)
                arena.Player.DelBuff(enduranceIndex);
            arena.Player.ResetEffects();
            arena.Player.statDefense += defense;
            arena.Player.controlUseItem = true;
            Require(arena.Combat.TryUsePrimary(CombatArena.Right), "Dungeon sword charge starts for the critical test");
            arena.Tick(72);
            MartialTrail wave = arena.Attacks<MartialTrail>().First(trail => trail.Kind == MartialTrailKind.HongSwordWave);
            int crit = wave.AttackCrit;
            int actualDefense = (int)arena.Player.statDefense;
            arena.ReleasePrimary();
            return (crit, actualDefense);
        }

        var critAt40Defense = SwordCritChance(40);
        var critAtZeroDefense = SwordCritChance(0);
        Require(critAt40Defense.Crit - critAtZeroDefense.Crit == 20,
            $"Dungeon sword wave critical chance increases by half the player's defense (0 defense={critAtZeroDefense.Defense}, crit={critAtZeroDefense.Crit}; 40 defense={critAt40Defense.Defense}, crit={critAt40Defense.Crit})");

        arena.Reset(2);
        CombatArena.Equip<HongSword>(arena.Player, tier: 2);
        NPC chargeTarget = arena.Enemy(0, new Vector2(70, 0));
        arena.Player.controlUseItem = true;
        Require(arena.Combat.TryUsePrimary(CombatArena.Right), "Dungeon sword starts charging near an enemy");
        arena.Tick(15);
        Require(chargeTarget.life < CombatArena.EnemyLife,
            "Dungeon sword pulses damage and weak knockback while charging");
        arena.ReleasePrimary();
        arena.Tick();

        void CompleteSwordX(MartialTechniqueKind kind)
        {
            Require(arena.Combat.TryUseMartial(CombatArena.Right), $"Nameless Sword starts {kind}");
            MartialTechnique technique = arena.Attacks<MartialTechnique>().Single();
            Require(technique.Kind == kind, $"Nameless Sword uses {kind} for this press");
            arena.Tick(technique.Duration + 1);
        }

        arena.Reset();
        CombatArena.Equip<HongSword>(arena.Player);
        NPC swordTarget = arena.Enemy(0, new Vector2(75, 0));
        CompleteSwordX(MartialTechniqueKind.HongSwordMartial);
        int beforeCuts = swordTarget.life;
        int imbalance = swordTarget.GetGlobalNPC<NamelessCombatGlobalNPC>().ImbalanceStacks;
        CompleteSwordX(MartialTechniqueKind.HongSwordMartialFollowup);
        int secondPhaseDamage = beforeCuts - swordTarget.life;
        Require(imbalance > 0 && swordTarget.GetGlobalNPC<NamelessCombatGlobalNPC>().ImbalanceStacks > imbalance,
            "each sword phase stacks the melee-vulnerability debuff");
        Require(secondPhaseDamage > 0 && Combat(arena.Player).NamelessShield == secondPhaseDamage,
            "the three sword cuts grant a shield equal to their actual damage");

        arena.Player.statLife = 300;
        int lifeBeforeShieldHit = arena.Player.statLife;
        int shieldBeforeHit = Combat(arena.Player).NamelessShield;
        int previousOwner = Main.myPlayer;
        try
        {
            Main.myPlayer = arena.Player.whoAmI;
            arena.Player.Hurt(PlayerDeathReason.ByOther(0), 40, 1, false, true, -1, false, 0f, 0f, 0f);
        }
        finally
        {
            Main.myPlayer = previousOwner;
        }
        Require(arena.Player.statLife < lifeBeforeShieldHit
            && lifeBeforeShieldHit - arena.Player.statLife < 40
            && Combat(arena.Player).NamelessShield < shieldBeforeHit,
            "special shield reduces the life lost and is consumed by the absorbed damage");

        arena.Reset(3);
        CombatArena.Equip<HongSword>(arena.Player, tier: 3);
        NPC hardmodeTarget = arena.Enemy(0, new Vector2(85, 0));
        arena.Player.statLife = 100;
        CompleteSwordX(MartialTechniqueKind.HongSwordMartial);
        int beforeHardmodeCuts = hardmodeTarget.life;
        CompleteSwordX(MartialTechniqueKind.HongSwordMartialFollowup);
        int hardmodeDamage = beforeHardmodeCuts - hardmodeTarget.life;
        Require(hardmodeDamage > 0 && hardmodeTarget.GetGlobalNPC<NamelessCombatGlobalNPC>().ImbalanceStacks == 4
            && Combat(arena.Player).NamelessShield == hardmodeDamage
            && arena.Player.statLife == 100 + Math.Max(1, hardmodeDamage / 10),
            "Hardmode sword completes all three cuts, grants their damage as shield, and heals 10 percent");

        arena.Reset();
        CombatArena.Equip<HongSword>(arena.Player);
        arena.Enemy(0, new Vector2(75, 0));
        CompleteSwordX(MartialTechniqueKind.HongSwordMartial);
        CompleteSwordX(MartialTechniqueKind.HongSwordMartialFollowup);
        arena.Player.statLife = 200;
        arena.Tick(30);
        Require(arena.Player.statLife == 200,
            "the base shield does not grant the Plantera life-regeneration perk");

        arena.Reset(6);
        CombatArena.Equip<HongSword>(arena.Player, tier: 6);
        arena.Enemy(0, new Vector2(75, 0));
        CompleteSwordX(MartialTechniqueKind.HongSwordMartial);
        CompleteSwordX(MartialTechniqueKind.HongSwordMartialFollowup);
        arena.Player.statLife = 200;
        arena.Tick(30);
        Require(arena.Player.statLife == 201,
            "Plantera-tier special shield restores one life every 30 ticks");

        bool PlanteraSwordBlocksHit(MartialTechniqueKind kind)
        {
            arena.Reset(6);
            CombatArena.Equip<HongSword>(arena.Player, tier: 6);
            if (kind == MartialTechniqueKind.HongSwordMartialFollowup)
                CompleteSwordX(MartialTechniqueKind.HongSwordMartial);
            bool started = kind == MartialTechniqueKind.HongSwordSpecial
                ? arena.Combat.TryUseSpecial(CombatArena.Right)
                : arena.Combat.TryUseMartial(CombatArena.Right);
            Require(started, $"Plantera sword starts {kind}");
            arena.Tick();
            int life = arena.Player.statLife;
            int previousOwner = Main.myPlayer;
            try
            {
                Main.myPlayer = arena.Player.whoAmI;
                arena.Player.Hurt(PlayerDeathReason.ByOther(0), 40, 1, false, true, -1, false, 0f, 0f, 0f);
            }
            finally
            {
                Main.myPlayer = previousOwner;
            }
            return arena.Player.statLife == life;
        }

        Require(PlanteraSwordBlocksHit(MartialTechniqueKind.HongSwordMartial)
            && PlanteraSwordBlocksHit(MartialTechniqueKind.HongSwordMartialFollowup)
            && PlanteraSwordBlocksHit(MartialTechniqueKind.HongSwordSpecial),
            "Plantera sword grants immunity during the dash, three cuts, and C");

        arena.Reset();
        CombatArena.Equip<HongSpear>(arena.Player);
        NPC rooted = arena.Enemy(0, new Vector2(100, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => rooted.GetGlobalNPC<NamelessCombatGlobalNPC>().SnareTicks > 0, 12) >= 0,
            "Nameless Spear X roots an ordinary enemy");
        Require(rooted.GetGlobalNPC<NamelessCombatGlobalNPC>().ImbalanceStacks > 0,
            "Nameless Spear X applies melee-vulnerability stacks");

        arena.Reset();
        CombatArena.Equip<HongSpear>(arena.Player);
        NPC boss = arena.Enemy(0, new Vector2(100, 0), NPCID.KingSlime);
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => boss.GetGlobalNPC<NamelessCombatGlobalNPC>().SlowTicks > 0, 12) >= 0,
            "Nameless Spear X slows a boss instead of rooting it");

        arena.Reset(3);
        CombatArena.Equip<HongSpear>(arena.Player, tier: 3);
        NPC ringTarget = arena.Enemy(0, new Vector2(80, 0));
        NPC surroundingTarget = arena.Enemy(1, new Vector2(-135, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => arena.Attacks<NamelessFlameRing>().Any(), 12) >= 0,
            "Hardmode Spear X creates a fire ring");
        Require(surroundingTarget.GetGlobalNPC<NamelessCombatGlobalNPC>().SnareTicks > 0,
            "Hardmode Spear X roots enemies around the player, including behind the thrust direction");
        NamelessFlameRing followingRing = arena.Attacks<NamelessFlameRing>().Single();
        arena.Player.Center += new Vector2(35, 0);
        arena.Tick(22);
        Require(Vector2.Distance(followingRing.Projectile.Center, arena.Player.MountedCenter) < 1f
            && ringTarget.HasBuff(BuffID.OnFire),
            "the Hardmode ring follows its owner and applies burning damage");

        arena.Reset(6);
        CombatArena.Equip<HongSpear>(arena.Player, tier: 6);
        arena.Player.statMana = 100;
        arena.Player.AddBuff(ModContent.BuffType<NamelessFlowBuff>(), 300);
        arena.Player.controlUseItem = true;
        Require(arena.Combat.TryUsePrimary(CombatArena.Right), "Flowing Cloud starts a shortened spear spin-up");
        arena.Tick(29);
        Require(!arena.Attacks<MartialTechnique>().Any(technique => technique.Kind == MartialTechniqueKind.HongSpearBasic
            && Math.Abs(technique.Projectile.rotation) > .01f), "the boosted spin has not started before 30 ticks");
        arena.Tick();
        MartialTechnique spin = arena.Attacks<MartialTechnique>().Single(technique => technique.Kind == MartialTechniqueKind.HongSpearBasic);
        Require(Math.Abs(spin.Projectile.rotation) > .01f
            && !arena.Player.HasBuff(ModContent.BuffType<NamelessFlowBuff>()),
            "Plantera-tier Flowing Cloud is consumed to start the spin in 0.5 seconds");
        arena.Player.velocity = Vector2.UnitX * 3f;
        arena.Tick(29);
        Require(arena.Player.statMana == 99 && arena.Player.velocity.X == 3f,
            "the spinning spear spends mana periodically without stopping player movement");

        arena.Reset(2);
        CombatArena.Equip<HongSpear>(arena.Player, tier: 2);
        arena.Player.statMana = 100;
        arena.Player.controlUseItem = true;
        Require(arena.Combat.TryUsePrimary(CombatArena.Right), "Dungeon spear starts its ordinary wind-up");
        arena.Tick(119);
        Require(!arena.Attacks<MartialTechnique>().Any(technique => technique.Kind == MartialTechniqueKind.HongSpearBasic
            && Math.Abs(technique.Projectile.rotation) > .01f), "the ordinary spear does not spin before 120 ticks");
        arena.Tick();
        Projectile blocked = arena.HostileProjectile(ProjectileID.WoodenArrowHostile,
            arena.Player.MountedCenter + Vector2.UnitY * 30f, Vector2.UnitX * 8f);
        arena.Tick(4);
        Require(!blocked.active, "Dungeon spear rotation blocks a moving hostile projectile");
        arena.ReleasePrimary();
        arena.Tick();

        arena.Reset(6);
        CombatArena.Equip<HongSpear>(arena.Player, tier: 6);
        NPC fixedRingTarget = arena.Enemy(0, new Vector2(80, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => arena.Attacks<NamelessFlameRing>().Any(), 12) >= 0,
            "Plantera spear X creates a persistent fire ring");
        NamelessFlameRing fixedRing = arena.Attacks<NamelessFlameRing>().Single();
        Vector2 fixedCenter = fixedRing.Projectile.Center;
        arena.Player.Center += new Vector2(65, 0);
        arena.Tick(24);
        Require(Vector2.Distance(fixedRing.Projectile.Center, fixedCenter) < .01f
            && fixedRingTarget.HasBuff(BuffID.OnFire),
            "the Plantera ring remains at the cast location and burns enemies");

        Mod.Logger.Info("SIX_SCHOOLS_CHECK Nameless charge thresholds and buffs, Dungeon charge damage and critical chance, imbalance stacks, shield life absorption, boss control, Flowing Cloud spin-up, mana, projectile blocking and fire rings");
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
