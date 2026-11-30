using System;
using System.Collections.Generic;
using DrunkenTwinForms.Content.Tiles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.UI.Elements;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace DrunkenTwinForms.Common.Systems;

public sealed class WardenTrialPresentation : ModSystem
{
    internal static readonly Color Brass = new(248, 208, 135);
    private static readonly Color Ink = new(32, 36, 52);
    private static readonly Color Muted = new(52, 53, 64);
    internal const int TileSize = 24;
    internal static Asset<Texture2D> Art { get; private set; }
    private UserInterface trialInterface;
    private TrialPage page;
    private BoundaryStoneReference source;

    public override void Load()
    {
        if (Main.dedServ)
            return;
        Art = ModContent.Request<Texture2D>(Mod.Name + "/Assets/Bosses/WardenTrialHonors");
        trialInterface = new UserInterface();
    }

    public override void Unload()
    {
        Art = null;
        trialInterface = null;
        page = null;
    }

    public override void ClearWorld() => Close();

    internal static string Translate(string key, params object[] args) =>
        Language.GetTextValue(WardenTrials.Text + key, args);

    internal static void Toggle(BoundaryStoneEntity stone)
    {
        var system = ModContent.GetInstance<WardenTrialPresentation>();
        var selected = new BoundaryStoneReference(stone.Position, stone.ID);
        if (system.page != null && system.source == selected)
        {
            system.Close();
            return;
        }
        if (!BoundaryStoneTravelSystem.WithinReach(Main.LocalPlayer, selected.Tile))
            return;
        system.source = selected;
        system.page = new TrialPage(system.Close);
        system.trialInterface.SetState(system.page);
    }

    private void Close()
    {
        trialInterface?.SetState(null);
        page = null;
    }

    public override void UpdateUI(GameTime gameTime)
    {
        if (page == null)
            return;
        Player player = Main.LocalPlayer;
        if (Main.gameMenu || Main.mapFullscreen || !MartialCombatMath.Available(player) ||
            !BoundaryStoneTravelSystem.ValidStone(source) || !BoundaryStoneTravelSystem.WithinReach(player, source.Tile))
        {
            Close();
            return;
        }
        page.Refresh(player);
        trialInterface.Update(gameTime);
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int index = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
        if (index < 0)
            return;
        layers.Insert(index, new LegacyGameInterfaceLayer(Mod.Name + ": Warden Honor", DrawTitle, InterfaceScaleType.None));
        layers.Insert(index + 1, new LegacyGameInterfaceLayer(Mod.Name + ": Warden Trials", () =>
        {
            if (page != null)
                trialInterface.Draw(Main.spriteBatch, new GameTime());
            return true;
        }, InterfaceScaleType.UI));
    }

    private static bool DrawTitle()
    {
        Player player = Main.LocalPlayer;
        var data = player.GetModPlayer<WardenTrialPlayer>();
        if (Main.gameMenu || Main.mapFullscreen || Main.playerInventory || !MartialCombatMath.Available(player)
            || player.invis || data.Displayed is not { } warden)
            return true;
        string title = Translate("Honor." + warden, Grade(data.Record(warden).Honors));
        var worldAnchor = player.Top - Main.screenPosition - new Vector2(0, 35);
        var anchor = Vector2.Transform(worldAnchor, Main.GameViewMatrix.TransformationMatrix);
        var font = Terraria.GameContent.FontAssets.MouseText.Value;
        anchor.X -= font.MeasureString(title).X * .375f;
        Utils.DrawBorderString(Main.spriteBatch, title, anchor, Brass, .75f);
        return true;
    }

    internal static Rectangle Frame(TrialWarden warden, int row = 0) => new((int)warden * TileSize, row * TileSize, TileSize, TileSize);

    internal static void ShowResult(TrialWarden warden, int ticks, int hits)
    {
        var grade = TrialRecord.Rate(warden, ticks, hits);
        Main.NewText(Translate("Result", Translate("Boss." + warden), Grade(grade), Duration(ticks), hits), Brass);
    }

    internal static string Grade(TrialHonors honors)
    {
        string key = (honors & TrialHonors.Perfect) != 0 ? "Perfect"
            : honors == (TrialHonors.NoHit | TrialHonors.Timed) ? "Both"
            : (honors & TrialHonors.NoHit) != 0 ? "NoHit"
            : (honors & TrialHonors.Timed) != 0 ? "Timed" : "Clear";
        return Translate("Grade." + key);
    }

    private static string Duration(int ticks)
    {
        long centiseconds = ticks * 100L / 60;
        return $"{centiseconds / 6000}:{centiseconds / 100 % 60:00}.{centiseconds % 100:00}";
    }

    private sealed class TrialPage(Action close) : UIState
    {
        private readonly UIText[] recordText = new UIText[WardenTrials.WardenCount];
        private readonly UIText[] recentText = new UIText[WardenTrials.WardenCount];
        private readonly UITextPanel<string>[] starts = new UITextPanel<string>[WardenTrials.WardenCount];
        private readonly UITextPanel<string>[] displays = new UITextPanel<string>[WardenTrials.WardenCount];
        private UIPanel panel;

