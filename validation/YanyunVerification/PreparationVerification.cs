using System;
using System.IO;
using System.Linq;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.NPCs.Bosses;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace YanyunVerification;

public sealed partial class SharedEntryVerificationSystem
{
    private void VerifyPreparationAndReturn(CombatArena arena)
    {
        arena.Reset(2);
        Player actor = arena.Player;
        var system = BoundaryStoneTravelSystem.Instance;
        var discovery = ModContent.GetInstance<BoundaryStoneSystem>();
        var saved = new TagCompound();
        discovery.SaveWorldData(saved);
        var source = PlaceStone(new Point16(148, 77), actor);
        var target = PlaceStone(new Point16(204, 77), actor);
        try
        {
            var session = actor.GetModPlayer<SharedEntryPlayer>();
            session.OnEnterWorld();
            Require(BoundaryStoneTravelSystem.TryReturn(actor) == BoundaryStoneResult.NoReturnStone,
                "an old character starts without a return destination");
            actor.Center = source.Tile.ToWorldCoordinates(24, 40);

            var medicine = actor.GetModPlayer<MedicineBoxPlayer>();
            medicine.LoadData(new TagCompound());
            var jingyuan = actor.GetModPlayer<JingyuanPlayer>();
            jingyuan.PlayerDisconnect();
            jingyuan.AcceptProfile(0, 20);
            var box = PutBox<GoldenMedicineBox>(actor, 0);
            var otherBox = PutBox<ClayMedicineBox>(actor, 1);
            otherBox.ApplyCharges(1);
            actor.statLife = 140;
            var use = Routed(MedicineBoxProtocol.Request, Bytes(writer =>
            {
                writer.Write((byte)0);
                writer.Write(box.InstanceId.ToByteArray());
            }));
            ApplyInSequence(session, 1, use, actor);
            ApplyInSequence(session, 1, use, actor);
            Require(actor.statLife == 340 && box.Charges == 6 && jingyuan.Current == 53,
                "golden box spends one dose and grants 8 + 25 Jingyuan once");

            actor.statMana = 17;
            actor.AddBuff(BuffID.Poisoned, 600);
            actor.AddBuff(BuffID.Bleeding, 600);
            actor.AddBuff(BuffID.WellFed, 600);
            actor.AddBuff(BuffID.PotionSickness, 600);
            var boss = arena.Enemy(0, Vector2.Zero, NPCID.EyeofCthulhu);
            Require(BoundaryStoneTravelSystem.TryRest(actor, source) == BoundaryStoneResult.BossActive
                && BoundaryStoneTravelSystem.TryReturn(actor) == BoundaryStoneResult.BossActive
                && box.Charges == 6 && actor.statLife == 340 && actor.HasBuff(BuffID.Poisoned),
                "vanilla boss blocks rest and quick return before effects");
            boss.active = false;

            var rest = Routed(SharedEntryProtocol.Rest, Bytes(source.Write));
            ApplyInSequence(session, 2, rest, actor);
            Require(actor.statMana == 200, "rest restores full mana on authority");
            actor.statMana = 194;
            ApplyInSequence(session, 2, rest, actor);
            Require(actor.statLife == 400 && actor.statMana == 194 && !actor.HasBuff(BuffID.Poisoned)
                && !actor.HasBuff(BuffID.Bleeding) && actor.HasBuff(BuffID.WellFed)
                && actor.HasBuff(BuffID.PotionSickness) && box.Charges == box.MaxCharges && otherBox.Charges == 1
                && medicine.CooldownTicks == MedicineBoxPlayer.FullCooldownTicks && jingyuan.Current == 53,
                "rest restores vitals once, clears common debuffs, refills only the held box and keeps cooldowns");
            var savedMedicine = new TagCompound();
            medicine.SaveData(savedMedicine);
            var loaded = ItemIO.Load(ItemIO.Save(box.Item));
            arena.Ally.GetModPlayer<MedicineBoxPlayer>().LoadData(savedMedicine);
            Require(loaded.ModItem is MedicineBox loadedBox && loadedBox.Charges == 7
                && loadedBox.InstanceId == box.InstanceId
                && arena.Ally.GetModPlayer<MedicineBoxPlayer>().CooldownTicks == MedicineBoxPlayer.FullCooldownTicks,
                "golden box charges, identity and player cooldown round-trip");

            Require(BoundaryStoneTravelSystem.TryTravel(actor, source, target) == BoundaryStoneResult.Travelled
                && BoundaryStoneTravelSystem.TryReturn(arena.Ally) == BoundaryStoneResult.NoReturnStone,
                "free map travel and another player's independent return state");
            ApplyInSequence(session, 3, Routed(SharedEntryProtocol.BoundaryAction, (byte)BoundaryAction.Return), actor);
            Require(Vector2.Distance(actor.Center, source.Tile.ToWorldCoordinates(24, 40)) < 96,
                "quick return uses the authority's last rested stone from outside interaction range");
            session.OnEnterWorld();
            Require(BoundaryStoneTravelSystem.TryReturn(actor) == BoundaryStoneResult.NoReturnStone,
                "world entry resets transient return state");
        }
        finally
        {
            WorldGen.KillTile(source.Tile.X + 1, source.Tile.Y + 2);
            WorldGen.KillTile(target.Tile.X + 1, target.Tile.Y + 2);
            discovery.LoadWorldData(saved);
        }
        Mod.Logger.Info("PREPARATION_CHECK PASS golden box +33 Jingyuan, duplicate rejection, save readback, rest vitals, free travel and quick return");
    }

