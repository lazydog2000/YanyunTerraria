using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.WorldBuilding;

namespace DrunkenTwinForms.Common.Systems;

public enum BoundaryStoneBiome : byte
{
    Forest,
    Snow,
    Jungle,
    Desert,
    Ocean,
    Corruption,
    Crimson,
    Hallow,
    GlowingMushroom,
    Underground,
    Underworld
}

public enum BoundaryStoneActivation
{
    Rejected,
    AlreadyLit,
    Lit,
    FirstBiomeDiscovery
}

public sealed class BoundaryStoneSystem : ModSystem
{
    private const string LocalizationPrefix = "Mods.DrunkenTwinForms.BoundaryStone.";
    private const string DiscoveriesTag = "firstDiscoveries";
    private static readonly BoundaryStoneBiome[] Biomes = Enum.GetValues<BoundaryStoneBiome>();
    private static readonly Color MessageColor = new(146, 228, 197);
    private readonly Dictionary<BoundaryStoneBiome, Point16> firstDiscoveries = new();

    /// <summary>Client-side right click. The shared packet route can send the clicked tile cell to the server.</summary>
    public static event Action<Point16> ActivationRequested;

    public override void Unload() => ActivationRequested = null;

    internal static bool RequestActivation(int x, int y)
    {
        if (ActivationRequested is not { } sendRequest)
            return false;

        sendRequest(new Point16(x, y));
        return true;
    }

    /// <summary>Looks up the historical first activation, even if that stone was removed.</summary>
    public bool TryGetFirstDiscovery(BoundaryStoneBiome biome, out Point16 topLeft) =>
        firstDiscoveries.TryGetValue(biome, out topLeft);

