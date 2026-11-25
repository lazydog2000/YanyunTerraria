using System;
using System.Linq;
using System.Reflection;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace YanyunVerification;

public sealed partial class DustVerificationSystem : ModSystem
{
    public override void OnWorldLoad()
    {
        using var arena = new CombatArena();
        UmbrellaRoundTrip(arena);
        NativeThrowAndCatch(arena);
        TargetedAfterimage(arena);
        AfterimageResonance(arena);
        FlightIndependence(arena);
        RopeDart(arena);
        Journal(arena);
        Mod.Logger.Info("DUST_CHECK ALL PASSED");
    }

    private void UmbrellaRoundTrip(CombatArena arena)
    {
        CombatArena.Equip<SpringUmbrella>(arena.Player);
        CombatArena.PutWeapon<CloudRopeDart>(arena.Player, 1);
        NPC close = arena.Enemy(0, new Vector2(25, 12));
        arena.Aim(new Vector2(130, 0));
        arena.Press("Martial");
        Require(arena.Attacks<MartialTechnique>().Any(technique => technique.Kind == MartialTechniqueKind.DustUmbrellaMartial),
            "X starts the umbrella's close spin");
        Require(arena.WaitFor(() => close.life < CombatArena.EnemyLife, 30) >= 0, "X damages a nearby enemy");

        arena.Reset();
        CombatArena.Wall(165, true);
        try
        {
            NPC behind = arena.Enemy(0, new Vector2(235, 0));
            arena.Aim(CombatArena.Right * 540);
            arena.Press("Special");
            Require(arena.WaitFor(() => arena.Combat.DeployedUmbrella is { Kind: MartialUmbrellaKind.Dust }, 30) >= 0,
                "a single C launches one flying Dust umbrella");
            MartialUmbrella flight = arena.Combat.DeployedUmbrella;
            Require(arena.WaitFor(() => behind.life < CombatArena.EnemyLife, 28) >= 0 && !flight.IsReturning,
                "the outward leg hits a target behind solid tiles");
            int outwardLife = behind.life;
            arena.Player.selectedItem = 1;
            Require(arena.WaitFor(() => behind.life < outwardLife, 75) >= 0 && flight.IsReturning,
                "the return leg can hit the same target after switching weapons");
            arena.Tick(5);
            int returnLife = behind.life;
            Require(arena.WaitFor(() => !flight.Projectile.active, 80) >= 0 && behind.life == returnLife,
                "the return only hits once and automatically collects the umbrella");
            Require(Vector2.Distance(flight.Projectile.Center, arena.Player.MountedCenter) < 65f && arena.Combat.DeployedUmbrella == null,
                "return finishes at the owner's hand and frees the slot");
        }
        finally
        {
            CombatArena.Wall(165, false);
        }
        Mod.Logger.Info("DUST_CHECK close X spin and C wall-crossing, native damage on both legs, switch and automatic catch");
    }

