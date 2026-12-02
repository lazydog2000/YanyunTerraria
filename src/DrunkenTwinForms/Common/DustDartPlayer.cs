using System;
using System.IO;
using DrunkenTwinForms.Content.Buffs;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using GameMod = global::DrunkenTwinForms.DrunkenTwinForms;

namespace DrunkenTwinForms.Common;

internal readonly record struct DustDartView(Vector2 Center, Vector2 HalfSize)
{
    internal bool Contains(Vector2 position) =>
        MathF.Abs(position.X - Center.X) <= HalfSize.X && MathF.Abs(position.Y - Center.Y) <= HalfSize.Y;

    internal static DustDartView Capture()
    {
        Vector2 halfScreen = new(Main.screenWidth * .5f, Main.screenHeight * .5f);
        return new(Main.screenPosition + halfScreen, halfScreen / Main.GameViewMatrix.Zoom);
    }

    internal bool IsPlausible(Player player, Vector2 cursor) =>
        MartialCombatMath.Finite(Center) && MartialCombatMath.Finite(HalfSize) && MartialCombatMath.Finite(cursor)
        && HalfSize.X is > 0f and <= 8192f && HalfSize.Y is > 0f and <= 8192f
        && new DustDartView(Center, HalfSize + new Vector2(640f)).Contains(player.Center)
        && new DustDartView(Center, HalfSize + new Vector2(2f)).Contains(cursor);
}

public sealed class DustDartPlayer : ModPlayer
{
    internal const byte SnapRequest = 126;
    internal const int MartialMana = 40, SnapMana = 60;

    internal MartialTechnique Primary { get; set; }
    internal (Vector2 Cursor, DustDartView View)? Snap { get; private set; }
    internal ulong Session { get; private set; }

    private static int RecallType => ModContent.BuffType<DustDartRecall>();
    internal bool HasRecall => Player.HasBuff(RecallType);

    public override void OnEnterWorld() => ClearSession();
    public override void PlayerDisconnect() => ClearSession();

    private void ClearSession()
    {
        Session++;
        Primary = null;
        Snap = null;
    }

    internal void GrantRecall()
    {
        if (!HasRecall)
            YiCombatMath.BuffPlayer<DustDartRecall>(Player, DustDartRecall.PersistenceTicks);
    }

    internal void ConsumeRecall()
    {
        Player.ClearBuff(RecallType);
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.PlayerBuffs, number: Player.whoAmI);
    }

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient || Player.HeldItem.ModItem is not CloudRopeDart
            || Player.mouseInterface || Main.mapFullscreen || !GameMod.SpecialKey.JustPressed
            || GameMod.ParryKey.JustPressed || GameMod.MartialKey.JustPressed
            || Player.GetModPlayer<MartialCombatPlayer>().SpecialCooldownTicks > 0)
            return;

        DustDartView view = DustDartView.Capture();
        Vector2 cursor = Main.MouseWorld;
        if (!view.IsPlausible(Player, cursor) || SharedEntryProtocol.BeginRequest(SnapRequest) is not { } packet)
            return;

        NetMessage.SendData(MessageID.PlayerControls, number: Player.whoAmI);
        packet.Write((byte)Player.selectedItem);
        packet.WriteVector2(cursor);
        packet.WriteVector2(view.Center);
        packet.WriteVector2(view.HalfSize);
        packet.Send();
    }

    internal static Action<Player> ReadSnap(BinaryReader reader)
    {
        if (!SharedEntryProtocol.ExactLength(reader, 25))
            return null;

        int slot = reader.ReadByte();
        Vector2 cursor = reader.ReadVector2();
        var view = new DustDartView(reader.ReadVector2(), reader.ReadVector2());
        return player =>
        {
            if (slot < 59 && player.selectedItem == slot)
                player.GetModPlayer<DustDartPlayer>().TrySnap(cursor, view);
        };
    }

    internal bool TrySnap(Vector2 cursor, DustDartView view)
    {
        if (!MartialCombatMath.Authority || Player.HeldItem.ModItem is not CloudRopeDart
            || !view.IsPlausible(Player, cursor))
            return false;

        Snap = (cursor, view);
        try
        {
            return Player.GetModPlayer<MartialCombatPlayer>().TryUseSpecial(cursor - Player.MountedCenter);
        }
        finally
        {
            Snap = null;
        }
    }
}
