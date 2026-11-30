#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace YanyunVerification;

public sealed class JingyuanVerificationSystem : ModSystem
{
    private const BindingFlags InternalStatic = BindingFlags.NonPublic | BindingFlags.Static;
    private static readonly Type Protocol = typeof(JingyuanPlayer).Assembly.GetType(
        "DrunkenTwinForms.Common.Growth.JingyuanProtocol", throwOnError: true)!;
    private static readonly MethodInfo ReadRequest = Protocol.GetMethod("ReadRequest", InternalStatic)!;
    private static readonly MethodInfo ReadSnapshot = Protocol.GetMethod("ReadSnapshot", InternalStatic)!;

    public override void PostAddRecipes()
    {
        var recipes = Main.recipe.Take(Recipe.numRecipes).ToArray();
        CheckRecipe<JuyuanDraught>(Condition.DownedEowOrBoc, (ItemID.GlowingMushroom, 10),
            (ItemID.FallenStar, 5), (ItemID.HellstoneBar, 4), (ItemID.DemoniteBar, 4));
        CheckRecipe<JuyuanDraught>(Condition.DownedEowOrBoc, (ItemID.GlowingMushroom, 10),
            (ItemID.FallenStar, 5), (ItemID.HellstoneBar, 4), (ItemID.CrimtaneBar, 4));
        CheckRecipe<NingshenDraught>(Condition.Hardmode, (ItemID.CrystalShard, 10),
            (ItemID.SoulofLight, 6), (ItemID.SoulofNight, 6), (ItemID.SoulofFlight, 6));
        Mod.Logger.Info("JINGYUAN_CHECK PASS three native potion recipes, materials, progression and station");

        void CheckRecipe<T>(Condition gate, params (int Type, int Count)[] materials) where T : ModItem =>
            Require(recipes.Any(recipe => recipe.createItem.type == ModContent.ItemType<T>()
                && recipe.requiredTile.Contains(TileID.Bottles) && recipe.Conditions.Contains(gate)
                && recipe.requiredItem.Count == materials.Length && materials.All(material =>
                    recipe.requiredItem.Any(item => item.type == material.Type && item.stack == material.Count))),
                $"recipe for {typeof(T).Name} with {materials[^1].Type}");
    }