    /// <summary>Called on the game thread. In multiplayer, pass the server player bound to the packet sender.</summary>
    public static BoundaryStoneActivation TryActivate(Player player, int x, int y)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || player is not { active: true, dead: false }
            || !BoundaryStoneEntity.TryGetAt(x, y, out var stone)
            || !player.IsInTileInteractionRange(x, y, TileReachCheckSettings.Simple)
            || !stone.IsTileValidForEntity(stone.Position.X, stone.Position.Y))
            return BoundaryStoneActivation.Rejected;

        if (stone.IsLit)
            return BoundaryStoneActivation.AlreadyLit;

        var system = ModContent.GetInstance<BoundaryStoneSystem>();
        var biome = ClassifyBiome(stone.Position.X + 1, stone.Position.Y + 2);
        bool first = system.firstDiscoveries.TryAdd(biome, stone.Position);
        stone.Light();
        if (first && Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.WorldData);

        string messageKey = LocalizationPrefix + (first ? "Discovered" : "Lit");
        if (Main.netMode == NetmodeID.Server)
        {
            if ((uint)player.whoAmI < Main.maxPlayers
                && Netplay.Clients[player.whoAmI] is { IsActive: true } client && client.IsConnected())
            {
                var biomeText = NetworkText.FromKey(LocalizationPrefix + "Biomes." + biome);
                ChatHelper.SendChatMessageToClient(NetworkText.FromKey(messageKey, biomeText), MessageColor, player.whoAmI);
            }
        }
        else
        {
            string biomeText = Language.GetTextValue(LocalizationPrefix + "Biomes." + biome);
            Main.NewText(Language.GetTextValue(messageKey, biomeText), MessageColor);
        }
        return first ? BoundaryStoneActivation.FirstBiomeDiscovery : BoundaryStoneActivation.Lit;
    }

    public override void ClearWorld() => firstDiscoveries.Clear();

    public override void SaveWorldData(TagCompound tag)
    {
        if (firstDiscoveries.Count == 0)
            return;

        var entries = new List<TagCompound>();
        foreach (var biome in Biomes)
        {
            if (firstDiscoveries.TryGetValue(biome, out var origin))
                entries.Add(new TagCompound { ["biome"] = biome.ToString(), ["x"] = (int)origin.X, ["y"] = (int)origin.Y });
        }
        tag[DiscoveriesTag] = entries;
    }

    public override void LoadWorldData(TagCompound tag)
    {
        firstDiscoveries.Clear();
        foreach (var entry in tag.GetList<TagCompound>(DiscoveriesTag))
        {
            string key = entry.GetString("biome");
            if (Enum.TryParse(key, out BoundaryStoneBiome biome) && biome.ToString() == key && Enum.IsDefined(biome))
                LoadDiscovery(biome, entry.GetInt("x"), entry.GetInt("y"));
        }
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write((byte)firstDiscoveries.Count);
        foreach (var (biome, origin) in firstDiscoveries)
        {
            writer.Write((byte)biome);
            writer.Write(origin.X);
            writer.Write(origin.Y);
        }
    }

    public override void NetReceive(BinaryReader reader)
    {
        firstDiscoveries.Clear();
        int count = reader.ReadByte();
        for (int i = 0; i < count; i++)
        {
            var biome = (BoundaryStoneBiome)reader.ReadByte();
            int x = reader.ReadInt16();
            int y = reader.ReadInt16();
            if (Enum.IsDefined(biome))
                LoadDiscovery(biome, x, y);
        }
    }

    private void LoadDiscovery(BoundaryStoneBiome biome, int x, int y)
    {
        if (WorldGen.InWorld(x, y) && WorldGen.InWorld(x + BoundaryStoneTile.Width - 1, y + BoundaryStoneTile.Height - 1))
            firstDiscoveries.TryAdd(biome, new Point16(x, y));
    }

    public override void PostWorldGen()
    {
        const int surfaceBiomeCount = (int)BoundaryStoneBiome.Crimson + 1;
        const int spawnSearchRadius = 180;
        var placed = new HashSet<BoundaryStoneBiome>();
        int firstGroundY = Math.Max(16, (int)(Main.worldSurface * 0.45));
        int lastGroundY = Math.Min((int)Main.worldSurface + 12, Main.maxTilesY - 12);

        // Give spawn a second chance on naturally occupied grass before searching more distant sites.
        for (int distance = 16; distance <= spawnSearchRadius; distance++)
        {
            TryPlaceSurfaceStone(Main.spawnTileX + distance, firstGroundY, lastGroundY, placed);
            TryPlaceSurfaceStone(Main.spawnTileX - distance, firstGroundY, lastGroundY, placed);
        }
        for (int distance = 16; distance <= spawnSearchRadius && placed.Count == 0; distance++)
        {
            TryPlaceSurfaceStone(Main.spawnTileX + distance, firstGroundY, lastGroundY, placed, allowGroundPlants: true);
            TryPlaceSurfaceStone(Main.spawnTileX - distance, firstGroundY, lastGroundY, placed, allowGroundPlants: true);
        }

        // Scan from spawn outwards, choosing the first safe surface site in each supported biome.
        for (int distance = spawnSearchRadius + 1; distance < Main.maxTilesX && placed.Count < surfaceBiomeCount; distance++)
        {
            TryPlaceSurfaceStone(Main.spawnTileX + distance, firstGroundY, lastGroundY, placed);
            TryPlaceSurfaceStone(Main.spawnTileX - distance, firstGroundY, lastGroundY, placed);
        }

        if (placed.Count == 0)
            Mod.Logger.Warn("No safe surface site for a boundary stone. A Boundary Stone Blank can be crafted at a Work Bench.");
    }

    private void TryPlaceSurfaceStone(int centerX, int firstGroundY, int lastGroundY,
        HashSet<BoundaryStoneBiome> placed, bool allowGroundPlants = false)
    {
        if (centerX < 16 || centerX >= Main.maxTilesX - 16)
            return;

        // Ignore high sky islands. Use the first solid ground in the surface band.
        int groundY = firstGroundY;
        for (; groundY <= lastGroundY; groundY++)
        {
            Tile tile = Main.tile[centerX, groundY];
            if (tile.HasTile && Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType])
                break;
        }
        if (groundY > lastGroundY)
            return;

        int x = centerX - BoundaryStoneTile.Origin.X;
        int y = groundY - BoundaryStoneTile.Height;
        for (int tx = x; tx < x + BoundaryStoneTile.Width; tx++)
        {
            Tile support = Main.tile[tx, groundY];
            if (!WorldGen.SolidTile(tx, groundY) || support.LiquidAmount != 0)
                return;

            for (int ty = y; ty < groundY; ty++)
            {
                Tile tile = Main.tile[tx, ty];
                if (tile.WallType != WallID.None || tile.LiquidAmount != 0
                    || (tile.HasTile && !(allowGroundPlants && IsGroundPlant(tile.TileType))))
                    return;
            }
        }

        var biome = ClassifyBiome(centerX, y + 2);
        if (biome > BoundaryStoneBiome.Crimson || placed.Contains(biome))
            return;

        var site = new Rectangle(x, y, BoundaryStoneTile.Width, BoundaryStoneTile.Height + 1);
        if (!GenVars.structures.CanPlace(site, 2))
            return;

        int type = ModContent.TileType<BoundaryStoneTile>();
        if (!WorldGen.PlaceObject(centerX, y + BoundaryStoneTile.Origin.Y, type, mute: true)
            || !BoundaryStoneEntity.HasIntactFootprint(x, y))
            return;

        // WorldGen.PlaceObject doesn't run the player's placement hook.
        ModContent.GetInstance<BoundaryStoneEntity>().Place(x, y);
        GenVars.structures.AddProtectedStructure(site, 2);
        placed.Add(biome);
        Mod.Logger.Info($"Boundary stone generated in {biome} at ({x}, {y}).");
    }

    private static bool IsGroundPlant(ushort type) => type is
        TileID.Plants or TileID.Plants2 or TileID.JunglePlants or TileID.JunglePlants2 or TileID.CorruptPlants
        or TileID.CrimsonPlants or TileID.HallowedPlants or TileID.HallowedPlants2;

    internal static BoundaryStoneBiome ClassifyBiome(int x, int y)
    {
        if (y >= Main.UnderworldLayer)
            return BoundaryStoneBiome.Underworld;
        if (y <= Main.worldSurface + 12 && (x < 300 || x >= Main.maxTilesX - 300))
            return BoundaryStoneBiome.Ocean;

        // Sample terrain around the stone instead of using the clicking player's biome flags.
        // Pick a dominant terrain type at mixed borders, with a small minimum to ignore loose blocks.
        Span<int> counts = stackalloc int[Biomes.Length];
        counts.Clear();
        for (int tx = Math.Max(0, x - 26); tx <= Math.Min(x + 26, Main.maxTilesX - 1); tx += 2)
        for (int ty = Math.Max(0, y - 18); ty <= Math.Min(y + 18, Main.maxTilesY - 1); ty += 2)
        {
            Tile tile = Main.tile[tx, ty];
            if (tile.HasTile)
                counts[(int)ClassifyTerrain(tile.TileType)]++;
        }

        // Mushroom grass is a thin skin over mud, so a bare mud majority cannot mask an established patch.
        if (counts[(int)BoundaryStoneBiome.GlowingMushroom] >= 24)
            return BoundaryStoneBiome.GlowingMushroom;

        var biome = y <= Main.worldSurface + 12 ? BoundaryStoneBiome.Forest : BoundaryStoneBiome.Underground;
        int best = 23;
        for (int i = (int)BoundaryStoneBiome.Snow; i <= (int)BoundaryStoneBiome.GlowingMushroom; i++)
        {
            if (counts[i] > best)
            {
                biome = (BoundaryStoneBiome)i;
                best = counts[i];
            }
        }
        return biome;
    }

    private static BoundaryStoneBiome ClassifyTerrain(ushort type) => type switch
    {
        TileID.SnowBlock or TileID.IceBlock => BoundaryStoneBiome.Snow,
        TileID.JungleGrass or TileID.Mud => BoundaryStoneBiome.Jungle,
        TileID.Sand or TileID.HardenedSand or TileID.Sandstone => BoundaryStoneBiome.Desert,
        TileID.CorruptGrass or TileID.CorruptJungleGrass or TileID.Ebonstone or TileID.Ebonsand
            or TileID.CorruptIce or TileID.CorruptHardenedSand or TileID.CorruptSandstone => BoundaryStoneBiome.Corruption,
        TileID.CrimsonGrass or TileID.CrimsonJungleGrass or TileID.Crimstone or TileID.Crimsand
            or TileID.FleshIce or TileID.CrimsonHardenedSand or TileID.CrimsonSandstone => BoundaryStoneBiome.Crimson,
        TileID.HallowedGrass or TileID.Pearlstone or TileID.Pearlsand or TileID.HallowedIce
            or TileID.HallowHardenedSand or TileID.HallowSandstone => BoundaryStoneBiome.Hallow,
        TileID.MushroomGrass => BoundaryStoneBiome.GlowingMushroom,
        _ => BoundaryStoneBiome.Forest
    };
}
