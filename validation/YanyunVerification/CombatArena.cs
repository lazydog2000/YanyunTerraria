using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using GameMod = DrunkenTwinForms.DrunkenTwinForms;

namespace YanyunVerification;

internal sealed class CombatArena : IDisposable
{
    internal static readonly Type[] WeaponTypes =
    {
        typeof(KilnKnuckles), typeof(CrescentPair), typeof(SpringUmbrella), typeof(CloudRopeDart),
        typeof(LinFan), typeof(LinUmbrella), typeof(YuFan), typeof(YuUmbrella),
        typeof(YiFan), typeof(YiDrum), typeof(HongSword), typeof(HongSpear),
        typeof(YingSword), typeof(YingSpear), typeof(TingSpear), typeof(WeiGreatblade), typeof(WeiSpear),
        typeof(JunSabre), typeof(JunGreatblade), typeof(FengBlades), typeof(FengDart), typeof(YuanGauntlets), typeof(YuanDart)
    };

    internal static readonly Vector2 Origin = new(160 * 16, 80 * 16);
    internal static readonly Vector2 Right = Vector2.UnitX;
    internal const int EnemyLife = 10000;

    private static readonly FieldInfo Clock = typeof(Main).GetFields(BindingFlags.Static | BindingFlags.Instance |
        BindingFlags.NonPublic | BindingFlags.Public).FirstOrDefault(field =>
        field.Name.TrimStart('_').Equals("gameUpdateCount", StringComparison.OrdinalIgnoreCase));

    private readonly int oldMode = Main.netMode;
    private readonly int oldOwner = Main.myPlayer;
    private readonly Player[] oldPlayers = Main.player.Take(3).ToArray();
    private readonly NPC[] oldEnemies = Main.npc.Take(16).ToArray();
    private readonly Projectile[] oldProjectiles = Main.projectile.Where(projectile => projectile.active).ToArray();
    private readonly List<Projectile> hostileProjectiles = new();
    private readonly Vector2 oldScreenPosition = Main.screenPosition;
    private readonly int oldMouseX = Main.mouseX;
    private readonly int oldMouseY = Main.mouseY;
    private readonly bool oldHardMode = Main.hardMode;
    private readonly bool oldEvilBoss = NPC.downedBoss2;
    private readonly bool oldDungeon = NPC.downedBoss3;
    private readonly bool oldMech1 = NPC.downedMechBoss1;
    private readonly bool oldMech2 = NPC.downedMechBoss2;
    private readonly bool oldMech3 = NPC.downedMechBoss3;
    private readonly bool oldPlantera = NPC.downedPlantBoss;
    private readonly bool oldGolem = NPC.downedGolemBoss;
    private readonly bool oldMoon = NPC.downedMoonlord;
    private readonly object clockHost = Clock?.IsStatic == false ? Main.instance : null;
    private readonly object originalClock;

    internal Player Player { get; }
    internal Player Ally { get; }
    internal Player Outsider { get; }
    internal MartialCombatPlayer Combat => Player.GetModPlayer<MartialCombatPlayer>();

    internal CombatArena()
    {
        originalClock = Clock?.GetValue(clockHost);
        Main.netMode = NetmodeID.Server;
        Main.myPlayer = Main.maxPlayers;
        ClearArenaTiles();
        Player = CreatePlayer(0, 1);
        Ally = CreatePlayer(1, 1);
        Outsider = CreatePlayer(2, 2);
        Reset();
    }

    private static Player CreatePlayer(int index, int team)
    {
        var player = new Player { whoAmI = index, active = true, team = team, direction = 1, gravDir = 1f,
            statLife = 400, statLifeMax = 400, statLifeMax2 = 400 };
        Main.player[index] = player;
        return player;
    }

    internal void Reset(int stage = 0)
    {
        ClearAttacks();
        ClearHostileProjectiles();
        ClearArenaTiles();
        SetStage(stage);
        for (int i = 0; i < oldEnemies.Length; i++)
            Main.npc[i] = new NPC { whoAmI = i };

        foreach (Player player in new[] { Player, Ally, Outsider })
        {
            player.Center = Origin;
            player.direction = 1;
            player.velocity = Vector2.Zero;
            player.statLife = player.statLifeMax2 = 400;
            player.dead = player.ghost = player.noItems = false;
            player.statMana = player.statManaMax2 = 200;
            player.hostile = false;
            player.immune = false;
            player.immuneTime = 0;
            player.controlUseItem = player.controlUseTile = false;
            player.controlLeft = player.controlRight = player.controlUp = player.controlDown = player.controlJump = false;
            Array.Clear(player.buffType);
            Array.Clear(player.buffTime);
            player.releaseUseItem = true;
            player.itemTime = player.itemAnimation = player.altFunctionUse = 0;
            player.selectedItem = 0;
            player.GetModPlayer<MartialCombatPlayer>().OnEnterWorld();
            player.GetModPlayer<YuUmbrellaPlayer>().OnEnterWorld();
            player.GetModPlayer<YiCombatPlayer>().OnEnterWorld();
            player.GetModPlayer<PairedCombatPlayer>().OnEnterWorld();
        }

        Ally.Center += new Vector2(100, 0);
        Outsider.Center += new Vector2(100, 20);
    }

