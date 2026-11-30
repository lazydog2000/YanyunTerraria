using System;
using System.Linq;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Net.Sockets;

namespace YanyunVerification;

public sealed class SwallowStepVerificationSystem : ModSystem
{
    public override void OnWorldLoad()
    {
        using var arena = new CombatArena();
        VerifyRecipes();
        try
        {
            VerifyMovementAndGoldCue(arena);
            VerifyAuthority(arena);
            VerifyClientConfirmation(arena);
        }
        finally
        {
            SetFloor(false);
            CombatArena.Wall(164, false);
        }
        Mod.Logger.Info("SWALLOW_STEP_CHECK ALL PASSED");
    }

    private static void VerifyRecipes()
    {
        int pendant = ModContent.ItemType<SwallowStepCharm>();
        int baseCharm = ModContent.ItemType<ThousandJinCharm>();
        Recipe[] recipes = Main.recipe.Take(Recipe.numRecipes).Where(recipe => recipe.createItem.type == pendant).ToArray();
        Require(recipes.Length == 2, "exactly two pendant recipes");
        foreach (int evil in new[] { ItemID.ShadowScale, ItemID.TissueSample })
        {
            Require(recipes.Count(recipe => recipe.requiredTile.SequenceEqual(new int[] { TileID.TinkerersWorkbench })
                && recipe.requiredItem.Count == 4
                && recipe.requiredItem.Any(item => item.type == baseCharm && item.stack == 1)
                && recipe.requiredItem.Any(item => item.type == ItemID.Feather && item.stack == 6)
                && recipe.requiredItem.Any(item => item.type == ItemID.Silk && item.stack == 6)
                && recipe.requiredItem.Any(item => item.type == evil && item.stack == 6)) == 1, "crafting materials and station");
        }
    }