    private void NativeThrowAndCatch(CombatArena arena)
    {
        arena.Reset();
        CombatArena.Equip<SpringUmbrella>(arena.Player);
        CombatArena.PutWeapon<LinUmbrella>(arena.Player, 1);
        arena.Aim(CombatArena.Right * 130);
        int owner = Main.myPlayer;
        Main.myPlayer = arena.Player.whoAmI;
        CombatArena.Wall(165, true);
        try
        {
            NPC behindWall = arena.Enemy(0, new Vector2(178, 0));
            arena.UseItem();
            Require(arena.WaitFor(() => arena.Combat.DeployedUmbrella != null, 18) >= 0,
                "Terraria ItemCheck starts the native throw animation and releases the umbrella");
            MartialUmbrella original = arena.Combat.DeployedUmbrella;
            Require(original is { Kind: MartialUmbrellaKind.Dust, QuickThrow: false } && CountUmbrellas(arena, arena.Player) == 1,
                "Terraria ItemCheck launches one real Dust umbrella from a single normal click");
            float normalSpeed = original.Projectile.velocity.Length();
            Require(arena.WaitFor(() => behindWall.life < CombatArena.EnemyLife, 32) >= 0 && !original.IsReturning,
                "the real primary flight crosses solid stone and hits the enemy beyond it");
            int outwardLife = behindWall.life;

            arena.Tick(8);
            Require(!original.CatchReady, "the early click is outside the catch window");
            arena.UseItem(releaseAfter: false);
            Require(ReferenceEquals(arena.Combat.DeployedUmbrella, original) && CountUmbrellas(arena, arena.Player) == 1
                && arena.Combat.DustQuickThrowTicks == 0, "a fresh early click neither duplicates the flight nor earns a perfect catch");
            Require(arena.WaitFor(() => original.CatchReady, 75) >= 0, "the missed flight still reaches its real catch window");
            Require(behindWall.life < outwardLife, "the native throw can hit the same enemy again through stone on return");
            for (int tick = 0; tick < 24 && ReferenceEquals(arena.Combat.DeployedUmbrella, original); tick++)
            {
                arena.UseItem(justPressed: false, releaseAfter: false);
                arena.Tick();
                Require(CountUmbrellas(arena, arena.Player) <= 1 && arena.Combat.DustQuickThrowTicks == 0,
                    "a held mouse button causes neither repeat throws nor a perfect catch");
            }
            Require(arena.Combat.DeployedUmbrella == null && arena.Combat.DustQuickThrowTicks == 0,
                "missing the window automatically collects the flight without a reward");
            Require(!arena.Attacks<MartialSupportEffect>().Any(effect => effect.Kind == MartialSupportEffectKind.DustCatchFlash),
                "an automatic return does not play a successful catch effect");
            arena.ReleasePrimary();

            arena.UseItem();
            Require(arena.WaitFor(() => arena.Combat.DeployedUmbrella != null, 18) >= 0,
                "normal item use can throw again after the umbrella is collected");
            MartialUmbrella catchable = arena.Combat.DeployedUmbrella;
            Require(catchable is { QuickThrow: false } && arena.WaitFor(() => arena.Combat.DustCatchReady, 95) >= 0,
                "a second normal cast presents its catch prompt");
            arena.UseItem();
            Require(!arena.Attacks<MartialUmbrella>().Contains(catchable) && arena.Combat.DeployedUmbrella == null
                && arena.Combat.DustQuickThrowTicks > 0, "a fresh click in the window collects the projectile and grants quick throw");
            Require(arena.Attacks<MartialSupportEffect>().Count(effect => effect.Kind == MartialSupportEffectKind.DustCatchFlash
                && effect.OwnerId == arena.Player.whoAmI) == 1, "the accepted catch sends one flash for its owner");

            arena.Tick(16);
            arena.UseItem();
            Require(arena.WaitFor(() => arena.Combat.DeployedUmbrella != null, 18) >= 0, "the rewarded left-click throws a real projectile");
            MartialUmbrella quick = arena.Combat.DeployedUmbrella;
            Require(quick is { QuickThrow: true } && quick.Projectile.velocity.Length() > normalSpeed * 1.1f
                && arena.Combat.DustQuickThrowTicks == 0 && CountUmbrellas(arena, arena.Player) == 1,
                "the next normal click is visibly faster and consumes the one-shot quick throw reward");

            arena.Player.selectedItem = 1;
            Require(arena.Combat.TryUseSpecial(CombatArena.Right)
                && arena.WaitFor(() => arena.Combat.DeployedUmbrella?.Kind == MartialUmbrellaKind.Lin, 42) >= 0
                && CountUmbrellas(arena, arena.Player) == 1, "a different umbrella replaces the existing real Dust flight");
            arena.Tick(26);
            arena.Player.selectedItem = 0;
            arena.UseItem();
            Require(arena.WaitFor(() => arena.Combat.DeployedUmbrella?.Kind == MartialUmbrellaKind.Dust, 18) >= 0
                && arena.Combat.DeployedUmbrella is { QuickThrow: false }
                && CountUmbrellas(arena, arena.Player) == 1, "normal Dust launch replaces the Lin umbrella without restoring spent quick throw");
        }
        finally
        {
            CombatArena.Wall(165, false);
            Main.myPlayer = owner;
        }
        Mod.Logger.Info("DUST_CHECK native left-click wall crossing, one flight, missed and held catches, timed click and one-use faster throw");
    }

