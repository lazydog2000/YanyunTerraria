using System;
using System.Linq;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Buffs;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Net.Sockets;

namespace YanyunVerification;

public sealed class AdvancedSwallowStepVerificationSystem : ModSystem
{
    public override void OnWorldLoad()
    {
        if (!Main.dedServ || Main.netMode != NetmodeID.Server)
            return;

        using var arena = new CombatArena();
        VerifyRecipes();
        VerifyJump(arena);
        arena.Reset();
        VerifyAirDash(arena);
        arena.Reset();
        VerifyClientRefresh(arena);
        arena.Reset();
        VerifyLanding(arena);
        Mod.Logger.Info("ADVANCED_SWALLOW_STEP_CHECK ALL PASSED");
    }

    private void VerifyRecipes()
    {
        Recipe cloud = RecipeFor<CloudstepCharm>(TileID.TinkerersWorkbench,
            (ModContent.ItemType<SwallowStepCharm>(), 1), (ItemID.Bone, 15), (ItemID.HellstoneBar, 8), (ItemID.CloudinaBottle, 1));
        Require(GetIngredients(cloud).SetEquals(new int[] { ItemID.CloudinaBottle, ItemID.BlizzardinaBottle,
            ItemID.SandstorminaBottle, ItemID.TsunamiInABottle, ItemID.FartinaJar, ItemID.LuckyHorseshoe }),
            "all five bottles and Lucky Horseshoe substitute");
        Recipe wind = RecipeFor<WindridingCharm>(TileID.MythrilAnvil,
            (ModContent.ItemType<CloudstepCharm>(), 1), (ItemID.SoulofFlight, 12), (ItemID.SoulofLight, 6), (ItemID.SoulofNight, 6));
        Require(wind.acceptedGroups.Count == 0, "only the specified souls upgrade Windriding");
        Recipe moon = RecipeFor<MoondragonCharm>(TileID.MythrilAnvil,
            (ModContent.ItemType<WindridingCharm>(), 1), (ItemID.ChlorophyteBar, 8), (ItemID.Ectoplasm, 8), (ItemID.UnicornHorn, 1));
        Require(GetIngredients(moon).SetEquals(new int[] { ItemID.UnicornHorn, ItemID.TurtleShell })
            && ContentSamples.ItemsByType[ItemID.OrichalcumAnvil].createTile == TileID.MythrilAnvil,
            "Turtle Shell and Orichalcum Anvil substitute");
        Mod.Logger.Info("ADVANCED_SWALLOW_STEP_CHECK PASS three recipes, eight interchangeable ingredients and both Hardmode anvils");
    }

    private static Recipe RecipeFor<T>(int tile, params (int Type, int Stack)[] ingredients) where T : ModItem
    {
        Recipe recipe = Main.recipe.Take(Recipe.numRecipes).Single(r => r.createItem.type == ModContent.ItemType<T>());
        Require(recipe.requiredTile.SequenceEqual(new[] { tile }) && recipe.requiredItem.Count == ingredients.Length
            && ingredients.All(ingredient => recipe.requiredItem.Any(item => item.type == ingredient.Type
                && item.stack == ingredient.Stack)), typeof(T).Name + " ingredients and station");
        return recipe;
    }

    private static System.Collections.Generic.HashSet<int> GetIngredients(Recipe recipe) =>
        RecipeGroup.recipeGroups[recipe.acceptedGroups.Single()].ValidItems;

    private void VerifyJump(CombatArena arena)
    {
        Player player = arena.Player;
        Main.netMode = NetmodeID.SinglePlayer;
        Main.myPlayer = player.whoAmI;
        var step = player.GetModPlayer<SwallowStepPlayer>();
        var jump = ModContent.GetInstance<SwallowTripleJump>();
        Equip<SwallowStepCharm>(player);
        Require(!player.GetJumpState(jump).Enabled, "previous tier keeps its existing jumps");
        Equip<MoondragonCharm>(player);
        ModContent.GetInstance<SwallowStepCharm>().UpdateAccessory(player, false);
        Require(step.Tier == SwallowStepTier.Moon && step.ParryCooldownReductionTicks == 15, "highest tier wins on mixed equipment");

        player.GetJumpState(ExtraJump.CloudInABottle).Enable();
        player.RefreshExtraJumps();
        player.rocketTime = 8;
        player.wingTime = 26;
        player.controlJump = true;
        player.velocity.Y = 2;
        ExtraJumpLoader.ProcessJumps(player);
        Require(player.GetJumpState(ExtraJump.CloudInABottle).Active && player.GetJumpState(jump).Available
            && !arena.Attacks<SwallowJumpFlare>().Any(), "native bottle jump is consumed first");

        for (int expected = 1; expected <= 2; expected++)
        {
            player.StopExtraJumpInProgress();
            player.velocity.Y = 2;
            ExtraJumpLoader.ProcessJumps(player);
            Require(player.GetJumpState(jump).Active && player.velocity.Y < 0
                && player.GetJumpState(jump).Available == (expected == 1)
                && arena.Attacks<SwallowJumpFlare>().Count() == expected, "extra jump " + expected);
        }
        Require(!player.AnyExtraJumpUsable() && player.wingTime == 26 && player.rocketTime == 8,
            "spent jump cannot chain indefinitely or consume wings or boots");
        player.RefreshExtraJumps();
        Require(player.GetJumpState(jump).Available && player.GetJumpState(ExtraJump.CloudInABottle).Available,
            "native ground refresh restores both jump sources");
        Main.netMode = NetmodeID.Server;
        Main.myPlayer = Main.maxPlayers;
        Mod.Logger.Info("ADVANCED_SWALLOW_STEP_CHECK PASS native bottle priority, two additional jumps, refresh and retained flight resources");
    }

