using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace DrunkenTwinForms.Common.Growth;

public sealed class ExplorationWheel : ModSystem
{
    private static readonly Vector2[] Directions = { -Vector2.UnitY, new(.866f, .5f), new(-.866f, .5f) };
    private static readonly Color Ink = new(30, 42, 46);
    private static readonly Color Brass = new(245, 208, 129);
    private const float Radius = 61f;
    private const int FrameSize = 32;
    private static readonly Vector2 FrameCenter = new(FrameSize / 2f);
    private Asset<Texture2D> art;
    private Asset<Texture2D>[] manuals;
    internal static ModKeybind WheelKey { get; private set; }
    internal static ModKeybind CastKey { get; private set; }

    public override void Load()
    {
        if (Main.dedServ)
            return;
        WheelKey = KeybindLoader.RegisterKeybind(Mod, "ExplorationWheel", "J");
        CastKey = KeybindLoader.RegisterKeybind(Mod, "ExplorationCast", "K");
        art = ModContent.Request<Texture2D>(Mod.Name + "/Assets/ExplorationWheel");
        manuals = new[]
        {
            ModContent.Request<Texture2D>(Mod.Name + "/Content/Items/StarGraspManual"),
            ModContent.Request<Texture2D>(Mod.Name + "/Content/Items/TaijiManual")
        };
    }

    public override void Unload()
    {
        WheelKey = CastKey = null;
        ExplorationPlayer.UnloadRoutes();
    }

    internal static Vector2 ClampCenter(Vector2 cursor)
    {
        Vector2 viewport = new(Main.screenWidth, Main.screenHeight);
        Vector2 margin = Vector2.Min(new Vector2(155, 105), viewport / 2);
        return Vector2.Clamp(cursor, margin, viewport - margin);
    }

    internal static ExplorationSkill? SkillAt(Vector2 offset)
    {
        if (offset.LengthSquared() < 20 * 20)
            return null;
        int index = 0;
        float best = float.NegativeInfinity;
        for (int candidate = 0; candidate < Directions.Length; candidate++)
        {
            float dot = Vector2.Dot(offset, Directions[candidate]);
            if (dot > best)
            {
                best = dot;
                index = candidate;
            }
        }
        return (ExplorationSkill)index;
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int index = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
        if (index >= 0)
            layers.Insert(index, new LegacyGameInterfaceLayer(Mod.Name + ": Exploration", DrawInterface, InterfaceScaleType.None));
    }

    private bool DrawInterface()
    {
        if (Main.gameMenu || Main.mapFullscreen || art?.IsLoaded != true)
            return true;
        var player = Main.LocalPlayer.GetModPlayer<ExplorationPlayer>();
        if (player.WheelOpen)
            DrawWheel(player);

        var result = player.LastResult;
        ulong age = Main.GameUpdateCount - player.LastResultTick;
        if (result.Result != ExplorationResult.None && age < 120)
        {
            var color = (result.Result is ExplorationResult.Learned or >= ExplorationResult.Pull) ? Brass : Color.LightGray;
            // Inventory feedback remains visible while learning a manual.
            Label(new Vector2(Main.screenWidth / 2f, Main.screenHeight * .67f),
                Translate("Result." + result.Result), color * Math.Min(1f, (120 - age) / 20f), .95f);
        }
        return true;
    }

    private void DrawWheel(ExplorationPlayer player)
    {
        var batch = Main.spriteBatch;
        var center = player.WheelCenter;
        player.Player.mouseInterface = true;
        for (int index = 0; index < Directions.Length; index++)
        {
            var skill = (ExplorationSkill)index;
            var at = center + Directions[index] * Radius;
            bool available = player.CanSelect(skill);
            bool pointed = player.Hovered == skill;
            Color rim = pointed ? (available ? Brass : Color.LightGray) : player.Selected == skill ? Color.Wheat : Color.SlateGray;
            batch.Draw(art.Value, at, Frame(3), Ink, 0f, FrameCenter, 1.55f, SpriteEffects.None, 0f);
            batch.Draw(art.Value, at, Frame(3), rim, 0f, FrameCenter, 1.33f, SpriteEffects.None, 0f);
            Color iconColor = available ? Color.White : new(116, 128, 136);
            if (index == 0)
                batch.Draw(art.Value, at, Frame(0), iconColor, 0, FrameCenter, 1f, SpriteEffects.None, 0f);
            else if (manuals[index - 1].IsLoaded)
            {
                var icon = manuals[index - 1].Value;
                batch.Draw(icon, at, null, iconColor, 0, icon.Size() * .5f, 1f, SpriteEffects.None, 0f);
            }
        }

        ExplorationSkill focus = player.Hovered ?? player.Selected;
        string name = Translate("Skill." + focus);
        string info = player.CanSelect(focus)
            ? focus == ExplorationSkill.WindSense ? Translate("Ready") : Translate("Cost", ExplorationPlayer.Cost(focus))
            : Translate("Locked." + focus);
        Label(center - new Vector2(0, 8), name, Brass, 1f);
        Label(center + new Vector2(0, 13), info, Color.White, .8f);
    }

    public override void PostDrawTiles()
    {
        if (Main.mapFullscreen || art?.IsLoaded != true)
            return;
        var player = Main.LocalPlayer.GetModPlayer<ExplorationPlayer>();
        var result = player.LastResult;
        ulong age = Main.GameUpdateCount - player.LastResultTick;
        if (result.Result < ExplorationResult.Pull || age >= 18)
            return;

        float progress = age / 18f;
        float scale = .8f + progress * .65f;
        float opacity = 1f - progress;
        Vector2 position = result.Impact;
        if (result.Result == ExplorationResult.Pull)
            position = Vector2.Lerp(position, player.Player.Center, progress);
        var batch = Main.spriteBatch;
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        batch.Draw(art.Value, position - Main.screenPosition, Frame(result.Skill == ExplorationSkill.StarGrasp ? 1 : 2),
            Color.White * opacity, 0f, FrameCenter, scale, SpriteEffects.None, 0f);
        batch.End();
    }

    private static Rectangle Frame(int row) => new(0, row * FrameSize, FrameSize, FrameSize);

    private static void Label(Vector2 position, string text, Color color, float scale) =>
        Utils.DrawBorderString(Main.spriteBatch, text, position, color, scale, .5f, .5f);

    private static string Translate(string key, params object[] args) =>
        Language.GetTextValue(ExplorationPlayer.Text + key, args);
}
