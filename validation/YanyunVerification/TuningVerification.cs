using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace YanyunVerification;

public sealed partial class SharedEntryVerificationSystem
{
    private void VerifyTuning(CombatArena arena)
    {
        arena.Reset(3);
        Player player = arena.Player;
        player.inventory[0] = new Item(ModContent.ItemType<DustCodex>());
        var training = player.GetModPlayer<DustTraining>();
        var oldWeapon = new TagCompound
        {
            ["mod"] = "DrunkenTwinForms", ["name"] = nameof(HongSword),
            ["stack"] = 1, ["prefix"] = (byte)PrefixID.Demonic,
            ["globalData"] = new List<TagCompound> { new() { ["mod"] = "DrunkenTwinForms", ["name"] = "DustTempering",
                ["data"] = new TagCompound { ["forgeTier"] = 2 } } }
        };
        const int weaponSlot = 4, materialSlot = 8;
        Item weapon = player.inventory[weaponSlot] = ItemIO.Load(oldWeapon);
        player.inventory[5] = ItemIO.Load(oldWeapon);
        var tempering = weapon.GetGlobalItem<DustTempering>();
        var tuning = weapon.GetGlobalItem<WeaponTuning>();
        Require(tempering.Tier == 2 && weapon.prefix == PrefixID.Demonic && tuning.At(0) == Tuning.None,
            "old prefixed, tempered weapon loads through ItemIO into an empty tuning slot");
        training.Act(JournalAction.Open, default);
        var session = player.GetModPlayer<SharedEntryPlayer>();
        session.OnEnterWorld();
        void Put<T>() where T : ModItem => player.inventory[materialSlot] = new Item(ModContent.ItemType<T>());
        byte[] Imprint(int slot, Tuning previous, Tuning choice) => Bytes(writer =>
        {
            writer.Write((byte)1);
            writer.Write((byte)weaponSlot);
            writer.Write(weapon.type);
            writer.Write(weapon.prefix);
            writer.Write((byte)tempering.Tier);
            writer.Write((byte)DustProgression.Stage);
            writer.Write(tempering.JournalInstanceId.ToByteArray());
            writer.Write((byte)slot);
            writer.Write((byte)previous);
            writer.Write((byte)choice);
        });

        var first = Routed(TuningProtocol.Action, Imprint(0, Tuning.None, Tuning.Pressure));
        ApplyInSequence(session, 1, first, player);
        Require(tuning.At(0) == Tuning.None, "missing stone leaves old weapon untouched");
        Put<PressureTuningStone>();
        var boss = arena.Enemy(0, Vector2.Zero, NPCID.EyeofCthulhu);
        ApplyInSequence(session, 2, first, player);
        Require(!player.inventory[materialSlot].IsAir && tuning.At(0) == Tuning.None, "live boss blocks tuning");
        boss.active = false;
        ApplyInSequence(session, 3, first, player);
        Require(tuning.At(0) == Tuning.Pressure && player.inventory[materialSlot].IsAir
            && player.inventory[5].GetGlobalItem<WeaponTuning>().At(0) == Tuning.None,
            "the authority consumes one stone on the selected copy");
        Put<RecoveryTuningStone>();
        ApplyInSequence(session, 4, Routed(TuningProtocol.Action, Imprint(1, Tuning.None, Tuning.Recovery)), player);
        ApplyInSequence(session, 5, Routed(TuningProtocol.Action, Imprint(0, Tuning.None, Tuning.Recovery)), player);
        Require(!player.inventory[materialSlot].IsAir && tuning.At(1) == Tuning.None,
            "locked slot and stale observed inscription preserve the stone");
        CombatArena.SetStage(6);
        ApplyInSequence(session, 6, Routed(TuningProtocol.Action, Imprint(1, Tuning.None, Tuning.Recovery)), player);
        Put<FocusTuningStone>();
        int before = player.GetWeaponDamage(weapon);
        var replacement = Routed(TuningProtocol.Action, Imprint(0, Tuning.Pressure, Tuning.Focus));
        ApplyInSequence(session, 7, replacement, player);
        Put<FocusTuningStone>();
        ApplyInSequence(session, 7, replacement, player);
        Require(tuning.At(0) == Tuning.Focus && tuning.At(1) == Tuning.Recovery
            && !player.inventory[materialSlot].IsAir && player.GetWeaponDamage(weapon) > before,
            "Plantera unlocks the second slot and replacement changes damage once");
        var loaded = ItemIO.Load(ItemIO.Save(weapon));
        Require(loaded.prefix == PrefixID.Demonic && loaded.GetGlobalItem<DustTempering>().Tier == 2
            && loaded.GetGlobalItem<DustTempering>().JournalInstanceId == tempering.JournalInstanceId
            && WeaponTuning.Has(loaded, Tuning.Recovery), "new item save keeps old prefix, tier and instance");
        using (var data = new MemoryStream())
        {
            using var writer = new BinaryWriter(data);
            tuning.NetSend(weapon, writer);
            data.Position = 0;
            using var reader = new BinaryReader(data);
            var copy = new Item(weapon.type);
            copy.GetGlobalItem<WeaponTuning>().NetReceive(copy, reader);
            Require(WeaponTuning.Has(copy, Tuning.Focus) && WeaponTuning.Has(copy, Tuning.Recovery),
                "remote observer receives both tuning slots through the item wire format");
        }
        CombatArena.SetStage(3);
        Require(WeaponTuning.Has(loaded, Tuning.Focus) && !WeaponTuning.Has(loaded, Tuning.Recovery),
            "returning to Hardmode locks the second inscription");
        CombatArena.SetStage(0);
        Require(!WeaponTuning.Has(loaded, Tuning.Focus) && loaded.GetGlobalItem<WeaponTuning>().At(1) == Tuning.Recovery,
            "early worlds disable both inscriptions and preserve saved values");

        VerifyTuningEffects(arena, weapon, tuning);
        VerifyRealm(arena, session, loaded);
        Require(Language.Exists(TuningRules.Text + "Title") && Language.Exists(TuningRules.Text + "Realm"),
            "both journal sections load their localization");
        Require(Routed(TuningProtocol.Profile, 0) == null
            && Routed(TuningProtocol.Action, Imprint(2, Tuning.None, Tuning.Focus)) == null,
            "the shared decoder rejects invalid rank and slot");
        Mod.Logger.Info("TUNING_CHECK ALL PASSED: old ItemIO, four effects, exact payment, replace/replay, cross-world limits, wire state and realm save/readback");
    }

