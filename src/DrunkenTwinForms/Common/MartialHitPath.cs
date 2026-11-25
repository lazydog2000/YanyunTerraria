using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Enums;
using Terraria.ID;

namespace DrunkenTwinForms.Common;

internal readonly record struct MartialHitPath(Vector2 Origin, Vector2 End, Vector2 EarlierEnd, float Width,
    bool Radial = false, float OriginRadius = 0f)
{
    internal static MartialHitPath Line(Vector2 start, Vector2 end, float width, float originRadius = 0f) =>
        new(start, end, end, width, OriginRadius: originRadius);

    internal static MartialHitPath Circle(Vector2 center, float radius) => new(center, center, center, radius, Radial: true);

    internal bool Intersects(Rectangle hitbox)
    {
        if (Radial)
            return MartialCombatMath.Near(Origin, Width, hitbox);
        return (OriginRadius > 0f && MartialCombatMath.Near(Origin, OriginRadius, hitbox))
            || (Origin != End && MartialCombatMath.Along(Origin, End, Width, hitbox))
            || (EarlierEnd != End && (MartialCombatMath.Along(Origin, EarlierEnd, Width, hitbox)
                || MartialCombatMath.Along(EarlierEnd, End, Width, hitbox)));
    }

    internal void CutTiles(bool passesThroughTerrain = false)
    {
        if (!MartialCombatMath.Authority)
            return;

        Vector2 margin = new(Radial ? Width : Math.Max(Width * .5f, OriginRadius));
        Vector2 min = Vector2.Min(Origin, Vector2.Min(End, EarlierEnd)) - margin;
        Vector2 max = Vector2.Max(Origin, Vector2.Max(End, EarlierEnd)) + margin;
        int left = Math.Max(1, (int)MathF.Floor(min.X / 16f));
        int right = Math.Min(Main.maxTilesX - 2, (int)MathF.Floor(max.X / 16f));
        int top = Math.Max(1, (int)MathF.Floor(min.Y / 16f));
        int bottom = Math.Min(Main.maxTilesY - 2, (int)MathF.Floor(max.Y / 16f));

        for (int x = left; x <= right; x++)
        for (int y = top; y <= bottom; y++)
        {
            Tile tile = Main.tile[x, y];
            if (!tile.HasTile || !Main.tileCut[tile.TileType]
                || !WorldGen.CanCutTile(x, y, TileCuttingContext.AttackProjectile))
                continue;

            var hitbox = new Rectangle(x * 16, y * 16, 16, 16);
            if (!Intersects(hitbox) || (!passesThroughTerrain
                && !Collision.CanHitLine(Origin, 1, 1, hitbox.Center.ToVector2(), 1, 1)))
                continue;

            WorldGen.KillTile(x, y);
            if (!tile.HasTile && Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.TileManipulation, number: 0, number2: x, number3: y);
        }
    }
}
