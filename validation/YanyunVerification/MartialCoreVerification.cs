using System;
using System.Linq;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Buffs;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using GameMod = DrunkenTwinForms.DrunkenTwinForms;

namespace YanyunVerification;

public sealed partial class SixSchoolsVerificationSystem
{
    private void RecoveryPrimary(CombatArena arena)
    {
        int owner = Main.myPlayer;
        Main.myPlayer = arena.Player.whoAmI;
        try
        {
            arena.Reset();
            CombatArena.Equip<LinFan>(arena.Player);
            NPC target = arena.Enemy(0, new Vector2(62f, 0f));
            Require(arena.Combat.TryUseSpecial(-CombatArena.Right), "Lin fan skill starts the recovery fixture");
            Require(!arena.Combat.TryUsePrimary(CombatArena.Right), "a primary cannot queue before the recovery window");
            arena.Tick(16);
            arena.Aim(CombatArena.Right * 100f);
            arena.UseItem();
            Require(!arena.Combat.TryUsePrimary(-CombatArena.Right), "the recovery accepts at most one queued input");
            arena.Tick(7);
            Require(target.life == CombatArena.EnemyLife
                && !arena.Attacks<MartialTechnique>().Any(p => p.Kind == MartialTechniqueKind.LinFanBasic),
                "the buffered normal attack waits for the skill lock to end");
            arena.Aim(-CombatArena.Right * 100f);
            Require(arena.WaitFor(() => target.life < CombatArena.EnemyLife, 12) >= 0,
                "one native click during recovery hits in the original direction without a second click");

            arena.Reset();
            CombatArena.Equip<YuFan>(arena.Player);
            arena.Player.statMana = arena.Player.statManaMax2 = 20;
            Require(arena.Combat.TryUseMartial(-CombatArena.Right), "Yu fan's separately timed X starts");
            int inputBufferWindow = MartialCombatPlayer.PrimaryBufferTicks;
            arena.Tick(YuFanTechnique.MartialDuration - inputBufferWindow);
            NPC yuTarget = arena.Enemy(0, new Vector2(160f, 0f));
            arena.Aim(CombatArena.Right * 100f);
            arena.UseItem();
            int ticksBeforeRelease = inputBufferWindow + YuFanTechnique.PrimaryWindup - 2;
            arena.Tick(ticksBeforeRelease);
            Require(yuTarget.life == CombatArena.EnemyLife && arena.Player.statMana == 20,
                "Yu fan keeps the queued primary through X recovery and charge without spending mana early");
            Require(arena.WaitFor(() => yuTarget.life < CombatArena.EnemyLife && HasBone(yuTarget), 12) >= 0
                && arena.Player.statMana == 14, "Yu fan releases the buffered attack and pays mana once");

            arena.Reset();
            CombatArena.Equip<LinFan>(arena.Player);
            CombatArena.PutWeapon<YiFan>(arena.Player, 1);
            Require(arena.Combat.TryUseSpecial(-CombatArena.Right), "Lin fan starts a slot change fixture");
            arena.Tick(16);
            arena.Aim(CombatArena.Right * 100f);
            arena.UseItem();
            arena.Player.selectedItem = 1;
            arena.Tick(14);
            Require(!arena.Attacks<MartialTechnique>().Any(p => p.Kind is MartialTechniqueKind.LinFanBasic
                or MartialTechniqueKind.YiFanBasic), "changing slots discards the queued click");

            foreach (bool hold in new[] { false, true })
            {
                arena.Reset();
                CombatArena.Equip<LinFan>(arena.Player);
                CombatArena.PutWeapon<HongSword>(arena.Player, 1);
                Require(arena.Combat.TryUseSpecial(-CombatArena.Right), "Lin fan starts a held charge fixture");
                arena.Tick(16);
                arena.Player.selectedItem = 1;
                arena.Aim(CombatArena.Right * 100f);
                arena.UseItem(releaseAfter: !hold);
                NPC nearby = arena.Enemy(0, new Vector2(48f, 0f));
                arena.Tick(15);
                Require(arena.Attacks<MartialTechnique>().Any(p => p.Kind == MartialTechniqueKind.HongSwordBasic)
                    && (nearby.life == CombatArena.EnemyLife) == hold,
                    "a queued Nameless Sword click slashes on release and charges when held");
            }
        }
        finally
        {
            Main.myPlayer = owner;
        }
        arena.Reset();
        Mod.Logger.Info("SIX_SCHOOLS_CHECK recovery buffers one native left click for Lin, Yu and Nameless Sword, and cancels on slot change");
    }

