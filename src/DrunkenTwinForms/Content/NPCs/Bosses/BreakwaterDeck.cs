using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace DrunkenTwinForms.Content.NPCs.Bosses;

internal sealed class BreakwaterDeck
{
    internal const int StripWidth = 8;
    internal const int StripsPerSector = 12;
    internal const int StripCount = 5 * StripsPerSector;
    internal const int FireHeight = 48;
    internal const int RushHeight = 52;
    private const sbyte Gap = sbyte.MinValue;
    private const int DriveFirst = 13, DriveLast = 46;
    private readonly sbyte[] heights;
    private readonly int floorY;

    private BreakwaterDeck(Point anchor, sbyte[] heights)
    {
        Left = anchor.X - StripWidth * StripCount / 2;
        floorY = anchor.Y;
        this.heights = heights;
    }

    internal int Left { get; }
    internal float DriveMin => Left + DriveFirst * StripWidth + 32;
    internal float DriveMax => Left + (DriveLast + 1) * StripWidth - 32;

    internal static BreakwaterDeck Sample(Point anchor)
    {
        var heights = new sbyte[StripCount];
        var deck = new BreakwaterDeck(anchor, heights);
        for (int i = 0; i < StripCount; i++)
            heights[i] = deck.ReadHeight(i);
        return deck;
    }

    internal bool IsUsable()
    {
        for (int i = DriveFirst; i <= DriveLast; i++)
        {
            if (heights[i] == Gap || i > DriveFirst && Math.Abs(heights[i] - heights[i - 1]) > 16)
                return false;
        }
        return true;
    }

    internal bool StillMatches()
    {
        for (int i = 0; i < StripCount; i++)
            if (ReadHeight(i) != heights[i])
                return false;
        return true;
    }

    private sbyte ReadHeight(int strip)
    {
        int pixelX = Left + strip * StripWidth;
        int x = pixelX / 16, baseY = floorY / 16;
        int sampleX = pixelX % 16 + StripWidth / 2;
        for (int y = baseY - 4; y <= baseY + 5; y++)
        {
            if (!WorldGen.InWorld(x, y - 3, 5))
                return Gap;
            Tile tile = Main.tile[x, y];
            if (tile.LiquidAmount > 0)
                return Gap;
            if (!tile.HasUnactuatedTile)
                continue;
            int type = tile.TileType;
            if (TileID.Sets.TouchDamageHot[type] || TileID.Sets.TouchDamageImmediate[type] > 0)
                return Gap;
            if (!Main.tileSolid[type] || Main.tileSolidTop[type])
                continue;
            if (tile.BottomSlope)
                return Gap;
            for (int above = y - 3; above < y; above++)
            {
                Tile air = Main.tile[x, above];
                if (air.LiquidAmount > 0
                    || air.HasUnactuatedTile && (Main.tileSolid[air.TileType] && !Main.tileSolidTop[air.TileType]
                        || TileID.Sets.TouchDamageHot[air.TileType] || TileID.Sets.TouchDamageImmediate[air.TileType] > 0))
                    return Gap;
            }
            int rise = tile.Slope switch
            {
                SlopeType.SlopeDownLeft => sampleX,
                SlopeType.SlopeDownRight => 16 - sampleX,
                _ => tile.IsHalfBlock ? 8 : 0
            };
            return (sbyte)(y * 16 + rise - floorY);
        }
        return Gap;
    }

    internal int SectorAt(float x) => Math.Clamp(((int)x - Left) / (StripWidth * StripsPerSector), 0, 4);

    internal Vector2 WheelAt(float x)
    {
        x = Math.Clamp(x, DriveMin, DriveMax);
        int first = Math.Max(DriveFirst, ((int)x - 28 - Left) / StripWidth);
        int last = Math.Min(DriveLast, ((int)x + 28 - Left) / StripWidth);
        int top = heights[first];
        for (int strip = first + 1; strip <= last; strip++)
            top = Math.Min(top, heights[strip]);
        return new Vector2(x, floorY + top);
    }

    internal bool TryStrip(int index, int height, out Rectangle bounds)
    {
        int y = floorY + heights[index];
        bounds = new Rectangle(Left + index * StripWidth, y - height, StripWidth, height);
        return heights[index] != Gap;
    }

    internal bool TryRushStrip(int index, float start, float end, out Rectangle bounds)
    {
        if (!TryStrip(index, RushHeight, out bounds))
            return false;
        int left = Math.Max(bounds.Left, (int)Math.Min(start, end) - 28);
        int right = Math.Min(bounds.Right, (int)Math.Max(start, end) + 28);
        bounds.X = left;
        bounds.Width = right - left;
        return bounds.Width > 0;
    }

    internal void Write(BinaryWriter writer)
    {
        foreach (sbyte height in heights)
            writer.Write(height);
    }

    internal static BreakwaterDeck Read(BinaryReader reader, Point anchor)
    {
        var heights = new sbyte[StripCount];
        for (int i = 0; i < heights.Length; i++)
            heights[i] = reader.ReadSByte();
        return new BreakwaterDeck(anchor, heights);
    }
}
