using DrunkenTwinForms.Common.Systems;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace DrunkenTwinForms.Content.Tiles;

public sealed class BoundaryStoneTile : ModTile
{
    public const int Width = 3;
    public const int Height = 5;
    internal const int FrameStride = 18;
    internal static readonly Point16 Origin = new(1, Height - 1);

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = true;
        Main.tileLighted[Type] = true;
        TileID.Sets.DisableSmartCursor[Type] = true;
        DustType = DustID.Stone;

        TileObjectData.newTile.CopyFrom(TileObjectData.Style3x4);
        TileObjectData.newTile.Width = Width;
        TileObjectData.newTile.Height = Height;
        TileObjectData.newTile.Origin = Origin;
        TileObjectData.newTile.CoordinateHeights = [16, 16, 16, 16, 16];
        TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile, Width, 0);
        TileObjectData.newTile.HookPostPlaceMyPlayer =
            ModContent.GetInstance<BoundaryStoneEntity>().Generic_HookPostPlaceMyPlayer;
        TileObjectData.addTile(Type);
    }

    public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) => true;

    public override bool RightClick(int i, int j)
    {
        if (Main.netMode != NetmodeID.Server && BoundaryStoneEntity.TryGetAt(i, j, out var stone) && stone.IsLit)
            WardenTrialPresentation.Toggle(stone);
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return BoundaryStoneSystem.RequestActivation(i, j);

        return Main.netMode == NetmodeID.SinglePlayer
            && BoundaryStoneSystem.TryActivate(Main.LocalPlayer, i, j) != BoundaryStoneActivation.Rejected;
    }

    public override void MouseOver(int i, int j)
    {
        if (!BoundaryStoneEntity.TryGetAt(i, j, out var stone) || !stone.IsLit)
            return;
        Player player = Main.LocalPlayer;
        player.cursorItemIconEnabled = true;
        player.cursorItemIconID = -1;
        player.cursorItemIconText = Language.GetTextValue(WardenTrials.Text + "StoneHint");
    }

    public override void KillMultiTile(int i, int j, int frameX, int frameY) =>
        ModContent.GetInstance<BoundaryStoneEntity>().Kill(i, j);

    public override void AnimateIndividualTile(int type, int i, int j, ref int frameXOffset, ref int frameYOffset)
    {
        if (BoundaryStoneEntity.TryGetAt(i, j, out var stone) && stone.IsLit)
            frameXOffset = Width * FrameStride;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        Tile tile = Main.tile[i, j];
        if (tile.TileFrameX != FrameStride || tile.TileFrameY != 2 * FrameStride
            || !BoundaryStoneEntity.TryGetAt(i, j, out var stone) || !stone.IsLit)
            return;

        r = 0.23f;
        g = 0.62f;
        b = 0.51f;
    }
}
