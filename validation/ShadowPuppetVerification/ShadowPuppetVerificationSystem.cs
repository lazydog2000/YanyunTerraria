using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.NPCs.Bosses;
using DrunkenTwinForms.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.IO;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;
using GameMod = DrunkenTwinForms.DrunkenTwinForms;

namespace ShadowPuppetVerification;

public sealed class ShadowPuppetVerificationSystem : ModSystem
{
    private const BindingFlags NonPublicInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo Clock = typeof(Main).GetField("_gameUpdateCount",
        BindingFlags.Static | BindingFlags.NonPublic);
    private const ushort LegacyBosses = 0x2001;
    private static string PlayerSavePath => Path.ChangeExtension(Main.ActiveWorldFileData.Path, ".plr");

    public override void PostWorldLoad()
    {
        if (!Main.dedServ)
            return;
        string scenario = Environment.GetEnvironmentVariable("PHOB29_SCENARIO");
        var world = ModContent.GetInstance<ShadowPuppetEncounter>();
        if (scenario == "reload")
        {
            Require(world.FirstVictory, "first victory survived a full .twld reload");
            Point16 source = new(Main.spawnTileX + 14, Main.spawnTileY - 35);
            var stones = ModContent.GetInstance<BoundaryStoneSystem>();
            Require(stones.TryGetFirstDiscovery(BoundaryStoneBiome.Forest, out var discovered) && discovered == source
                && BoundaryStoneEntity.TryGetAt(source.X, source.Y, out var from) && from.IsLit
                && BoundaryStoneEntity.TryGetAt(source.X + 42, source.Y, out var to) && to.IsLit,
                "both lit stones and the original forest discovery survive together with the first victory");
            Require(File.Exists(Path.ChangeExtension(PlayerSavePath, ".tplr")), "the journal was saved to a modded character file");
            var training = Player.LoadPlayer(PlayerSavePath, false).Player.GetModPlayer<DustTraining>();
            VerifySavedJournal(training);
            Require(training.Experience == 67, "the first victory and field XP survived a full character reload");
            Mod.Logger.Info($"SHADOW_PUPPET_CHECK reloaded first victory, both lit stones, forest origin and journal level {training.Level} / XP {training.Experience}");
            Mod.Logger.Info("SHADOW_PUPPET_CHECK PASS reload");
            return;
        }
        if (scenario != "fight")
            return;

        uint tick = Main.GameUpdateCount;
        Player previous = Main.player[0];
        try
        {
            Require(!world.FirstVictory, "legacy fixture has no first victory flag");
            var actor = new Player { whoAmI = 0, active = true, direction = 1, statLife = 500, statLifeMax2 = 500 };
            Main.player[0] = actor;
            VerifyFight(actor, world);
        }
        finally
        {
            Main.player[0] = previous;
            SetTick(tick);
        }
        WorldFile.SaveWorld();
        Mod.Logger.Info("SHADOW_PUPPET_CHECK PASS fight");
    }

