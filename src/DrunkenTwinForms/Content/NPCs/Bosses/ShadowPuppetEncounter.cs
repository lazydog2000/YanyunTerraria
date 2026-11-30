using System;
using System.IO;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Growth;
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

public sealed class ShadowPuppetEncounter : ModSystem
{
    internal const string Text = "Mods.DrunkenTwinForms.ShadowPuppet.";
    private const string VictoryTag = "firstVictory";
    private const int FirstVictoryExperience = 200;
    private static readonly Color MessageColor = new(158, 226, 196);

    public bool FirstVictory { get; private set; }

    /// <summary>Authority notification for the shared journal's first-victory XP award.</summary>
    public static event Action<Player, int> FirstVictoryExperienceEarned;

    public override void Unload() => FirstVictoryExperienceEarned = null;
    public override void ClearWorld() => FirstVictory = false;
    public override void SaveWorldData(TagCompound tag)
    {
        if (FirstVictory)
            tag[VictoryTag] = true;
    }

    public override void LoadWorldData(TagCompound tag) => FirstVictory = tag.GetBool(VictoryTag);
    public override void NetSend(BinaryWriter writer) => writer.Write(FirstVictory);
    public override void NetReceive(BinaryReader reader) => FirstVictory = reader.ReadBoolean();

    internal static void UseThreadSeal(Player player)
    {
        if (!MartialCombatMath.Authority || (uint)player.whoAmI >= Main.maxPlayers
            || !ReferenceEquals(Main.player[player.whoAmI], player) || !MartialCombatMath.Available(player)
            || player.CCed || player.noItems || player.HeldItem.ModItem is not ShadowPuppetThreadSeal)
            return;

        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.ModNPC is not ShadowPuppetBoss boss || npc.life <= 0)
                continue;
            if (!boss.TryExecute(player))
                Tell(player, "ExecutionUnavailable");
            return;
        }

        if (BoundaryStoneTravelSystem.HasActiveBoss())
        {
            Tell(player, "BossActive");
            return;
        }

        if (FindForestStone(player) is not { } stone)
        {
            Tell(player, "ForestStoneRequired");
            return;
        }

        Spawn(player, new(stone.Position, stone.ID));
    }

    internal static void RequestChallenge(Player player, bool retry, bool trial = false)
    {
        if (!MartialCombatMath.Authority || !MartialCombatMath.Available(player) || player.CCed || player.noItems)
            return;
        if (BoundaryStoneTravelSystem.HasActiveBoss())
        {
            Tell(player, "BossActive");
            return;
        }
        if (FindForestStone(player) is not { } stone)
        {
            Tell(player, "ForestStoneRequired");
            return;
        }
        var source = new BoundaryStoneReference(stone.Position, stone.ID);
        if (retry ? player.GetModPlayer<SharedEntryPlayer>().FailedChallenge != source
            : !ModContent.GetInstance<ShadowPuppetEncounter>().FirstVictory)
        {
            Tell(player, retry ? "NoRetry" : "SealRequired");
            return;
        }
        Spawn(player, source, trial);
    }

    private static void Spawn(Player player, BoundaryStoneReference source, bool trial = false)
    {
        Vector2 anchor = source.Tile.ToWorldCoordinates(24, 60);
        Vector2 spawn = anchor + new Vector2(player.Center.X < anchor.X ? 140 : -140, -74);
        if (!FindSpawn(ref spawn, anchor))
        {
            Tell(player, "ClearSpace");
            return;
        }

        int slot = NPC.NewNPC(player.GetSource_ItemUse(player.HeldItem), (int)spawn.X, (int)spawn.Y,
            ModContent.NPCType<ShadowPuppetBoss>(), Target: player.whoAmI, ai0: anchor.X, ai1: anchor.Y);
        if ((uint)slot >= Main.maxNPCs || Main.npc[slot].ModNPC is not ShadowPuppetBoss boss)
        {
            Tell(player, "ClearSpace");
            return;
        }
        boss.SetChallengeSource(source, player.GetModPlayer<SharedEntryPlayer>());
        if (trial)
            WardenTrials.Begin(TrialWarden.ShadowPuppet, boss.NPC, player, boss.Participates, boss.Withdraw);
        foreach (Player participant in Main.ActivePlayers)
        {
            var session = participant.GetModPlayer<SharedEntryPlayer>();
            if (session.FailedChallenge == source)
                session.FailedChallenge = null;
        }
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, number: slot);
        Tell(player, "Challenge");
    }

    private static BoundaryStoneEntity FindForestStone(Player player)
    {
        // Look up the live tile entities directly so use immediately after lighting also works.
        Point tile = player.Center.ToTileCoordinates();
        BoundaryStoneEntity nearest = null;
        float distance = float.MaxValue;
        foreach (var entity in TileEntity.ByPosition.Values)
        {
            if (entity is not BoundaryStoneEntity { IsLit: true } stone)
                continue;
            Point16 top = stone.Position;
            if (Math.Abs(tile.X - top.X) > 16 || Math.Abs(tile.Y - top.Y) > 16)
                continue;
            if (!BoundaryStoneTravelSystem.WithinReach(player, top)
                || !stone.IsTileValidForEntity(top.X, top.Y) || !IsForest(top.X + 1, top.Y + 2))
                continue;
            float candidate = Vector2.DistanceSquared(player.Center, top.ToWorldCoordinates(24, 40));
            if (candidate < distance)
            {
                distance = candidate;
                nearest = stone;
            }
        }
        return nearest;
    }

    private static bool IsForest(int x, int y)
    {
        if (y > Main.worldSurface + 12 || y >= Main.UnderworldLayer || x < 300 || x >= Main.maxTilesX - 300)
            return false;

        // Match the forest boundary of the stone's activation classifier using the current world tiles.
        Span<int> counts = stackalloc int[(int)BoundaryStoneBiome.Underground];
        counts.Clear();
        for (int tx = Math.Max(0, x - 26); tx <= Math.Min(x + 26, Main.maxTilesX - 1); tx += 2)
        for (int ty = Math.Max(0, y - 18); ty <= Math.Min(y + 18, Main.maxTilesY - 1); ty += 2)
        {
            Tile tile = Main.tile[tx, ty];
            if (!tile.HasTile)
                continue;
            BoundaryStoneBiome biome = TerrainBiome(tile.TileType);
            if (biome != BoundaryStoneBiome.Forest && ++counts[(int)biome] >= 24)
                return false;
        }
        return true;
    }

    private static BoundaryStoneBiome TerrainBiome(ushort type) => type switch
    {
        TileID.SnowBlock or TileID.IceBlock => BoundaryStoneBiome.Snow,
        TileID.JungleGrass or TileID.Mud => BoundaryStoneBiome.Jungle,
        TileID.Sand or TileID.HardenedSand or TileID.Sandstone => BoundaryStoneBiome.Desert,
        TileID.CorruptGrass or TileID.CorruptJungleGrass or TileID.Ebonstone or TileID.Ebonsand
            or TileID.CorruptIce or TileID.CorruptHardenedSand or TileID.CorruptSandstone => BoundaryStoneBiome.Corruption,
        TileID.CrimsonGrass or TileID.CrimsonJungleGrass or TileID.Crimstone or TileID.Crimsand
            or TileID.FleshIce or TileID.CrimsonHardenedSand or TileID.CrimsonSandstone => BoundaryStoneBiome.Crimson,
        TileID.HallowedGrass or TileID.Pearlstone or TileID.Pearlsand or TileID.HallowHardenedSand
            or TileID.HallowSandstone => BoundaryStoneBiome.Hallow,
        TileID.MushroomGrass => BoundaryStoneBiome.GlowingMushroom,
        _ => BoundaryStoneBiome.Forest
    };

    private static bool FindSpawn(ref Vector2 spawn, Vector2 anchor)
    {
        foreach (float offset in new[] { 0f, 32f, 64f, 96f })
        {
            Vector2 candidate = spawn - new Vector2(0, offset);
            if (Collision.SolidCollision(candidate - new Vector2(29, 40), 58, 40)
                || !Collision.CanHitLine(anchor - new Vector2(0, 30), 1, 1, candidate, 1, 1))
                continue;
            spawn = candidate;
            return true;
        }
        return false;
    }

    internal void RewardFirstVictory(NPC boss, Func<Player, bool> participated)
    {
        if (!MartialCombatMath.Authority || FirstVictory)
            return;

        FirstVictory = true;
        Item.NewItem(boss.GetSource_Loot(), boss.Hitbox, ModContent.ItemType<ChangshengWuxiang>());
        Item.NewItem(boss.GetSource_Loot(), boss.Hitbox, ModContent.ItemType<ShadowPuppetTrainingNotes>(), 2);
        foreach (Player player in Main.ActivePlayers)
        {
            if (participated(player) && boss.playerInteraction[player.whoAmI])
                FirstVictoryExperienceEarned?.Invoke(player, FirstVictoryExperience);
        }
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.WorldData);
    }

    internal static void Tell(Player player, string key)
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
            Main.NewText(Language.GetTextValue(Text + key), MessageColor);
        else if ((uint)player.whoAmI < Main.maxPlayers
            && Netplay.Clients[player.whoAmI] is { IsActive: true } client && client.IsConnected())
            ChatHelper.SendChatMessageToClient(NetworkText.FromKey(Text + key), MessageColor, player.whoAmI);
    }
}