    private static void ClearArenaTiles()
    {
        for (int x = 124; x <= 235; x++)
            for (int y = 50; y <= 110; y++)
                Main.tile[x, y].ClearEverything();
    }

    internal static void SetStage(int tier)
    {
        NPC.downedBoss2 = tier >= 1;
        NPC.downedBoss3 = tier >= 2;
        Main.hardMode = tier >= 3;
        NPC.downedMechBoss1 = tier >= 4;
        NPC.downedMechBoss2 = NPC.downedMechBoss3 = tier >= 5;
        NPC.downedPlantBoss = tier >= 6;
        NPC.downedGolemBoss = tier >= 7;
        NPC.downedMoonlord = tier >= 8;
    }

    internal static Item Equip<T>(Player player, int slot = 0, int tier = 0) where T : MartialWeapon
    {
        player.selectedItem = slot;
        return PutWeapon<T>(player, slot, tier);
    }

    internal static Item PutWeapon<T>(Player player, int slot, int tier = 0) where T : MartialWeapon
    {
        var item = new Item(ModContent.ItemType<T>());
        item.GetGlobalItem<DustTempering>().LoadData(item, new TagCompound { ["forgeTier"] = tier });
        player.inventory[slot] = item;
        return item;
    }

    internal NPC Enemy(int index, Vector2 offset, int type = NPCID.BlueSlime)
    {
        var enemy = new NPC();
        enemy.SetDefaults(type);
        enemy.whoAmI = index;
        enemy.active = true;
        enemy.lifeMax = enemy.life = EnemyLife;
        enemy.defense = 0;
        enemy.noGravity = true;
        enemy.Center = Origin + offset;
        enemy.velocity = Vector2.Zero;
        Main.npc[index] = enemy;
        return enemy;
    }

    internal Projectile HostileProjectile(int type, Vector2 position, Vector2 velocity)
    {
        int index = Projectile.NewProjectile(Player.GetSource_Misc("YanyunVerificationHostileProjectile"),
            position, velocity, type, 40, 1f, Main.maxPlayers);
        if ((uint)index >= Main.maxProjectiles)
            throw new InvalidOperationException("Could not create a verification projectile.");

        Projectile projectile = Main.projectile[index];
        projectile.hostile = true;
        projectile.friendly = false;
        projectile.damage = 40;
        projectile.tileCollide = false;
        hostileProjectiles.Add(projectile);
        return projectile;
    }

    internal static void Wall(int x, bool active)
    {
        for (int y = 72; y <= 87; y++)
        {
            var tile = Main.tile[x, y];
            tile.ClearEverything();
            if (active)
            {
                tile.HasTile = true;
                tile.TileType = TileID.Stone;
            }
        }
    }

    internal IEnumerable<Projectile> Attacks() => Main.projectile.Where(projectile => projectile.active
        && projectile.ModProjectile is { } modProjectile && modProjectile.Mod is GameMod && !oldProjectiles.Contains(projectile));

    internal IEnumerable<T> Attacks<T>() where T : ModProjectile => Attacks().Select(projectile => projectile.ModProjectile).OfType<T>();

    private void ClearAttacks()
    {
        foreach (Projectile projectile in Attacks().ToArray())
            projectile.Kill();
    }

    private void ClearHostileProjectiles()
    {
        foreach (Projectile projectile in hostileProjectiles)
            if (projectile.active)
                projectile.Kill();
        hostileProjectiles.Clear();
    }

    internal void Tick(int count = 1, bool simulatePlayerMovement = false)
    {
        for (int tick = 0; tick < count; tick++)
        {
            if (Clock != null)
                Clock.SetValue(clockHost, Convert.ChangeType(Convert.ToUInt64(Clock.GetValue(clockHost)) + 1, Clock.FieldType));

            foreach (Player player in new[] { Player, Ally, Outsider })
            {
                player.GetModPlayer<MartialCombatPlayer>().PreUpdate();
                player.GetModPlayer<YuUmbrellaPlayer>().PreUpdate();
                player.GetModPlayer<YiCombatPlayer>().PreUpdate();
                player.GetModPlayer<PairedCombatPlayer>().PreUpdate();
                if (player.itemTime > 0) player.itemTime--;
                if (player.itemAnimation > 0) player.itemAnimation--;
            }

            foreach (Projectile projectile in Attacks().ToArray())
                projectile.Update(projectile.whoAmI);

            if (simulatePlayerMovement)
                foreach (Player player in new[] { Player, Ally, Outsider })
                {
                    player.GetModPlayer<YiCombatPlayer>().PreUpdateMovement();
                    player.position += Collision.TileCollision(player.position, player.velocity,
                        player.width, player.height, fallThrough: true, gravDir: (int)player.gravDir);
                }

            foreach (NPC enemy in Main.npc.Take(oldEnemies.Length).Where(enemy => enemy.active))
                for (int i = 0; i < oldPlayers.Length; i++)
                    if (enemy.immune[i] > 0)
                        enemy.immune[i]--;
        }
    }