    private void VerifyFight(Player actor, ShadowPuppetEncounter world)
    {
        Require(Language.Exists("Mods.DrunkenTwinForms.NPCs.ShadowPuppetBoss.DisplayName")
            && Language.Exists("Mods.DrunkenTwinForms.Items.ShadowPuppetThreadSeal.Tooltip")
            && Language.Exists("Mods.DrunkenTwinForms.ShadowPuppet.ForestStoneRequired"), "localization loaded");
        Point16 source = new(Main.spawnTileX + 14, Main.spawnTileY - 35);
        Point16 destination = new(source.X + 42, source.Y);
        PrepareArea(source, destination);
        BoundaryStoneReference from = PlaceStone(source);
        BoundaryStoneReference to = PlaceStone(destination);
        actor.inventory[0].SetDefaults(ModContent.ItemType<ShadowPuppetThreadSeal>());
        MoveTo(actor, source);
        UseSeal(actor);
        Require(LiveBoss() == null, "unlit source rejected");
        Require(BoundaryStoneSystem.TryActivate(actor, source.X, source.Y) == BoundaryStoneActivation.FirstBiomeDiscovery,
            "source lit as forest");
        MoveTo(actor, destination);
        Require(BoundaryStoneSystem.TryActivate(actor, destination.X, destination.Y) == BoundaryStoneActivation.Lit,
            "second forest stone lit");
        int sealCount = actor.inventory[0].stack;
        Require(BoundaryStoneTravelSystem.TryTravel(actor, to, from) == BoundaryStoneResult.Travelled
            && Vector2.Distance(actor.Center, source.ToWorldCoordinates(24, 60)) < 96
            && actor.inventory[0].stack == sealCount, "travel is free and arrives at the other lit stone");
        MoveTo(actor, destination);
        actor.Center += new Vector2(0, -400);
        UseSeal(actor);
        Require(LiveBoss() == null, "out of reach rejected");

        MoveTo(actor, source);
        Point16 vanillaSpawn = new(source.X + 12, source.Y);
        Vector2 vanillaPosition = vanillaSpawn.ToWorldCoordinates();
        int vanillaSlot = NPC.NewNPC(actor.GetSource_FromThis(), (int)vanillaPosition.X, (int)vanillaPosition.Y, NPCID.EyeofCthulhu);
        Require((uint)vanillaSlot < Main.maxNPCs, "the vanilla boss spawned");
        Vector2 beforeTravel = actor.position;
        Require(BoundaryStoneTravelSystem.TryTravel(actor, from, to) == BoundaryStoneResult.BossActive
            && BoundaryStoneTravelSystem.TryRest(actor, from) == BoundaryStoneResult.BossActive
            && actor.position == beforeTravel, "the vanilla boss blocks both stone actions");
        Main.npc[vanillaSlot].active = false;
        Require(BoundaryStoneTravelSystem.TryRest(actor, from) == BoundaryStoneResult.Rested,
            "rest resumes when the vanilla boss leaves");
        Mod.Logger.Info("SHADOW_PUPPET_CHECK old world stones lit, free travel succeeded, vanilla boss blocked both stone actions");
        actor.dead = true;
        UseSeal(actor);
        Require(LiveBoss() == null, "dead player cannot use the seal at a lit stone");
        actor.dead = false;
        SetTemporarySand(source, true);
        UseSeal(actor);
        Require(LiveBoss() == null, "non-forest terrain rejected");
        SetTemporarySand(source, false);
        UseSeal(actor);
        ShadowPuppetBoss boss = LiveBoss() ?? throw new InvalidOperationException("valid seal use did not summon");
        UseSeal(actor);
        Require(Main.npc.Count(n => n.active && n.ModNPC is ShadowPuppetBoss) == 1, "repeat summon rejected");
        Require(BoundaryStoneTravelSystem.TryTravel(actor, from, to) == BoundaryStoneResult.BossActive
            && BoundaryStoneTravelSystem.TryRest(actor, from) == BoundaryStoneResult.BossActive, "both stone actions locked");
        Mod.Logger.Info("SHADOW_PUPPET_CHECK authority accepted only the reachable lit forest stone and locked travel/rest");

        NextBeat(boss);
        Require(Field(boss, "move") == "Lunge", "act one starts with lunge");
        PostureAttack lunge = AimAtActor(boss, actor);
        SetTick(lunge.ParryOpensAtTick.Value - 1);
        Require(Press(boss, actor, lunge.Id) == PosturePressResult.OutsideWindow, "early V rejected");
        SetTick(lunge.ParryOpensAtTick.Value);
        Require(Press(boss, actor, lunge.Id + 1) == PosturePressResult.Stale, "wrong segment ID rejected");
        Require(Press(boss, actor, lunge.Id) == PosturePressResult.Parried
            && Press(boss, actor, lunge.Id) == PosturePressResult.Stale, "first eligible V accepted once");
        boss.AI();
        Require(Field(boss, "beat") == "Cancelled" && Posture(boss).Qi == 70, "lunge cancelled and Qi debited once");
        int health = actor.statLife;
        NextBeat(boss);
        NextBeat(boss);
        Require(actor.statLife == health, "parried lunge did not hurt");

        Require(Field(boss, "move") == "Reversal", "reversal follows lunge");
        PostureAttack firstCut = AimAtActor(boss, actor);
        int direction = Read<int>(boss, "facing");
        ExpectImpact(boss, actor, true);
        Require(Press(boss, actor, firstCut.Id) == PosturePressResult.Stale, "V rejected after resolution");
        NextBeat(boss);
        PostureAttack secondCut = AimAtActor(boss, actor);
        Require(secondCut.Id == firstCut.Id + 1 && Read<int>(boss, "facing") == -direction, "second cut flips and has its own ID");
        ExpectImpact(boss, actor, true);
        NextBeat(boss);
        NextBeat(boss);

        Require(Field(boss, "move") == "Fan", "ordinary fan follows the two cuts");
        NextBeat(boss);
        var shuttles = Shuttles();
        Require(shuttles.Length == 5, "fan fired five regular shuttles");
        actor.Center = shuttles[0].Center;
        ResetHurt(actor);
        shuttles[0].ModProjectile.AI();
        Require(actor.statLife < actor.statLifeMax2 && !shuttles[0].active, "shuttle damage and removal use server collision");
        ClearShuttles();
        MoveTo(actor, source);
        NextBeat(boss);
        NextBeat(boss);

        Require(Field(boss, "move") == "Drop", "gold drop closes phase one");
        PostureAttack gold = Read<PostureAttack>(boss, "strike");
        Require(gold.Cue == PostureCue.Gold && Press(boss, actor, gold.Id) == PosturePressResult.Stale, "gold ignores V");
        VerifyTelegraphWire(boss);
        actor.Center = Read<Vector2>(boss, "mark") + new Vector2(160, 0);
        ExpectImpact(boss, actor, false);
        NextBeat(boss);
        Require(Field(boss, "beat") == "Recovery", "gold drop opens recovery");
        NPC.HitModifiers exposed = default;
        exposed.Defense = StatModifier.Default;
        boss.ModifyIncomingHit(ref exposed);
        Require(exposed.Defense.ApplyTo(12) == 6, "back exposure cuts armor in half");
        Mod.Logger.Info("SHADOW_PUPPET_CHECK red V edges, cancelled lunge, two opposite cuts, five shuttles and gold dodge passed");

        MoveTo(actor, source);
        BreakQi(boss, actor);
        var beforeExecution = Posture(boss);
        var retiredWindow = beforeExecution.ExecutionWindow.Value;
        ulong retiredEncounter = Read<ulong>(boss, "encounterId");
        int executionDamage = boss.NPC.lifeMax * 15 / 100;
        Require(boss.NPC.life == boss.NPC.lifeMax && Field(boss, "beat") == "Exhausted", "first exhaustion begins at full HP");
        actor.Center = boss.NPC.Center + new Vector2(74, 0);
        SetTick(retiredWindow.OpenedAtTick + 37);
        var jingyuan = actor.GetModPlayer<JingyuanPlayer>();
        typeof(JingyuanPlayer).GetMethod("AcceptProfile", NonPublicInstance)
            .Invoke(jingyuan, new object[] { 0, 10 });
        UseSeal(actor);
        Require(boss.NPC.active && boss.NPC.life == boss.NPC.lifeMax - executionDamage
            && boss.NPC.life > boss.NPC.lifeMax / 2 && !Read<bool>(boss, "secondAct"),
            "execution deals exactly 15% max HP and does not skip to phase two");
        Require(jingyuan.Current == 45 && !Execute(boss, actor) && jingyuan.Current == 45
            && !world.FirstVictory && beforeExecution.ExecutionWindow == null,
            "first execution restores 35 Jingyuan and the spent window cannot be credited twice");
        SetTick(retiredWindow.OpenedAtTick + 209);
        boss.AI();
        Require(Posture(boss) == beforeExecution && Posture(boss).Qi == 0 && Field(boss, "beat") == "Exhausted",
            "nonlethal execution leaves the remainder of the original exhaustion intact");
        SetTick(retiredWindow.OpenedAtTick + 210);
        boss.AI();
        Require(Posture(boss) != beforeExecution && Posture(boss).Qi == 100
            && Read<ulong>(boss, "encounterId") != retiredEncounter && !Execute(boss, actor),
            "original deadline re-registers a live posture and keeps the old window closed");
        Mod.Logger.Info("SHADOW_PUPPET_CHECK 15% nonlethal execution at full HP, same-window rejection and re-registration at original deadline passed");

        MoveTo(actor, source);
        boss.NPC.life = boss.NPC.lifeMax / 2;
        boss.AI();
        NextBeat(boss);
        Require(Field(boss, "move") == "Stitch", "half health starts phase two");
        for (int i = 0; i < 3; i++)
        {
            PostureAttack stitch = AimAtActor(boss, actor);
            int[] windups = { 27, 23, 50 };
            Require(stitch.ImpactTick - Main.GameUpdateCount == (ulong)windups[i], $"stitch windup {i + 1}");
            if (i == 0)
                Require(BossPostureSystem.ResolvePress(actor, retiredEncounter, stitch.Id) == PosturePressResult.Stale
                    && Press(boss, actor, retiredWindow.Id) == PosturePressResult.Stale,
                    "old encounter and old attack IDs cannot address the current red window");
            if (i < 2)
                ParryAtImpact(boss, actor, stitch);
            else
                ExpectImpact(boss, actor, true);
            NextBeat(boss);
        }
        NextBeat(boss);
        Require(Field(boss, "move") == "Echoes", "echoes follow the three stitches");
        NextBeat(boss);
        shuttles = Shuttles();
        Require(shuttles.Length == 3 && shuttles.Select(p => p.Center.X).Distinct().Count() == 3,
            "one shuttle from each of three distinct echo origins");
        ClearShuttles();
        MoveTo(actor, source);
        NextBeat(boss);
        NextBeat(boss);
        Require(Field(boss, "move") == "RingToNeedle" && Read<PostureAttack>(boss, "strike").Cue == PostureCue.Gold,
            "finishing move starts gold");
        actor.Center = Read<Vector2>(boss, "mark");
        ExpectImpact(boss, actor, true);
        NextBeat(boss);
        PostureAttack needle = AimAtActor(boss, actor);
        Require(needle.Cue == PostureCue.Red, "gold resolves before the new red warning");
        VerifyTelegraphWire(boss);
        ParryAtImpact(boss, actor, needle);
        BreakQi(boss, actor);
        var opened = Posture(boss).ExecutionWindow.Value;
        Require(Field(boss, "beat") == "Exhausted" && Posture(boss).Qi == 0, "breaking red enters exhaustion");
        actor.Center += new Vector2(360, 0);
        Require(!Execute(boss, actor), "out-of-reach execution rejected");
        SetTick(opened.OpenedAtTick + 209);
        boss.AI();
        Require(Posture(boss).ExecutionWindow == opened, "exhaustion still open at tick 209");
        SetTick(opened.OpenedAtTick + 210);
        boss.AI();
        Require(Posture(boss).ExecutionWindow == null && Posture(boss).Qi == 100 && !Execute(boss, actor),
            "exhaustion ends at 210 ticks and restores Qi");
        Mod.Logger.Info("SHADOW_PUPPET_CHECK fast-fast-slow, three echoes, gold hit then red, Qi break and 210-tick timeout passed");

        MoveTo(actor, source);
        BreakQi(boss, actor);
        VerifyVictories(actor, world, boss, source, destination, from, to, executionDamage);
    }