public sealed class ShadowPuppetThreadSeal : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 34;
        Item.height = 34;
        Item.useTime = Item.useAnimation = 20;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.rare = ItemRarityID.Blue;
        Item.UseSound = SoundID.Item4;
    }

    public override bool? UseItem(Player player)
    {
        if (player.ItemTimeIsZero)
            ShadowPuppetEncounter.UseThreadSeal(player);
        return true;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.Wood, 8).AddIngredient(ItemID.Silk, 3).AddIngredient(ItemID.FallenStar)
        .AddTile(TileID.WorkBenches).Register();
}

public sealed class ChangshengWuxiang : InnerWayBook
{
    public override InnerWay Way => InnerWay.ChangshengWuxiang;
}

public sealed class ShadowPuppetTrainingNotes : ModItem
{
    public override string Texture => $"Terraria/Images/Item_{ItemID.Book}";

    public override void SetDefaults()
    {
        Item.width = 24;
        Item.height = 22;
        Item.rare = ItemRarityID.Blue;
        Item.maxStack = Item.CommonMaxStack;
    }
}

public sealed class ShadowPuppetThread : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 24;
        Item.height = 24;
        Item.rare = ItemRarityID.Blue;
        Item.maxStack = Item.CommonMaxStack;
        Item.material = true;
    }
}