    private void TargetedAfterimage(CombatArena arena)
    {
        void CheckLanding(string label, Vector2 aim, Vector2 landing, bool checkResonance = false, bool move = false)
        {
            arena.Reset();
            CombatArena.Equip<SpringUmbrella>(arena.Player);
            Vector2 target = arena.Player.MountedCenter + landing;
            arena.Aim(aim);
            arena.Press("Special");
            if (move)
                arena.Player.Center += new Vector2(18, 10);
            arena.Aim(new Vector2(-160, 12));

            Require(arena.WaitFor(() => arena.Combat.DeployedUmbrella is { IsReturning: false } flight
                && Vector2.DistanceSquared(flight.Projectile.Center, target) < .01f, 45) >= 0,
                label + " C reaches the expected world point on its outward leg");
            Require(arena.WaitFor(() => arena.Attacks<DustAfterimage>().Any(), 2) >= 0,
                label + " C spawns an afterimage at the turn");
            DustAfterimage image = arena.Attacks<DustAfterimage>().Single();
            Require(Vector2.DistanceSquared(image.Projectile.Center, target) < .01f,
                label + " afterimage is centered at the actual landing point");
            Require(arena.WaitFor(() => arena.Combat.DeployedUmbrella == null, 75) >= 0 && !image.HasResonated,
                label + " C returns without triggering its own afterimage");
            if (!checkResonance)
                return;

            NPC inside = arena.Enemy(0, target - CombatArena.Origin + new Vector2(0, 113));
            NPC outside = arena.Enemy(1, target - CombatArena.Origin + new Vector2(0, -145));
            Require(arena.Combat.TryUsePrimary(target - arena.Player.MountedCenter),
                label + " primary throw starts toward the placed afterimage");
            Require(arena.WaitFor(() => image.ResonanceCount == 1 && inside.life < CombatArena.EnemyLife, 40) >= 0
                && outside.life == CombatArena.EnemyLife,
                label + " resonance damages the target inside the landing-centered radius and leaves the outside target intact");
        }

        CheckLanding("at hand", Vector2.Zero, Vector2.Zero);
        CheckLanding("near", new Vector2(72, -36), new Vector2(72, -36), checkResonance: true, move: true);
        CheckLanding("middle", new Vector2(-280, 84), new Vector2(-280, 84), checkResonance: true);
        CheckLanding("at range", new Vector2(324, 432), new Vector2(324, 432));
        CheckLanding("beyond range", new Vector2(-1296, -1728), new Vector2(-324, -432));
        Mod.Logger.Info("DUST_CHECK mouse-world C at hand, near, middle, 540px and over range, fixed aim during windup, and landing-centered resonance");
    }

    private void AfterimageResonance(CombatArena arena)
    {
        arena.Reset();
        CombatArena.Equip<SpringUmbrella>(arena.Player);
        CombatArena.Equip<SpringUmbrella>(arena.Ally);
        Require(arena.Combat.TryUseSpecial(CombatArena.Right * 540) && arena.WaitFor(() => arena.Combat.DeployedUmbrella != null, 22) >= 0,
            "C launches the real umbrella used to create the afterimage");
        Require(arena.WaitFor(() => arena.Attacks<DustAfterimage>().Any(image => image.OwnerId == arena.Player.whoAmI), 55) >= 0,
            "base C leaves its afterimage at the turn point");
        DustAfterimage image = arena.Attacks<DustAfterimage>().Single(current => current.OwnerId == arena.Player.whoAmI);
        Vector2 turn = image.Projectile.Center;
        Require(turn.X > CombatArena.Origin.X + 200f && arena.Combat.DeployedUmbrella is { IsReturning: true },
            "the stationary afterimage is left at the distant turnaround");
        NPC besideImage = arena.Enemy(0, turn - CombatArena.Origin + new Vector2(0, 66));
        Require(arena.WaitFor(() => arena.Combat.DeployedUmbrella == null, 75) >= 0 && !image.HasResonated
            && besideImage.life == CombatArena.EnemyLife, "the returning C umbrella cannot resonate with its own afterimage");

        void PositionForPass(Player player)
        {
            player.Center += turn - new Vector2(430, 0) - player.MountedCenter;
        }

        PositionForPass(arena.Ally);
        MartialCombatPlayer ally = arena.Ally.GetModPlayer<MartialCombatPlayer>();
        Require(ally.TryUsePrimary(CombatArena.Right), "another player can throw toward the afterimage");
        Require(arena.WaitFor(() => ally.DeployedUmbrella is { IsReturning: false } flight && flight.Projectile.Center.X > turn.X + 28f, 37) >= 0,
            "the other player's umbrella crosses the same world position");
        Require(!image.HasResonated && besideImage.life == CombatArena.EnemyLife, "other players' umbrellas cannot activate the afterimage");

        PositionForPass(arena.Player);
        Require(arena.Combat.TryUsePrimary(CombatArena.Right), "the owner can throw a later normal umbrella towards the afterimage");
        Require(arena.WaitFor(() => arena.Combat.DeployedUmbrella != null, 18) >= 0
            && CountUmbrellas(arena, arena.Player) == 1 && CountUmbrellas(arena, arena.Ally) == 1,
            "each player owns exactly one flight while both umbrellas are active");
        Require(arena.WaitFor(() => image.ResonanceCount == 1 && besideImage.life < CombatArena.EnemyLife, 30) >= 0,
            "the owner's normal throw resonates and damages an enemy outside the ordinary flight path");
        int resonanceLife = besideImage.life;
        Require(arena.WaitFor(() => arena.Combat.DeployedUmbrella is { IsReturning: true } flight && flight.Projectile.Center.X < turn.X - 32f, 45) >= 0
            && arena.Attacks<DustAfterimage>().Contains(image) && image.ResonanceCount == 1 && besideImage.life == resonanceLife,
            "later contact while the same afterimage is still visible cannot add another round of resonance damage");
        Require(arena.WaitFor(() => arena.Combat.DeployedUmbrella == null, 65) >= 0, "the resonant throw still returns and collects normally");
        Require(CountUmbrellas(arena, arena.Player) == 0 && CountUmbrellas(arena, arena.Ally) <= 1,
            "afterimage resonance does not use or duplicate either player's deployment slot");
        Require(arena.Combat.TryUsePrimary(CombatArena.Right)
            && arena.WaitFor(() => image.ResonanceCount == 2 && besideImage.life < resonanceLife, 40) >= 0,
            "the same living afterimage can resonate once more with a different real flight");
        Require(arena.WaitFor(() => arena.Combat.DeployedUmbrella == null, 60) >= 0 && arena.Attacks<DustAfterimage>().Contains(image),
            "the original afterimage remains after the next normal flight");
        Require(arena.Combat.TryUseSpecial(-CombatArena.Right * 540) && arena.WaitFor(() =>
            arena.Attacks<DustAfterimage>().Any(next => next.OwnerId == arena.Player.whoAmI && !ReferenceEquals(next, image)), 55) >= 0,
            "another C leaves a new afterimage at its own turn");
        Require(arena.Attacks<DustAfterimage>().Count(afterimage => afterimage.OwnerId == arena.Player.whoAmI) == 1
            && !arena.Attacks<DustAfterimage>().Contains(image), "the new C replaces the older afterimage");
        Mod.Logger.Info("DUST_CHECK C turn-point afterimage, generator and other-player exclusion, repeat use limited to once per normal flight");
    }

