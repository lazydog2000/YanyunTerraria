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
        CombatArena.Equip<YuFan>(arena.Player);
        NPC near = arena.Enemy(0, new Vector2(90, 0));
        NPC far = arena.Enemy(1, new Vector2(185, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Yu fan X launches a straight wind blade");
        Require(arena.WaitFor(() => near.life < CombatArena.EnemyLife && far.life < CombatArena.EnemyLife, 45) >= 0,
            "the same Yu wind blade pierces two native enemies");

        int HomingCount(int tier)
        {
            arena.Reset(tier);
            CombatArena.Equip<YuFan>(arena.Player, tier: tier);
            NPC enemy = arena.Enemy(0, new Vector2(185, 105));
            Require(arena.Combat.TryUseSpecial(CombatArena.Right), "Yu fan C starts its homing barrage");
            bool HasHoming() => arena.Attacks<MartialSupportEffect>().Any(effect => effect.Kind == MartialSupportEffectKind.YuHomingBolt);
            Require(arena.WaitFor(HasHoming, 30) >= 0, "Yu fan C emits several bolts");
            var effects = arena.Attacks<MartialSupportEffect>().ToArray();
            Require(effects.Count(effect => effect.Kind == MartialSupportEffectKind.YuSplashBolt) == (tier >= 6 ? 1 : 0),
                "only Plantera's last bolt has an area burst");
            int emitted = effects.Count(effect => effect.Kind is MartialSupportEffectKind.YuHomingBolt or MartialSupportEffectKind.YuSplashBolt);
            Require(arena.WaitFor(() => enemy.life < CombatArena.EnemyLife, 55) >= 0, "Yu homing bolts turn toward an off-axis enemy");
            if (tier >= 6)
                Require(arena.WaitFor(() => arena.Attacks<MartialSupportEffect>().Any(effect => effect.Kind == MartialSupportEffectKind.YuSplashFlash), 35) >= 0,
                    "the final upgraded bolt detonates on native contact");
            return emitted;
        }

        int ordinary = HomingCount(0);
        Require(ordinary > 1 && HomingCount(2) == ordinary + 1 && HomingCount(6) == ordinary + 1,
            "Dungeon adds one bolt and Plantera changes the final bolt without changing the count");

        arena.Reset();
        CombatArena.Equip<YuUmbrella>(arena.Player);
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "Yu umbrella X starts fan-shaped fire");
        Require(arena.WaitFor(() => YuBolts(arena).Length >= 3, 27) >= 0, "Yu umbrella X fires multiple bolts");
        var velocities = YuBolts(arena).Select(effect => effect.Projectile.velocity).ToArray();
        Require(velocities.Any(velocity => velocity.Y > 1f) && velocities.Any(velocity => velocity.Y < -1f),
            "the Yu umbrella X bolts spread to both sides");

        int ShotInterval(int tier)
        {
            arena.Reset(tier);
            CombatArena.Equip<YuUmbrella>(arena.Player, tier: tier);
            Require(arena.Combat.TryUseSpecial(CombatArena.Right) && WaitUmbrella(arena, MartialUmbrellaKind.Yu),
                "Yu umbrella C is deployed at tier " + tier);
            arena.Enemy(0, new Vector2(195, 0));
            Require(arena.WaitFor(() => YuBolts(arena, homing: true).Length > 0, 65) >= 0, "deployed umbrella auto-fires a homing bolt on finding an enemy");
            Require(arena.WaitFor(() => YuBolts(arena, homing: true).Length == 0, 23) >= 0, "the first shot hits or clears before the next");
            return arena.WaitFor(() => YuBolts(arena, homing: true).Length > 0, 65);
        }

        int normalInterval = ShotInterval(0);
        int dungeonInterval = ShotInterval(2);
        Require(dungeonInterval > 0 && dungeonInterval < normalInterval, "Dungeon upgrades the automatic firing rate");

        arena.Reset(6);
        CombatArena.Equip<YuUmbrella>(arena.Player, tier: 6);
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && WaitUmbrella(arena, MartialUmbrellaKind.Yu), "Plantera Yu umbrella deploys");
        arena.Tick(353);
        Require(YuBolts(arena, homing: true).Length == 0, "an active umbrella stays quiet without nearby targets");
        arena.Enemy(0, new Vector2(195, 0));
        Require(arena.WaitFor(() => arena.Combat.DeployedUmbrella == null, 12) >= 0 && YuBolts(arena, homing: true).Length >= 4,
            "natural Plantera expiration sends its target a volley");
        Mod.Logger.Info("SIX_SCHOOLS_CHECK Yu piercing blade, homing and Plantera splash bolts, spread, automatic fire and expiration volley");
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
        CombatArena.Equip<LinUmbrella>(arena.Player, tier: 6);
        CombatArena.PutWeapon<YuUmbrella>(arena.Player, 1, tier: 6);
        CombatArena.PutWeapon<SpringUmbrella>(arena.Player, 2, tier: 6);
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && WaitUmbrella(arena, MartialUmbrellaKind.Lin),
            "the first umbrella occupies the shared owner slot");
        arena.Tick(24);
        arena.Player.selectedItem = 1;
        Require(arena.Combat.DeployedUmbrella is { Kind: MartialUmbrellaKind.Lin }, "switching alone leaves the old umbrella deployed");
        arena.Ally.statLife = 44;
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && WaitUmbrella(arena, MartialUmbrellaKind.Yu),
            "deploying a different umbrella replaces the first");
        Require(arena.Attacks<MartialUmbrella>().Count() == 1 && arena.Ally.statLife == 44,
            "replacing Lin's umbrella does not trigger the natural-expiration heal");
        arena.Tick(24);
        arena.Player.selectedItem = 2;
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && WaitUmbrella(arena, MartialUmbrellaKind.Dust)
            && arena.Attacks<MartialUmbrella>().Count() == 1 && YuBolts(arena, homing: true).Length == 0,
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

    private static MartialSupportEffect[] YuBolts(CombatArena arena, bool homing = false) => arena.Attacks<MartialSupportEffect>()
        .Where(effect => effect.Kind == (homing ? MartialSupportEffectKind.YuUmbrellaHomingBolt : MartialSupportEffectKind.YuUmbrellaBolt)).ToArray();

    private static void Require(bool condition, string label)
    {
        if (!condition)
            throw new InvalidOperationException("SIX_SCHOOLS_CHECK FAIL " + label);
    }
}