        public override void OnInitialize()
        {
            panel = new UIPanel { BackgroundColor = Ink, BorderColor = Brass, HAlign = .5f, VAlign = .44f };
            panel.Width.Set(568, 0);
            panel.Height.Set(337, 0);
            Append(panel);
            Label(Translate("Title"), 0, 0, 1.02f).TextColor = Brass;
            Label(Translate("Conditions"), 0, 23, .76f);
            Button("×", 507, -4, 34, close);
            for (int index = 0; index < WardenTrials.WardenCount; index++)
            {
                var warden = (TrialWarden)index;
                int y = 49 + index * 53;
                var icon = new HonorIcon(warden);
                icon.Top.Set(y + 3, 0);
                panel.Append(icon);
                Label(Translate("Boss." + warden), 32, y, .91f);
                recordText[index] = Label("", 32, y + 19, .69f);
                recentText[index] = Label("", 32, y + 33, .69f);
                starts[index] = Button("", 329, y + 3, 100, () => TryStart(warden));
                displays[index] = Button("", 438, y + 3, 103, () =>
                    Main.LocalPlayer.GetModPlayer<WardenTrialPlayer>().ToggleDisplay(warden));
            }
        }

        private UIText Label(string text, int x, int y, float scale)
        {
            var label = new UIText(text, scale);
            label.Left.Set(x, 0);
            label.Top.Set(y, 0);
            panel.Append(label);
            return label;
        }

        private UITextPanel<string> Button(string text, int x, int y, int width, Action click)
        {
            var button = new UITextPanel<string>(text, .75f);
            button.SetPadding(3);
            button.Left.Set(x, 0);
            button.Top.Set(y, 0);
            button.Width.Set(width, 0);
            button.Height.Set(31, 0);
            button.OnLeftClick += (_, _) => click();
            panel.Append(button);
            return button;
        }

        private void TryStart(TrialWarden warden)
        {
            if (!WardenTrials.Unlocked(warden) || BoundaryStoneTravelSystem.HasActiveBoss())
                return;
            BoundaryStoneTravelSystem.RequestAction(Main.LocalPlayer, BoundaryAction.ShadowPuppetTrial + (byte)warden);
            close();
        }

        internal void Refresh(Player player)
        {
            if (panel == null)
                return;
            if (panel.ContainsPoint(Main.MouseScreen))
                player.mouseInterface = true;
            var data = player.GetModPlayer<WardenTrialPlayer>();
            bool bossActive = BoundaryStoneTravelSystem.HasActiveBoss();
            for (int index = 0; index < recordText.Length; index++)
            {
                var warden = (TrialWarden)index;
                int limit = WardenTrials.LimitSeconds(warden);
                TrialRecord record = data.Record(warden);
                string details = record.Cleared
                    ? Translate("Record", Grade(record.Honors), Duration(record.FastestTicks), record.FewestHits)
                    : Translate("NoRecord", limit);
                if (recordText[index].Text != details)
                    recordText[index].SetText(details);
                string recent = record.Cleared
                    ? Translate("LastRecord", Duration(record.LastTicks), record.LastHits, limit) : "";
                if (recentText[index].Text != recent)
                    recentText[index].SetText(recent);

                bool unlocked = WardenTrials.Unlocked(warden);
                SetButton(starts[index], Translate(!unlocked ? "LockedButton" : bossActive ? "BusyButton" : "StartButton"),
                    unlocked && !bossActive);
                SetButton(displays[index], Translate(data.Displayed == warden ? "HideButton" : "WearButton"),
                    record.Honors != TrialHonors.None);
            }
        }

        private static void SetButton(UITextPanel<string> button, string text, bool enabled)
        {
            if (button.Text != text)
                button.SetText(text);
            button.BackgroundColor = enabled ? button.IsMouseHovering ? new Color(119, 64, 48) : new Color(85, 52, 49) : Muted;
            button.BorderColor = enabled ? Brass : Color.Gray;
        }
    }

    private sealed class HonorIcon(TrialWarden warden) : UIElement
    {
        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            var texture = Art?.Value;
            if (texture != null)
                spriteBatch.Draw(texture, GetDimensions().Position(), Frame(warden), Color.White);
        }
    }
}

public sealed class WardenTrialGlowLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.Head);

    public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) => !drawInfo.drawPlayer.dead
        && drawInfo.drawPlayer.whoAmI == Main.myPlayer && !drawInfo.drawPlayer.invis
        && drawInfo.shadow == 0 && !Main.mapFullscreen
        && drawInfo.drawPlayer.GetModPlayer<WardenTrialPlayer>().Displayed.HasValue;

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        var data = drawInfo.drawPlayer.GetModPlayer<WardenTrialPlayer>();
        if (data.Displayed is not { } warden || WardenTrialPresentation.Art?.Value is not { } texture)
            return;
        Player player = drawInfo.drawPlayer;
        Vector2 origin = new(WardenTrialPresentation.TileSize / 2f);
        Vector2 anchor = drawInfo.Position - Main.screenPosition + new Vector2(player.width / 2f, -19);
        anchor = new Vector2((int)anchor.X, (int)anchor.Y);
        int frame = (int)(Main.GameUpdateCount / 9 % 4) + 1;
        drawInfo.DrawDataCache.Add(new DrawData(texture, anchor, WardenTrialPresentation.Frame(warden, frame),
            Color.White, 0, origin, 1f, SpriteEffects.None, 0));
        drawInfo.DrawDataCache.Add(new DrawData(texture, anchor, WardenTrialPresentation.Frame(warden),
            Color.White, 0, origin, .75f, SpriteEffects.None, 0));
    }
}