    private void FlightIndependence(CombatArena arena)
    {
        bool WideReturn(int tier)
        {
            arena.Reset(tier);
            CombatArena.Equip<SpringUmbrella>(arena.Player, tier: tier);
            NPC offCenter = arena.Enemy(0, new Vector2(220, 40));
            Require(arena.Combat.TryUseSpecial(CombatArena.Right * 540), "umbrella starts its width probe");
            Require(arena.WaitFor(() => arena.Combat.DeployedUmbrella?.IsReturning == true, 70) >= 0,
                "umbrella begins returning in its width probe");
            Require(offCenter.life == CombatArena.EnemyLife, "a slightly offset target stays outside the outgoing path");
            arena.Tick(70);
            return offCenter.life < CombatArena.EnemyLife;
        }

        Require(!WideReturn(0) && WideReturn(2), "the Dungeon upgrade widens the return path");
        arena.Reset(6);
        CombatArena.Equip<SpringUmbrella>(arena.Player, tier: 6);
        CombatArena.Equip<SpringUmbrella>(arena.Ally);
        Require(arena.Combat.TryUseSpecial(CombatArena.Right * 540), "Plantera umbrella starts");
        Require(arena.Ally.GetModPlayer<MartialCombatPlayer>().TryUseSpecial(-CombatArena.Right * 540),
            "another player can deploy their own umbrella");
        Require(arena.WaitFor(() => arena.Attacks<MartialUmbrella>().Count() == 2, 30) >= 0,
            "both players' umbrellas coexist");
        MartialUmbrella flight = arena.Combat.DeployedUmbrella;
        Require(arena.WaitFor(() => flight.IsReturning, 60) >= 0 &&
            arena.Attacks<DustAfterimage>().Any(image => image.OwnerId == arena.Player.whoAmI),
            "Plantera umbrella forms an echo on its turn");
        DustAfterimage echo = arena.Attacks<DustAfterimage>().Single(image => image.OwnerId == arena.Player.whoAmI);
        NPC besideEcho = arena.Enemy(0, echo.Projectile.Center - CombatArena.Origin + new Vector2(0, 88));
        Require(arena.WaitFor(() => besideEcho.life < CombatArena.EnemyLife, 23) >= 0 && !echo.HasResonated,
            "the Plantera afterimage automatically sweeps once without a later throw or consuming its resonance");
        arena.Player.dead = true;
        Require(arena.WaitFor(() => !flight.Projectile.active, 6) >= 0, "losing the owner cleans up the flight");
        Require(arena.Attacks<MartialUmbrella>().Any(umbrella => umbrella.OwnerId == arena.Ally.whoAmI),
            "owner loss leaves the other player's umbrella intact");
        Mod.Logger.Info("DUST_CHECK wider Dungeon return, independent owner slots, Plantera echo at turn, and death cleanup");
    }