    public override void OnWorldLoad()
    {
        if (!Main.dedServ || Main.netMode != NetmodeID.Server)
            return;

        using var arena = new CombatArena();
        var player = arena.Player;
        var state = player.GetModPlayer<JingyuanPlayer>();
        var ally = arena.Ally.GetModPlayer<JingyuanPlayer>();
        state.LoadData(new TagCompound { ["legacyNotes"] = 8 });
        Require(state.Current == 100 && state.Capacity == 100 && !state.TrySpend(1), "old save and server gate");
        Require(Request("Profile", 0) == null && Request("Profile", 0, 101) == null
            && Request("Profile", 3, 100) == null && Request("Profile", 0, 100, 0) == null
            && Request("Drink", 10, 1) == null && Request("Drink", 0, 0) == null
            && Snapshot(1, 130) == null, "reject truncated, extended, and out-of-range payloads");
        Request("Profile", 0, 100)!(player);
        Request("Profile", 0, 100)!(arena.Ally);
        Require(state.TrySpend(40) && state.Current == 60 && ally.Current == 100
            && !state.TrySpend(61) && !state.TrySpend(0), "atomic spend and separate characters");
        arena.Tick(120);
        Request("Profile", 2, 140)!(player);
        Require(state.Capacity == 100 && state.Current == 60, "profile is immutable after join");

        arena.Reset(0);
        int first = ModContent.ItemType<JuyuanDraught>();
        int second = ModContent.ItemType<NingshenDraught>();
        player.selectedItem = 0;
        player.inventory[0].SetDefaults(first);
        player.inventory[0].stack = 2;
        Request("Drink", 0, 1)!(player);
        Require(state.Capacity == 100 && player.inventory[0].stack == 2, "first draught gated by evil boss");
        arena.Reset(3);
        player.selectedItem = 0;
        player.inventory[0].SetDefaults(second);
        Request("Drink", 0, 2)!(player);
        Require(state.Capacity == 100 && !player.inventory[0].IsAir, "second draught requires the first");
        player.inventory[0].SetDefaults(first);
        player.inventory[0].stack = 2;
        Request("Drink", 1, 1)!(player);
        Request("Drink", 0, 2)!(player);
        Require(state.Current == 60 && player.inventory[0].stack == 2, "selected slot and draught type");
        Request("Drink", 0, 1)!(player);
        Request("Drink", 0, 1)!(player);
        Require(state.Current == 80 && state.Capacity == 120 && player.inventory[0].stack == 1, "once, exactly one item");
        CombatArena.SetStage(2);
        player.inventory[0].SetDefaults(second);
        Request("Drink", 0, 2)!(player);
        Require(state.Capacity == 120 && !player.inventory[0].IsAir, "second draught requires Hardmode");
        CombatArena.SetStage(3);
        Mod.Logger.Info("JINGYUAN_CHECK PASS authority, profile bounds, progression, inventory and replay rejection");

        var enemy = arena.Enemy(0, new Vector2(40, 0));
        var dummy = arena.Enemy(1, new Vector2(80, 0), NPCID.TargetDummy);
        bool hit = false;
        Require(state.RewardPrimaryHit(enemy, 0, ref hit) == 0
            && state.RewardPrimaryHit(dummy, 100, ref hit) == 0, "no credit for misses or dummies");
        Require(state.RewardPrimaryHit(enemy, 10, ref hit) == 4
            && state.RewardPrimaryHit(enemy, 10, ref hit) == 0, "one credit across multiple contacts");
        player.statLife = 250;
        bool heal = false;
        Require(state.RewardHealing(250, ref heal) == 0 && state.RewardHealing(240, ref heal) == 8
            && state.RewardHealing(240, ref heal) == 0, "actual restored life and one credit per heal");

        var posture = new BossPosture(100);
        var gold = posture.BeginAttack(1, PostureCue.Gold, 112, 0);
        Require(state.RewardPerfectParry(gold) == 0, "gold cannot credit a perfect parry");
        var beforeUpgrade = posture.BeginAttack(2, PostureCue.Red, 112, 10);
        Require(state.RewardPerfectParry(beforeUpgrade) == 0 && posture.AdvanceTo(101)
            && posture.TryPerfectParry(beforeUpgrade, player.whoAmI), "red needs a committed mark");
        Require(state.RewardPerfectParry(beforeUpgrade) == 20 && state.RewardPerfectParry(beforeUpgrade) == 0
            && ally.RewardPerfectParry(beforeUpgrade) == 0, "unupgraded parry and owner deduplication");

        player.inventory[0].SetDefaults(second);
        Request("Drink", 0, 2)!(player);
        Require(state.Current == 132 && state.Capacity == 140 && player.inventory[0].IsAir, "second draught and empty slot");
        Require(state.TrySpend(60), "space for upgraded parry");
        var afterUpgrade = posture.BeginAttack(3, PostureCue.Red, 114, 10);
        Require(posture.AdvanceTo(103) && posture.TryPerfectParry(afterUpgrade, player.whoAmI)
            && state.RewardPerfectParry(afterUpgrade) == 25, "Ningshen gives exactly 25% more");
        Require(state.Restore(int.MaxValue) == 43 && state.Current == 140, "clamp at the current capacity");
        Mod.Logger.Info("JINGYUAN_CHECK PASS primary hit, perfect parry, effective healing, cap and deduplication");

        Require(state.TrySpend(17), "save a partially filled resource");
        var saved = new TagCompound();
        state.SaveData(saved);
        var restored = arena.Outsider.GetModPlayer<JingyuanPlayer>();
        restored.LoadData(saved);
        Require(restored.Capacity == 140 && restored.Current == 123, "character tag round trip");
        state.PlayerDisconnect();
        Require(state.Capacity == 100 && !state.IsReady && !state.TrySpend(1), "disconnect invalidates server slot");
        Request("Profile", 2, 123)!(player);
        Require(state.IsReady && state.Capacity == 140 && state.Current == 123, "new connection applies saved profile");
        Main.netMode = NetmodeID.MultiplayerClient;
        Main.myPlayer = arena.Outsider.whoAmI;
        Snapshot(2, 110)!();
        Require(restored.IsReady && restored.Current == 110 && !restored.TrySpend(1) && restored.Restore(10) == 0,
            "client snapshot is read-only");
        Main.netMode = NetmodeID.Server;
        Main.myPlayer = Main.maxPlayers;
        Mod.Logger.Info("JINGYUAN_CHECK PASS local character tags, rejoin profile and read-only client snapshot via in-process endpoints");

        state.PlayerDisconnect();
        arena.Reset(1);
        player.inventory[0].SetDefaults(first);
        player.selectedItem = 0;
        arena.UseItem();
        Require(state.Capacity == 120 && player.inventory[0].IsAir,
            $"normal single-player item input (capacity {state.Capacity}, stack {player.inventory[0].stack}, animation {player.itemAnimation})");
        Main.netMode = NetmodeID.SinglePlayer;
        Main.myPlayer = player.whoAmI;
        Require(state.TrySpend(30), "prepare native healing");
        player.statLife = 350;
        On_Player.HealEffect += SuppressHealText;
        try
        {
            player.Heal(100);
            player.Heal(100);
        }
        finally
        {
            On_Player.HealEffect -= SuppressHealText;
        }
        Require(player.statLife == 400 && state.Current == 98, "direct healing credits only effective treatment");
        Main.netMode = NetmodeID.Server;
        Main.myPlayer = Main.maxPlayers;
        Mod.Logger.Info("JINGYUAN_CHECK PASS native single-player item input and effective healing in dedicated engine harness");
        Mod.Logger.Info("JINGYUAN_CHECK ALL PASSED");
    }

    private static Action<Player>? Request(string opcode, params byte[] data)
    {
        using var reader = new BinaryReader(new MemoryStream(data));
        byte value = (byte)Protocol.GetField(opcode, InternalStatic)!.GetRawConstantValue()!;
        return (Action<Player>?)ReadRequest.Invoke(null, new object[] { value, reader });
    }

    private static Action? Snapshot(params byte[] data)
    {
        using var reader = new BinaryReader(new MemoryStream(data));
        return (Action?)ReadSnapshot.Invoke(null, new object[] { reader });
    }

    // The dedicated engine has no combat-text fonts. Keep the vanilla Heal life mutation.
    private static void SuppressHealText(On_Player.orig_HealEffect original, Player player, int amount, bool broadcast) { }

    private static void Require(bool passed, string caseName)
    {
        if (!passed)
            throw new InvalidOperationException("JINGYUAN_CHECK FAIL " + caseName);
    }
}
