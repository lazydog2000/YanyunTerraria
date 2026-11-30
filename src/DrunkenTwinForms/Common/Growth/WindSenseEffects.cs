using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;

namespace DrunkenTwinForms.Common.Growth;

public sealed class WindSenseEffects : ModSystem
{
    private static readonly Rectangle WindFrame = new(0, 0, 32, 16);
    internal static readonly Rectangle ThreatFrame = new(32, 0, 8, 24);
    private static readonly Rectangle CornerFrame = new(0, 32, 64, 64);
    private static readonly Color Gold = new(243, 215, 153);
    private static readonly Rectangle TreasureWind = new(0, 0, 24, 16);
    private static readonly Rectangle Ore = new(24, 0, 16, 16);
    private static readonly Rectangle Crystal = new(40, 0, 16, 16);
    private static readonly Rectangle Chest = new(56, 0, 16, 16);
    private static readonly Rectangle Revealed = new(0, 16, 24, 24);
    private static readonly Rectangle Breach = new(24, 16, 24, 24);
    private static Asset<Texture2D> ranksArt;
    internal static ModKeybind PulseKey { get; private set; }
    internal static Asset<Texture2D> Art { get; private set; }

    public override void Load()
    {
        if (Main.dedServ)
            return;
        PulseKey = KeybindLoader.RegisterKeybind(Mod, "WindSense", "G");
        Art = ModContent.Request<Texture2D>(Mod.Name + "/Assets/WindSenseFx");
        ranksArt = ModContent.Request<Texture2D>(Mod.Name + "/Assets/WindSenseRanksFx");
    }

    public override void Unload()
    {
        PulseKey = null;
        Art = null;
        ranksArt = null;
        WindSensePlayer.UnloadRoutes();
    }

    public override void PostDrawTiles()
    {
        var wind = Main.LocalPlayer.GetModPlayer<WindSensePlayer>();
        byte rank = wind.ActiveRank;
        if (Main.mapFullscreen || Art?.IsLoaded != true || ranksArt?.IsLoaded != true)
            return;

        var batch = Main.spriteBatch;
        bool drawing = rank != 0;
        if (drawing)
            BeginWorldBatch(batch);
        if (rank != 0 && wind.PulseAge < WindSensePlayer.SweepTicks)
            DrawWave(batch, wind, rank);
        if (rank != 0 && wind.Bearing != WindSensePlayer.NoBearing)
        {
            float angle = wind.Bearing * MathHelper.TwoPi / WindSensePlayer.BearingCount;
            Vector2 direction = angle.ToRotationVector2();
            Vector2 anchor = wind.Player.Center - Main.screenPosition;
            float travel = wind.PulseAge % 36 / 36f;
            float endFade = Math.Min(1f, (WindSensePlayer.Duration(rank) - wind.PulseAge) / 18f);
            batch.Draw(Art.Value, anchor + direction * (25f + travel * 18f), WindFrame,
                Color.White * ((.78f - travel * .38f) * endFade), angle, new Vector2(10, 8), 1f, SpriteEffects.None, 0f);
            batch.Draw(Art.Value, anchor + direction * (44f + travel * 18f), WindFrame,
                Color.White * ((.38f - travel * .23f) * endFade), angle, new Vector2(10, 8), .72f, SpriteEffects.None, 0f);
        }
        if (rank == 3 && wind.PulseAge < WindSensePlayer.TreasureTicks)
        {
            DrawTreasure(batch, wind, wind.FirstTreasure, 38f);
            DrawTreasure(batch, wind, wind.SecondTreasure, 64f);
        }

        foreach (NPC npc in Main.ActiveNPCs)
        {
            var exposure = npc.GetGlobalNPC<WindSenseExposure>();
            int breach = exposure.BreachVisualTicks;
            int reveal = exposure.RevealVisualTicks;
            if (breach == 0 && reveal == 0)
                continue;
            if (!drawing)
            {
                BeginWorldBatch(batch);
                drawing = true;
            }
            var anchor = npc.Top - Main.screenPosition;
            if (reveal > 0)
                DrawCue(batch, Revealed, anchor + new Vector2(0f, -10f), reveal);
            if (breach > 0)
                DrawCue(batch, Breach, anchor + new Vector2(reveal > 0 ? 22f : 0f, -10f), breach);
        }
        if (drawing)
            batch.End();
    }

    private static void BeginWorldBatch(SpriteBatch batch) => batch.Begin(SpriteSortMode.Deferred,
        BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone,
        null, Main.GameViewMatrix.TransformationMatrix);

    private static void DrawCue(SpriteBatch batch, Rectangle frame, Vector2 position, int ticks) =>
        batch.Draw(ranksArt.Value, position, frame, Color.White * Math.Min(ticks / 18f, 1f),
            0f, new Vector2(frame.Width, frame.Height) * .5f, 1f, SpriteEffects.None, 0f);