    private void VerifyMovementAndGoldCue(CombatArena arena)
    {
        arena.Reset();
        SetFloor(true);
        Player player = arena.Player;
        var step = player.GetModPlayer<SwallowStepPlayer>();
        var slam = player.GetModPlayer<HeavyLandingPlayer>();
        Main.netMode = NetmodeID.SinglePlayer;
        Main.myPlayer = player.whoAmI;

        Vector2 grounded = CombatArena.Origin - new Vector2(0f, player.height * .5f);
        player.Center = grounded;
        Equip(player, true);
        Press(step);
        step.PreUpdateMovement();
        Require(player.velocity == Vector2.Zero, "grounded input leaves the player in place");

        player.Center = grounded - new Vector2(0f, 80f);
        player.velocity = new Vector2(2f, -3f);
        Equip(player, false);
        Press(step);
        step.PreUpdateMovement();
        Require(player.velocity == new Vector2(2f, -3f), "ordinary movement with no pendant");

        Equip(player, true);
        player.wingTime = 23;
        player.rocketTime = 8;
        player.controlJump = true;
        player.controlLeft = true;
        Press(step);
        step.PreUpdateMovement();
        Require(player.velocity == new Vector2(-12f, -3f) && player.direction == -1,
            "left input controls horizontal displacement and preserves vertical velocity");
        Require(player.wingTime == 23 && player.rocketTime == 8 && player.controlJump,
            "dash preserves the wing and rocket-boot resources and jump input");
        SwallowStepEcho visual = arena.Attacks<SwallowStepEcho>().Single();
        visual.AI();
        Require(visual.Projectile.active && visual.Projectile.ai[0] == -1f
            && visual.Projectile.ai[1] == player.whoAmI + 1, "single-player visual uses the accepted dash direction");
        player.controlLeft = false;
        var enemy = arena.Enemy(0, new Vector2(0f, -80f));
        var posture = new BossPosture(Main.GameUpdateCount);
        var gold = posture.BeginAttack(1, PostureCue.Gold, Main.GameUpdateCount + 6, 0);
        var damage = PlayerDeathReason.ByNPC(enemy.whoAmI);
        Projectile bolt = arena.HostileProjectile(ProjectileID.DeathLaser, player.Center, Vector2.Zero);
        var projectileDamage = PlayerDeathReason.ByProjectile(bolt.owner, bolt.whoAmI);
        Require(gold != null && !posture.TryPerfectParry(gold, player.whoAmI), "approved gold prototype rejects a parry");

        for (int tick = 1; tick <= 10; tick++)
        {
            if (tick > 1)
                step.PreUpdateMovement();
            Require(step.ImmuneTo(damage, 0, true) == (tick <= 6), $"gold impact protection at tick {tick}");
            Require(step.ImmuneTo(projectileDamage, 0, true) == (tick <= 6), $"hostile projectile at tick {tick}");
            Require(!step.ImmuneTo(damage, 0, false)
                && !step.ImmuneTo(PlayerDeathReason.ByPlayerItem(arena.Ally.whoAmI, new Item(ItemID.CopperShortsword)), 0, true),
                "non-dodgeable damage and PvP still resolve");
            if (tick == 6 || tick == 7)
            {
                Main.netMode = NetmodeID.Server;
                Main.myPlayer = Main.maxPlayers;
                double healthLost = player.Hurt(damage, 40, 0, quiet: true);
                Main.netMode = NetmodeID.SinglePlayer;
                Main.myPlayer = player.whoAmI;
                Require((healthLost == 0) == (tick == 6), $"native Hurt at gold impact offset {tick}");
            }
            step.PostUpdate();
        }

        step.PreUpdateMovement();
        Press(step);
        step.PreUpdateMovement();
        Require(player.velocity.X == 0f, "horizontal boost ends and cannot be repeated while airborne");

        player.Center = grounded;
        player.velocity = Vector2.Zero;
        step.PreUpdateMovement();
        player.Center = grounded - new Vector2(0f, 50f);
        player.controlRight = true;
        Press(step);
        step.PreUpdateMovement();
        Require(player.velocity.X == 12f, "land and re-launch toward the held direction");

        CombatArena.Wall(164, true);
        float wallEdge = 164 * 16f;
        player.position.X = wallEdge - player.width - 2f;
        Vector2 movement = Collision.TileCollision(player.position, player.velocity, player.width, player.height);
        Require(movement.X == 2f, "vanilla tile collision stops the dash at a wall");

        player.controlDown = true;
        slam.PreUpdateMovement();
        player.controlDown = false;
        slam.PreUpdateMovement();
        player.controlDown = true;
        slam.PreUpdateMovement();
        step.PreUpdateMovement();
        Require(slam.SlamActive && player.velocity.Y >= 20f && !step.ImmuneTo(damage, 0, true),
            "the upgraded pendant retains double-Down and switches away from the horizontal dash");
        Mod.Logger.Info("SWALLOW_STEP_CHECK PASS input, landing, wall, rocket boots and wings, double-Down and gold impact");
    }

    private void VerifyAuthority(CombatArena arena)
    {
        arena.Reset();
        SetFloor(true);
        Main.netMode = NetmodeID.Server;
        Main.myPlayer = Main.maxPlayers;
        Player player = arena.Ally;
        player.Center = CombatArena.Origin - new Vector2(0f, 64f);
        var step = player.GetModPlayer<SwallowStepPlayer>();
        var damage = PlayerDeathReason.ByNPC(0);

        Equip(player, false);
        RelayIntent(player, 1, 1);
        step.PreUpdateMovement();
        Require(!arena.Attacks<SwallowStepEcho>().Any(), "server rejects unequipped intent");
        Equip(player, true);
        RelayIntent(player, 1, 2, actor: arena.Player.whoAmI + 1);
        step.PreUpdateMovement();
        Require(!arena.Attacks<SwallowStepEcho>().Any(), "client-owned marker cannot confirm a dash");
        RelayIntent(player, -1, 3);
        Require(!step.ImmuneTo(damage, 0, true), "receiving intent alone grants no immunity");
        step.PreUpdateMovement();
        Projectile echo = arena.Attacks<SwallowStepEcho>().Single().Projectile;
        Require(echo.owner == Main.maxPlayers && echo.ai[0] == -1f && echo.ai[1] == player.whoAmI + 1
            && echo.ai[2] == 3f && player.velocity.X == -12f && step.ImmuneTo(damage, 0, true)
            && arena.Player.velocity == Vector2.Zero, "dedicated server confirms and protects only the requesting player");
        RelayIntent(player, 1, 4);
        step.PreUpdateMovement();
        Require(arena.Attacks<SwallowStepEcho>().Count() == 1 && player.velocity.X == -12f, "repeated airborne intent is discarded");
        Mod.Logger.Info("SWALLOW_STEP_CHECK PASS server intent and confirmation at native projectile endpoint");
    }