    private void VerifyVictories(Player actor, ShadowPuppetEncounter world, ShadowPuppetBoss boss,
        Point16 source, Point16 destination, BoundaryStoneReference from, BoundaryStoneReference to, int executionDamage)
    {
        var training = ReceiveJournal(actor, opened: true);
        int startingLevel = training.Level;
        Player[] previous = Main.player.Skip(1).Take(3).ToArray();
        var unopened = new Player { whoAmI = 1, active = true };
        var spectator = new Player { whoAmI = 2, active = true };
        var pending = new Player { whoAmI = 3, active = true };
        int xpEvents = 0;
        void CollectExperience(Player awarded, int xp)
        {
            Require((awarded == actor || awarded == unopened || awarded == pending) && xp == 200,
                "authority XP notification names a participating player and 200 XP");
            xpEvents++;
        }
        ShadowPuppetEncounter.FirstVictoryExperienceEarned += CollectExperience;
        try
        {
            boss.NPC.life = executionDamage;
            actor.Center = boss.NPC.Center + new Vector2(74, 0);
            Main.player[1] = unopened;
            Main.player[2] = spectator;
            Main.player[3] = pending;
            unopened.Center = spectator.Center = pending.Center = actor.Center;
            var unopenedTraining = ReceiveJournal(unopened, opened: false);
            var spectatorTraining = ReceiveJournal(spectator, opened: true);
            var pendingTraining = pending.GetModPlayer<DustTraining>();
            pendingTraining.LoadData(new TagCompound { ["journalVersion"] = 2, ["level"] = startingLevel, ["xp"] = 27 });
            boss.NPC.PlayerInteraction(unopened.whoAmI);
            boss.NPC.PlayerInteraction(pending.whoAmI);
            UseSeal(actor);
            Require(!boss.NPC.active && !Execute(boss, actor), "lethal execution resolves once through the held seal");
            Require(world.FirstVictory && xpEvents == 3 && CountItems<ChangshengWuxiang>() == 1
                && CountItems<ShadowPuppetTrainingNotes>() == 3, "first defeat yields one manual, three notes and one event per participant");
            Require(training.Level == startingLevel + 2 && training.Experience == 67,
                "the open journal receives 200 victory XP plus the existing 40 field XP");
            Require(!unopenedTraining.Opened && unopenedTraining.Experience == 27
                && spectatorTraining.Level == startingLevel && spectatorTraining.Experience == 27
                && pendingTraining.Level == startingLevel && pendingTraining.Experience == 27,
                "unopened journals, spectators and profiles awaiting the handshake earn no XP");
            int thread = CountItems<ShadowPuppetThread>();
            Require(thread is >= 4 and <= 6, "first defeat also yields four to six shadow threads");
            MoveTo(actor, source);
            Require(BoundaryStoneTravelSystem.TryRest(actor, from) == BoundaryStoneResult.Rested
                && BoundaryStoneTravelSystem.TryTravel(actor, from, to) == BoundaryStoneResult.Travelled, "travel and rest resume");
            MoveTo(actor, destination);
            UseSeal(actor);
            var rematch = LiveBoss() ?? throw new InvalidOperationException("rematch at a second lit forest stone failed");
            rematch.NPC.PlayerInteraction(actor.whoAmI);
            rematch.NPC.StrikeNPC(new NPC.HitInfo { Damage = rematch.NPC.life }, noPlayerInteraction: true);
            Require(!rematch.NPC.active && CountItems<ChangshengWuxiang>() == 1 && CountItems<ShadowPuppetTrainingNotes>() == 4
                && xpEvents == 3 && CountItems<ShadowPuppetThread>() - thread is >= 4 and <= 6,
                "repeat victory adds four to six threads and one note without repeating first rewards");
            Require(training.Level == startingLevel + 2 && training.Experience == 67, "repeat victory adds no bonus XP");
            VerifySavedJournal(training);
            SaveCharacter(actor);
        }
        finally
        {
            ShadowPuppetEncounter.FirstVictoryExperienceEarned -= CollectExperience;
            Array.Copy(previous, 0, Main.player, 1, previous.Length);
        }
        Mod.Logger.Info("SHADOW_PUPPET_CHECK lethal execution, 4–6 shadow threads and one normal note per kill, first manual/2 bonus notes/XP event once, travel and rest recovery passed");
        Mod.Logger.Info("SHADOW_PUPPET_CHECK journal credited 200 victory XP once to the recognized open profile, kept vanilla flags and saved the resulting character");
    }

