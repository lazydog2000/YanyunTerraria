using System;
using System.Linq;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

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
        for (int stage = 0; stage <= 3; stage++)
        {
            arena.Reset(2);
            CombatArena.Equip<CloudRopeDart>(arena.Player, tier: 2);
            NPC target = arena.Enemy(0, new Vector2(92, 0));
            NPC close = arena.Enemy(1, new Vector2(-22, 0));
            Require(arena.Combat.TryUsePrimary(CombatArena.Right), "rope first press starts charging");
            arena.Tick(stage * 60);
            Require(target.life == CombatArena.EnemyLife && close.life == CombatArena.EnemyLife,
                "rope charge deals no damage");
            if (stage != 0)
                Require(close.velocity.X < 0, "charging weakly pushes a nearby enemy");
            Require(arena.Combat.TryUsePrimary(CombatArena.Right), "rope second press throws");
            arena.Tick(40);
            var state = target.GetGlobalNPC<DustDartSouls>();
            int segments = 3 + stage;
            Require(state.Stacks == segments % 5 && (state.Mark != 0) == (segments >= 5)
                && arena.Attacks<DustDartGhost>().Count() == segments / 5,
                "charge stage " + stage + " resolves its damage pulses and conversion separately");
        }

        arena.Reset(2);
        CombatArena.Equip<CloudRopeDart>(arena.Player, tier: 2);
        NPC first = arena.Enemy(0, new Vector2(85, 0));
        NPC second = arena.Enemy(1, new Vector2(100, 0));
        var combat = arena.Player.GetModPlayer<DustDartPlayer>();
        arena.Player.statMana = 39;
        Require(!arena.Combat.TryUseMartial(CombatArena.Right) && !combat.HasRecall, "X requires its mana payment");
        arena.Player.statMana = 200;
        Require(arena.Combat.TryUseMartial(CombatArena.Right) && combat.HasRecall && arena.Player.statMana == 160,
            "X damages nearby targets and grants recall");
        Require(first.life < CombatArena.EnemyLife && second.life < CombatArena.EnemyLife,
            "Dungeon X deals damage in its circle");
        int oldPlayer = Main.myPlayer;
        try
        {
            Main.myPlayer = arena.Player.whoAmI;
            arena.Aim(CombatArena.Right * 120);
            arena.UseItem(releaseAfter: false);
            arena.Tick(10);
            arena.UseItem(justPressed: false);
            Require(first.GetGlobalNPC<DustDartSouls>().Stacks == 0 && combat.HasRecall,
                "holding the native attack input does not release the dart");
            arena.UseItem();
            arena.Tick(36);
            Require(!combat.HasRecall && arena.Attacks<DustDartGhost>().Count() == 2
                && first.GetGlobalNPC<DustDartSouls>().Stacks == 3 && second.GetGlobalNPC<DustDartSouls>().Stacks == 3,
                "native taps spend recall once and affect all targets of the first landed pulse");
            arena.Tick(250);
            Require(!arena.Attacks<DustDartGhost>().Any() && first.GetGlobalNPC<DustDartSouls>().Mark != 0,
                "natural ghost bursts leave the mark");
        }
        finally
        {
            Main.myPlayer = oldPlayer;
        }
        arena.Tick(360);
        first.GetGlobalNPC<DustDartSouls>().PostAI(first);
        Require(first.GetGlobalNPC<DustDartSouls>().Stacks == 0 && first.GetGlobalNPC<DustDartSouls>().Mark == 0,
            "six seconds out of combat clears both soul statuses");

        arena.Reset(2);
        CombatArena.Equip<CloudRopeDart>(arena.Player, tier: 2);
        NPC surviving = arena.Enemy(0, new Vector2(158, 0));
        var survivingSouls = surviving.GetGlobalNPC<DustDartSouls>();
        var snapshot = MartialAttack.From(arena.Player);
        var ghostSource = arena.Player.GetSource_Misc("DartVerification");
        survivingSouls.Add(surviving, 4);
        survivingSouls.PrimaryHit(surviving, arena.Player, snapshot, recalled: false, ghostSource);
        survivingSouls.Add(surviving, 4);
        survivingSouls.PrimaryHit(surviving, arena.Player, snapshot, recalled: false, ghostSource);
        Require(survivingSouls.Mark != 0 && survivingSouls.Stacks == 0 && arena.Attacks<DustDartGhost>().Count() == 2,
            "a marked target can create additional ghosts");

        Vector2 cursor = CombatArena.Origin + new Vector2(435, 0);
        Vector2 viewCenter = CombatArena.Origin + new Vector2(100, 0);
        var view = new DustDartView(viewCenter, new Vector2(420, 210));
        NPC gathered = arena.Enemy(1, new Vector2(490, 0));
        NPC boss = arena.Enemy(2, new Vector2(385, 125), NPCID.KingSlime);
        for (int i = 0; i < 8; i++)
            DustDartGhost.Spawn(ghostSource, arena.Ally, snapshot, boss.Center, boss);
        DustDartGhost.Spawn(ghostSource, arena.Player, snapshot, CombatArena.Origin + new Vector2(565, 0));
        Require(!combat.TrySnap(cursor + new Vector2(500, 0), view) && arena.Player.statMana == 200,
            "a cursor beyond the submitted view is rejected without mana payment");
        Require(combat.TrySnap(cursor, view) && arena.Player.statMana == 140, "a valid screen snapshot casts C for mana");
        Require(arena.Attacks<DustDartGhost>().Count(ghost => ghost.Snapped) == 10
            && arena.Attacks<DustDartGhost>().Count(ghost => !ghost.Snapped) == 1,
            "C selects every ghost in view and leaves one beyond the screen edge");
        Require(survivingSouls.Mark == 0 && gathered.life < CombatArena.EnemyLife
            && Vector2.Distance(gathered.Center, cursor) < 20f, "C clears the selected mark and gathers at a remote cursor");
        arena.Tick(60);
        Require(survivingSouls.Stacks == 8 && boss.GetGlobalNPC<DustDartSouls>().Stacks == 8,
            "surviving mobs get four stacks per burst and a boss gets one per burst");

        arena.Reset(2);
        CombatArena.Equip<CloudRopeDart>(arena.Player, tier: 2);
        NPC killed = arena.Enemy(0, new Vector2(273, 0));
        killed.life = 1;
        DustDartGhost.Spawn(ghostSource, arena.Player, snapshot, killed.Center, killed);
        Require(combat.TrySnap(CombatArena.Origin, view), "C begins a kill-chain check");
        arena.Tick(40);
        Require(!killed.active && arena.Attacks<DustDartGhost>().Single().Snapped == false,
            "a snapped ghost that kills an ordinary enemy creates one fresh ghost");

        arena.Reset(6);
        CombatArena.Equip<CloudRopeDart>(arena.Player, tier: 6);
        snapshot = MartialAttack.From(arena.Player);
        boss = arena.Enemy(0, new Vector2(335, -60), NPCID.KingSlime);
        NPC fieldTarget = arena.Enemy(1, new Vector2(115, 0));
        arena.Ally.Center = CombatArena.Origin + new Vector2(-235, 0);
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "hardmode X places a field");
        arena.Tick(16);
        arena.Ally.Center = CombatArena.Origin + new Vector2(-44, 0);
        arena.Tick(17);
        Require(arena.Ally.GetModPlayer<DustDartPlayer>().HasRecall
            && fieldTarget.GetGlobalNPC<DustDartSouls>().Stacks == 2
            && Vector2.Distance(fieldTarget.Center, CombatArena.Origin) < 80f,
            "field stacks, gathers and grants recall on entering during a boss fight");

        DustDartGhost.Spawn(ghostSource, arena.Player, snapshot, boss.Center, boss);
        for (int i = 0; i < 22; i++)
            DustDartGhost.Spawn(ghostSource, arena.Ally, snapshot, CombatArena.Origin - new Vector2(640, 0));
        Require(combat.TrySnap(CombatArena.Origin, view), "Plantera C snapshots recall");
        arena.Tick(32);
        var poisoned = boss.GetGlobalNPC<DustDartSouls>();
        Require(combat.HasRecall && Math.Abs(poisoned.PoisonMultiplier() - 1.10f) < .0001f,
            "Plantera boss poison counts live allied ghosts and caps at 10 percent");
        int lifeBefore = boss.life;
        arena.Ally.ApplyDamageToNPC(boss, 1000, 0f, 1, false, damageVariation: false);
        int allyDamage = lifeBefore - boss.life;
        lifeBefore = boss.life;
        arena.Outsider.ApplyDamageToNPC(boss, 1000, 0f, 1, false, damageVariation: false);
        Require(allyDamage == 1100 && lifeBefore - boss.life == 1000, "poison boosts allied damage only");
        foreach (DustDartGhost ghost in arena.Attacks<DustDartGhost>().ToArray())
            ghost.Projectile.Kill();
        Require(poisoned.PoisonMultiplier() == 1f, "poison bonus follows the current live ghost count");

        arena.Reset(6);
        CombatArena.Equip<CloudRopeDart>(arena.Player, tier: 6);
        snapshot = MartialAttack.From(arena.Player);
        NPC executionTarget = arena.Enemy(0, new Vector2(265, 0));
        combat.GrantRecall();
        DustDartGhost.Spawn(ghostSource, arena.Player, snapshot, executionTarget.Center, executionTarget);
        DustDartGhost executionGhost = arena.Attacks<DustDartGhost>().Single();
        Require(combat.TrySnap(CombatArena.Origin, view), "recall enables a Plantera execution roll");
        executionGhost.Projectile.Center = executionTarget.Center;
        UnifiedRandom original = Main.rand;
        try
        {
            int seed = Enumerable.Range(0, 128).First(value => new UnifiedRandom(value).Next(10) == 0);
            Main.rand = new UnifiedRandom(seed);
            executionGhost.AI();
        }
        finally
        {
            Main.rand = original;
        }
        Require(!executionTarget.active && arena.Attacks<DustDartGhost>().Count() == 2,
            "a successful execution kills a full-health ordinary target and spawns two new ghosts");

        Mod.Logger.Info("DUST_CHECK rope tap charge, 3-6 pulses, recall, six-second expiry, screen snap, ghost kills, field, team poison and execution");
    }

    private static void Require(bool condition, string label)
    {
        if (!condition)
            throw new InvalidOperationException("DUST_CHECK FAIL " + label);
    }
}
