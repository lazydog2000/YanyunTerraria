using System;
using System.Collections.Generic;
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

public sealed class ZunVerificationSystem : ModSystem
{
    private delegate bool ConsumeSnakeMark(MartialCombatPlayer player, NPC target, out NPC markedTarget,
        out ulong markedToken);

    public override void OnWorldLoad()
    {
        using var arena = new CombatArena();
        NativeInputAndMiss(arena);
        BasicBladeCuts(arena);
        SnakeMarkingAndDiveFollowUps(arena);
        ComboFromBothWeapons(arena);
        BladeDive(arena);
        FistTigerHead(arena);
        TrainingDummyCompatibility(arena);
        Progression(arena);
        Mod.Logger.Info("ZUN_CHECK ALL PASSED");
    }

    private void NativeInputAndMiss(CombatArena arena)
    {
        CombatArena.Equip<KilnKnuckles>(arena.Player);
        arena.Aim(new Vector2(100, 0));
        NPC close = arena.Enemy(0, new Vector2(25, 0));
        arena.UseItem();
        Require(Has(arena, MartialTechniqueKind.ZunKnucklesBasic), "Terraria ItemCheck starts a normal fist attack");
        int mode = Main.netMode;
        int owner = Main.myPlayer;
        try
        {
            // Keep the local input owner while resolving damage with the dedicated server's combat text disabled.
            Main.netMode = NetmodeID.Server;
            Main.myPlayer = arena.Player.whoAmI;
            Require(arena.WaitFor(() => close.life < CombatArena.EnemyLife, 35) >= 0, "left-click damages a native slime");
        }
        finally
        {
            Main.myPlayer = owner;
            Main.netMode = mode;
        }

        arena.Reset();
        var far = arena.Enemy(0, new Vector2(380, 0));
        arena.Press("Martial");
        Require(Has(arena, MartialTechniqueKind.ZunKnucklesMartial), "a single X press starts the shoulder charge");
        arena.Tick(35);
        Require(far.life == CombatArena.EnemyLife && arena.Combat.ZunEmpowerTicks == 0,
            "a missed X grants no opportunity");
        arena.Press("Special");
        Require(Has(arena, MartialTechniqueKind.ZunKnucklesSpecial), "one C after a miss starts the ordinary drink and punches");
        arena.Tick(280);
        arena.Press("Special", justPressed: false);
        Require(!arena.Attacks<MartialTechnique>().Any(), "holding C after recovery starts no second action");
        Mod.Logger.Info("ZUN_CHECK native item use, X and C press, and no enhancement on miss");
    }

    private void ComboFromBothWeapons(CombatArena arena)
    {
        arena.Reset();
        CombatArena.Equip<KilnKnuckles>(arena.Player);
        CombatArena.PutWeapon<CrescentPair>(arena.Player, 1);
        NPC close = arena.Enemy(0, new Vector2(26, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "shoulder charge starts");
        Require(arena.Combat.ZunEmpowerTicks == 0, "startup alone does not enhance C");
        Require(arena.WaitFor(() => arena.Combat.ZunEmpowerTicks > 0, 30) >= 0 && close.life < CombatArena.EnemyLife,
            "shoulder contact hurts a native slime and grants the opportunity");
        arena.Tick(35);
        arena.Player.selectedItem = 1;
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && Has(arena, MartialTechniqueKind.ZunBladesEmpowered),
            "switching from fists to blades preserves the enhancement");
        Require(arena.Combat.ZunEmpowerTicks == 0, "accepting enhanced C immediately consumes the shared opportunity");
        int enhancedContacts = CountContactFrames(arena, close, 115);
        Require(enhancedContacts is >= 1 and <= 4,
            "the enhanced drink attack reaches the locked target with its dive and marked-snake follow-ups");

        arena.Reset();
        CombatArena.Equip<CrescentPair>(arena.Player, 1);
        close = arena.Enemy(0, new Vector2(26, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "blade launcher starts");
        Require(CountContactFrames(arena, close, 45) == 2, "one X performs both launcher and automatic descending slash");
        Require(arena.Combat.ZunEmpowerTicks > 0, "the blade X also grants the opportunity on contact");
        arena.Player.selectedItem = 0;
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && Has(arena, MartialTechniqueKind.ZunKnucklesEmpowered),
            "switching from blades to fists also preserves the enhancement");
        Mod.Logger.Info("ZUN_CHECK real X contact, shared opportunity in both directions, two automatic cuts, and an enhanced dive");
    }

