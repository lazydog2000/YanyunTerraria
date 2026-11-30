using System;
using System.IO;
using System.Runtime.CompilerServices;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Content.NPCs.Bosses;

public sealed class BreakwaterHelmsmithEncounter : ModSystem
{
    internal const int RequiredStage = 8;
    internal const string Text = "Mods.DrunkenTwinForms.BreakwaterHelmsmith.";
    private const string VictoryTag = "firstVictory";
    private static readonly Color MessageColor = new(243, 204, 135);
    private readonly ConditionalWeakTable<object, RetryStone> failures = new();
    private sealed record RetryStone(BoundaryStoneReference Source);

    public bool FirstVictory { get; private set; }
    public event Action<BreakwaterHelmsmithBoss> Started;
    public event Action<BreakwaterHelmsmithBoss, Player, int> PlayerDamaged;
    public event Action<BreakwaterHelmsmithBoss, bool> Ended;

    internal static BreakwaterHelmsmithEncounter Instance => ModContent.GetInstance<BreakwaterHelmsmithEncounter>();

    public override void ClearWorld()
    {
        FirstVictory = false;
        failures.Clear();
    }

    public override void SaveWorldData(TagCompound tag)
    {
        if (FirstVictory)
            tag[VictoryTag] = true;
    }

    public override void LoadWorldData(TagCompound tag) => FirstVictory = tag.GetBool(VictoryTag);
    public override void NetSend(BinaryWriter writer) => writer.Write(FirstVictory);
    public override void NetReceive(BinaryReader reader) => FirstVictory = reader.ReadBoolean();

    internal static bool IsBeach(Point16 tile) =>
        BoundaryStoneSystem.ClassifyBiome(tile.X + 1, tile.Y + 2) == BoundaryStoneBiome.Ocean;

    internal static void RequestChallenge(Player player, bool retry, bool trial = false)
    {
        if (!MartialCombatMath.Authority || (uint)player.whoAmI >= Main.maxPlayers
            || !ReferenceEquals(Main.player[player.whoAmI], player) || !MartialCombatMath.Available(player)
            || player.CCed || player.noItems || BoundaryStoneTravelSystem.Instance.WorldSession == Guid.Empty)
            return;
        if (DustProgression.Stage < RequiredStage)
        {
            Tell(player, "StageRequired");
            return;
        }
        if (BoundaryStoneTravelSystem.HasActiveBoss())
        {
            Tell(player, "BossActive");
            return;
        }
        if (!TryFindStone(player, retry, out var source, out string error))
        {
            Tell(player, error);
            return;
        }

        var anchor = source.Tile.ToWorldCoordinates(24, BoundaryStoneTile.Height * 16).ToPoint();
        var deck = BreakwaterDeck.Sample(anchor);
        if (!deck.IsUsable())
        {
            Tell(player, "ClearSpace");
            return;
        }
        float spawnX = player.Center.X < anchor.X ? deck.DriveMax : deck.DriveMin;
        Vector2 spawn = deck.WheelAt(spawnX);
        int slot = NPC.NewNPC(player.GetSource_FromThis(), (int)spawn.X, (int)spawn.Y,
            ModContent.NPCType<BreakwaterHelmsmithBoss>(), Target: player.whoAmI, ai0: anchor.X, ai1: anchor.Y);
        if ((uint)slot >= Main.maxNPCs || Main.npc[slot].ModNPC is not BreakwaterHelmsmithBoss boss)
        {
            Tell(player, "NoRoom");
            return;
        }
        boss.Begin(source, deck, player);
        if (trial)
            WardenTrials.Begin(TrialWarden.BreakwaterHelmsmith, boss.NPC, player, boss.InArena, () => boss.Withdraw());
        foreach (var entry in Instance.failures)
        {
            if (entry.Value.Source == source)
                Instance.failures.Remove(entry.Key);
        }
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, number: slot);
        Tell(player, "Started");
        Instance.Started?.Invoke(boss);
    }

    private static bool TryFindStone(Player player, bool retry, out BoundaryStoneReference source, out string error)
    {
        source = default;
        error = retry ? "NoRetry" : "Venue";
        if (retry)
        {
            if (!Instance.failures.TryGetValue(Connection(player), out var failure))
                return false;
            source = failure.Source;
            error = "RetryVenue";
            return IsBeach(source.Tile) && BoundaryStoneTravelSystem.ValidStone(source)
                && BoundaryStoneTravelSystem.WithinReach(player, source.Tile);
        }

        float nearest = float.MaxValue;
        foreach (var entity in TileEntity.ByPosition.Values)
        {
            if (entity is not BoundaryStoneEntity { IsLit: true } stone)
                continue;
            Point16 tile = stone.Position;
            float distance = Vector2.DistanceSquared(player.Center, tile.ToWorldCoordinates(24, 40));
            if (distance >= nearest || !BoundaryStoneTravelSystem.WithinReach(player, tile)
                || !stone.IsTileValidForEntity(tile.X, tile.Y) || !IsBeach(tile))
                continue;
            source = new BoundaryStoneReference(tile, stone.ID);
            nearest = distance;
        }
        return nearest < float.MaxValue;
    }

    internal static object Connection(Player player) => player.GetModPlayer<SharedEntryPlayer>().ConnectionToken;

    internal void RecordFailure(Player player, BoundaryStoneReference source)
    {
        var token = Connection(player);
        failures.Remove(token);
        failures.Add(token, new RetryStone(source));
        Tell(player, "RetryReady");
    }

    internal void RecordDamage(BreakwaterHelmsmithBoss boss, Player player, int damage) =>
        PlayerDamaged?.Invoke(boss, player, damage);

    internal void Settle(BreakwaterHelmsmithBoss boss, bool won)
    {
        if (won && WardenTrials.For(boss.NPC) == null)
        {
            bool first = !FirstVictory;
            FirstVictory = true;
            NPC npc = boss.NPC;
            Item.NewItem(npc.GetSource_Loot(), npc.Hitbox, ModContent.ItemType<TidefireCore>(),
                Main.rand.Next(3, 6) + (first ? 4 : 0));
            if (first && Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.WorldData);
        }
        Ended?.Invoke(boss, won);
    }

    internal static void Tell(Player player, string key)
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
            Main.NewText(Language.GetTextValue(Text + key), MessageColor);
        else if (Netplay.Clients[player.whoAmI] is { IsActive: true } client && client.IsConnected())
            ChatHelper.SendChatMessageToClient(NetworkText.FromKey(Text + key), MessageColor, player.whoAmI);
    }
}

public sealed class BreakwaterParticipantPlayer : ModPlayer
{
    public override void PlayerDisconnect()
    {
        if (!MartialCombatMath.Authority)
            return;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.ModNPC is BreakwaterHelmsmithBoss)
                npc.playerInteraction[Player.whoAmI] = false;
        }
    }
}
