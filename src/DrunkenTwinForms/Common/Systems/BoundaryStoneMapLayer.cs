using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.Localization;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;

namespace DrunkenTwinForms.Common.Systems;

public sealed class BoundaryStoneMapLayer : ModMapLayer
{
    private Asset<Texture2D> texture;

    public override void Draw(ref MapOverlayDrawContext context, ref string text)
    {
        if (!Main.LocalPlayer.active || Main.LocalPlayer.dead)
            return;
        texture ??= ModContent.Request<Texture2D>("DrunkenTwinForms/Content/Tiles/BoundaryStoneTile");
        var system = BoundaryStoneTravelSystem.Instance;
        BoundaryStoneReference? source = Main.mapFullscreen ? system.NearbyStone(Main.LocalPlayer) : null;
        BoundaryStoneReference? hovered = null;
        foreach (var stone in system.LitStones())
        {
            var position = new Vector2(stone.Tile.X + 1.5f, stone.Tile.Y + 2.5f);
            var color = source == stone ? Color.LightGreen : Color.White;
            if (context.Draw(texture.Value, position, color, new SpriteFrame(6, 5, 4, 2), .8f, 1f, Alignment.Center).IsMouseOver)
                hovered = stone;
        }

        if (hovered is not { } target)
            return;
        bool targetIsNearby = source == target;
        text = Language.GetTextValue(BoundaryStoneTravelSystem.Text
            + (targetIsNearby ? "RestHint" : source.HasValue ? "TravelHint" : "MapMarker"));
        if (source is not { } from)
            return;
        if (targetIsNearby && Main.mouseRight && Main.mouseRightRelease)
        {
            Main.mouseRightRelease = false;
            system.Request(Main.LocalPlayer, from, null);
        }
        else if (!targetIsNearby && Main.mouseLeft && Main.mouseLeftRelease)
        {
            Main.mouseLeftRelease = false;
            system.Request(Main.LocalPlayer, from, target);
        }
    }
}