    private static int CountUmbrellas(CombatArena arena, Player owner) =>
        arena.Attacks<MartialUmbrella>().Count(umbrella => umbrella.OwnerId == owner.whoAmI);

    private void RopeDart(CombatArena arena)
    {
        arena.Reset();
        CombatArena.Equip<CloudRopeDart>(arena.Player);
        NPC horizontal = arena.Enemy(0, new Vector2(92, 0));
        NPC behind = arena.Enemy(1, new Vector2(-92, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "rope X starts its sweep");
        arena.Tick(38);
        Require(horizontal.life < CombatArena.EnemyLife && behind.life == CombatArena.EnemyLife,
            "rope X reaches horizontally and leaves a target outside its sweep untouched");

        VerifyStraightGather(arena, 0, 170f, 23);
        VerifyStraightGather(arena, 6, 236f, 16);

        float Pull(int tier, bool useBoss)
        {
            arena.Reset(tier);
            CombatArena.Equip<CloudRopeDart>(arena.Player, tier: tier);
            NPC enemy = arena.Enemy(0, new Vector2(205, 0), useBoss ? NPCID.KingSlime : NPCID.BlueSlime);
            float distance = Vector2.Distance(enemy.Center, arena.Player.Center);
            Require(arena.Combat.TryUseSpecial(CombatArena.Right * 205), "rope C starts at tier " + tier);
            arena.Tick(32);
            return distance - Vector2.Distance(enemy.Center, arena.Player.Center);
        }

        Require(Pull(0, false) < 5f && Pull(2, false) > 30f, "Dungeon forging extends the rope's pull to a farther enemy");
        Require(Pull(2, true) < 5f, "rope C leaves bosses in place");

        arena.Reset(6);
        CombatArena.Equip<CloudRopeDart>(arena.Player, tier: 6);
        NPC close = arena.Enemy(0, new Vector2(124, 0));
        NPC behindCaster = arena.Enemy(1, new Vector2(-110, 0));
        Require(arena.Combat.TryUseSpecial(CombatArena.Right * 124), "Plantera rope C starts");
        Require(arena.WaitFor(() => Vector2.Distance(close.Center, arena.Player.Center) < 80f, 36) >= 0,
            "Plantera rope C pulls its target");
        int lifeAfterPull = close.life;
        Require(arena.WaitFor(() => close.life < lifeAfterPull, 35) >= 0, "Plantera rope C follows the pull with a damaging sweep");
        Require(behindCaster.Center == CombatArena.Origin + new Vector2(-110, 0), "the aimed pull ignores enemies behind the caster");
        Mod.Logger.Info("DUST_CHECK straight aimed dart throw and return, Dungeon pull range, boss immunity, and Plantera follow-up hit");
    }

    private static void VerifyStraightGather(CombatArena arena, int tier, float radius, int returnTick)
    {
        arena.Reset(tier);
        CombatArena.Equip<CloudRopeDart>(arena.Player, tier: tier);
        Vector2 aim = new(tier == 0 ? 120f : -120f, -90f);
        Require(arena.Combat.TryUseSpecial(aim), "rope C starts when facing the pointer");
        MartialTechnique cast = arena.Attacks<MartialTechnique>().Single();
        MethodInfo line = typeof(MartialTechnique).GetMethod("GatheringDartLine", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Cannot inspect the gathering dart segment.");

        float ReachAlongFacing()
        {
            var (start, tip) = ((Vector2, Vector2))line.Invoke(cast, null);
            Vector2 direction = Vector2.UnitX * Math.Sign(aim.X);
            Require(Vector2.Distance(start, cast.Projectile.Center + direction * 9f) < .01f
                && Vector2.Distance(Vector2.Normalize(tip - start), direction) < .001f,
                "the gathering rope is a single segment along the locked horizontal facing");
            return Vector2.Distance(tip, cast.Projectile.Center);
        }

        arena.Tick(4);
        float outbound = ReachAlongFacing();
        arena.Tick(7);
        float furthest = ReachAlongFacing();
        arena.Tick(returnTick - 12);
        float returning = ReachAlongFacing();
        Require(outbound > 25f && Math.Abs(furthest - radius) < .01f && returning < outbound,
            "the dart extends to the pull radius and returns along the same line before the follow-up or end");
    }

    private static void Require(bool condition, string label)
    {
        if (!condition)
            throw new InvalidOperationException("DUST_CHECK FAIL " + label);
    }
}
