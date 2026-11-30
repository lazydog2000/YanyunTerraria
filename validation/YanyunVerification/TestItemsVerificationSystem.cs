using System;
using System.Linq;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using GameMod = DrunkenTwinForms.DrunkenTwinForms;

namespace YanyunVerification;

public sealed class TestItemsVerificationSystem : ModSystem
{
    private const string KeyName = "DrunkenTwinForms/TestItems";

    public override void OnWorldLoad()
    {
        var game = ModContent.GetInstance<GameMod>();
        var expected = CombatArena.WeaponTypes.Select(type => game.Find<ModItem>(type.Name).Type).ToHashSet();
        expected.Add(ModContent.ItemType<DustCodex>());
        expected.Add(ModContent.ItemType<ThousandJinCharm>());
        Require(expected.Count == 25, "twenty-three distinct weapons, one journal, and one Thousand Jin charm");

        var before = Main.item.Select(item => item.active).ToArray();
        var pressed = PlayerInput.Triggers.JustPressed.KeyStatus;
        var held = PlayerInput.Triggers.Current.KeyStatus;
        bool hadPressed = pressed.TryGetValue(KeyName, out bool previousPress);
        bool hadHeld = held.TryGetValue(KeyName, out bool previousHold);
        int mode = Main.netMode;
        int owner = Main.myPlayer;
        var previousPlayer = Main.player[0];

        var tester = new Player { whoAmI = 0, active = true, statLife = 100, statLifeMax2 = 100 };
        tester.Center = new Vector2(160 * 16f, 80 * 16f);
        tester.inventory[0].SetDefaults(ItemID.Wood);
        tester.inventory[0].stack = 17;
        Main.player[0] = tester;
        var handler = tester.GetModPlayer<TestItemsPlayer>();
        try
        {
            Main.myPlayer = 0;
            pressed[KeyName] = true;
            held[KeyName] = true;

            Main.netMode = NetmodeID.Server;
            handler.ProcessTriggers(PlayerInput.Triggers.Current);
            Require(NewDrops(before).Length == 0, "a server does not execute the local test hotkey");

            Main.netMode = NetmodeID.SinglePlayer;
            Main.myPlayer = 1;
            handler.ProcessTriggers(PlayerInput.Triggers.Current);
            Require(NewDrops(before).Length == 0, "another player's triggers do not spawn the local test set");
            Main.myPlayer = 0;
            tester.dead = true;
            handler.ProcessTriggers(PlayerInput.Triggers.Current);
            Require(NewDrops(before).Length == 0, "a dead player cannot spawn the test set");

            tester.dead = false;
            handler.ProcessTriggers(PlayerInput.Triggers.Current);
            Item[] drops = NewDrops(before);
            Require(drops.Length == expected.Count && expected.SetEquals(drops.Select(item => item.type))
                && drops.All(item => item.stack == 1), "one copy of each of the twenty-three weapons, one journal, and one Thousand Jin charm");
            Require(tester.inventory[0].type == ItemID.Wood && tester.inventory[0].stack == 17,
                "the existing inventory was preserved");

            pressed[KeyName] = false;
            handler.ProcessTriggers(PlayerInput.Triggers.Current);
            Require(NewDrops(before).Length == drops.Length, "holding the key does not grant duplicates");

            Mod.Logger.Info($"TEST_ITEMS_CHECK ALL PASSED ({drops.Length} native item drops)");
        }
        finally
        {
            for (int index = 0; index < before.Length; index++)
                if (!before[index] && Main.item[index].active)
                    Main.item[index].TurnToAir();
            if (hadPressed) pressed[KeyName] = previousPress;
            else pressed.Remove(KeyName);
            if (hadHeld) held[KeyName] = previousHold;
            else held.Remove(KeyName);
            Main.player[0] = previousPlayer;
            Main.myPlayer = owner;
            Main.netMode = mode;
        }
    }

    private static Item[] NewDrops(bool[] before) =>
        Main.item.Where((item, index) => item.active && !before[index]).ToArray();

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException($"TEST_ITEMS_CHECK FAIL {message}");
    }
}