    private void BasicBladeCuts(CombatArena arena)
    {
        const int cycleTicks = 25;
        const int frontCutTick = 6;
        const int rearCutTick = 14;
        arena.Reset();
        CombatArena.Equip<CrescentPair>(arena.Player);
        NPC close = arena.Enemy(0, new Vector2(27, 0));
        Require(arena.Combat.TryUsePrimary(CombatArena.Right), "the twin scimitars start a normal cut");
        var hitTicks = new List<int>();
        for (int tick = 1; tick <= cycleTicks; tick++)
        {
            int life = close.life;
            arena.Tick();
            if (close.life < life)
                hitTicks.Add(tick);
            if (tick == cycleTicks - 1)
                Require(!arena.Combat.TryUsePrimary(CombatArena.Right),
                    "a second basic cut cannot interrupt its 25-tick recovery");
        }

        Require(hitTicks.Count == 2
            && hitTicks[0] == frontCutTick
            && hitTicks[1] == rearCutTick,
            "the long and short blades land once at the separated front and rear cut timings");
        Require(arena.Combat.TryUsePrimary(CombatArena.Right),
            "the basic cut can be used again after its full recovery");
        Mod.Logger.Info("ZUN_CHECK basic cuts land at ticks " + string.Join(",", hitTicks)
            + " and recover after " + cycleTicks + " ticks");
    }