    private void VerifyGrowthRoutes(CombatArena arena)
    {
        arena.Reset(2);
        Player actor = arena.Player;
        var training = actor.GetModPlayer<DustTraining>();
        var inner = actor.GetModPlayer<InnerWayPlayer>();
        var combat = actor.GetModPlayer<CombatMysticPlayer>();
        var exploration = actor.GetModPlayer<ExplorationPlayer>();
        var legacy = new TagCompound();
        inner.LoadData(legacy);
        combat.LoadData(legacy);
        exploration.LoadData(legacy);
        Require(inner.LearnedRank(InnerWay.YizuiQianqiu) < 0 && combat.LearnedRank(CombatMystic.ToadLeap) == 0
            && exploration.CanSelect(ExplorationSkill.WindSense) && !exploration.CanSelect(ExplorationSkill.StarGrasp),
            "old character tags keep inner ways and combat unlearned and Wind Sense available");
        Require(Routed(InnerWayProtocol.Profile, new byte[16]) == null
            && Routed(CombatMysticProtocol.Action, (byte)MysticAction.Learn, 0) == null
            && Routed(ExplorationProtocol.Request, Exploratory(ExplorationRequestKind.Cast,
                ExplorationSkill.StarGrasp, 0, new(float.NaN, 0))) == null
            && Routed(SharedEntryProtocol.BoundaryAction, 255) == null
            && Routed(SharedEntryProtocol.BoundaryAction, (byte)BoundaryAction.Retry, 0) == null,
            "router rejects incomplete, nonfinite, unknown and extended payloads");
        var session = actor.GetModPlayer<SharedEntryPlayer>();
        session.OnEnterWorld();
        var profile = new byte[InnerWayCatalog.BookCount + InnerWayCatalog.MaxSlots];
        profile[(int)InnerWay.NuzhanMa - 1] = 1;
        ApplyInSequence(session, 1, Routed(InnerWayProtocol.Profile, profile), actor);
        ApplyInSequence(session, 2, Routed(CombatMysticProtocol.Profile, new byte[5]), actor);
        ApplyInSequence(session, 3, Routed(ExplorationProtocol.Request,
            Exploratory(ExplorationRequestKind.Profile, ExplorationSkill.WindSense, 0)), actor);

        actor.inventory[0] = new Item(ModContent.ItemType<YizuiQianqiu>()) { stack = 2 };
        var learn = Routed(InnerWayProtocol.Action, (byte)InnerWayAction.Learn, (byte)InnerWay.YizuiQianqiu, 0);
        ApplyInSequence(session, 4, learn, actor);
        ApplyInSequence(session, 4, learn, actor);
        Require(actor.HeldItem.stack == 1 && inner.SlottedWay(0) == InnerWay.YizuiQianqiu,
            "the actual inner-way route consumes one book and fills the first slot");

        actor.inventory[1] = new Item(ModContent.ItemType<InnerWayNotes>()) { stack = 4 };
        actor.inventory[2] = new Item(ItemID.DemoniteBar) { stack = 6 };
        var breakthrough = Routed(InnerWayProtocol.Action, (byte)InnerWayAction.Breakthrough, (byte)InnerWay.YizuiQianqiu, 0);
        ApplyInSequence(session, 5, breakthrough, actor);
        Require(inner.LearnedRank(InnerWay.YizuiQianqiu) == 0 && actor.inventory[1].stack == 4,
            "breakthrough without the journal or a nearby lit stone is rejected");
        actor.inventory[0] = new Item(ModContent.ItemType<DustCodex>());
        using var hello = new BinaryReader(new MemoryStream(new byte[] { 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }));
        DustTraining.Receive(64, hello, actor.whoAmI);
        Require(training.Act(JournalAction.Open, default) == JournalResult.None && training.Opened, "journal opens on authority");
        var boss = arena.Enemy(0, Vector2.Zero, NPCID.EyeofCthulhu);
        ApplyInSequence(session, 6, breakthrough, actor);
        Require(inner.LearnedRank(InnerWay.YizuiQianqiu) == 0, "boss blocks preparation even with an opened journal");
        boss.active = false;
        ApplyInSequence(session, 7, breakthrough, actor);
        ApplyInSequence(session, 8, breakthrough, actor);
        Require(inner.LearnedRank(InnerWay.YizuiQianqiu) == 1 && actor.inventory[1].stack == 2 && actor.inventory[2].stack == 3,
            "breakthrough pays once and rejects a stale expected rank");
        ApplyInSequence(session, 9,
            Routed(InnerWayProtocol.Action, (byte)InnerWayAction.SetSlot, (byte)InnerWay.NuzhanMa, 1), actor);
        Require(inner.ActiveRank(InnerWay.NuzhanMa) == 0, "journal equips the other learned inner way");

        actor.inventory[0] = new Item(ModContent.ItemType<ToadLeapScroll>()) { stack = 3 };
        ApplyInSequence(session, 10, Routed(CombatMysticProtocol.Action, (byte)MysticAction.Learn, 0, (byte)CombatMystic.WineFlame), actor);
        var scroll = Routed(CombatMysticProtocol.Action, (byte)MysticAction.Learn, 0, (byte)CombatMystic.ToadLeap);
        ApplyInSequence(session, 11, scroll, actor);
        arena.Tick(8);
        ApplyInSequence(session, 11, scroll, actor);
        Require(actor.HeldItem.stack == 2 && combat.Equipped(0) == CombatMystic.ToadLeap,
            "scroll identity and replay protection apply on the combat-mystic route");

        actor.inventory[0] = new Item(ModContent.ItemType<StarGraspManual>()) { stack = 2 };
        var manual = Routed(ExplorationProtocol.Request, Exploratory(ExplorationRequestKind.Learn, ExplorationSkill.StarGrasp, 0));
        ApplyInSequence(session, 12, manual, actor);
        arena.Tick(8);
        ApplyInSequence(session, 12, manual, actor);
        Require(actor.HeldItem.stack == 1 && exploration.CanSelect(ExplorationSkill.StarGrasp),
            "exploration route consumes one eligible manual");

        var jingyuan = actor.GetModPlayer<JingyuanPlayer>();
        jingyuan.PlayerDisconnect();
        jingyuan.AcceptProfile(0, 100);
        var cast = Routed(CombatMysticProtocol.Action, Bytes(writer =>
        {
            writer.Write((byte)MysticAction.Cast);
            writer.Write(120f);
            writer.Write(0f);
        }));
        ApplyInSequence(session, 13, cast, actor);
        ApplyInSequence(session, 13, cast, actor);
        Require(jingyuan.Current == 77, "Toad Leap spends 25 then Nuzhan Ma refunds 2 once");
        Point switchTile = (actor.Center + new Vector2(96, 0)).ToTileCoordinates();
        Tile switchCell = Main.tile[switchTile.X, switchTile.Y];
        switchCell.ResetToType(TileID.Switches);
        try
        {
            var exploreCast = Routed(ExplorationProtocol.Request, Exploratory(ExplorationRequestKind.Cast,
                ExplorationSkill.StarGrasp, 0, switchTile.ToWorldCoordinates()));
            ApplyInSequence(session, 14, exploreCast, actor);
            arena.Tick(8);
            ApplyInSequence(session, 14, exploreCast, actor);
            ApplyInSequence(session, 15, exploreCast, actor);
            Require(jingyuan.Current == 68, "Star Grasp spends 10 then refunds 1 once and rejects a new cast during cooldown");
        }
        finally
        {
            switchCell.ClearEverything();
        }
        var innerSave = new TagCompound();
        var combatSave = new TagCompound();
        var exploreSave = new TagCompound();
        inner.SaveData(innerSave);
        combat.SaveData(combatSave);
        exploration.SaveData(exploreSave);
        arena.Ally.GetModPlayer<InnerWayPlayer>().LoadData(innerSave);
        arena.Ally.GetModPlayer<CombatMysticPlayer>().LoadData(combatSave);
        arena.Ally.GetModPlayer<ExplorationPlayer>().LoadData(exploreSave);
        Require(arena.Ally.GetModPlayer<InnerWayPlayer>().LearnedRank(InnerWay.YizuiQianqiu) == 1
            && arena.Ally.GetModPlayer<CombatMysticPlayer>().Equipped(0) == CombatMystic.ToadLeap
            && arena.Ally.GetModPlayer<ExplorationPlayer>().CanSelect(ExplorationSkill.StarGrasp),
            "all three profiles reload from character data");
        Mod.Logger.Info("PREPARATION_CHECK PASS routed inner ways, mystics and exploration, once-only costs and refunds, stale rank and profile readback");
    }