    private static void DrawTreasure(SpriteBatch batch, WindSensePlayer wind, WindSenseTreasure treasure, float offset)
    {
        if (treasure.Kind == WindSenseTreasureKind.None)
            return;
        int remaining = WindSensePlayer.TreasureTicks - wind.PulseAge;
        float alpha = Math.Min(remaining / 24f, 1f);
        Vector2 delta = treasure.Position - wind.Player.Center;
        Vector2 direction = delta.SafeNormalize(Vector2.UnitY);
        if (delta.LengthSquared() > offset * offset)
            batch.Draw(ranksArt.Value, wind.Player.Center - Main.screenPosition + direction * offset, TreasureWind,
                Color.White * alpha, direction.ToRotation(), new Vector2(12f, 8f), 1f, SpriteEffects.None, 0f);

        if (!treasure.StillPresent)
            return;
        Rectangle frame = treasure.Kind switch
        {
            WindSenseTreasureKind.Chest => Chest,
            WindSenseTreasureKind.Crystal => Crystal,
            _ => Ore
        };
        DrawCue(batch, frame, treasure.Position - Main.screenPosition, remaining);
        Vector3 light = treasure.Kind == WindSenseTreasureKind.Chest ? new(.32f, .24f, .10f) : new(.09f, .30f, .23f);
        Lighting.AddLight(treasure.Position, light * alpha);
    }

    private static void DrawWave(SpriteBatch batch, WindSensePlayer wind, byte rank)
    {
        const int arcs = 48;
        float progress = wind.PulseAge / (float)WindSensePlayer.SweepTicks;
        float radius = progress * WindSensePlayer.Range(rank);
        Vector2 center = wind.PulseOrigin - Main.screenPosition;
        for (int index = 0; index < arcs; index++)
        {
            float angle = index * MathHelper.TwoPi / arcs;
            Vector2 ray = angle.ToRotationVector2();
            float length = MathHelper.Lerp(4f, 12f, progress) * (index % 3 == 0 ? 1f : .62f);
            var tint = Gold * ((1f - progress) * (index % 3 == 0 ? .52f : .26f));
            batch.Draw(TextureAssets.MagicPixel.Value, center + ray * radius, new Rectangle(0, 0, 1, 1), tint, angle + MathHelper.PiOver2,
                new Vector2(.5f), new Vector2(length, index % 3 == 0 ? 2f : 1f), SpriteEffects.None, 0f);
        }
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int index = layers.FindIndex(layer => layer.Name == "Vanilla: Resource Bars");
        if (index >= 0)
            layers.Insert(index, new LegacyGameInterfaceLayer(Mod.Name + ": Wind Sense", DrawCorners, InterfaceScaleType.None));
    }

    private static bool DrawCorners()
    {
        if (Main.mapFullscreen || Main.playerInventory || Art?.IsLoaded != true)
            return true;
        var wind = Main.LocalPlayer.GetModPlayer<WindSensePlayer>();
        if (wind.ActiveRank == 0)
            return true;

        float fade = Math.Min(Math.Min(1f, wind.PulseAge / 10f),
            (WindSensePlayer.Duration(wind.ActiveRank) - wind.PulseAge) / 18f);
        int width = Main.screenWidth / 3;
        int height = Main.screenHeight / 3;
        Color tint = Color.White * (.46f * fade);
        for (int corner = 0; corner < 4; corner++)
        {
            bool right = (corner & 1) != 0;
            bool bottom = (corner & 2) != 0;
            var destination = new Rectangle(right ? Main.screenWidth - width : 0,
                bottom ? Main.screenHeight - height : 0, width, height);
            SpriteEffects flip = (right ? SpriteEffects.FlipHorizontally : SpriteEffects.None)
                | (bottom ? SpriteEffects.FlipVertically : SpriteEffects.None);
            Main.spriteBatch.Draw(Art.Value, destination, CornerFrame, tint, 0f, Vector2.Zero, flip, 0f);
        }
        return true;
    }
}

public sealed class WindSenseThreatDraw : GlobalNPC
{
    public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        var player = Main.LocalPlayer;
        var wind = player.GetModPlayer<WindSensePlayer>();
        if (wind.ActiveRank != 1 || WindSenseEffects.Art?.IsLoaded != true || npc.hide || npc.Opacity < .15f
            || !npc.CanBeChasedBy() || Vector2.DistanceSquared(npc.Center, player.Center) > WindSensePlayer.FirstRange * WindSensePlayer.FirstRange
            || !Collision.CanHitLine(player.position, player.width, player.height, npc.position, npc.width, npc.height))
            return;

        Point tile = npc.Center.ToTileCoordinates();
        if (Lighting.Brightness(tile.X, tile.Y) > .32f)
            return;

        float flicker = .42f + .14f * MathF.Sin(wind.PulseAge * .21f + npc.whoAmI);
        Color tint = Color.White * (flicker * Math.Min(1f, (WindSensePlayer.Duration(1) - wind.PulseAge) / 18f));
        float edge = npc.width * .5f + 3f;
        Vector2 center = npc.Center - screenPos;
        Vector2 scale = new(1f, Math.Clamp(npc.height / 24f, .7f, 2f));
        Vector2 origin = new(4, 12);
        var texture = WindSenseEffects.Art.Value;
        spriteBatch.Draw(texture, center - new Vector2(edge, 0), WindSenseEffects.ThreatFrame,
            tint, 0f, origin, scale, SpriteEffects.None, 0f);
        spriteBatch.Draw(texture, center + new Vector2(edge, 0), WindSenseEffects.ThreatFrame,
            tint, 0f, origin, scale, SpriteEffects.FlipHorizontally, 0f);
    }
}