    private static DustTraining ReceiveJournal(Player player, bool opened)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((byte)64);
        writer.Write(opened);
        writer.Write((byte)1);
        writer.Write((byte)27);
        writer.Write((byte)2);
        writer.Write(LegacyBosses);
        writer.Write(new byte[9]);
        writer.Flush();
        stream.Position = 0;
        using var reader = new BinaryReader(stream);
        ModContent.GetInstance<GameMod>().HandlePacket(reader, player.whoAmI);
        return player.GetModPlayer<DustTraining>();
    }

    private static void VerifySavedJournal(DustTraining training)
    {
        var saved = new TagCompound();
        training.SaveData(saved);
        Require(training.Opened && training.Pattern == 2 && saved.GetInt("bosses") == LegacyBosses,
            "journal remains open with the same pattern and vanilla first-victory flags");
    }

    private static void SaveCharacter(Player actor)
    {
        actor.name = "Curtainfall Journal";
        var save = typeof(Player).GetMethod("InternalSavePlayerFile", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new MissingMethodException(typeof(Player).FullName, "InternalSavePlayerFile");
        save.Invoke(null, new object[] { new PlayerFileData(PlayerSavePath, false)
        {
            Metadata = FileMetadata.FromCurrentSettings(FileType.Player),
            Player = actor
        } });
    }

    private static void UseSeal(Player actor)
    {
        actor.itemTime = 0;
        actor.HeldItem.ModItem.UseItem(actor);
    }

    private static ShadowPuppetBoss LiveBoss() =>
        Main.npc.Where(n => n.active).Select(n => n.ModNPC).OfType<ShadowPuppetBoss>().SingleOrDefault();

    private static void MoveTo(Player actor, Point16 tile) =>
        actor.Center = tile.ToWorldCoordinates(18, 44);

    private static void PrepareArea(Point16 source, Point16 destination)
    {
        for (int x = source.X - 34; x <= destination.X + 34; x++)
        for (int y = source.Y - 22; y <= source.Y + 21; y++)
            Main.tile[x, y].ClearEverything();

        foreach (Point16 site in new[] { source, destination })
        {
            for (int x = site.X - 8; x <= site.X + 10; x++)
            {
                Tile tile = Main.tile[x, site.Y + BoundaryStoneTile.Height];
                tile.HasTile = true;
                tile.TileType = TileID.Stone;
            }
        }
    }

    private static void SetTemporarySand(Point16 stone, bool active)
    {
        for (int x = stone.X - 24; x <= stone.X - 10; x++)
        for (int y = stone.Y - 12; y <= stone.Y + 2; y++)
        {
            Tile tile = Main.tile[x, y];
            tile.HasTile = active;
            tile.TileType = active ? TileID.Sand : (ushort)0;
        }
    }

    private static BoundaryStoneReference PlaceStone(Point16 site)
    {
        int type = ModContent.TileType<BoundaryStoneTile>();
        Point16 origin = TileObjectData.GetTileData(type, 0).Origin;
        int x = site.X + origin.X;
        int y = site.Y + origin.Y;
        Require(TileObject.CanPlace(x, y, type, 0, 1, out TileObject placement) && TileObject.Place(placement), "stone placed");
        TileObjectData.CallPostPlacementPlayerHook(x, y, type, 0, 1, placement.alternate, placement);
        Require(BoundaryStoneEntity.TryGetAt(x, y, out BoundaryStoneEntity stone), "stone entity created");
        return new(site, stone.ID);
    }

    private static void ResetHurt(Player actor)
    {
        actor.statLife = actor.statLifeMax2;
        actor.immune = false;
        actor.immuneTime = 0;
        Array.Clear(actor.hurtCooldowns);
    }

    private static void ExpectImpact(ShadowPuppetBoss boss, Player actor, bool damage)
    {
        ResetHurt(actor);
        NextBeat(boss);
        Require(Field(boss, "beat") == "Impact" && (actor.statLife < actor.statLifeMax2) == damage,
            $"{Field(boss, "move")} impact expected damage={damage}, health={actor.statLife}");
    }

    private static PostureAttack AimAtActor(ShadowPuppetBoss boss, Player actor)
    {
        actor.Center = Read<Vector2>(boss, "origin") + Read<Vector2>(boss, "aim") * 116f;
        return Read<PostureAttack>(boss, "strike");
    }

    private static PosturePressResult Press(ShadowPuppetBoss boss, Player player, ulong strike) =>
        BossPostureSystem.ResolvePress(player, Read<ulong>(boss, "encounterId"), strike);

    private static void ParryAtImpact(ShadowPuppetBoss boss, Player actor, PostureAttack strike)
    {
        SetTick(strike.ImpactTick);
        Require(Press(boss, actor, strike.Id) == PosturePressResult.Parried, $"impact-tick V accepted for {strike.Id}");
        boss.AI();
    }

    private static void BreakQi(ShadowPuppetBoss boss, Player actor)
    {
        for (int tickJump = 0; tickJump < 40 && !Posture(boss).ExecutionWindow.HasValue; tickJump++)
        {
            NextBeat(boss);
            if (Field(boss, "beat") == "Warning" && Read<PostureAttack>(boss, "strike") is { Cue: PostureCue.Red })
                ParryAtImpact(boss, actor, AimAtActor(boss, actor));
        }
        Require(Posture(boss).ExecutionWindow is not null, "AI routine yields enough red segments to break Qi");
    }

    private static T Read<T>(ShadowPuppetBoss boss, string field) =>
        (T)typeof(ShadowPuppetBoss).GetField(field, NonPublicInstance).GetValue(boss);

    private static string Field(ShadowPuppetBoss boss, string field) => Read<object>(boss, field).ToString();
    private static BossPosture Posture(ShadowPuppetBoss boss) => Read<BossPosture>(boss, "posture");

    private static bool Execute(ShadowPuppetBoss boss, Player player) =>
        (bool)typeof(ShadowPuppetBoss).GetMethod("TryExecute", NonPublicInstance).Invoke(boss, new object[] { player });

    private static void NextBeat(ShadowPuppetBoss boss)
    {
        SetTick(Read<ulong>(boss, "until"));
        boss.AI();
    }

    private static void SetTick(ulong tick) => Clock.SetValue(null, (uint)tick);

    private static Projectile[] Shuttles() =>
        Main.projectile.Where(p => p.active && p.ModProjectile is ShadowPuppetShuttle).ToArray();

    private static void ClearShuttles()
    {
        foreach (Projectile shuttle in Shuttles())
            shuttle.Kill();
    }

    private static void VerifyTelegraphWire(ShadowPuppetBoss boss)
    {
        using var packet = new MemoryStream();
        using var writer = new BinaryWriter(packet);
        using var reader = new BinaryReader(packet);
        boss.SendExtraAI(writer);
        writer.Flush();
        packet.Position = 0;
        var replica = new ShadowPuppetBoss();
        replica.ReceiveExtraAI(reader);
        Require(Field(replica, "beat") == "Warning" && Field(replica, "move") == Field(boss, "move")
            && Field(replica, "shape") == Field(boss, "shape")
            && Read<int>(replica, "facing") == Read<int>(boss, "facing")
            && Read<int>(replica, "visualTicks") == Read<int>(boss, "visualTicks")
            && Read<Vector2>(replica, "origin") == Read<Vector2>(boss, "origin")
            && Read<Vector2>(replica, "aim") == Read<Vector2>(boss, "aim")
            && Read<Vector2>(replica, "mark") == Read<Vector2>(boss, "mark"), "telegraph snapshot round-trip");
    }

    private static int CountItems<T>() where T : ModItem =>
        Main.item.Where(i => i.active && i.type == ModContent.ItemType<T>()).Sum(i => i.stack);

    private static void Require(bool expected, string detail)
    {
        if (!expected)
            throw new InvalidOperationException("SHADOW_PUPPET_CHECK FAIL " + detail);
    }
}