    private void VerifyChallengeRoutes(CombatArena arena)
    {
        arena.Reset(2);
        Player actor = arena.Player;
        var world = ModContent.GetInstance<ShadowPuppetEncounter>();
        var discoveries = ModContent.GetInstance<BoundaryStoneSystem>();
        var saved = new TagCompound();
        discoveries.SaveWorldData(saved);
        var legacyWorld = new TagCompound();
        world.SaveWorldData(legacyWorld);
        var tile = new Point16(Main.spawnTileX + 100, Main.spawnTileY - 35);
        for (int x = tile.X - 27; x <= tile.X + 27; x++)
        for (int y = tile.Y - 19; y <= tile.Y + 19; y++)
            Main.tile[x, y].ClearEverything();
        var source = PlaceStone(tile, actor);
        try
        {
            world.LoadWorldData(new TagCompound());
            var session = actor.GetModPlayer<SharedEntryPlayer>();
            session.OnEnterWorld();
            var challenge = Routed(SharedEntryProtocol.BoundaryAction, (byte)BoundaryAction.Challenge);
            var retry = Routed(SharedEntryProtocol.BoundaryAction, (byte)BoundaryAction.Retry);
            ApplyInSequence(session, 1, challenge, actor);
            ApplyInSequence(session, 2, retry, actor);
            Require(LivePuppet() == null && !world.FirstVictory, "legacy world requires the seal and has no retry");
            actor.inventory[0] = new Item(ModContent.ItemType<ShadowPuppetThreadSeal>());
            ShadowPuppetEncounter.UseThreadSeal(actor);
            var first = LivePuppet();
            Require(first != null, "original seal starts the first attempt");
            actor.dead = true;
            for (int tick = 0; tick < 150; tick++)
            {
                arena.Tick();
                first.AI();
            }
            actor.dead = false;
            Require(LivePuppet() == null && !world.FirstVictory && session.FailedChallenge == source
                && arena.Ally.GetModPlayer<SharedEntryPlayer>().FailedChallenge == null,
                "a withdrawn attempt grants only the challenger a retry and leaves first victory locked");
            actor.inventory[0] = new Item(ModContent.ItemType<DustCodex>());
            ApplyInSequence(session, 3, retry, actor);
            ApplyInSequence(session, 3, retry, actor);
            var second = LivePuppet();
            Require(second != null && second != first && second.NPC.life == second.NPC.lifeMax
                && session.FailedChallenge == null, "retry starts a fresh fight once without a seal");
            world.RewardFirstVictory(second.NPC, _ => false);
            second.OnKill();
            second.NPC.active = false;
            var victorious = new TagCompound();
            world.SaveWorldData(victorious);
            world.LoadWorldData(new TagCompound());
            world.LoadWorldData(victorious);
            Require(world.FirstVictory, "first victory flag round-trips independently of retry");

            var boss = arena.Enemy(1, Vector2.Zero, NPCID.EyeofCthulhu);
            ApplyInSequence(session, 4, challenge, actor);
            Require(LivePuppet() == null, "another active boss blocks even a free rematch");
            boss.active = false;
            ApplyInSequence(session, 5, challenge, actor);
            Require(LivePuppet() is { } rematch && rematch.NPC.life == rematch.NPC.lifeMax,
                "a world with first victory can start a free rematch");
        }
        finally
        {
            if (LivePuppet() is { } boss)
            {
                boss.OnKill();
                boss.NPC.active = false;
            }
            WorldGen.KillTile(source.Tile.X + 1, source.Tile.Y + 2);
            world.LoadWorldData(legacyWorld);
            discoveries.LoadWorldData(saved);
        }
        Require(Language.Exists("Mods.DrunkenTwinForms.Preparation.Title"), "preparation localization loads");
        Mod.Logger.Info("PREPARATION_CHECK PASS seal first attempt, participant defeat retry, saved first victory and free rematch");
    }