    private void VerifyAirDash(CombatArena arena)
    {
        Player player = arena.Ally;
        Player other = arena.Outsider;
        Equip<WindridingCharm>(player);
        var step = player.GetModPlayer<SwallowStepPlayer>();
        var jingyuan = player.GetModPlayer<JingyuanPlayer>();
        jingyuan.AcceptProfile(0, 40);
        player.Center = CombatArena.Origin + new Vector2(0, -80);
        step.QueueServerIntent(1, 1);
        step.PreUpdateMovement();
        Require(player.velocity.X == 12f, "server accepted first airborne dash");
        FinishDash(step);

        NPC boss = arena.Enemy(0, new Vector2(0, -80));
        var posture = new BossPosture(Main.GameUpdateCount);
        PostureAttack red = posture.BeginAttack(1, PostureCue.Red, Main.GameUpdateCount + 11, 40);
        ulong encounter = BossPostureSystem.Register(boss, posture, p => p == player, _ => red);
        try
        {
            Require(BossPostureSystem.ResolvePress(other, encounter, red.Id) == PosturePressResult.Stale
                && !arena.Attacks<SwallowStepEcho>().Any(echo => echo.Projectile.ai[0] == SwallowStepEcho.Refresh),
                "another player cannot claim the reset");
            Require(BossPostureSystem.ResolvePress(player, encounter, red.Id) == PosturePressResult.Parried
                && posture.Qi == 60 && jingyuan.Current == 60, "confirmed red strike uses the shared parry and Jingyuan paths");
            Projectile refresh = arena.Attacks<SwallowStepEcho>().Single(
                echo => echo.Projectile.ai[0] == SwallowStepEcho.Refresh).Projectile;
            Require(refresh.owner == Main.maxPlayers && refresh.ai[1] == player.whoAmI + 1 && refresh.ai[2] == 1,
                "server refresh is bound to the actor and their accepted dash");
            step.QueueServerIntent(1, 1);
            step.PreUpdateMovement();
            Require(player.velocity.X == 0f, "replaying the last dash cannot consume the new charge");
            Equip<MoondragonCharm>(player);
            step.QueueServerIntent(-1, 2);
            step.PreUpdateMovement();
            Require(player.velocity.X == -12f, "fresh intent consumes the reset without landing");

            var source = PlayerDeathReason.ByNPC(boss.whoAmI);
            int cooldown = ImmunityCooldownID.Bosses;
            player.hurtCooldowns[cooldown] = 5;
            player.Hurt(source, 40, 0, quiet: true, cooldownCounter: cooldown);
            Require(jingyuan.Current == 60, "an existing immunity window cannot earn dodge credit");
            player.hurtCooldowns[cooldown] = 0;
            double damage = player.Hurt(source, 40, 0, quiet: true, cooldownCounter: cooldown);
            Require(damage == 0d && jingyuan.Current == 68, "server Hurt is dodged and earns eight Jingyuan");
            player.Hurt(source, 40, 0, quiet: true, cooldownCounter: cooldown);
            Require(jingyuan.Current == 68, "repeated hits during one dash only earn one reward");
            FinishDash(step);
            Require(player.Hurt(source, 40, 0, quiet: true, cooldownCounter: cooldown) > 0
                && jingyuan.Current == 68, "outside the dash protection window damage applies");
        }
        finally
        {
            BossPostureSystem.Unregister(boss, encounter);
        }
        Mod.Logger.Info("ADVANCED_SWALLOW_STEP_CHECK PASS server parry reset, replay rejection, owner isolation and once-per-dash Jingyuan");
    }