    private void NamelessSwordInput(CombatArena arena)
    {
        int owner = Main.myPlayer;
        Main.myPlayer = arena.Player.whoAmI;
        try
        {
            arena.Reset();
            CombatArena.Equip<HongSword>(arena.Player);
            NPC nearby = arena.Enemy(0, new Vector2(45f, 0f));
            NPC distant = arena.Enemy(1, new Vector2(95f, 0f));
            arena.Aim(CombatArena.Right * 100f);
            arena.UseItem();
            arena.Tick(8);
            Require(nearby.life < CombatArena.EnemyLife && distant.life == CombatArena.EnemyLife
                && !arena.Attacks<MartialTrail>().Any(),
                "a native tap damages a nearby target without sending a wave or reaching a distant one");
            int remainingLife = nearby.life;
            arena.Tick(8);
            Require(nearby.life == remainingLife && arena.Combat.CanUsePrimary,
                "the tap hits once and frees the action lock after the slash");

            arena.Reset();
            CombatArena.Equip<HongSword>(arena.Player);
            nearby = arena.Enemy(0, new Vector2(45f, 0f));
            arena.Aim(CombatArena.Right * 100f);
            arena.UseItem(releaseAfter: false);
            arena.Tick(13);
            arena.ReleasePrimary();
            arena.Tick(16);
            Require(nearby.life == CombatArena.EnemyLife && !arena.Attacks<MartialTrail>().Any()
                && !arena.Attacks<MartialTechnique>().Any(),
                "releasing a partial charge does not turn it into a tap or finish it");

            foreach (bool special in new[] { false, true })
            {
                arena.Reset();
                CombatArena.Equip<HongSword>(arena.Player);
                arena.Aim(CombatArena.Right * 100f);
                if (special)
                    Require(arena.Combat.TryUseSpecial(new Vector2(100f, 0f)), "C begins its short charge");
                else
                    arena.UseItem(releaseAfter: false);
                arena.Tick((special ? 15 : 72) - 2);
                arena.Player.position += new Vector2(25f, 0f);
                arena.Aim(new Vector2(-160f, -93f));
                Vector2 expected = new Vector2(-160f, -90f).SafeNormalize(Vector2.UnitX);
                int mode = Main.netMode;
                try
                {
                    Main.netMode = NetmodeID.SinglePlayer;
                    arena.Combat.PreItemCheck();
                }
                finally
                {
                    Main.netMode = mode;
                }
                arena.Tick();
                MartialTechnique charge = arena.Attacks<MartialTechnique>().Single();
                Require(Vector2.Dot(charge.Direction, expected) > .999f && !arena.Attacks<MartialTrail>().Any(),
                    "the held blade tracks the cursor during the charge, before emitting a wave");
                arena.Tick();
                MartialTrail wave = arena.Attacks<MartialTrail>().Single(trail => trail.Kind == MartialTrailKind.HongSwordWave);
                Require(Vector2.Dot(wave.Projectile.velocity.SafeNormalize(Vector2.UnitX), expected) > .999f,
                    "a sword wave follows the final world cursor after movement and a change of side");

                if (special)
                {
                    Vector2 releasePosition = arena.Player.Center;
                    arena.Tick(3, simulatePlayerMovement: true);
                    Require(arena.Player.Center == releasePosition, "C releases the wave before retreating");
                    arena.Tick(6, simulatePlayerMovement: true);
                    Require(Vector2.Distance(arena.Player.Center, releasePosition - expected * 63f) < 1f,
                        "C retreats 63 pixels opposite the final aim over its six movement ticks");
                    arena.Tick(7);
                    Require(arena.Combat.HasNamelessFlow, "C grants Flowing Cloud after retreating");
                }
            }

            arena.Reset();
            CombatArena.Equip<HongSword>(arena.Player);
            int wallColumn = (int)(CombatArena.Origin.X / 16f) - 3;
            CombatArena.Wall(wallColumn, active: true);
            float wallRight = (wallColumn + 1) * 16f;
            float startX = arena.Player.position.X;
            Require(arena.Combat.TryUseSpecial(CombatArena.Right), "C starts facing away from a wall");
            arena.Tick(24, simulatePlayerMovement: true);
            Require(arena.Player.position.X >= wallRight && arena.Player.position.X < startX,
                "the longer C retreat stops at a solid wall");
            CombatArena.Wall(wallColumn, active: false);
            Mod.Logger.Info("SIX_SCHOOLS_CHECK Nameless Sword native tap, interrupted charge, final aim, and terrain-safe C retreat");
        }
        finally
        {
            Main.myPlayer = owner;
        }
    }

