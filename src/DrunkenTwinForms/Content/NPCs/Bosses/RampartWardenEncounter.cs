using System;
using System.IO;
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

public sealed class RampartWardenEncounter : ModSystem
{
    internal const string Text = "Mods.DrunkenTwinForms.RampartWarden.";
    private const string VictoryTag = "firstVictory";

    public bool FirstVictory { get; private set; }
    internal static bool StageReady => DustProgression.Stage >= DustTempering.DungeonTier;

    public override void ClearWorld() => FirstVictory = false;

    public override void SaveWorldData(TagCompound tag)
    {
        if (FirstVictory)
            tag[VictoryTag] = true;
    }

    public override void LoadWorldData(TagCompound tag) => FirstVictory = tag.GetBool(VictoryTag);
    public override void NetSend(BinaryWriter writer) => writer.Write(FirstVictory);
    public override void NetReceive(BinaryReader reader) => FirstVictory = reader.ReadBoolean();

    internal static void RequestChallenge(Player player, bool retry, bool trial = false)
    {
        if (!MartialCombatMath.Authority || player == null || (uint)player.whoAmI >= Main.maxPlayers
            || !ReferenceEquals(Main.player[player.whoAmI], player) || !MartialCombatMath.Available(player)
            || player.CCed || player.noItems || BoundaryStoneTravelSystem.Instance.WorldSession == Guid.Empty)
            return;

        if (!StageReady)
        {
            Tell(player, "StageRequired");
            return;
        }
        if (BoundaryStoneTravelSystem.HasActiveBoss())
        {
            if (!retry && ActiveWarden() is { } warden && warden.TryExecute(player))
                return;
            Tell(player, "BossActive");
            return;
        }

        var state = player.GetModPlayer<RampartChallengePlayer>();
        BoundaryStoneReference? source = retry ? state.RetryStone : FindNearbyStone(player);
        if (source is not { } stone || !BoundaryStoneTravelSystem.ValidStone(stone)
            || !BoundaryStoneTravelSystem.WithinReach(player, stone.Tile) || !IsRampart(stone.Tile))
        {
            Tell(player, retry ? "RetryRequired" : "StoneRequired");
            return;
        }

        Vector2 anchor = stone.Tile.ToWorldCoordinates(24, BoundaryStoneTile.Height * 16);
        if (!TryFindSpawn(anchor, player.Center.X < anchor.X ? 1 : -1, out Vector2 feet))
        {
            Tell(player, "ClearSpace");
            return;
        }
        int index = NPC.NewNPC(player.GetSource_FromThis(), (int)feet.X, (int)feet.Y,
            ModContent.NPCType<RampartWardenBoss>(), Target: player.whoAmI, ai0: anchor.X, ai1: anchor.Y);
        if ((uint)index >= Main.maxNPCs || Main.npc[index].ModNPC is not RampartWardenBoss boss)
        {
            Tell(player, "ClearSpace");
            return;
        }

        boss.SetChallengeSource(stone, player);
        if (trial)
            WardenTrials.Begin(TrialWarden.RampartWarden, boss.NPC, player, boss.Participates, boss.Withdraw);
        foreach (Player participant in Main.ActivePlayers)
        {
            var other = participant.GetModPlayer<RampartChallengePlayer>();
            if (other.RetryStone == stone)
                other.RetryStone = null;
        }
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, number: index);
        Tell(player, "Started");
    }

    internal static RampartWardenBoss ActiveWarden()
    {
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.life > 0 && npc.ModNPC is RampartWardenBoss boss)
                return boss;
        }
        return null;
    }

    internal static BoundaryStoneReference? FindNearbyStone(Player player)
    {
        BoundaryStoneReference? nearest = null;
        float distance = float.MaxValue;
        foreach (var entity in TileEntity.ByPosition.Values)
        {
            if (entity is not BoundaryStoneEntity { IsLit: true } stone)
                continue;
            Point16 tile = stone.Position;
            float candidate = Vector2.DistanceSquared(player.Center, tile.ToWorldCoordinates(24, 40));
            if (candidate >= distance || !BoundaryStoneTravelSystem.WithinReach(player, tile)
                || !stone.IsTileValidForEntity(tile.X, tile.Y) || !IsRampart(tile))
                continue;
            distance = candidate;
            nearest = new BoundaryStoneReference(tile, stone.ID);
        }
        return nearest;
    }

    private static bool IsRampart(Point16 stone)
    {
        int x = stone.X + 1, y = stone.Y + 2;
        if (!WorldGen.InWorld(x, y, 8) || y > Main.worldSurface + 18 || Main.wallDungeon[Main.tile[x, y].WallType])
            return false;
        if (Main.dungeonX > 0 && Math.Abs(x - Main.dungeonX) <= 96)
            return true;

        int sand = 0;
        for (int tx = Math.Max(0, x - 26); tx <= Math.Min(x + 26, Main.maxTilesX - 1); tx += 2)
        for (int ty = y; ty <= Math.Min(y + 18, Main.maxTilesY - 1); ty += 2)
        {
            Tile tile = Main.tile[tx, ty];
            if (tile.HasUnactuatedTile && tile.TileType is TileID.Sand or TileID.HardenedSand or TileID.Sandstone
                && ++sand >= 24)
                return true;
        }
        return false;
    }

    internal static Vector2 ClipMotion(Vector2 position, Vector2 motion, int width, int height) =>
        Collision.TileCollision(position, motion, width, height, fallThrough: false);

    internal static bool TryLand(Vector2 position, int width, int height, int maxDrop, out Vector2 landing)
    {
        // TileCollision resolves short steps. A long step can skip a thin platform or tile.
        landing = position;
        if (Collision.SolidCollision(position, width, height))
            return false;
        for (int offset = 0; offset < maxDrop;)
        {
            int step = Math.Min(6, maxDrop - offset);
            Vector2 movement = ClipMotion(landing, new Vector2(0, step), width, height);
            landing += movement;
            if (movement.Y < step)
                return true;
            offset += step;
        }
        return false;
    }

    private static bool TryFindSpawn(Vector2 anchor, int facing, out Vector2 feet)
    {
        const int height = RampartWardenBoss.BodyHeight;
        const int width = RampartWardenBoss.BodyWidth;
        for (int offset = 112; offset <= 208; offset += 32)
        for (int side = facing; side != 0; side = side == facing ? -facing : 0)
        for (int rise = 0; rise <= 96; rise += 24)
        {
            Vector2 position = anchor + new Vector2(offset * side - width / 2f, -height - rise);
            if (!WorldGen.InWorld((int)position.X / 16, (int)position.Y / 16, 8)
                || !TryLand(position, width, height, rise + 96, out Vector2 landing))
                continue;
            Vector2 candidate = landing + new Vector2(width / 2f, height);
            if (!Collision.CanHitLine(anchor - new Vector2(0, 38), 1, 1,
                candidate - new Vector2(0, height / 2f), 1, 1))
                continue;
            feet = candidate;
            return true;
        }
        feet = default;
        return false;
    }

    internal void RewardFirstVictory(NPC boss)
    {
        if (!MartialCombatMath.Authority || FirstVictory)
            return;
        FirstVictory = true;
        Item.NewItem(boss.GetSource_Loot(), boss.Hitbox, ModContent.ItemType<MinghuiTongchen>());
        Item.NewItem(boss.GetSource_Loot(), boss.Hitbox, ModContent.ItemType<InnerWayNotes>(), 2);
        if (Main.netMode == NetmodeID.Server)
        {
            NetMessage.SendData(MessageID.WorldData);
            ChatHelper.BroadcastChatMessage(NetworkText.FromKey(Text + "FirstVictory",
                NetworkText.FromKey("Mods.DrunkenTwinForms.Items.MinghuiTongchen.DisplayName")), new Color(244, 204, 129));
        }
        else
            Main.NewText(Language.GetTextValue(Text + "FirstVictory",
                Lang.GetItemNameValue(ModContent.ItemType<MinghuiTongchen>())), new Color(244, 204, 129));
    }

    internal static void Tell(Player player, string key)
    {
        Color color = new(244, 204, 129);
        if (Main.netMode == NetmodeID.SinglePlayer)
            Main.NewText(Language.GetTextValue(Text + key), color);
        else if (Netplay.Clients[player.whoAmI] is { IsActive: true } client && client.IsConnected())
            ChatHelper.SendChatMessageToClient(NetworkText.FromKey(Text + key), color, player.whoAmI);
    }
}

public sealed class RampartChallengePlayer : ModPlayer
{
    internal BoundaryStoneReference? RetryStone { get; set; }

    public override void OnEnterWorld() => RetryStone = null;
    public override void PlayerDisconnect() => RetryStone = null;
}
