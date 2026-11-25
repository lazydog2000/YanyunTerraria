using System;
using System.Linq;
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
            arena.Tick(10);
            NPC yuTarget = arena.Enemy(0, new Vector2(75f, 0f));
            arena.Aim(CombatArena.Right * 100f);
            arena.UseItem();
            Require(arena.WaitFor(() => yuTarget.life < CombatArena.EnemyLife && HasBone(yuTarget), 26) >= 0
                && arena.Player.statMana == 14, "Yu fan buffers its normal attack and pays mana once at release");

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
                arena.Tick((special ? 18 : 90) - 1);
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
                MartialTrail wave = arena.Attacks<MartialTrail>().Single(trail => trail.Kind == MartialTrailKind.HongSwordWave);
                Require(Vector2.Dot(wave.Projectile.velocity.SafeNormalize(Vector2.UnitX), expected) > .999f,
                    "a sword wave follows the final world cursor after movement and a change of side");
            }
            Mod.Logger.Info("SIX_SCHOOLS_CHECK Nameless Sword native tap, interrupted charge, and final cursor for left-click and C");
        }
        finally
        {
            Main.myPlayer = owner;
        }
    }

    private void NamelessSwordUppercut(CombatArena arena)
    {
        try
        {
            foreach (int gravity in new[] { 1, -1 })
            foreach (int facing in new[] { 1, -1 })
            {
                arena.Reset();
                arena.Player.gravDir = gravity;
                CombatArena.Equip<HongSword>(arena.Player);
                NPC low = arena.Enemy(0, new Vector2(46f * facing, 30f * gravity));
                NPC high = arena.Enemy(1, new Vector2(51f * facing, -65f * gravity));
                NPC behind = arena.Enemy(2, new Vector2(-55f * facing, 0f));

                Require(arena.Combat.TryUseMartial(new Vector2(facing, .9f * gravity)),
                    "Nameless Sword X accepts aim on either side and under either gravity");
                arena.Tick(6);
                Require(arena.Player.velocity == Vector2.Zero && low.life == CombatArena.EnemyLife
                    && high.life == CombatArena.EnemyLife, "the uppercut winds up before moving or hitting");
                arena.Tick();
                Require(arena.Player.velocity.X * facing > 8f && arena.Player.velocity.Y * gravity < -4f
                    && low.life < CombatArena.EnemyLife && high.life == CombatArena.EnemyLife,
                    "the uppercut launches diagonally up and cuts low first, even with the cursor aimed down");
                arena.Tick(4);
                Require(high.life < CombatArena.EnemyLife && behind.life == CombatArena.EnemyLife
                    && high.GetGlobalNPC<NamelessCombatGlobalNPC>().ImbalanceStacks == 1,
                    "the uppercut rises into the upper target once and misses the target behind");
            }
        }
        finally
        {
            arena.Player.gravDir = 1f;
        }
        Mod.Logger.Info("SIX_SCHOOLS_CHECK Nameless Sword X wind-up, diagonal launch, low-to-high hits and mirrored gravity");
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
        Mod.Logger.Info("SIX_SCHOOLS_CHECK twelve weapon primaries cut vanilla plants, pots and vines use native destruction, and solid terrain stays intact");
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
