using System;
using System.Linq;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace YanyunVerification;

public sealed class HeavyLandingVerificationSystem : ModSystem
{
    private const int FloorRow = 80;
    private const int CeilingRow = 75;

    public override void OnWorldLoad()
    {
        using var arena = new CombatArena();
        Main.netMode = NetmodeID.SinglePlayer;
        Main.myPlayer = arena.Player.whoAmI;
        arena.Reset();
        SetTiles(floor: true, ceiling: false);

        try
        {
            VerifyInputsAndLanding(arena);
            VerifyReversedGravity(arena);
            Mod.Logger.Info("HEAVY_LANDING_CHECK ALL PASSED");
        }
        finally
        {
            SetTiles(floor: false, ceiling: false);
        }
    }

    private static void VerifyInputsAndLanding(CombatArena arena)
    {
        Player player = arena.Player;
        HeavyLandingPlayer heavyLanding = player.GetModPlayer<HeavyLandingPlayer>();
        player.Center = CombatArena.Origin + new Vector2(0f, -50f);
        player.gravDir = 1f;
        player.controlDown = false;

        TapDown(player, heavyLanding, equipped: false);
        TapDown(player, heavyLanding, equipped: false);
        Require(!heavyLanding.SlamActive, "the charm must be equipped before its input can activate");

        player.Center = CombatArena.Origin + new Vector2(0f, -player.height * .5f);
        TapDown(player, heavyLanding, equipped: true);
        TapDown(player, heavyLanding, equipped: true);
        Require(!heavyLanding.SlamActive, "two down taps on a solid floor must not activate a slam");

        player.Center = CombatArena.Origin + new Vector2(0f, -50f);
        TapDown(player, heavyLanding, equipped: true);
        for (int tick = 0; tick < 17; tick++)
            UpdatePlayer(player, heavyLanding, equipped: true);
        TapDown(player, heavyLanding, equipped: true);
        Require(!heavyLanding.SlamActive, "the two taps must fall inside the short double-tap window");
        for (int tick = 0; tick < 17; tick++)
            UpdatePlayer(player, heavyLanding, equipped: true);

        HoldDown(player, heavyLanding, equipped: true, ticks: 20);
        Require(!heavyLanding.SlamActive, "a long hold cannot substitute for a second down press");

        TapDown(player, heavyLanding, equipped: true);
        TapDown(player, heavyLanding, equipped: true);
        Require(heavyLanding.SlamActive && player.velocity.Y >= 20f,
            "two distinct down taps while airborne must begin a fast downward slam");

        NPC target = arena.Enemy(0, new Vector2(64f, -16f));
        Main.netMode = NetmodeID.Server;
        Main.myPlayer = Main.maxPlayers;
        LandOnFloor(player, heavyLanding);
        HeavyLandingImpact impact = arena.Attacks<HeavyLandingImpact>().Single();
        Require(!heavyLanding.SlamActive && heavyLanding.SlamCooldownTicks > 0,
            "the first ground collision must end the move and start its cooldown");

        arena.Tick(5);
        Require(target.life < CombatArena.EnemyLife,
            "landing spawns a single area attack from the player's feet");
        int afterImpact = target.life;
        heavyLanding.PostUpdate();
        Require(arena.Attacks<HeavyLandingImpact>().Count() == 1 && target.life == afterImpact,
            "a landing can spawn and resolve only one impact");
        _ = impact;

        for (int tick = 0; tick < 60; tick++)
            UpdatePlayer(player, heavyLanding, equipped: true);
    }

    private static void VerifyReversedGravity(CombatArena arena)
    {
        Main.netMode = NetmodeID.SinglePlayer;
        Main.myPlayer = arena.Player.whoAmI;
        SetTiles(floor: false, ceiling: true);
        Player player = arena.Player;
        HeavyLandingPlayer heavyLanding = player.GetModPlayer<HeavyLandingPlayer>();
        player.Center = CombatArena.Origin + new Vector2(0f, -25f);
        player.gravDir = -1f;
        player.velocity = Vector2.Zero;
        player.controlDown = false;
        TapDown(player, heavyLanding, equipped: true);
        TapDown(player, heavyLanding, equipped: true);
        Require(heavyLanding.SlamActive && player.velocity.Y <= -20f,
            "reversed gravity must accelerate toward the player's grounded side");
    }

    private static void LandOnFloor(Player player, HeavyLandingPlayer heavyLanding)
    {
        for (int tick = 0; tick < 8 && heavyLanding.SlamActive; tick++)
        {
            UpdatePlayer(player, heavyLanding, equipped: true);
            Vector2 incoming = player.velocity;
            Vector2 allowed = Collision.TileCollision(player.position, incoming, player.width, player.height,
                fallThrough: false, fall2: false, gravDir: (int)player.gravDir);
            player.position += allowed;
            if (allowed.Y != incoming.Y)
                player.velocity.Y = 0f;
            heavyLanding.PostUpdate();
        }
    }

    private static void SetTiles(bool floor, bool ceiling)
    {
        for (int x = 158; x <= 162; x++)
        {
            var floorTile = Main.tile[x, FloorRow];
            var ceilingTile = Main.tile[x, CeilingRow];
            floorTile.ClearEverything();
            ceilingTile.ClearEverything();
            if (floor)
            {
                floorTile.HasTile = true;
                floorTile.TileType = TileID.Platforms;
            }
            if (ceiling)
            {
                ceilingTile.HasTile = true;
                ceilingTile.TileType = TileID.Stone;
            }
        }
    }

    private static void Equip(Player player)
    {
        if (player.armor[3].type != ModContent.ItemType<ThousandJinCharm>())
            player.armor[3] = new Item(ModContent.ItemType<ThousandJinCharm>());
        Item accessory = player.armor[3];
        accessory.ModItem.UpdateAccessory(player, hideVisual: false);
    }

    private static void UpdatePlayer(Player player, HeavyLandingPlayer heavyLanding, bool equipped)
    {
        heavyLanding.ResetEffects();
        if (equipped)
            Equip(player);
        heavyLanding.PreUpdateMovement();
    }

    private static void TapDown(Player player, HeavyLandingPlayer heavyLanding, bool equipped)
    {
        player.controlDown = true;
        UpdatePlayer(player, heavyLanding, equipped);
        player.controlDown = false;
        UpdatePlayer(player, heavyLanding, equipped);
    }

    private static void HoldDown(Player player, HeavyLandingPlayer heavyLanding, bool equipped, int ticks)
    {
        player.controlDown = true;
        for (int tick = 0; tick < ticks; tick++)
            UpdatePlayer(player, heavyLanding, equipped);
        player.controlDown = false;
        UpdatePlayer(player, heavyLanding, equipped);
    }

    private static void Require(bool condition, string label)
    {
        if (!condition)
            throw new InvalidOperationException("HEAVY_LANDING_CHECK FAIL " + label);
    }
}