    private void VerifyClientRefresh(CombatArena arena)
    {
        Player player = arena.Player;
        player.Center = CombatArena.Origin + new Vector2(0, -70);
        Equip<WindridingCharm>(player);
        var step = player.GetModPlayer<SwallowStepPlayer>();
        step.OnEnterWorld();
        var originalSocket = Netplay.Connection.Socket;
        ISocket socket = new TcpSocket();
        Netplay.Connection.Socket = socket;
        Main.netMode = NetmodeID.MultiplayerClient;
        Main.myPlayer = player.whoAmI;
        try
        {
            PressDash(step);
            DeliverEcho(player, 1, 1);
            step.PreUpdateMovement();
            Require(player.velocity.X == 12f, $"original dash accepted by client endpoint ({player.velocity.X}, facing {player.direction})");
            FinishDash(step);
            DeliverEcho(player, SwallowStepEcho.Refresh, 2);
            PressDash(step);
            DeliverEcho(player, 1, 2);
            step.PreUpdateMovement();
            Require(player.velocity.X == 0f, "mismatched refresh cannot rearm a spent dash");
            DeliverEcho(player, SwallowStepEcho.Refresh, 1);
            PressDash(step);
            DeliverEcho(player, -1, 2);
            step.PreUpdateMovement();
            Require(player.velocity.X == -12f, "matched refresh allows the next confirmed dash");
            FinishDash(step);
            DeliverEcho(player, SwallowStepEcho.Refresh, 1);
            PressDash(step);
            DeliverEcho(player, 1, 3);
            step.PreUpdateMovement();
            Require(player.velocity.X == 0f, "old refresh cannot apply to a newer dash");
        }
        finally
        {
            Main.netMode = NetmodeID.Server;
            Main.myPlayer = Main.maxPlayers;
            Netplay.Connection.Socket = originalSocket;
            socket.Close();
        }
        Mod.Logger.Info("ADVANCED_SWALLOW_STEP_CHECK PASS simulated receiving client applies a refresh only to its matching dash");
    }

    private static void DeliverEcho(Player player, int action, ushort request)
    {
        int index = Projectile.NewProjectile(player.GetSource_Misc("SwallowStepVerification"), player.Center,
            Vector2.Zero, ModContent.ProjectileType<SwallowStepEcho>(), 0, 0f, Main.maxPlayers);
        Require((uint)index < Main.maxProjectiles, "echo created for client simulation");
        Projectile projectile = Main.projectile[index];
        projectile.ai[0] = action;
        projectile.ai[1] = player.whoAmI + 1;
        projectile.ai[2] = request;
        projectile.ModProjectile.AI();
        projectile.active = false;
    }

    private static void PressDash(SwallowStepPlayer step)
    {
        var pressed = PlayerInput.Triggers.JustPressed.KeyStatus;
        const string key = "DrunkenTwinForms/SwallowStep";
        bool existed = pressed.TryGetValue(key, out bool previous);
        try
        {
            pressed[key] = true;
            step.ProcessTriggers(PlayerInput.Triggers.Current);
            step.PreUpdateMovement();
        }
        finally
        {
            if (existed)
                pressed[key] = previous;
            else
                pressed.Remove(key);
        }
    }

