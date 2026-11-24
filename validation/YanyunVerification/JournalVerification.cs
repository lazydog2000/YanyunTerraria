using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using GameMod = DrunkenTwinForms.DrunkenTwinForms;

namespace YanyunVerification;

public sealed partial class DustVerificationSystem
{
    private void Journal(CombatArena arena)
    {
        arena.Reset(2);
        Player player = arena.Player;
        DustTraining training = player.GetModPlayer<DustTraining>();
        var mod = ModContent.GetInstance<GameMod>();
        int[] slots = Enumerable.Range(10, CombatArena.WeaponTypes.Length).ToArray();
        for (int i = 0; i < slots.Length; i++)
            player.inventory[slots[i]] = new Item(mod.Find<ModItem>(CombatArena.WeaponTypes[i].Name).Type);
        player.inventory[0] = new Item(ModContent.ItemType<DustCodex>());
        Require(player.inventory[slots[0]].Prefix(PrefixID.Demonic), "a genuine vanilla weapon prefix applies");
        int prefix = player.inventory[slots[0]].prefix;
        Send(player, writer =>
        {
            writer.Write((byte)64);
            writer.Write(false);
            writer.Write((byte)1);
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((ushort)0);
            for (int stage = 0; stage < 9; stage++) writer.Write((byte)0);
        });
        Send(player, writer =>
        {
            writer.Write((byte)65);
            writer.Write((ushort)1);
            writer.Write((byte)0);
        });
        Require(training.Opened && training.Level == 23, "server opens a held journal and applies the world floor");

        const int boneSlot = 24;
        const int silkSlot = 25;
        player.inventory[boneSlot] = new Item(ItemID.Bone) { stack = 15 + (slots.Length - 1) * 2 };
        int firstMaterialCount = player.inventory[boneSlot].stack;
        ushort request = 2;
        Forge(player, request++, slots[0], 2);
        Require(Tier(player.inventory[slots[0]]) == 0 && player.inventory[boneSlot].stack == firstMaterialCount,
            "forging away from an anvil leaves materials and the selected weapon intact");

        var tile = Main.tile[158, 80];
        tile.HasTile = true;
        tile.TileType = TileID.Anvils;
        try
        {
            Forge(player, request++, slots[0], 2);
            Require(Tier(player.inventory[slots[0]]) == 0 && player.inventory[boneSlot].stack == firstMaterialCount,
                "an incomplete price leaves every ingredient intact");

            player.inventory[silkSlot] = new Item(ItemID.Silk) { stack = 3 };
            ushort successfulRequest = request++;
            Forge(player, successfulRequest, slots[0], 2);
            Require(Tier(player.inventory[slots[0]]) == 2 && slots.Skip(1).All(slot => Tier(player.inventory[slot]) == 0)
                && player.inventory[slots[0]].prefix == prefix && player.inventory[silkSlot].IsAir && training.Pattern == 2,
                "the first full price upgrades only the selected item, preserving its prefix and learning the pattern");
            Require(player.inventory[boneSlot].stack == (slots.Length - 1) * 2, "first forge charged the full price exactly once");

            Forge(player, successfulRequest, slots[1], 2);
            Require(Tier(player.inventory[slots[1]]) == 0 && player.inventory[boneSlot].stack == (slots.Length - 1) * 2,
                "reusing one request ID does not upgrade a different valid slot");

            Item displaced = player.inventory[slots[1]];
            player.inventory[slots[1]] = new Item(displaced.type);
            Forge(player, request++, slots[1], 2, displaced);
            Require(Tier(player.inventory[slots[1]]) == 0 && player.inventory[boneSlot].stack == (slots.Length - 1) * 2,
                "an identically typed replacement is protected from a stale selection");
            player.inventory[slots[1]] = displaced;

            foreach (int slot in slots.Skip(1))
            {
                Forge(player, request++, slot, 2);
                Require(Tier(player.inventory[slot]) == 2, "the learned pattern can forge " + player.inventory[slot].ModItem.Name);
            }
            Require(player.inventory[boneSlot].IsAir, "individual copies cost exactly two bones each after learning the pattern");

            CombatArena.SetStage(0);
            Require(Tier(player.inventory[slots[0]]) == 2 && DustTempering.EffectiveTier(player.inventory[slots[0]]) == 0
                && training.EffectiveLevel == 10, "changing worlds caps effective power and leaves saved progress intact");
        }
        finally
        {
            tile.ClearEverything();
        }

        OldSaves(arena);
        FieldProgress(arena, training);
        Mod.Logger.Info("DUST_CHECK server journal packets, anvil and payment checks, stale and duplicate rejection, all twelve individual forges, legacy ItemIO and field progression");
    }