    internal int WaitFor(Func<bool> condition, int limit, bool simulatePlayerMovement = false)
    {
        int ticks = 0;
        while (!condition() && ticks < limit)
        {
            Tick(simulatePlayerMovement: simulatePlayerMovement);
            ticks++;
        }
        return condition() ? ticks : -1;
    }

    internal void Aim(Vector2 direction)
    {
        Main.screenPosition = Player.MountedCenter - new Vector2(200, 200);
        Main.mouseX = (int)(200 + direction.X);
        Main.mouseY = (int)(200 + direction.Y);
    }

    internal void UseItem(bool justPressed = true, bool releaseAfter = true)
    {
        int mode = Main.netMode;
        int owner = Main.myPlayer;
        bool mouseLeft = Main.mouseLeft;
        bool mouseLeftRelease = Main.mouseLeftRelease;
        var pressed = PlayerInput.Triggers.JustPressed.KeyStatus;
        var held = PlayerInput.Triggers.Current.KeyStatus;
        const string binding = "MouseLeft";
        bool hadPress = pressed.TryGetValue(binding, out bool previousPress);
        bool hadHold = held.TryGetValue(binding, out bool previousHold);
        try
        {
            Main.netMode = NetmodeID.SinglePlayer;
            Main.myPlayer = Player.whoAmI;
            Main.mouseLeft = true;
            Main.mouseLeftRelease = justPressed;
            pressed[binding] = justPressed;
            held[binding] = true;
            Player.controlUseItem = true;
            Player.releaseUseItem = justPressed;
            Player.ItemCheck();
        }
        catch (NullReferenceException error) when (Main.dedServ && error.TargetSite?.Name == "ItemCheck_PlayInstruments")
        {
            // The dedicated server has no instrument input. ItemCheck runs the weapon use before reaching it.
        }
        finally
        {
            if (releaseAfter)
                ReleasePrimary();
            if (hadPress) pressed[binding] = previousPress;
            else pressed.Remove(binding);
            if (hadHold) held[binding] = previousHold;
            else held.Remove(binding);
            Main.mouseLeft = mouseLeft;
            Main.mouseLeftRelease = mouseLeftRelease;
            Main.myPlayer = owner;
            Main.netMode = mode;
        }
    }

    internal void ReleasePrimary()
    {
        int mode = Main.netMode;
        int owner = Main.myPlayer;
        try
        {
            Main.netMode = NetmodeID.SinglePlayer;
            Main.myPlayer = Player.whoAmI;
            Player.controlUseItem = false;
            Combat.PreItemCheck();
        }
        finally
        {
            Main.myPlayer = owner;
            Main.netMode = mode;
        }
    }

    internal void Press(string key, bool justPressed = true)
    {
        string id = $"DrunkenTwinForms/{key}";
        var pressed = PlayerInput.Triggers.JustPressed.KeyStatus;
        var held = PlayerInput.Triggers.Current.KeyStatus;
        string[] bindings = { "DrunkenTwinForms/Parry", "DrunkenTwinForms/Martial", "DrunkenTwinForms/Special" };
        var previousPresses = bindings.Where(pressed.ContainsKey).ToDictionary(binding => binding, binding => pressed[binding]);
        bool hadHeld = held.TryGetValue(id, out bool previousHold);
        try
        {
            // Dedicated servers lack the client input initialization that registers off-key entries.
            foreach (string binding in bindings)
                pressed[binding] = binding == id && justPressed;
            held[id] = true;
            Combat.ProcessTriggers(PlayerInput.Triggers.Current);
        }
        finally
        {
            foreach (string binding in bindings)
            {
                if (previousPresses.TryGetValue(binding, out bool value)) pressed[binding] = value;
                else pressed.Remove(binding);
            }
            if (hadHeld) held[id] = previousHold;
            else held.Remove(id);
        }
    }

    public void Dispose()
    {
        ClearAttacks();
        ClearHostileProjectiles();
        Array.Copy(oldPlayers, Main.player, oldPlayers.Length);
        Array.Copy(oldEnemies, Main.npc, oldEnemies.Length);
        if (Clock != null)
            Clock.SetValue(clockHost, originalClock);
        Main.screenPosition = oldScreenPosition;
        Main.mouseX = oldMouseX;
        Main.mouseY = oldMouseY;
        Main.hardMode = oldHardMode;
        NPC.downedBoss2 = oldEvilBoss;
        NPC.downedBoss3 = oldDungeon;
        NPC.downedMechBoss1 = oldMech1;
        NPC.downedMechBoss2 = oldMech2;
        NPC.downedMechBoss3 = oldMech3;
        NPC.downedPlantBoss = oldPlantera;
        NPC.downedGolemBoss = oldGolem;
        NPC.downedMoonlord = oldMoon;
        Main.myPlayer = oldOwner;
        Main.netMode = oldMode;
    }
}