    private void VerifyLanding(CombatArena arena)
    {
        Player player = arena.Outsider;
        var step = player.GetModPlayer<SwallowStepPlayer>();
        var heavy = player.GetModPlayer<HeavyLandingPlayer>();
        var jingyuan = player.GetModPlayer<JingyuanPlayer>();
        Equip<MoondragonCharm>(player);
        jingyuan.AcceptProfile(0, 44);
        var boss = arena.Enemy(0, new Vector2(43, -18));
        var segment = arena.Enemy(1, new Vector2(50, -23));
        segment.realLife = boss.whoAmI;
        var enemy = arena.Enemy(2, new Vector2(-52, -19));
        var distant = arena.Enemy(3, new Vector2(-150, -19));
        var posture = new BossPosture(Main.GameUpdateCount);
        ulong encounter = BossPostureSystem.Register(boss, posture, p => p == player, _ => null);
        try
        {
            var platform = Main.tile[160, 80];
            platform.HasTile = true;
            platform.TileType = TileID.Platforms;
            player.Center = CombatArena.Origin + new Vector2(7f, -52f);
            Main.netMode = NetmodeID.SinglePlayer;
            Main.myPlayer = player.whoAmI;
            TapDown(player, heavy);
            TapDown(player, heavy);
            Require(heavy.SlamActive && heavy.SlamCooldownTicks > 0, "double Down starts Mighty Landing cooldown");

            Main.netMode = NetmodeID.Server;
            Main.myPlayer = Main.maxPlayers;
            step.QueueServerIntent(1, 1);
            step.PreUpdateMovement();
            Require(player.velocity.X == 0, "a simultaneous dash cannot cancel the active slam");
            for (int i = 0; heavy.SlamActive && i < 8; i++)
            {
                heavy.PreUpdateMovement();
                Vector2 allowed = Collision.TileCollision(player.position, player.velocity,
                    player.width, player.height, fallThrough: false);
                player.position += allowed;
                if (allowed.Y != player.velocity.Y)
                    player.velocity.Y = 0;
                heavy.PostUpdate();
            }
            int guard = ModContent.BuffType<MightyLandingGuard>();
            int index = player.FindBuffIndex(guard);
            Require(!heavy.SlamActive && player.noFallDmg && index >= 0
                && player.buffTime[index] == MightyLandingGuard.Duration,
                "actual platform landing ends slam and applies its 90-tick guard");
            player.endurance = 0f;
            ModContent.GetInstance<MightyLandingGuard>().Update(player, ref index);
            Require(player.endurance == .25f && Main.buffNoSave[guard], "guard grants 25% reduction and never enters saves");
            arena.Tick(3);
            Require(jingyuan.Current == 44 && posture.Qi == 100, "windup does not damage or restore resources");
            arena.Tick(1);
            Require(boss.life < CombatArena.EnemyLife && enemy.life < CombatArena.EnemyLife
                && distant.life == CombatArena.EnemyLife && jingyuan.Current == 56
                && posture.Qi == 65,
                "one landing hits nearby enemies, deducts 35 Qi once across boss parts and earns one 12-point credit");
            int bossLife = boss.life;
            arena.Tick(7);
            Require(jingyuan.Current == 56 && boss.life == bossLife
                && arena.Attacks<HeavyLandingImpact>().Count() == 1, "one projectile resolves exactly once");
            TapDown(player, heavy);
            TapDown(player, heavy);
            Require(!heavy.SlamActive && heavy.SlamCooldownTicks > 0, "repeat input cannot bypass landing cooldown");

            // A late hit can restore a spent dash even after the move is over.
            player.Center = CombatArena.Origin + new Vector2(0, -65);
            step.QueueServerIntent(1, 2);
            step.PreUpdateMovement();
            FinishDash(step);
            Require(posture.TryApplyPressure(30), "boss starts the next impact at 35 Qi");
            int followup = Projectile.NewProjectile(player.GetSource_Misc("MightyLandingVerification"),
                CombatArena.Origin + new Vector2(0, -18), Vector2.Zero, ModContent.ProjectileType<HeavyLandingImpact>(),
                30, 0f, Main.maxPlayers, player.whoAmI, 0f, (float)SwallowStepTier.Moon);
            Require((uint)followup < Main.maxProjectiles, "second landing attack created");
            arena.Tick(4);
            Require(posture.Phase == BossPosturePhase.Exhausted && posture.ExecutionWindow.HasValue
                && arena.Attacks<SwallowStepEcho>().Any(echo => echo.Projectile.ai[0] == SwallowStepEcho.Refresh
                    && echo.Projectile.ai[2] == 2), "landing breaks remaining Qi and publishes a dash reset");
        }
        finally
        {
            BossPostureSystem.Unregister(boss, encounter);
        }
        Mod.Logger.Info("ADVANCED_SWALLOW_STEP_CHECK PASS platform landing, guard, cooldown, root-deduped posture break, radius and landing reward");
    }

    private static void Equip<T>(Player player) where T : ModItem
    {
        player.GetModPlayer<HeavyLandingPlayer>().ResetEffects();
        player.GetModPlayer<SwallowStepPlayer>().ResetEffects();
        ModContent.GetInstance<T>().UpdateAccessory(player, false);
    }

    private static void TapDown(Player player, HeavyLandingPlayer heavy)
    {
        player.controlDown = true;
        heavy.PreUpdateMovement();
        player.controlDown = false;
        heavy.PreUpdateMovement();
    }

    private static void FinishDash(SwallowStepPlayer step)
    {
        for (int i = 0; i < 10; i++)
        {
            step.PostUpdate();
            step.PreUpdateMovement();
        }
    }

    private static void Require(bool value, string message)
    {
        if (!value)
            throw new InvalidOperationException("ADVANCED_SWALLOW_STEP_CHECK FAIL " + message);
    }
}