    private void SnakeMarkingAndDiveFollowUps(CombatArena arena)
    {
        arena.Reset();
        CombatArena.Equip<CrescentPair>(arena.Player);
        NPC aimed = arena.Enemy(0, new Vector2(27, 0));
        NPC nearby = arena.Enemy(1, new Vector2(68, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => arena.Combat.ZunEmpowerTicks > 0, 35) >= 0,
            "blade X reaches a live enemy and grants the empowered opportunity");
        ZunSnakeMarkVisual[] marks = MarkVisuals(arena, arena.Player.whoAmI);
        Require(marks.Length == 1 && (int)marks[0].Projectile.ai[1] == aimed.whoAmI,
            "X creates one mark on the hit closest to the cursor");
        Require(aimed.life < CombatArena.EnemyLife && nearby.life < CombatArena.EnemyLife,
            "the cursor-selected mark is chosen from enemies the X actually hit");

        arena.Reset();
        CombatArena.Equip<CrescentPair>(arena.Player);
        arena.Enemy(0, new Vector2(380, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "a blade X can be aimed at a distant miss");
        arena.Tick(38);
        Require(arena.Combat.ZunEmpowerTicks == 0 && MarkVisuals(arena, arena.Player.whoAmI).Length == 0,
            "a missed blade X grants neither the opportunity nor a snake mark");

        arena.Reset();
        CombatArena.Equip<CrescentPair>(arena.Player);
        aimed = arena.Enemy(0, new Vector2(27, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => arena.Combat.ZunEmpowerTicks > 0, 35) >= 0,
            "owner-isolation setup creates the first player's X mark");
        MethodInfo markMethod = typeof(MartialCombatPlayer).GetMethod("ApplyZunSnakeMark", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("ZUN_CHECK missing mark entry");
        MethodInfo consumeMethod = typeof(MartialCombatPlayer).GetMethod("TryConsumeZunSnakeMark", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("ZUN_CHECK missing mark consumer");
        Action<MartialCombatPlayer, NPC> applyMark = markMethod.CreateDelegate<Action<MartialCombatPlayer, NPC>>();
        ConsumeSnakeMark consumeMark = consumeMethod.CreateDelegate<ConsumeSnakeMark>();
        MartialCombatPlayer allyCombat = arena.Ally.GetModPlayer<MartialCombatPlayer>();
        NPC consumed;
        ulong token;
        Require(!consumeMark(allyCombat, aimed, out consumed, out token)
            && MarkVisuals(arena, arena.Player.whoAmI).Length == 1,
            "another player's strike cannot consume the mark or visual");
        applyMark(allyCombat, aimed);
        Require(consumeMark(allyCombat, aimed, out consumed, out token) && ReferenceEquals(consumed, aimed)
            && MarkVisuals(arena, arena.Ally.whoAmI).Length == 0
            && MarkVisuals(arena, arena.Player.whoAmI).Length == 1,
            "each player consumes only their own mark on the shared NPC");
        Require(consumeMark(arena.Combat, aimed, out consumed, out token)
            && MarkVisuals(arena, arena.Player.whoAmI).Length == 0,
            "the owning player can then consume their remaining mark");

        arena.Reset();
        NPC root = arena.Enemy(0, new Vector2(300, 0));
        NPC segment = arena.Enemy(1, new Vector2(27, 0));
        segment.realLife = root.whoAmI;
        applyMark(arena.Combat, segment);
        marks = MarkVisuals(arena, arena.Player.whoAmI);
        Require(marks.Length == 1 && (int)marks[0].Projectile.ai[1] == root.whoAmI
            && consumeMark(arena.Combat, segment, out consumed, out token) && ReferenceEquals(consumed, root),
            "a segmented enemy mark is rooted on the actual shared enemy instance");

        arena.Reset();
        NPC oldInstance = arena.Enemy(0, new Vector2(27, 0));
        applyMark(arena.Combat, oldInstance);
        var replacement = new NPC();
        replacement.SetDefaults(NPCID.BlueSlime);
        replacement.whoAmI = oldInstance.whoAmI;
        replacement.active = true;
        replacement.lifeMax = replacement.life = CombatArena.EnemyLife;
        replacement.Center = oldInstance.Center;
        Main.npc[oldInstance.whoAmI] = replacement;
        arena.Tick();
        Require(MarkVisuals(arena, arena.Player.whoAmI).Length == 0,
            "an NPC slot reused by a fresh instance cannot inherit an old mark");

        VerifyMarkedDiveRoute(arena, new Vector2(0, 100), SnakeDiveRoute.PathOnly);
        VerifyMarkedDiveRoute(arena, new Vector2(80, 0), SnakeDiveRoute.ImpactOnly);
        VerifyMarkedDiveRoute(arena, new Vector2(0, 48), SnakeDiveRoute.PathAndImpact);
        Mod.Logger.Info("ZUN_CHECK X mark and miss, per-player ownership, segmented-root identity, slot reuse, path and endpoint snake follow-ups");
    }

    private enum SnakeDiveRoute { PathOnly, ImpactOnly, PathAndImpact }

    private void VerifyMarkedDiveRoute(CombatArena arena, Vector2 targetOffset, SnakeDiveRoute route)
    {
        arena.Reset();
        CombatArena.Equip<CrescentPair>(arena.Player);
        NPC marked = arena.Enemy(0, new Vector2(27, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => MarkVisuals(arena, arena.Player.whoAmI).Length == 1, 35) >= 0,
            "the dive route starts with a live blade-X mark");
        arena.Tick(35);
        arena.Player.velocity = Vector2.Zero;
        Vector2 aim = new(0f, -180f);
        Vector2 endpoint = arena.Player.MountedCenter + aim;
        marked.Center = endpoint + targetOffset;
        NPC unmarked = route == SnakeDiveRoute.ImpactOnly
            ? arena.Enemy(1, endpoint - CombatArena.Origin + new Vector2(62f, 0f)) : null;
        Require(arena.Combat.TryUseSpecial(aim) && Has(arena, MartialTechniqueKind.ZunBladesEmpowered),
            "the marked dive retains the cursor world point");

        bool sawImpact = false;
        bool snakeBeforeImpact = false;
        int groupsObserved = 0;
        int maxSimultaneousGroups = 0;
        int groupTick = -1;
        int impactTick = -1;
        int firstMainContact = -1;
        var followUpTicks = new List<int>();
        int previousLife = marked.life;
        int unmarkedLifeAfterImpact = unmarked?.life ?? 0;
        for (int tick = 0; tick < 75; tick++)
        {
            arena.Tick();
            Vector2 movement = Collision.TileCollision(arena.Player.position, arena.Player.velocity,
                arena.Player.width, arena.Player.height, gravDir: (int)arena.Player.gravDir);
            arena.Player.position += movement;

            bool impactExists = arena.Attacks<CrescentDiveImpact>().Any();
            if (impactExists && impactTick < 0)
                impactTick = tick;
            sawImpact |= impactExists;
            ZunSnakeStrike[] activeStrikes = arena.Attacks<ZunSnakeStrike>().ToArray();
            maxSimultaneousGroups = Math.Max(maxSimultaneousGroups, activeStrikes.Length);
            if (activeStrikes.Length > 0)
            {
                groupsObserved = 1;
                if (groupTick < 0)
                    groupTick = tick;
                if (!impactExists)
                    snakeBeforeImpact = true;
            }

            if (marked.life < previousLife)
            {
                if (firstMainContact < 0)
                    firstMainContact = tick;
                else
                    followUpTicks.Add(tick);
                previousLife = marked.life;
            }

            if (route == SnakeDiveRoute.ImpactOnly && impactExists && unmarkedLifeAfterImpact > unmarked.life)
                unmarkedLifeAfterImpact = unmarked.life;
        }

        Mod.Logger.Info($"ZUN_CHECK snake route={route} impactTick={impactTick} groupTick={groupTick} beforeImpact={snakeBeforeImpact} markedMainTick={firstMainContact} followUps={followUpTicks.Count} maxGroups={maxSimultaneousGroups}");
        Require(sawImpact, "the empowered C still completes at the selected world point");
        Require(groupsObserved == 1 && maxSimultaneousGroups <= 1
            && MarkVisuals(arena, arena.Player.whoAmI).Length == 0,
            "one mark spawns only one paired group even when path and landing both hit");
        if (route == SnakeDiveRoute.PathOnly)
            Require(snakeBeforeImpact && firstMainContact >= 0,
                "the existing dive path can consume the mark before the endpoint");
        else if (route == SnakeDiveRoute.ImpactOnly)
        {
            Require(!snakeBeforeImpact && firstMainContact >= 0,
                "the existing endpoint impact can consume a mark missed by the dive path");
            Require(unmarked != null && unmarkedLifeAfterImpact < CombatArena.EnemyLife,
                "the ordinary landing impact still hits an unmarked nearby enemy");
            Require(followUpTicks.Count >= 2 && followUpTicks[0] - firstMainContact == 6
                && followUpTicks[1] - followUpTicks[0] == 6,
                "the two owner-bound snake strikes both damage once with six-tick spacing");
            Require(unmarked.life == unmarkedLifeAfterImpact,
                "snake follow-ups do not spill damage onto an unmarked neighbor");
        }
    }

    private static ZunSnakeMarkVisual[] MarkVisuals(CombatArena arena, int owner) =>
        arena.Attacks<ZunSnakeMarkVisual>().Where(mark => mark.OwnerId == owner).ToArray();

    private void BladeDive(CombatArena arena)
    {
        arena.Reset();
        CombatArena.Equip<CrescentPair>(arena.Player);
        NPC launcherTarget = arena.Enemy(0, new Vector2(27, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => arena.Combat.ZunEmpowerTicks > 0, 30) >= 0
            && launcherTarget.life < CombatArena.EnemyLife,
            "a blade launcher hit primes the aerial dive");
        Vector2 start = arena.Player.Center;
        Vector2 aim = new(150f, 12f);
        Vector2 requestedPoint = arena.Player.MountedCenter + aim;
        NPC destination = arena.Enemy(1, aim);
        arena.Player.selectedItem = 0;
        Require(arena.Combat.TryUseSpecial(aim)
            && !Has(arena, MartialTechniqueKind.ZunBladesEmpowered),
            "the primed blade C queues during launcher recovery");
        arena.Tick(24);
        arena.Player.position += new Vector2(46f, 0f);
        arena.Player.velocity = Vector2.Zero;
        arena.Tick(12);
        Require(Has(arena, MartialTechniqueKind.ZunBladesEmpowered),
            "the queued blade C starts after launcher recovery");
        int highest = 0;
        CrescentDiveImpact impact = null;
        for (int tick = 0; tick < 65 && impact == null; tick++)
        {
            arena.Tick();
            Vector2 movement = Collision.TileCollision(arena.Player.position, arena.Player.velocity,
                arena.Player.width, arena.Player.height, gravDir: (int)arena.Player.gravDir);
            arena.Player.position += movement;
            highest = Math.Max(highest, (int)MathF.Round(start.Y - arena.Player.Center.Y));
            impact = arena.Attacks<CrescentDiveImpact>().FirstOrDefault();
        }

        Require(highest is >= 70 and <= 80,
            $"the empowered special lifts the player about 75 pixels before the dive (height={highest})");
        Require(impact != null, "the empowered dive spawns a synchronized impact at its endpoint");
        Require(Vector2.Distance(impact.Projectile.Center, requestedPoint) <= 23f,
            "the queued dive retains its mouse world point while the player moves");
        arena.Tick(8);
        Require(destination.life < CombatArena.EnemyLife,
            "the path or endpoint shockwave reaches the aimed enemy");
        Require(arena.Combat.CanUsePrimary && arena.Combat.SpecialCooldownTicks > 0,
            "the action enters a synchronized short recovery after its impact");

        arena.Reset();
        CombatArena.Equip<CrescentPair>(arena.Player);
        launcherTarget = arena.Enemy(0, new Vector2(27, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => arena.Combat.ZunEmpowerTicks > 0, 30) >= 0
            && launcherTarget.life < CombatArena.EnemyLife,
            "a third blade launcher hit primes the overhead clearance test");
        arena.Tick(35);
        arena.Player.velocity = Vector2.Zero;
        start = arena.Player.Center;
        float playerTop = arena.Player.Center.Y - arena.Player.height * .5f;
        int ceilingY = (int)MathF.Floor((playerTop - 1f) / 16f) - 1;
        int playerTileX = (int)MathF.Floor(arena.Player.Center.X / 16f);
        for (int tileX = playerTileX - 1; tileX <= playerTileX + 1; tileX++)
        {
            var tile = Main.tile[tileX, ceilingY];
            tile.ClearEverything();
            tile.HasTile = true;
            tile.TileType = TileID.Stone;
        }

        Vector2 ceilingAim = new(160f, 0f);
        Vector2 ceilingPoint = arena.Player.MountedCenter + ceilingAim;
        Require(arena.Combat.TryUseSpecial(ceilingAim)
            && Has(arena, MartialTechniqueKind.ZunBladesEmpowered),
            "the empowered dive accepts an aimed point under a low ceiling");
        impact = null;
        float ceilingLeft = (playerTileX - 1) * 16f;
        float ceilingRight = (playerTileX + 2) * 16f;
        float highestCenterUnderCeiling = start.Y;
        for (int tick = 0; tick < 65 && impact == null; tick++)
        {
            arena.Tick();
            Vector2 movement = Collision.TileCollision(arena.Player.position, arena.Player.velocity,
                arena.Player.width, arena.Player.height, gravDir: (int)arena.Player.gravDir);
            arena.Player.position += movement;
            float playerLeft = arena.Player.Center.X - arena.Player.width * .5f;
            float playerRight = arena.Player.Center.X + arena.Player.width * .5f;
            if (playerRight > ceilingLeft && playerLeft < ceilingRight)
                highestCenterUnderCeiling = Math.Min(highestCenterUnderCeiling, arena.Player.Center.Y);
            impact = arena.Attacks<CrescentDiveImpact>().FirstOrDefault();
        }

        float ceilingBottom = (ceilingY + 1) * 16f;
        float ceilingClearance = highestCenterUnderCeiling - arena.Player.height * .5f - ceilingBottom;
        Require(ceilingClearance >= -1f,
            "the higher launch remains below a solid ceiling");
        Require(impact != null && Vector2.Distance(impact.Projectile.Center, ceilingPoint) <= 23f,
            "the ceiling-safe launch can still reach and impact its aimed point");
        Mod.Logger.Info($"ZUN_CHECK empowered C rise={highest}px lowCeilingClearance={ceilingClearance:F1}px");

        arena.Reset();
        CombatArena.Equip<CrescentPair>(arena.Player);
        launcherTarget = arena.Enemy(0, new Vector2(27, 0));
        NPC beyondWall = arena.Enemy(1, new Vector2(180, 0));
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.WaitFor(() => arena.Combat.ZunEmpowerTicks > 0, 30) >= 0
            && launcherTarget.life < CombatArena.EnemyLife,
            "a second blade launcher hit primes the wall test");
        arena.Tick(35);
        CombatArena.Wall(162, active: true);
        start = arena.Player.Center;
        arena.Player.selectedItem = 0;
        Require(arena.Combat.TryUseSpecial(new Vector2(220f, 0f)),
            "the empowered dive accepts a target beyond a solid wall");
        impact = null;
        for (int tick = 0; tick < 65 && impact == null; tick++)
        {
            arena.Tick();
            Vector2 movement = Collision.TileCollision(arena.Player.position, arena.Player.velocity,
                arena.Player.width, arena.Player.height, gravDir: (int)arena.Player.gravDir);
            arena.Player.position += movement;
            impact = arena.Attacks<CrescentDiveImpact>().FirstOrDefault();
        }

        Require(impact != null, "a wall-blocked empowered dive still produces a local impact");
        float wallLeft = 162 * 16f;
        Require(impact.Projectile.Center.X <= wallLeft - arena.Player.width * .5f + 3f,
            $"the dive impact stays on the near side of the wall (x={impact.Projectile.Center.X:F1}, wall={wallLeft:F1})");
        arena.Tick(3);
        Require(beyondWall.life == CombatArena.EnemyLife,
            "a wall blocks both the dive path and the endpoint blast line of sight");
        CombatArena.Wall(162, active: false);
        Mod.Logger.Info("ZUN_CHECK aimed aerial dive, destination impact, short recovery, and collision stopping at a wall");
    }

    private void FistTigerHead(CombatArena arena)
    {
        arena.Reset(6);
        CombatArena.Equip<KilnKnuckles>(arena.Player, tier: 6);
        NPC ordinaryTarget = arena.Enemy(0, new Vector2(28, 0));
        Require(arena.Combat.TryUseSpecial(CombatArena.Right) && Has(arena, MartialTechniqueKind.ZunKnucklesSpecial),
            "unempowered C keeps the ordinary punches even at Plantera");
        int ordinaryHits = 0;
        for (int tick = 0; tick < 65; tick++)
        {
            int life = ordinaryTarget.life;
            arena.Tick();
            if (ordinaryTarget.life < life)
                ordinaryHits++;
            Require(!arena.Attacks<MartialTrail>().Any(), "ordinary C spawns neither a tiger head nor a falcon");
        }
        Require(ordinaryHits == 3, $"ordinary C deals three genuine punch hits (got {ordinaryHits})");

        void Empower()
        {
            arena.Reset();
            CombatArena.Equip<KilnKnuckles>(arena.Player);
            NPC shoulderTarget = arena.Enemy(0, new Vector2(31, 0));
            Require(arena.Combat.TryUseMartial(CombatArena.Right)
                && arena.WaitFor(() => arena.Combat.ZunEmpowerTicks > 0, 35) >= 0 && shoulderTarget.life < CombatArena.EnemyLife,
                "fist X actually damages an enemy to enable the tiger sequence");
            arena.Tick(28);
        }

        Empower();
        NPC close = Main.npc[0];
        Vector2 direction = Vector2.Normalize(new Vector2(5, -2));
        NPC firstFar = arena.Enemy(1, direction * 142f);
        NPC secondFar = arena.Enemy(2, direction * 219f);
        NPC offAxis = arena.Enemy(3, new Vector2(151, 60));
        arena.Aim(direction * 150f);
        arena.Press("Special");
        arena.Aim(new Vector2(0, 170));
        MartialTechnique sequence = arena.Attacks<MartialTechnique>().SingleOrDefault(technique =>
            technique.Kind == MartialTechniqueKind.ZunKnucklesEmpowered);
        Require(sequence != null && arena.Combat.ZunEmpowerTicks == 0, "one C starts the enhanced fist and consumes the opportunity");
        var scales = new List<float>(4);
        float[] expectedTigerScales = { .80f, 1.15f, 1.60f, 2.10f };
        var emitted = new HashSet<MartialTrail>();
        var enemyImpacts = new HashSet<ZunTigerImpact>();
        int closeBeforeTiger = 0, closeAfterTiger = 0, firstFarHits = 0, secondFarHits = 0;
        for (int tick = 0; tick < 100; tick++)
        {
            int closeLife = close.life, firstLife = firstFar.life, secondLife = secondFar.life;
            bool alreadyLaunched = emitted.Count > 0;
            arena.Tick();
            if (close.life < closeLife)
            {
                if (alreadyLaunched) closeAfterTiger++;
                else closeBeforeTiger++;
            }
            if (firstFar.life < firstLife) firstFarHits++;
            if (secondFar.life < secondLife) secondFarHits++;
            if (sequence.Projectile.active && sequence.TigerHeadScale > 0f)
            {
                float currentScale = sequence.TigerHeadScale;
                if (scales.Count == 0 || scales[^1] != currentScale)
                    scales.Add(currentScale);
            }
            foreach (ZunTigerImpact impact in arena.Attacks<ZunTigerImpact>().Where(impact => impact.Projectile.ai[0] == 0f))
                enemyImpacts.Add(impact);
            foreach (MartialTrail tiger in TigerHeads(arena))
            {
                if (!emitted.Add(tiger))
                    continue;
                Require(Vector2.Dot(Vector2.Normalize(tiger.Projectile.velocity), direction) > .999f,
                    "the fourth technique fires along the original aim after the mouse moves");
                Require(scales.Count == 4 && Math.Abs(tiger.Projectile.scale - scales[3]) < .001f,
                    "the projectile scale matches the fourth observed head scale");
            }
        }
        Require(scales.SequenceEqual(expectedTigerScales), "the four enlarged head scales appear in chronological increasing order");
        Require(closeBeforeTiger == 3 && closeAfterTiger <= 1 && emitted.Count == 1,
            "the first three stages are melee hits and the fourth spawns a single tiger head without extra melee hits");
        Require(firstFarHits == 1 && secondFarHits == 1 && offAxis.life == CombatArena.EnemyLife,
            "the projectile damages each aligned distant enemy once, even over multiple overlap frames");
        Require(enemyImpacts.Count >= 2, "separate hits create native enemy impact bursts");

        Empower();
        CombatArena.Wall(165, true);
        try
        {
            NPC behindWall = arena.Enemy(1, new Vector2(175, 0));
            Require(arena.Combat.TryUseSpecial(CombatArena.Right), "wall probe starts the tiger sequence");
            Require(arena.WaitFor(() => TigerHeads(arena).Any(), 70) >= 0, "the projectile launches toward the wall");
            MartialTrail blocked = TigerHeads(arena).Single();
            Require(arena.WaitFor(() => !blocked.Projectile.active, 22) >= 0 && blocked.Projectile.Center.X <= 165 * 16 + 2
                && behindWall.life == CombatArena.EnemyLife, "solid stone stops the projectile and protects an enemy behind it");
            Require(arena.Attacks<ZunTigerImpact>().Any(impact => impact.Projectile.ai[0] == 1f
                && Math.Abs(impact.Projectile.Center.X - 165 * 16) < 24f), "wall collision creates its terrain impact at the wall");
        }
        finally
        {
            CombatArena.Wall(165, false);
        }
        Mod.Logger.Info("ZUN_CHECK ordinary three punches, enhanced three melee contacts and one maximum-scale aimed tiger projectile, wall and per-enemy deduplication");
    }

    private static IEnumerable<MartialTrail> TigerHeads(CombatArena arena) =>
        arena.Attacks<MartialTrail>().Where(trail => trail.Kind == MartialTrailKind.ZunTigerHead);

    private void TrainingDummyCompatibility(CombatArena arena)
    {
        arena.Reset();
        CombatArena.Equip<KilnKnuckles>(arena.Player);
        NPC dummy = arena.Enemy(0, new Vector2(31, 0), NPCID.TargetDummy);
        NPC ordinaryEnemy = arena.Enemy(1, new Vector2(145, 0));
        NPC invulnerableEnemy = arena.Enemy(2, new Vector2(90, 0));
        invulnerableEnemy.immortal = true;
        Mod.Logger.Info($"ZUN_CHECK dummy defaults: immortal={dummy.immortal}, dontTakeDamage={dummy.dontTakeDamage}, friendly={dummy.friendly}, chased={dummy.CanBeChasedBy()}");
        Type combatMath = typeof(MartialCombatPlayer).Assembly.GetType("DrunkenTwinForms.Common.MartialCombatMath", throwOnError: true);
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var canStrike = combatMath.GetMethod("CanStrike", flags).CreateDelegate<Func<NPC, bool>>();
        var nearestEnemy = combatMath.GetMethod("NearestEnemy", flags).CreateDelegate<Func<Vector2, float, Vector2, float, NPC>>();
        Require(canStrike(dummy), "the vanilla target dummy accepts real melee hits despite its immortal flag");
        Require(!canStrike(invulnerableEnemy), "other immortal NPCs remain unhittable");
        Require(nearestEnemy(arena.Player.Center, 220f, arena.Player.Center, float.PositiveInfinity) == ordinaryEnemy,
            "automatic enemy selection skips the closer target dummy and other immortal NPCs");
        ordinaryEnemy.active = false;
        invulnerableEnemy.active = false;

        int originalLife = dummy.life;
        int strikeCalls = 0;
        int strikeDamage = 0;
        bool hideCombatText = true;
        int CaptureDummyStrike(On_NPC.orig_StrikeNPC_HitInfo_bool_bool orig, NPC npc, NPC.HitInfo hit,
            bool fromNet, bool noPlayerInteraction)
        {
            if (ReferenceEquals(npc, dummy))
            {
                strikeCalls++;
                strikeDamage = hit.Damage;
                hideCombatText = hit.HideCombatText;
            }
            return orig(npc, hit, fromNet, noPlayerInteraction);
        }

        On_NPC.StrikeNPC_HitInfo_bool_bool += CaptureDummyStrike;
        try
        {
            Require(arena.Combat.TryUseMartial(CombatArena.Right), "fist X starts against the original target dummy");
            Require(arena.WaitFor(() => arena.Combat.ZunEmpowerTicks > 0, 35) >= 0,
                "hitting the target dummy grants the shared opportunity for enhanced C");
            Require(strikeCalls > 0 && strikeDamage > 0 && !hideCombatText,
                "the vanilla StrikeNPC path receives positive, visible damage for the dummy");
            Require(dummy.active && dummy.life == originalLife,
                "the target dummy remains alive and keeps its vanilla health through X");
            arena.Tick(28);
            Require(arena.Combat.TryUseSpecial(CombatArena.Right)
                && Has(arena, MartialTechniqueKind.ZunKnucklesEmpowered),
                "the dummy-earned opportunity starts the empowered fist C");
            arena.Tick(100);
            Require(dummy.active && dummy.life == originalLife,
                "the dummy remains alive and keeps its vanilla health through empowered C");
        }
        finally
        {
            On_NPC.StrikeNPC_HitInfo_bool_bool -= CaptureDummyStrike;
        }
        Mod.Logger.Info($"ZUN_CHECK dummy strike calls={strikeCalls}, damage={strikeDamage}, hideCombatText={hideCombatText}; X→C passed");
    }

    private void Progression(CombatArena arena)
    {
        int FirstPunch(int tier)
        {
            arena.Reset(tier);
            CombatArena.Equip<KilnKnuckles>(arena.Player, tier: tier);
            NPC close = arena.Enemy(0, new Vector2(27, 0));
            Require(arena.Combat.TryUseSpecial(CombatArena.Right), "fist C starts at tier " + tier);
            return arena.WaitFor(() => close.life < CombatArena.EnemyLife, 45);
        }

        int normal = FirstPunch(0);
        int dungeon = FirstPunch(2);
        Require(normal > dungeon && dungeon > 0, "Dungeon forging shortens the drink before the first punch");

        float BladeLunge(int tier)
        {
            arena.Reset(tier);
            CombatArena.Equip<CrescentPair>(arena.Player, tier: tier);
            NPC close = arena.Enemy(0, new Vector2(52, 0));
            Require(arena.Combat.TryUseSpecial(CombatArena.Right) && Has(arena, MartialTechniqueKind.ZunBladesSpecial),
                "ordinary C starts a drinking lunge with either blade tier");
            float travel = 0f;
            for (int i = 0; i < 35; i++)
            {
                arena.Tick();
                travel += Math.Max(0f, arena.Player.velocity.X);
            }
            Require(close.life < CombatArena.EnemyLife, "the drinking lunge slashes a native enemy");
            return travel;
        }

        Require(BladeLunge(2) > BladeLunge(0), "Dungeon forging extends the blade lunge");

        foreach (bool useBlades in new[] { false, true })
        {
            arena.Reset(6);
            CombatArena.Equip<KilnKnuckles>(arena.Player, tier: 6);
            CombatArena.PutWeapon<CrescentPair>(arena.Player, 1, tier: 6);
            arena.Enemy(0, new Vector2(28, 0));
            Require(arena.Combat.TryUseMartial(CombatArena.Right), "Plantera shoulder charge starts");
            Require(arena.WaitFor(() => arena.Combat.ZunEmpowerTicks > 0, 30) >= 0, "Plantera shoulder charge connects");
            arena.Tick(35);
            arena.Player.selectedItem = useBlades ? 1 : 0;
            Require(arena.Combat.TryUseSpecial(CombatArena.Right), "Plantera enhanced C starts");
            MartialTrailKind followUp = useBlades ? MartialTrailKind.ZunBladeWave : MartialTrailKind.ZunFalcon;
            Require(arena.WaitFor(() => arena.Attacks<MartialTrail>().Any(trail => trail.Kind == followUp), 115) >= 0,
                "Plantera enhanced C emits " + followUp);
        }
        Mod.Logger.Info("ZUN_CHECK shorter Dungeon drink, longer blade lunge and Plantera falcon and blade wave");
    }

    private static int CountContactFrames(CombatArena arena, NPC target, int ticks)
    {
        int contacts = 0;
        for (int i = 0; i < ticks; i++)
        {
            int life = target.life;
            arena.Tick();
            if (target.life < life)
                contacts++;
        }
        return contacts;
    }

    private static bool Has(CombatArena arena, MartialTechniqueKind kind) =>
        arena.Attacks<MartialTechnique>().Any(technique => technique.Kind == kind);

    private static void Require(bool condition, string label)
    {
        if (!condition)
            throw new InvalidOperationException("ZUN_CHECK FAIL " + label);
    }
}
