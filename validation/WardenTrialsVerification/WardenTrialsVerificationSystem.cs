using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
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
using Terraria.Net;
using Terraria.Net.Sockets;
using Terraria.ObjectData;

namespace WardenTrialsVerification;

public sealed class WardenTrialsVerificationSystem : ModSystem
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const byte ResultOpcode = 147;
    private static readonly FieldInfo Clock = typeof(Main).GetField("_gameUpdateCount", Static);
    private static readonly MethodInfo ReadAction = typeof(BoundaryStoneTravelSystem).GetMethod("ReadAction", Static);
    private static readonly MethodInfo ReadResult = typeof(WardenTrials).GetMethod("ReadResult", Static);
    private static readonly MethodInfo ScaleDamage = typeof(WardenTrials).GetMethod("ScaleDamage", Static);
    private static readonly Func<bool>[] Victory =
    [
        () => ModContent.GetInstance<ShadowPuppetEncounter>().FirstVictory,
        () => ModContent.GetInstance<RampartWardenEncounter>().FirstVictory,
        () => ModContent.GetInstance<RimeArbiterEncounter>().FirstVictory,
        () => ModContent.GetInstance<ShaleveilWardenEncounter>().FirstVictory,
        () => ModContent.GetInstance<BreakwaterHelmsmithEncounter>().FirstVictory
    ];

    public override void PostWorldLoad()
    {
        switch (Environment.GetEnvironmentVariable("PHOB51_SCENARIO"))
        {
            case "fight" when Main.dedServ:
                Fight();
                break;
            case "reload" when Main.dedServ:
                Reload();
                break;
        }
    }

    private static string CharacterPath => Path.ChangeExtension(Main.ActiveWorldFileData.Path, ".plr");

    private void Fight()
    {
        uint initialTick = Main.GameUpdateCount;
        var oldPlayers = Main.player.Take(4).ToArray();
        var sockets = new CaptureSocket[oldPlayers.Length];
        var oldConnections = Netplay.Clients.Take(sockets.Length).Select(c => (c.Socket, c.State, c.IsActive)).ToArray();
        var actor = MakePlayer(0);
        var partner = MakePlayer(1);
        var observer = MakePlayer(2);
        var dropout = MakePlayer(3);
        Array.Copy(new[] { actor, partner, observer, dropout }, Main.player, sockets.Length);
        try
        {
            for (int i = 0; i < sockets.Length; i++)
            {
                sockets[i] = new CaptureSocket();
                Netplay.Clients[i].Socket = sockets[i];
                Netplay.Clients[i].State = 10;
                Netplay.Clients[i].IsActive = true;
            }
            Require(Enumerable.Range(0, 16).All(id => Decode((byte)id) != null) && Decode(16) == null
                && Decode(11, 1) == null, "legacy actions 0–10, trial actions 11–15, unknown and excess bytes");
            Require(Language.Exists("Mods.DrunkenTwinForms.WardenTrials.Title"), "load localized trial data");
            Require(Victory.All(flag => !flag()), "old world starts without wins");
            CheckLegacyCharacter(actor);
            VerifyBossLifeSync();

            Main.hardMode = NPC.downedBoss3 = NPC.downedMechBoss1 = NPC.downedPlantBoss
                = NPC.downedGolemBoss = NPC.downedMoonlord = true;
            int y = Math.Min(Main.spawnTileY - 35, (int)Main.worldSurface - 25);
            var forest = new Point16(Main.spawnTileX + 10, y);
            var rampart = new Point16(forest.X + 100, y);
            var snow = new Point16(rampart.X + 100, y);
            var desert = new Point16(snow.X + 100, y);
            var beach = new Point16(140, y);
            Point16[] sites = [forest, rampart, snow, desert, beach];
            Main.dungeonX = rampart.X;
            ushort[] floors = [TileID.Stone, TileID.Stone, TileID.SnowBlock, TileID.Sandstone, TileID.Sand];
            for (int i = 0; i < sites.Length; i++)
            {
                Place(sites[i], floors[i]);
                MoveTo(actor, sites[i]);
                Require(BoundaryStoneSystem.TryActivate(actor, sites[i].X, sites[i].Y) is
                    BoundaryStoneActivation.Lit or BoundaryStoneActivation.FirstBiomeDiscovery, "light fixture " + i);
            }

            for (int i = 0; i < sites.Length; i++)
            {
                foreach (var player in new[] { actor, partner, observer, dropout })
                    MoveTo(player, sites[i]);
                var trial = Decode((byte)(11 + i));
                trial(actor);
                Require(Live() == null, "locked trial " + i);
                int before = CountDrops();
                if (i == 0)
                {
                    actor.inventory[0].SetDefaults(ModContent.ItemType<ShadowPuppetThreadSeal>());
                    actor.HeldItem.ModItem.UseItem(actor);
                }
                else
                    Decode((byte)(1 + i * 2))(actor);
                NPC normal = Live() ?? throw Failure("normal spawn " + i);
                int normalHealth = normal.lifeMax;
                Require((int)ScaleDamage.Invoke(null, [normal, 25]) == 25, "ordinary damage stays unchanged");
                Kill(normal, actor);
                Require(Victory[i]() && CountDrops() > before && sockets[0].Results.Count == i, "normal victory and loot " + i);
                if (i > 0)
                {
                    MoveTo(actor, forest);
                    trial(actor);
                    Require(Live() == null, "wrong venue " + i);
                    MoveTo(actor, sites[i]);
                }

                trial(actor);
                NPC boss = Live() ?? throw Failure("trial spawn " + i);
                Require(boss.life == normalHealth + normalHealth / 4 && boss.lifeMax == boss.life, "trial scaled baseline health " + i);
                Require((int)ScaleDamage.Invoke(null, [boss, 25]) == 30, "trial adds twenty percent to strike damage");
                trial(actor);
                Require(Live() == boss, "existing trial cannot be restarted while active");
                RegisterStrike(boss, partner);
                RegisterStrike(boss, dropout);

                uint started = Main.GameUpdateCount;
                Require(Hurt(actor, boss) > 0, "server accepted a real wound");
                Require(Hurt(actor, boss) == 0, "cooldown blocked a repeated wound");
                Clock.SetValue(null, started + 60u);
                Require(Hurt(partner, boss, immune: true) == 0, "immunity blocked wound");
                var disconnected = Main.player[3];
                disconnected.GetModPlayer<WardenTrialPlayer>().PlayerDisconnect();
                disconnected.GetModPlayer<SharedEntryPlayer>().PlayerDisconnect();
                Main.player[3] = MakePlayer(3);
                MoveTo(Main.player[3], sites[i]);
                RegisterStrike(boss, Main.player[3]);
                int trialTicks = (120 + 30 * i) * 60;
                Clock.SetValue(null, started + (uint)trialTicks);
                int lootBeforeTrial = CountDrops();
                Kill(boss, actor);
                Require(CountDrops() == lootBeforeTrial && Victory[i](), "trial pays no material loot " + i);
                Require(sockets[0].Results.Count == i + 1 && sockets[1].Results.Count == i + 1
                    && sockets[2].Results.Count == 0 && sockets[3].Results.Count == 0, "only continuous contributors received a result " + i);
                Require(sockets[0].Results[i] == (i, trialTicks, 1) && sockets[1].Results[i] == (i, trialTicks, 0),
                    "authority uses full-run ticks and only applied hurt events " + i);
                boss.checkDead();
                Require(sockets[0].Results.Count == i + 1, "duplicate death cannot settle again");
                Deliver(sockets[0].Frames[i], actor);
                Deliver(sockets[1].Frames[i], partner);
                var entry = Save(actor).GetList<TagCompound>("wardenTrialRecords")[i];
                var clean = Save(partner).GetList<TagCompound>("wardenTrialRecords")[i];
                Require(entry.GetByte("honors") == 1 && clean.GetByte("honors") == 7, "timed versus whole-run no-hit grade " + i);
                Main.player[3] = dropout = MakePlayer(3);
                Mod.Logger.Info($"WARDEN_TRIAL_CHECK PASS warden={i} normal loot, +25% health, owner packets, no loot, ticks={trialTicks}, hits 1/0");
            }

            MoveTo(actor, forest);
            MoveTo(observer, forest);
            foreach (Player player in new[] { partner, dropout })
                MoveTo(player, beach);
            Decode(11)(actor);
            NPC abandoned = Live() ?? throw Failure("trial before retreat");
            RegisterStrike(abandoned, actor);
            actor.dead = true;
            actor.GetModPlayer<WardenTrialPlayer>().UpdateDead();
            Require(!abandoned.GetGlobalNPC<WardenTrialNPC>().PreAI(abandoned) && Live() == null
                && sockets[0].Results.Count == 5, "party defeat ends the trial while a spectator is still watching");
            actor.dead = false;
            actor.statLife = actor.statLifeMax2;
            Decode(11)(actor);
            NPC restarted = Live() ?? throw Failure("trial restart after retreat");
            Clock.SetValue(null, Main.GameUpdateCount + 7201u);
            Kill(restarted, actor);
            Require(sockets[0].Results.Count == 6 && sockets[0].Results[^1] == (0, 7201, 0),
                "fresh run clears prior hurt count and accepts a late no-hit victory");
            Deliver(sockets[0].Frames[^1], actor);
            var data = actor.GetModPlayer<WardenTrialPlayer>();
            var shadow = Save(actor).GetList<TagCompound>("wardenTrialRecords")[0];
            Require(shadow.GetByte("honors") == 3 && shadow.GetInt("bestTime") == 7200 && shadow.GetInt("bestHits") == 0,
                "separate timed and no-hit runs cannot award perfect");
            var toggle = typeof(WardenTrialPlayer).GetMethod("ToggleDisplay", Instance);
            var wardenType = toggle.GetParameters()[0].ParameterType;
            Require((bool)toggle.Invoke(data, [Enum.ToObject(wardenType, 0)]), "earned honor can be displayed");
            SaveCharacter(actor);

            Decode(11)(actor);
            Require(Live() != null && sockets[0].Results.Count == 6, "save world with an unfinished trial");
            Mod.Logger.Info("WARDEN_TRIAL_CHECK PASS retreat, restart, late no-hit, combined honors and character save");
        }
        finally
        {
            for (int i = 0; i < sockets.Length; i++)
                (Netplay.Clients[i].Socket, Netplay.Clients[i].State, Netplay.Clients[i].IsActive) = oldConnections[i];
            Array.Copy(oldPlayers, Main.player, oldPlayers.Length);
            Clock.SetValue(null, initialTick);
        }
        WorldFile.SaveWorld();
        Mod.Logger.Info("WARDEN_TRIAL_CHECK PASS fight");
    }

    private void VerifyBossLifeSync()
    {
        VerifyBossLifeSync<ShadowPuppetBoss>("shadow puppet");
        VerifyBossLifeSync<RampartWardenBoss>("rampart warden");
        VerifyBossLifeSync<RimeArbiterBoss>("rime arbiter");
        VerifyBossLifeSync<ShaleveilWardenBoss>("shaleveil warden");
        VerifyBossLifeSync<BreakwaterHelmsmithBoss>("breakwater helmsmith");
        Mod.Logger.Info("WARDEN_TRIAL_CHECK PASS five boss lifeMax/life snapshots (trial full, wounded at ordinary cap, same-type reuse)");
    }

    private static void VerifyBossLifeSync<T>(string name) where T : ModNPC
    {
        int type = ModContent.NPCType<T>();
        var source = new NPC();
        source.SetDefaults(type);
        int ordinaryMax = source.lifeMax;
        Require(ordinaryMax > 1, name + " has an ordinary max health");

        int trialMax = ordinaryMax + ordinaryMax / 4;
        source.lifeMax = trialMax;
        source.life = trialMax;
        var fullReplica = new NPC();
        fullReplica.SetDefaults(type);
        VerifyBossLifeSnapshot(source, fullReplica, name + " trial full health");

        source.life = ordinaryMax;
        var freshReplica = new NPC();
        freshReplica.SetDefaults(type);
        VerifyBossLifeSnapshot(source, freshReplica, name + " trial wounded at ordinary max");
        Require(freshReplica.lifeMax == trialMax && freshReplica.life == ordinaryMax,
            name + " reconnect preserves trial damage at ordinary max");

        source.life = ordinaryMax / 2;
        VerifyBossLifeSnapshot(source, freshReplica, name + " trial wounded below ordinary max");

        source.SetDefaults(type);
        int restoredMax = source.lifeMax;
        Require(restoredMax == ordinaryMax, name + " same-type reuse restores the ordinary max");
        source.life = restoredMax;
        VerifyBossLifeSnapshot(source, freshReplica, name + " same-type ordinary reuse");
    }

    private static void VerifyBossLifeSnapshot(NPC source, NPC replica, string detail)
    {
        using var packet = new MemoryStream();
        using var writer = new BinaryWriter(packet);
        using var reader = new BinaryReader(packet);
        source.GetGlobalNPC<WardenTrialNPC>().SendExtraAI(source, default, writer);
        writer.Flush();
        packet.Position = 0;
        replica.GetGlobalNPC<WardenTrialNPC>().ReceiveExtraAI(replica, default, reader);
        Require(packet.Position == packet.Length && replica.lifeMax == source.lifeMax && replica.life == source.life,
            detail + " serializes authoritative max/current health");
    }

    private void Reload()
    {
        Require(Victory.All(flag => flag()) && Live() == null, "five world flags persisted and active trial did not persist");
        Require(File.Exists(Path.ChangeExtension(CharacterPath, ".tplr")), "modded character file exists");
        var actor = Player.LoadPlayer(CharacterPath, false).Player;
        var saved = Save(actor);
        var entries = saved.GetList<TagCompound>("wardenTrialRecords");
        Require(entries.Count == 5 && entries[0].GetInt("time") == 7201 && entries[0].GetInt("hits") == 0
            && entries[0].GetInt("bestTime") == 7200 && entries[0].GetByte("honors") == 3
            && saved.ContainsKey("wardenTrialDisplay") && saved.GetInt("wardenTrialDisplay") == 0,
            "character honors, separate bests and selected display survived reload");
        CheckLegacyCharacter(MakePlayer(4));
        Mod.Logger.Info("WARDEN_TRIAL_CHECK PASS reload");
    }

    private static void RegisterStrike(NPC npc, Player player)
    {
        npc.PlayerInteraction(player.whoAmI);
        npc.StrikeNPC(new NPC.HitInfo { Damage = 1, SourceDamage = 1 }, noPlayerInteraction: true);
    }

    private static void Kill(NPC npc, Player player)
    {
        if (npc.ModNPC is BreakwaterHelmsmithBoss sea)
            sea.GetType().GetField("boilerOpen", Instance).SetValue(sea, true);
        npc.PlayerInteraction(player.whoAmI);
        npc.StrikeNPC(new NPC.HitInfo { Damage = npc.life, SourceDamage = npc.life }, noPlayerInteraction: true);
        Require(!npc.active, "engine NPC death and loot executed for " + npc.TypeName);
    }

    private static double Hurt(Player target, NPC boss, bool immune = false)
    {
        if (immune)
            target.hurtCooldowns[ImmunityCooldownID.Bosses] = 10;
        double dealt = target.Hurt(PlayerDeathReason.ByNPC(boss.whoAmI), 25, 1, quiet: true,
            cooldownCounter: ImmunityCooldownID.Bosses);
        if (immune)
            Array.Clear(target.hurtCooldowns);
        return dealt;
    }

    private static void Place(Point16 site, ushort floor)
    {
        int ground = site.Y + BoundaryStoneTile.Height;
        for (int x = site.X - 35; x <= site.X + 35; x++)
        for (int y = site.Y - 20; y <= ground + 14; y++)
        {
            Tile tile = Main.tile[x, y];
            tile.ClearEverything();
            if (y >= ground)
            {
                tile.HasTile = true;
                tile.TileType = floor;
            }
        }
        int type = ModContent.TileType<BoundaryStoneTile>();
        Point16 origin = TileObjectData.GetTileData(type, 0).Origin;
        int px = site.X + origin.X, py = site.Y + origin.Y;
        Require(TileObject.CanPlace(px, py, type, 0, 1, out var placement) && TileObject.Place(placement), "place fixture stone");
        TileObjectData.CallPostPlacementPlayerHook(px, py, type, 0, 1, placement.alternate, placement);
    }

    private static void MoveTo(Player player, Point16 site)
    {
        player.Center = site.ToWorldCoordinates(18, 44);
        player.statLife = player.statLifeMax2;
        player.immune = false;
        player.immuneTime = 0;
        Array.Clear(player.hurtCooldowns);
    }

    private static void Deliver(byte[] payload, Player player)
    {
        int previousPlayer = Main.myPlayer;
        try
        {
            Main.netMode = NetmodeID.MultiplayerClient;
            Main.myPlayer = player.whoAmI;
            using var reader = new BinaryReader(new MemoryStream(payload));
            ((Action)ReadResult.Invoke(null, [reader]))();
        }
        finally
        {
            Main.netMode = NetmodeID.Server;
            Main.myPlayer = previousPlayer;
        }
    }

    private static Action<Player> Decode(params byte[] data)
    {
        using var reader = new BinaryReader(new MemoryStream(data));
        return (Action<Player>)ReadAction.Invoke(null, [reader]);
    }

    private static Player MakePlayer(int slot) => new() { whoAmI = slot, active = true, direction = 1, statLife = 500, statLifeMax2 = 500 };
    private static NPC Live() => Main.npc.SingleOrDefault(n => n.active && n.ModNPC is
        (ShadowPuppetBoss or RampartWardenBoss or RimeArbiterBoss or ShaleveilWardenBoss or BreakwaterHelmsmithBoss));
    private static int CountDrops() => Main.item.Where(item => item.active).Sum(item => item.stack);

    private static TagCompound Save(Player player)
    {
        var tag = new TagCompound();
        player.GetModPlayer<WardenTrialPlayer>().SaveData(tag);
        return tag;
    }

    private static void CheckLegacyCharacter(Player player)
    {
        player.GetModPlayer<WardenTrialPlayer>().LoadData(new TagCompound());
        Require(Save(player).Count == 0, "legacy character loads without invented records");
    }

    private static void SaveCharacter(Player player)
    {
        player.name = "Warden Trial Probe";
        var file = new PlayerFileData(CharacterPath, false)
        {
            Metadata = FileMetadata.FromCurrentSettings(FileType.Player), Player = player
        };
        typeof(Player).GetMethod("InternalSavePlayerFile", Static).Invoke(null, [file]);
    }

    private static InvalidOperationException Failure(string message) => new("WARDEN_TRIAL_CHECK FAIL " + message);
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw Failure(message);
    }

    private sealed class CaptureSocket : ISocket
    {
        internal List<(int Warden, int Ticks, int Hits)> Results { get; } = new();
        internal List<byte[]> Frames { get; } = new();

        public void AsyncSend(byte[] data, int offset, int size, SocketSendCallback callback, object state)
        {
            if (size >= 31 && data[offset + 2] == MessageID.ModPacket && data[offset + size - 27] == ResultOpcode)
            {
                var result = data.AsSpan(offset + size - 9, 9).ToArray();
                Frames.Add(result);
                using var reader = new BinaryReader(new MemoryStream(result));
                Results.Add((reader.ReadByte(), reader.ReadInt32(), reader.ReadInt32()));
            }
            callback?.Invoke(state);
        }

        public void Close() { }
        public bool IsConnected() => true;
        public void Connect(RemoteAddress address) => throw new NotSupportedException();
        public void AsyncReceive(byte[] data, int offset, int size, SocketReceiveCallback callback, object state) =>
            throw new NotSupportedException();
        public bool IsDataAvailable() => false;
        public void SendQueuedPackets() { }
        public bool StartListening(SocketConnectionAccepted callback) => false;
        public void StopListening() { }
        public RemoteAddress GetRemoteAddress() => new TcpAddress(System.Net.IPAddress.Loopback, 0);
    }
}