    private static ShadowPuppetBoss LivePuppet() =>
        Main.npc.FirstOrDefault(npc => npc.active && npc.ModNPC is ShadowPuppetBoss)?.ModNPC as ShadowPuppetBoss;

    private static MedicineBox PutBox<T>(Player player, int slot) where T : MedicineBox
    {
        player.inventory[slot] = new Item(ModContent.ItemType<T>());
        var box = (MedicineBox)player.inventory[slot].ModItem;
        box.LoadData(new TagCompound());
        return box;
    }

    private static Action<Player> Routed(byte opcode, params byte[] payload) =>
        Decode(reader => SharedEntryProtocol.ReadRequest(opcode, reader), payload);

    private static void ApplyInSequence(SharedEntryPlayer session, uint sequence, Action<Player> action, Player player)
    {
        Require(action != null, "valid request decodes through the shared dispatcher");
        if (session.Accept(sequence))
            action(player);
    }

    private static byte[] Exploratory(ExplorationRequestKind kind, ExplorationSkill skill, byte slot, Vector2 aim = default) =>
        Bytes(writer =>
        {
            writer.Write((byte)kind);
            writer.Write((byte)skill);
            writer.Write(slot);
            writer.Write(aim.X);
            writer.Write(aim.Y);
        });

    private static byte[] Bytes(Action<BinaryWriter> write)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        write(writer);
        return stream.ToArray();
    }
}