    private void VerifyTuningEffects(CombatArena arena, Item weapon, WeaponTuning tuning)
    {
        CombatArena.SetStage(6);
        Player player = arena.Player;
        player.inventory[0] = weapon;
        tuning.Set(0, Tuning.Pressure);
        var enemy = arena.Enemy(1, Vector2.Zero);
        var jingyuan = player.GetModPlayer<JingyuanPlayer>();
        jingyuan.AcceptProfile(0, 0);
        int initial = jingyuan.Current;
        var credit = jingyuan.BeginPrimary();
        credit.Reward(player, enemy, 10);
        credit.Reward(player, enemy, 10);
        Require(jingyuan.Current == initial + 6, "recovery adds two once to an actual primary credit");

        var posture = new BossPosture(Main.GameUpdateCount);
        var strike = posture.BeginAttack(1, PostureCue.Red, Main.GameUpdateCount + 11, 20);
        ulong encounter = BossPostureSystem.Register(enemy, posture, p => p == player, _ => strike);
        Require(BossPostureSystem.ResolvePress(player, encounter, 1) == PosturePressResult.Parried
            && posture.Qi == 78, "perfect deflection uses tuned posture damage");
        BossPostureSystem.Unregister(enemy, encounter);
        enemy.active = false;
        Require(TuningRules.ChargeTicks(90, true) == 81 && TuningRules.ChargeTicks(120, true) == 108
            && TuningRules.ChargeTicks(30, false) == 30, "edge scales the guarded sword and spear charge thresholds");
        player.inventory[0] = new Item(ModContent.ItemType<DustCodex>());
    }

    private void VerifyRealm(CombatArena arena, SharedEntryPlayer session, Item weapon)
    {
        Player player = arena.Player;
        var realm = player.GetModPlayer<RealmPlayer>();
        for (int slot = 1; slot < DustProgression.BackpackSlots; slot++)
            player.inventory[slot] = new Item();
        realm.LoadData(new TagCompound());
        ApplyInSequence(session, 8, Routed(TuningProtocol.Profile, 1), player);
        Require(realm.Rank == 1 && realm.EffectiveRank == 1, "a legacy player starts in realm one");
        var firstRite = Routed(TuningProtocol.Action, 0, 1);
        ApplyInSequence(session, 9, firstRite, player);
        Require(realm.Rank == 1, "missing stage-one materials do not advance the realm");
        for (int current = 1; current < RealmPlayer.MaxRank; current++)
        {
            CombatArena.SetStage(current);
            var cost = RealmPlayer.Cost(current + 1);
            for (int index = 0; index < cost.Length; index++)
                player.inventory[20 + index] = new Item(cost[index].Types[0]) { stack = cost[index].Count };
            ApplyInSequence(session, (uint)(10 + current), Routed(TuningProtocol.Action, 0, (byte)current), player);
            Require(realm.Rank == current + 1 && player.inventory[20].IsAir,
                $"realm {current + 1} consumes its staged price, got rank {realm.Rank} and first stack {player.inventory[20].stack}");
        }
        var profile = new TagCompound();
        realm.SaveData(profile);
        var other = arena.Ally.GetModPlayer<RealmPlayer>();
        other.LoadData(profile);
        CombatArena.SetStage(2);
        Require(other.Rank == 9 && other.EffectiveRank == 3
            && arena.Outsider.GetModPlayer<RealmPlayer>().Rank == 1,
            "role data reloads and clamps in a lower world, without sharing realm or heart-method ranks");
        using var rankData = new BinaryReader(new MemoryStream(new byte[] { 9 }));
        var effect = TuningProtocol.ReadResponse(TuningProtocol.Realm, rankData);
        var identity = weapon.GetGlobalItem<DustTempering>().JournalInstanceId;
        using var receipt = new BinaryReader(new MemoryStream(Bytes(writer =>
        {
            writer.Write((byte)TuningResult.Applied);
            writer.Write(identity.ToByteArray());
            writer.Write((byte)0);
            writer.Write((byte)Tuning.Edge);
        })));
        var applyTuning = TuningProtocol.ReadResponse(TuningProtocol.Result, receipt);
        arena.Outsider.inventory[7] = weapon;
        int previousMode = Main.netMode, previousOwner = Main.myPlayer;
        Main.netMode = NetmodeID.MultiplayerClient;
        Main.myPlayer = arena.Outsider.whoAmI;
        try
        {
            effect();
            applyTuning();
            Require(arena.Outsider.GetModPlayer<RealmPlayer>().Rank == 9
                && arena.Outsider.GetModPlayer<RealmPlayer>().EffectiveRank == 3
                && weapon.GetGlobalItem<WeaponTuning>().At(0) == Tuning.Edge,
                "the owner applies both the realm snapshot and the receipt for a moved weapon");
        }
        finally
        {
            Main.netMode = previousMode;
            Main.myPlayer = previousOwner;
        }
        CombatArena.SetStage(8);
        Require(other.EffectiveRank == 9, "the saved realm is restored in a matching world");
    }
}