    private void VerifyClientConfirmation(CombatArena arena)
    {
        arena.Reset();
        Player player = arena.Outsider;
        player.Center = CombatArena.Origin - new Vector2(0f, 64f);
        Equip(player, true);
        var step = player.GetModPlayer<SwallowStepPlayer>();
        var damage = PlayerDeathReason.ByNPC(0);
        ISocket originalSocket = Netplay.Connection.Socket;
        ISocket socket = new TcpSocket();
        Netplay.Connection.Socket = socket;
        Main.netMode = NetmodeID.MultiplayerClient;
        Main.myPlayer = player.whoAmI;
        try
        {
            Press(step);
            step.PreUpdateMovement();
            Require(player.velocity.X == 0f && !step.ImmuneTo(damage, 0, true),
                "local trigger alone cannot move or protect an online player");

            DeliverConfirmation(player, 2);
            step.PreUpdateMovement();
            Require(player.velocity.X == 0f && !step.ImmuneTo(damage, 0, true),
                "unmatched server confirmation is ignored");

            DeliverConfirmation(player, 1);
            step.PreUpdateMovement();
            Require(player.velocity.X == 12f && step.ImmuneTo(damage, 0, true),
                "matching server confirmation starts local dash and protection");
        }
        finally
        {
            Main.netMode = NetmodeID.Server;
            Main.myPlayer = Main.maxPlayers;
            Netplay.Connection.Socket = originalSocket;
            socket.Close();
        }
        Mod.Logger.Info("SWALLOW_STEP_CHECK PASS simulated multiplayer client waits for matching server confirmation");
    }

    private static void DeliverConfirmation(Player player, int request)
    {
        int index = Projectile.NewProjectile(player.GetSource_Misc("SwallowStepVerification"), player.Center, Vector2.Zero,
            ModContent.ProjectileType<SwallowStepEcho>(), 0, 0f, Main.maxPlayers);
        Projectile echo = Main.projectile[index];
        echo.ai[0] = 1f;
        echo.ai[1] = player.whoAmI + 1;
        echo.ai[2] = request;
        echo.ModProjectile.AI();
    }

    private static void RelayIntent(Player player, int direction, int request, int actor = 0)
    {
        int index = Projectile.NewProjectile(player.GetSource_Misc("SwallowStepVerification"), player.Center, Vector2.Zero,
            ModContent.ProjectileType<SwallowStepEcho>(), 0, 0f, player.whoAmI);
        Projectile marker = Main.projectile[index];
        // SyncProjectile assigns these values when Terraria receives a client-owned projectile.
        marker.ai[0] = direction;
        marker.ai[1] = actor;
        marker.ai[2] = request;
        marker.ModProjectile.AI();
        Require(!Main.projectile[index].active, "intent marker consumed by the server");
    }

    private static void SetFloor(bool active)
    {
        for (int x = 157; x <= 164; x++)
        {
            var tile = Main.tile[x, 80];
            tile.ClearEverything();
            if (active)
            {
                tile.HasTile = true;
                tile.TileType = TileID.Platforms;
            }
        }
    }

    private static void Equip(Player player, bool equipped)
    {
        player.GetModPlayer<SwallowStepPlayer>().ResetEffects();
        player.GetModPlayer<HeavyLandingPlayer>().ResetEffects();
        if (equipped)
            ContentSamples.ItemsByType[ModContent.ItemType<SwallowStepCharm>()].ModItem.UpdateAccessory(player, false);
    }

    private static void Press(SwallowStepPlayer step)
    {
        const string key = "DrunkenTwinForms/SwallowStep";
        var keys = PlayerInput.Triggers.JustPressed.KeyStatus;
        bool existed = keys.TryGetValue(key, out bool previous);
        try
        {
            keys[key] = true;
            step.ProcessTriggers(PlayerInput.Triggers.Current);
        }
        finally
        {
            if (existed)
                keys[key] = previous;
            else
                keys.Remove(key);
        }
    }

    private static void Require(bool value, string message)
    {
        if (!value)
            throw new InvalidOperationException("SWALLOW_STEP_CHECK FAIL " + message);
    }
}
