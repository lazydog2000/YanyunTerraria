using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ObjectData;

namespace DrunkenTwinForms.Common.Growth;

internal enum WindSenseTreasureKind : byte { None, Ore, Crystal, Chest }

internal readonly record struct WindSenseTreasure(short X, short Y, WindSenseTreasureKind Kind)
{
    internal Vector2 Position => Kind == WindSenseTreasureKind.Ore ? new(X * 16 + 8, Y * 16 + 8)
        : new(X * 16 + 16, Y * 16 + 16);
    internal bool IsValid => Kind == WindSenseTreasureKind.None ? X == 0 && Y == 0
        : Kind <= WindSenseTreasureKind.Chest && WorldGen.InWorld(X, Y, 1);
    internal bool StillPresent => Classify(X, Y) == Kind;

    internal static (WindSenseTreasure First, WindSenseTreasure Second) Find(Vector2 origin)
    {
        const int tiles = WindSensePlayer.ThirdRange / 16;
        Point center = origin.ToTileCoordinates();
        int left = Math.Max(1, center.X - tiles - 1);
        int top = Math.Max(1, center.Y - tiles - 1);
        int right = Math.Min(Main.maxTilesX - 1, center.X + tiles + 1);
        int bottom = Math.Min(Main.maxTilesY - 1, center.Y + tiles + 1);
        var area = new Rectangle(left, top, right - left, bottom - top);
        WindSenseTreasure first = Best(origin, area, default, default);
        if (first.Kind == WindSenseTreasureKind.None)
            return default;
        if (first.Kind != WindSenseTreasureKind.Ore)
            return (first, Best(origin, area, first, default));

        Span<bool> firstVein = stackalloc bool[area.Width * area.Height];
        firstVein.Clear();
        MarkVein(area, first, firstVein);
        return (first, Best(origin, area, first, firstVein));
    }

    private static WindSenseTreasure Best(Vector2 origin, Rectangle area, WindSenseTreasure first, ReadOnlySpan<bool> firstVein)
    {
        const int radiusSquared = WindSensePlayer.ThirdRange * WindSensePlayer.ThirdRange;
        WindSenseTreasure best = default;
        float bestDistance = float.PositiveInfinity;
        for (int x = area.Left; x < area.Right; x++)
        for (int y = area.Top; y < area.Bottom; y++)
        {
            if (!firstVein.IsEmpty && firstVein[Index(area, x, y)])
                continue;
            var kind = Classify(x, y);
            if (kind == WindSenseTreasureKind.None || kind < best.Kind)
                continue;

            var candidate = new WindSenseTreasure((short)x, (short)y, kind);
            if (candidate == first)
                continue;
            float distance = Vector2.DistanceSquared(origin, candidate.Position);
            if (distance > radiusSquared || kind == best.Kind && distance >= bestDistance)
                continue;

            best = candidate;
            bestDistance = distance;
        }
        return best;
    }

    private static int Index(Rectangle area, int x, int y) => (y - area.Top) * area.Width + x - area.Left;

    // Only the first selected ore needs a flood fill. Each tile in the bounded area is queued at most once.
    private static void MarkVein(Rectangle area, WindSenseTreasure first, Span<bool> visited)
    {
        Span<short> pending = stackalloc short[visited.Length];
        int count = 1;
        pending[0] = (short)Index(area, first.X, first.Y);
        visited[pending[0]] = true;
        int ore = Main.tile[first.X, first.Y].TileType;
        for (int i = 0; i < count; i++)
        {
            int x = area.Left + pending[i] % area.Width;
            int y = area.Top + pending[i] / area.Width;
            for (int neighborX = Math.Max(area.Left, x - 1); neighborX <= Math.Min(area.Right - 1, x + 1); neighborX++)
            for (int neighborY = Math.Max(area.Top, y - 1); neighborY <= Math.Min(area.Bottom - 1, y + 1); neighborY++)
            {
                int index = Index(area, neighborX, neighborY);
                Tile tile = Main.tile[neighborX, neighborY];
                if (visited[index] || !tile.HasTile || tile.TileType != ore)
                    continue;
                visited[index] = true;
                pending[count++] = (short)index;
            }
        }
    }

    private static WindSenseTreasureKind Classify(int x, int y)
    {
        Tile tile = Main.tile[x, y];
        if (!tile.HasTile)
            return WindSenseTreasureKind.None;

        int type = tile.TileType;
        if (TileID.Sets.BasicChest[type])
            return TileObjectData.IsTopLeft(x, y) ? WindSenseTreasureKind.Chest : WindSenseTreasureKind.None;
        if (type == TileID.Heart)
            return tile.TileFrameX == 0 && tile.TileFrameY == 0 ? WindSenseTreasureKind.Crystal : WindSenseTreasureKind.None;
        return type is TileID.Demonite or TileID.Crimtane or TileID.Hellstone or TileID.Mythril or TileID.Orichalcum
            or TileID.Adamantite or TileID.Titanium or TileID.Chlorophyte
            ? WindSenseTreasureKind.Ore : WindSenseTreasureKind.None;
    }
}
