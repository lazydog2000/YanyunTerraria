using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Content.Tiles;

public sealed class BoundaryStoneEntity : ModTileEntity
{
    public bool IsLit { get; private set; }

    public override bool IsTileValidForEntity(int x, int y) => HasIntactFootprint(x, y);

    internal static bool HasIntactFootprint(int x, int y)
    {
        if (!WorldGen.InWorld(x, y) || !WorldGen.InWorld(x + BoundaryStoneTile.Width - 1, y + BoundaryStoneTile.Height - 1))
            return false;

        int type = ModContent.TileType<BoundaryStoneTile>();
        for (int dx = 0; dx < BoundaryStoneTile.Width; dx++)
        for (int dy = 0; dy < BoundaryStoneTile.Height; dy++)
        {
            Tile tile = Main.tile[x + dx, y + dy];
            if (!tile.HasTile || tile.TileType != type
                || tile.TileFrameX != dx * BoundaryStoneTile.FrameStride
                || tile.TileFrameY != dy * BoundaryStoneTile.FrameStride)
                return false;
        }
        return true;
    }

    /// <summary>Looks up a loaded stone using any of its 15 tile cells.</summary>
    public static bool TryGetAt(int x, int y, out BoundaryStoneEntity stone)
    {
        stone = null;
        if (!WorldGen.InWorld(x, y))
            return false;

        Tile tile = Main.tile[x, y];
        if (!tile.HasTile || tile.TileType != ModContent.TileType<BoundaryStoneTile>())
            return false;

        int dx = tile.TileFrameX / BoundaryStoneTile.FrameStride;
        int dy = tile.TileFrameY / BoundaryStoneTile.FrameStride;
        if (dx < 0 || dx >= BoundaryStoneTile.Width || dy < 0 || dy >= BoundaryStoneTile.Height
            || tile.TileFrameX % BoundaryStoneTile.FrameStride != 0
            || tile.TileFrameY % BoundaryStoneTile.FrameStride != 0)
            return false;

        var topLeft = new Point16(x - dx, y - dy);
        if (ByPosition.TryGetValue(topLeft, out var entity))
            stone = entity as BoundaryStoneEntity;
        return stone != null;
    }

    internal void Light()
    {
        IsLit = true;
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.TileEntitySharing, number: ID);
    }

    public override void SaveData(TagCompound tag)
    {
        if (IsLit)
            tag["lit"] = true;
    }

    public override void LoadData(TagCompound tag) => IsLit = tag.GetBool("lit");

    public override void NetSend(BinaryWriter writer) => writer.Write(IsLit);

    public override void NetReceive(BinaryReader reader) => IsLit = reader.ReadBoolean();
}