    private void NamelessSwordMartialCombo(CombatArena arena)
    {
        try
        {
            foreach (int gravity in new[] { 1, -1 })
            foreach (int facing in new[] { 1, -1 })
            {
                arena.Reset();
                arena.Player.gravDir = gravity;
                CombatArena.Equip<HongSword>(arena.Player);
                Vector2 aim = new(facing, .46f * gravity);
                Vector2 dashDirection = Vector2.Normalize(aim);
                Vector2 start = arena.Player.Center;
                NPC onDash = arena.Enemy(0, aim * 60f);
                NPC far = arena.Enemy(4, dashDirection * 245f);
                Require(arena.Combat.TryUseMartial(aim), "X starts the sword dash");
                MartialTechnique dash = arena.Attacks<MartialTechnique>().Single();
                arena.Tick(4, simulatePlayerMovement: true);
                Require(Vector2.Dot(arena.Player.velocity.SafeNormalize(Vector2.Zero), dashDirection) > .999f
                    && onDash.GetGlobalNPC<NamelessCombatGlobalNPC>().ImbalanceStacks == 1
                    && far.life == CombatArena.EnemyLife,
                    "the first X moves and hits along the cursor, under either gravity and facing");
                Require(!arena.Combat.TryUseMartial(aim), "X during the dash does not queue the second stage");
                arena.Tick(dash.Duration - dash.Age + 10, simulatePlayerMovement: true);
                Require(Vector2.Distance(arena.Player.Center, start + dashDirection * 160f) < 1f
                    && arena.Player.velocity == Vector2.Zero,
                    "the first X travels 160 pixels in the open and stops at the end of the dash");
                Require(far.GetGlobalNPC<NamelessCombatGlobalNPC>().ImbalanceStacks == 1
                    && onDash.GetGlobalNPC<NamelessCombatGlobalNPC>().ImbalanceStacks == 1,
                    "the longer dash reaches the far target and applies Imbalance once per target");
                Require(!arena.Attacks<MartialTechnique>().Any() && arena.Combat.NamelessShield == 0,
                    "the dash ends without automatically doing the slashes or granting their shield");

                Vector2 followupOrigin = arena.Player.Center - CombatArena.Origin;
                NPC high = arena.Enemy(1, followupOrigin + new Vector2(58f * facing, -67f * gravity));
                NPC low = arena.Enemy(2, followupOrigin + new Vector2(58f * facing, 65f * gravity));
                NPC behind = arena.Enemy(3, followupOrigin + new Vector2(-75f * facing, 0f));
                Require(arena.Combat.TryUseMartial(aim), "a fresh X after the dash begins the three-cut follow-up");
                MartialTechnique cuts = arena.Attacks<MartialTechnique>().Single();
                Require(cuts.Kind == MartialTechniqueKind.HongSwordMartialFollowup, "the second X is a separate technique");
                arena.Tick(6);
                Require(high.life < CombatArena.EnemyLife && low.life == CombatArena.EnemyLife
                    && arena.Player.velocity.Y * gravity > 4f, "the first cut starts high and moves down");
                arena.Tick(15);
                Require(low.GetGlobalNPC<NamelessCombatGlobalNPC>().ImbalanceStacks == 2
                    && high.GetGlobalNPC<NamelessCombatGlobalNPC>().ImbalanceStacks == 1
                    && arena.Player.velocity.Y * gravity < -5f, "the second cut starts low and moves up");
                arena.Tick(15);
                Require(high.GetGlobalNPC<NamelessCombatGlobalNPC>().ImbalanceStacks == 3
                    && low.GetGlobalNPC<NamelessCombatGlobalNPC>().ImbalanceStacks == 2
                    && behind.life == CombatArena.EnemyLife && arena.Player.velocity.Y * gravity > 4f,
                    "the third cut starts high and moves down without hitting behind");
                Require(!arena.Combat.TryUseMartial(aim), "the follow-up can only be used once per dash");
            }
        }
        finally
        {
            arena.Player.gravDir = 1f;
        }

        arena.Reset();
        CombatArena.Equip<HongSword>(arena.Player);
        int wallColumn = (int)(CombatArena.Origin.X / 16f) + 3;
        CombatArena.Wall(wallColumn, active: true);
        NPC behindWall = arena.Enemy(0, new Vector2(100f, 0f));
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "starts a sword dash aimed at a wall");
        arena.Tick(arena.Attacks<MartialTechnique>().Single().Duration + 1, simulatePlayerMovement: true);
        Require(arena.Player.Center.X > CombatArena.Origin.X && arena.Player.Right.X <= wallColumn * 16f
            && behindWall.life == CombatArena.EnemyLife,
            "the longer sword dash neither carries the player nor hits through a solid wall");
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.Attacks<MartialTechnique>().Single().Kind == MartialTechniqueKind.HongSwordMartialFollowup,
            "a blocked dash still opens the second X");

        arena.Reset();
        CombatArena.Equip<HongSword>(arena.Player);
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "starts a dash with an expiring follow-up window");
        MartialTechnique expiringDash = arena.Attacks<MartialTechnique>().Single();
        arena.Tick(expiringDash.Duration + 91);
        Require(!arena.Combat.TryUseMartial(CombatArena.Right), "an expired window leaves the dash cooldown in effect");
        arena.Tick(arena.Combat.MartialCooldownTicks);
        Require(arena.Combat.TryUseMartial(CombatArena.Right)
            && arena.Attacks<MartialTechnique>().Single().Kind == MartialTechniqueKind.HongSwordMartial,
            "the next X starts a new dash after cooldown");

        arena.Reset();
        CombatArena.Equip<HongSword>(arena.Player);
        CombatArena.PutWeapon<HongSword>(arena.Player, 1);
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "starts a dash before switching slots");
        arena.Tick(arena.Attacks<MartialTechnique>().Single().Duration + 1);
        arena.Player.selectedItem = 1;
        arena.Tick();
        arena.Player.selectedItem = 0;
        Require(!arena.Combat.TryUseMartial(CombatArena.Right), "switching slots clears the follow-up even with a second sword");

        arena.Reset();
        CombatArena.Equip<HongSword>(arena.Player);
        int floorY = (int)MathF.Ceiling(arena.Player.Bottom.Y / 16f);
        int floorX = (int)(arena.Player.Center.X / 16f);
        arena.Player.Bottom = new Vector2(arena.Player.Bottom.X, floorY * 16f);
        for (int x = floorX - 3; x <= floorX + 3; x++)
        {
            Tile tile = Main.tile[x, floorY];
            tile.HasTile = true;
            tile.TileType = TileID.Stone;
        }
        float standingY = arena.Player.position.Y;
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "starts a dash while standing on a solid floor");
        arena.Tick(arena.Attacks<MartialTechnique>().Single().Duration + 1);
        Require(arena.Combat.TryUseMartial(CombatArena.Right), "starts the cuts on the floor");
        arena.Tick(5, simulatePlayerMovement: true);
        float liftedY = arena.Player.position.Y;
        arena.Tick(1, simulatePlayerMovement: true);
        Require(liftedY < standingY - 5f && arena.Player.position.Y > liftedY,
            "the first cut hops off the floor before moving downward");

        Mod.Logger.Info("SIX_SCHOOLS_CHECK Nameless Sword 160-pixel aimed dash, terrain blocking, down-up-down cuts, mirrored gravity and window expiry");
    }

    private void WeaponTileCutting(CombatArena arena)
    {
        int tileX = (int)(CombatArena.Origin.X / 16f);
        int tileY = (int)(CombatArena.Origin.Y / 16f);
        void TileAt(int x, int y, ushort type, short frameX = 0, short frameY = 0)
        {
            Tile tile = Main.tile[tileX + x, tileY + y];
            tile.ClearEverything();
            tile.TileType = type;
            tile.TileFrameX = frameX;
            tile.TileFrameY = frameY;
            tile.HasTile = true;
        }

        bool HasTile(int x, int y) => Main.tile[tileX + x, tileY + y].HasTile;

        var game = ModContent.GetInstance<GameMod>();
        foreach (Type weapon in CombatArena.WeaponTypes)
        {
            arena.Reset();
            arena.Player.inventory[0] = new Item(game.Find<ModItem>(weapon.Name).Type);
            arena.Player.statMana = arena.Player.statManaMax2 = 200;
            arena.Player.controlUseItem = true;
            TileAt(2, 0, TileID.Plants);
            TileAt(2, 1, TileID.Grass);
            Require(arena.Combat.TryUsePrimary(CombatArena.Right), $"{weapon.Name} starts a normal attack");
            if (weapon == typeof(CloudRopeDart))
            {
                arena.Tick();
                Require(arena.Combat.TryUsePrimary(CombatArena.Right), "a second dart press releases the tile-cutting throw");
            }
            Require(arena.WaitFor(() => !HasTile(2, 0), 154) >= 0 && HasTile(2, 1),
                $"{weapon.Name} cuts a vanilla plant while retaining its solid support");
        }

        arena.Reset();
        CombatArena.Equip<YuFan>(arena.Player);
        arena.Player.statMana = arena.Player.statManaMax2 = 20;
        for (int x = 2; x <= 3; x++)
        {
            TileAt(x, -1, TileID.Pots, (short)((x - 2) * 18));
            TileAt(x, 0, TileID.Pots, (short)((x - 2) * 18), 18);
            TileAt(x, 1, TileID.Stone);
        }
        TileAt(5, -2, TileID.Grass);
        TileAt(5, -1, TileID.Vines);
        TileAt(7, 0, TileID.MushroomPlants);
        TileAt(7, 1, TileID.MushroomGrass);
        CombatArena.Wall(tileX + 10, true);
        TileAt(12, 0, TileID.Plants);
        TileAt(12, 1, TileID.Grass);

        Require(arena.Combat.TryUsePrimary(CombatArena.Right), "Yu fan starts against pots, vines and mushrooms");
        arena.Tick(55);
        Require(!HasTile(2, -1) && !HasTile(3, -1) && !HasTile(2, 0) && !HasTile(3, 0)
            && !HasTile(5, -1) && !HasTile(7, 0), "the gust breaks a complete pot, a vine and a mushroom plant");
        Require(HasTile(2, 1) && HasTile(5, -2) && HasTile(7, 1) && HasTile(10, 0) && HasTile(12, 0),
            "the gust preserves solid terrain and plants behind the wall");
        arena.Reset();
        Mod.Logger.Info("SIX_SCHOOLS_CHECK all 23 weapon primaries cut vanilla plants, pots and vines use native destruction, and solid terrain stays intact");
    }

    private void WeaponReachBoundaries(CombatArena arena)
    {
        void CheckReach<T>(float reach, int side, bool martial = false) where T : MartialWeapon
        {
            arena.Reset();
            CombatArena.Equip<T>(arena.Player);
            Vector2 direction = Vector2.UnitX * side;
            Vector2 pivot = arena.Player.MountedCenter - Vector2.UnitY * 3f;

            NPC Probe(int index, float distance)
            {
                NPC npc = arena.Enemy(index, Vector2.Zero);
                npc.width = npc.height = 10;
                npc.Center = pivot + direction * distance;
                return npc;
            }

            NPC inside = Probe(0, reach - 4f);
            NPC outside = Probe(1, reach + 26f);
            Require(martial ? arena.Combat.TryUseMartial(direction) : arena.Combat.TryUsePrimary(direction),
                $"{typeof(T).Name} starts a range check toward side {side}");
            if (typeof(T) == typeof(CloudRopeDart))
            {
                arena.Tick();
                Require(arena.Combat.TryUsePrimary(direction), "a second dart press releases the range-check throw");
            }
            arena.Tick(30);
            Require(inside.life < CombatArena.EnemyLife && outside.life == CombatArena.EnemyLife,
                $"{typeof(T).Name} hits {reach - 4f}px but misses {reach + 26f}px on side {side}");
        }

        foreach (int side in new[] { -1, 1 })
        {
            CheckReach<LinFan>(70f, side);
            CheckReach<CloudRopeDart>(112f, side);
            CheckReach<HongSpear>(220f, side, martial: true);
        }

        arena.Reset();
        Mod.Logger.Info("SIX_SCHOOLS_CHECK left and right damage boundaries at the shared fan, dart, drum and spear reach");
    }
}