    private static void Forge(Player player, ushort request, int slot, int stage, Item selected = null)
    {
        selected ??= player.inventory[slot];
        using var identity = new MemoryStream();
        using (var writer = new BinaryWriter(identity, System.Text.Encoding.UTF8, leaveOpen: true))
            selected.GetGlobalItem<DustTempering>().NetSend(selected, writer);
        byte[] bytes = identity.ToArray();
        Require(bytes.Length == 17, "the item sync includes both the tier and its sixteen-byte instance identity");

        Send(player, writer =>
        {
            writer.Write((byte)65);
            writer.Write(request);
            writer.Write((byte)1);
            writer.Write((byte)slot);
            writer.Write(selected.type);
            writer.Write((int)selected.prefix);
            writer.Write(bytes[0]);
            writer.Write((byte)stage);
            writer.Write(bytes, 1, 16);
        });
    }

    private static void Send(Player player, Action<BinaryWriter> write)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
            write(writer);
        stream.Position = 0;
        using var reader = new BinaryReader(stream);
        ModContent.GetInstance<GameMod>().HandlePacket(reader, player.whoAmI);
    }

    private static int Tier(Item item) => item.GetGlobalItem<DustTempering>().Tier;

    private static void OldSaves(CombatArena arena)
    {
        var oldProfile = new TagCompound { ["journalVersion"] = 2, ["level"] = 27, ["xp"] = 45, ["pattern"] = 2,
            ["surveys"] = new int[9], ["ranks"] = new[] { 1, 0 }, ["equipped"] = new[] { 0, 1 }, ["notes"] = 9 };
        var imported = arena.Ally.GetModPlayer<DustTraining>();
        imported.LoadData(oldProfile);
        var packed = new TagCompound();
        imported.SaveData(packed);
        Require(imported.Opened && imported.Level == 27 && imported.Experience == 45 && imported.Pattern == 2,
            "old journal saves preserve character growth and the learned pattern");
        Require(packed.GetIntArray("ranks").SequenceEqual(new[] { 1, 0 }) && packed.GetInt("notes") == 9,
            "legacy book metadata survives saving again");

        var mod = ModContent.GetInstance<GameMod>();
        foreach (Type weapon in CombatArena.WeaponTypes.Take(4))
        {
            int type = mod.Find<ModItem>(weapon.Name).Type;
            var oldWeapon = new TagCompound
            {
                ["mod"] = "DrunkenTwinForms",
                ["name"] = weapon.Name,
                ["stack"] = 1,
                ["prefix"] = (byte)PrefixID.Demonic,
                ["globalData"] = new List<TagCompound> { new() { ["mod"] = "DrunkenTwinForms", ["name"] = "DustTempering",
                    ["data"] = new TagCompound { ["forgeTier"] = 2 } } }
            };
            Item loaded = ItemIO.Load(oldWeapon);
            Require(loaded.type == type && loaded.ModItem is MartialWeapon && loaded.prefix == PrefixID.Demonic
                && Tier(loaded) == 2, "ItemIO loads the old internal type, prefix and forgeTier for " + weapon.Name);
            Item roundTrip = ItemIO.Load(ItemIO.Save(loaded));
            Require(roundTrip.type == type && roundTrip.prefix == loaded.prefix && Tier(roundTrip) == 2,
                "ItemIO stores and reloads " + weapon.Name);
        }
    }

    private static void FieldProgress(CombatArena arena, DustTraining training)
    {
        CombatArena.SetStage(2);
        arena.Player.ZoneJungle = true;
        int Progress() => training.Level * 100 + training.Experience;
        int start = Progress();
        for (int i = 0; i < 359; i++) training.PostUpdate();
        Require(Progress() == start, "a survey waits six seconds");
        training.PostUpdate();
        Require(Progress() == start + 100, "completing a biome survey awards experience");
        for (int i = 0; i < 380; i++) training.PostUpdate();
        Require(Progress() == start + 100, "one biome survey per stage");

        CombatArena.SetStage(3);
        training.PostUpdate();
        start = Progress();
        for (int i = 0; i < 359; i++) training.PostUpdate();
        Require(Progress() == start + 100, "a new world stage restarts the survey for the current biome");
        arena.Player.ZoneJungle = false;

        NPC victory = arena.Enemy(0, Vector2.Zero, NPCID.QueenBee);
        victory.playerInteraction[arena.Player.whoAmI] = true;
        var reward = victory.GetGlobalNPC<DustFieldRewards>();
        start = Progress();
        reward.OnKill(victory);
        training.PostUpdate();
        Require(Progress() == start + 240, "first boss victory awards boss and activity experience");
        reward.OnKill(victory);
        training.PostUpdate();
        Require(Progress() == start + 240, "repeated boss victory earns neither the first reward nor rapid activity experience");
        for (int i = 0; i < 90 * 60; i++) training.PostUpdate();
        reward.OnKill(victory);
        training.PostUpdate();
        Require(Progress() == start + 280, "activity can earn experience again after the cooldown");
    }
}
