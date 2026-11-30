using System;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Common.Growth;

internal enum WindSenseRequest : byte { Join, Pulse, Upgrade }

internal readonly record struct WindSenseSnapshot(byte LearnedRank, byte PulseRank,
    ushort PulseTicks, ushort CooldownTicks, sbyte Bearing, WindSenseTreasure First, WindSenseTreasure Second);

public sealed class WindSensePlayer : ModPlayer
{
    internal const string Text = "Mods.DrunkenTwinForms.WindSense.";
    internal const int FirstRange = 14 * 16;
    internal const int SecondRange = 28 * 16;
    internal const int ThirdRange = 35 * 16;
    internal const int TreasureTicks = 3 * 60;
    internal const int SweepTicks = 24;
    internal const int ExposureTicks = 8 * 60;
    internal const int BreachTicks = 6 * 60;
    internal const sbyte NoBearing = -1;
    internal const int BearingCount = 16;
    private const string UpgradeTag = "learnedSecondRank";
    private const string RankTag = "windSenseRank";
    private const int TicksPerSecond = 60;

    private byte learnedRank = 1;
    private bool rankSynced;
    private byte pulseRank;
    private ulong pulseStart;
    private ulong pulseEnd;
    private ulong cooldownEnd;
    private ulong nextBearingCheck;
    private ulong nextJoinRequest;
    private ulong nextJoinReply;
    private Item clickedWhistle;
    private int clickedSlot;

    internal object ExposureOwner { get; private set; } = new();
    internal Vector2 PulseOrigin { get; private set; }
    internal sbyte Bearing { get; private set; } = NoBearing;
    internal WindSenseTreasure FirstTreasure { get; private set; }
    internal WindSenseTreasure SecondTreasure { get; private set; }
    internal byte ActiveRank => Main.GameUpdateCount < pulseEnd && MartialCombatMath.Available(Player) ? pulseRank : (byte)0;
    internal int PulseAge => (int)(Main.GameUpdateCount - pulseStart);
    internal byte AvailableRank => (byte)Math.Min(learnedRank, WorldRank);
    internal static bool SecondRankAvailable => DustProgression.Stage >= 1;
    internal static bool RankAvailable(byte rank) => rank <= WorldRank;
    private static byte WorldRank => DustProgression.Stage switch
    {
        >= 6 => 4,
        >= 3 => 3,
        >= 1 => 2,
        _ => 1
    };

    // The shared transport binds requests to the sender, checks the world and sequence, and queues them on the game thread.
    internal static event Action<WindSenseRequest, byte> RequestToServer;
    internal static event Action<Player, WindSenseSnapshot> SnapshotToOwner;

    internal static void UnloadRoutes()
    {
        RequestToServer = null;
        SnapshotToOwner = null;
    }

    public override void SaveData(TagCompound tag)
    {
        if (learnedRank >= 2)
            tag[UpgradeTag] = true;
        if (learnedRank >= 3)
            tag[RankTag] = (int)learnedRank;
    }

    public override void LoadData(TagCompound tag)
    {
        int rank = tag.GetInt(RankTag);
        learnedRank = rank is 3 or 4 ? (byte)rank : tag.GetBool(UpgradeTag) ? (byte)2 : (byte)1;
    }

    public override void OnEnterWorld() => ResetSession();

    public override void PlayerDisconnect()
    {
        ResetSession();
        if (Main.netMode == NetmodeID.Server)
            learnedRank = 1;
    }

    private void ResetSession()
    {
        rankSynced = false;
        pulseRank = 0;
        pulseStart = pulseEnd = cooldownEnd = nextBearingCheck = nextJoinRequest = nextJoinReply = 0;
        Bearing = NoBearing;
        FirstTreasure = SecondTreasure = default;
        clickedWhistle = null;
        ExposureOwner = new object();
    }

    public override void ProcessTriggers(Terraria.GameInput.TriggersSet triggersSet)
    {
        if (WindSenseEffects.PulseKey?.JustPressed != true || !CanAct || Main.gameMenu || Main.mapFullscreen
            || Main.playerInventory || Main.drawingPlayerChat || Main.editSign || Main.editChest)
            return;

        RequestPulse();
    }

    internal void RequestPulse()
    {
        if (!CanAct)
            return;
        if (MartialCombatMath.Authority)
            TryPulse();
        else if (rankSynced)
            RequestToServer?.Invoke(WindSenseRequest.Pulse, 0);
        else if (RequestToServer == null)
            Show("NeedsServer");
    }

    internal void QueueWhistle(Item item)
    {
        int slot = Array.IndexOf(Player.inventory, item, 0, DustProgression.BackpackSlots);
        if (slot >= 0)
        {
            clickedWhistle = item;
            clickedSlot = slot;
        }
    }

    public override void PostUpdate()
    {
        ulong now = Main.GameUpdateCount;
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            if (Player.whoAmI != Main.myPlayer)
                return;
            if (!rankSynced && RequestToServer is { } send && now >= nextJoinRequest
                && BoundaryStoneTravelSystem.Instance.WorldSession != Guid.Empty)
            {
                nextJoinRequest = now + 120;
                send(WindSenseRequest.Join, learnedRank);
            }
        }

        if (clickedWhistle is { } whistle)
        {
            clickedWhistle = null;
            if (ReferenceEquals(whistle, Player.inventory[clickedSlot]))
            {
                if (MartialCombatMath.Authority)
                    TryUpgrade(clickedSlot);
                else if (rankSynced)
                    RequestToServer?.Invoke(WindSenseRequest.Upgrade, (byte)clickedSlot);
                else if (RequestToServer == null)
                    Show("NeedsServer");
            }
        }

        if (!MartialCombatMath.Authority || pulseRank == 0)
            return;
        if (ActiveRank == 0)
        {
            pulseRank = 0;
            Bearing = NoBearing;
            FirstTreasure = SecondTreasure = default;
            SendSnapshot();
            return;
        }
        if (pulseRank >= 2 && PulseAge <= SweepTicks)
            WindSenseExposure.Sweep(this);
        if (now >= nextBearingCheck)
        {
            nextBearingCheck = now + 12;
            sbyte bearing = GetBearing(Player.Center);
            if (bearing != Bearing)
            {
                Bearing = bearing;
                SendSnapshot();
            }
        }
    }

    public override void UpdateDead()
    {
        if (pulseRank == 0)
            return;
        pulseRank = 0;
        pulseEnd = 0;
        Bearing = NoBearing;
        FirstTreasure = SecondTreasure = default;
        if (MartialCombatMath.Authority)
            SendSnapshot();
    }

    public override void PostUpdateEquips()
    {
        if (!Main.dedServ && Player.whoAmI == Main.myPlayer && ActiveRank >= 2)
        {
            Player.dangerSense = true;
            Player.detectCreature = true;
            if (ActiveRank == 4)
                Player.findTreasure = true;
        }
    }

    // Called by the shared router once it has validated the sender, world and request sequence.
    internal void ReceiveRequest(WindSenseRequest request, byte argument)
    {
        if (Main.netMode != NetmodeID.Server || !Player.active)
            return;
        switch (request)
        {
            case WindSenseRequest.Join when argument is >= 1 and <= 4 && Main.GameUpdateCount >= nextJoinReply:
                nextJoinReply = Main.GameUpdateCount + 120;
                if (!rankSynced)
                {
                    learnedRank = argument;
                    rankSynced = true;
                }
                SendSnapshot();
                break;
            case WindSenseRequest.Pulse when rankSynced && argument == 0:
                TryPulse();
                break;
            case WindSenseRequest.Upgrade when rankSynced:
                TryUpgrade(argument);
                break;
        }
    }

    internal void ApplyServerSnapshot(WindSenseSnapshot state)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient || Player.whoAmI != Main.myPlayer
            || state.LearnedRank is < 1 or > 4 || state.PulseRank > state.LearnedRank
            || (state.PulseRank == 0) != (state.PulseTicks == 0)
            || state.PulseTicks > Duration(state.PulseRank) || state.CooldownTicks > Cooldown(1)
            || state.Bearing is < NoBearing or >= BearingCount)
            return;

        ulong now = Main.GameUpdateCount;
        if (state.PulseRank != 0 && ActiveRank == 0)
        {
            PulseOrigin = Player.Center;
            pulseStart = now - Math.Min(now, (ulong)(Duration(state.PulseRank) - state.PulseTicks));
        }
        if (rankSynced && state.LearnedRank > learnedRank)
            ShowLearned(state.LearnedRank);
        learnedRank = state.LearnedRank;
        rankSynced = true;
        pulseRank = state.PulseRank;
        pulseEnd = now + state.PulseTicks;
        cooldownEnd = now + state.CooldownTicks;
        Bearing = state.Bearing;
        FirstTreasure = state.First;
        SecondTreasure = state.Second;
    }

    private bool CanAct => MartialCombatMath.Available(Player) && !Player.CCed && !Player.noItems;

    private bool TryPulse()
    {
        ulong now = Main.GameUpdateCount;
        if (!MartialCombatMath.Authority || !CanAct || now < cooldownEnd)
            return false;
        pulseRank = AvailableRank;
        PulseOrigin = Player.Center;
        pulseStart = now;
        pulseEnd = now + (uint)Duration(pulseRank);
        cooldownEnd = now + (uint)Cooldown(pulseRank);
        Bearing = GetBearing(Player.Center);
        (FirstTreasure, SecondTreasure) = pulseRank == 3 ? WindSenseTreasure.Find(PulseOrigin) : default;
        nextBearingCheck = now + 12;
        SendSnapshot();
        return true;
    }

    private bool TryUpgrade(int slot)
    {
        if (!MartialCombatMath.Authority || !CanAct || (uint)slot >= DustProgression.BackpackSlots
            || Player.inventory[slot] is not { ModItem: WindSenseWhistle whistle, stack: > 0 })
            return false;
        byte rank = whistle.GrantedRank;
        if (rank <= learnedRank || rank != learnedRank + 1 || !RankAvailable(rank))
        {
            Show(rank <= learnedRank ? "AlreadyLearned" : rank != learnedRank + 1 ? "NeedPreviousRank"
                : rank == 2 ? "Locked" : $"Locked{rank}");
            return false;
        }

        learnedRank = rank;
        GrowthItemReceipt.Consume(Player, slot);
        if (Main.netMode == NetmodeID.SinglePlayer)
            ShowLearned(rank);
        SendSnapshot();
        return true;
    }

    private void SendSnapshot()
    {
        if (Main.netMode != NetmodeID.Server || !rankSynced)
            return;
        ulong now = Main.GameUpdateCount;
        byte activeRank = ActiveRank;
        SnapshotToOwner?.Invoke(Player, new(learnedRank, activeRank,
            activeRank == 0 ? (ushort)0 : (ushort)(pulseEnd - now),
            cooldownEnd > now ? (ushort)(cooldownEnd - now) : (ushort)0, activeRank == 0 ? NoBearing : Bearing,
            activeRank == 3 ? FirstTreasure : default, activeRank == 3 ? SecondTreasure : default));
    }

    private void ShowLearned(byte rank) => Show(rank == 2 ? "Learned" : $"Learned{rank}");

    private void Show(string key)
    {
        Color color = new(230, 203, 145);
        if (Main.netMode == NetmodeID.Server)
        {
            if (Netplay.Clients[Player.whoAmI] is { IsActive: true } client && client.IsConnected())
                Terraria.Chat.ChatHelper.SendChatMessageToClient(NetworkText.FromKey(Text + key), color, Player.whoAmI);
        }
        else if (Player.whoAmI == Main.myPlayer)
            Main.NewText(Language.GetTextValue(Text + key), color);
    }

    internal static int Duration(byte rank) => (rank switch { 1 => 4, 2 => 5, 3 => 6, 4 => 8, _ => 0 }) * TicksPerSecond;
    internal static int Cooldown(byte rank) => (rank switch { 2 => 15, 3 => 12, 4 => 10, _ => 18 }) * TicksPerSecond;
    internal static int Range(byte rank) => rank >= 3 ? ThirdRange : rank == 2 ? SecondRange : FirstRange;

    private static sbyte GetBearing(Vector2 origin)
    {
        if (FindNearestUnlit(origin) is not { } position)
            return NoBearing;
        Vector2 delta = StoneCenter(position) - origin;
        if (delta.LengthSquared() < 4)
            return NoBearing;
        int step = (int)MathF.Round(delta.ToRotation() * BearingCount / MathHelper.TwoPi);
        return (sbyte)((step + BearingCount) % BearingCount);
    }

    private static Vector2 StoneCenter(Point16 tile) =>
        tile.ToWorldCoordinates(BoundaryStoneTile.Width * 8, BoundaryStoneTile.Height * 8);

    internal static Point16? FindNearestUnlit(Vector2 origin)
    {
        Point16? nearest = null;
        float best = float.PositiveInfinity;
        foreach (var (tile, entity) in TileEntity.ByPosition)
        {
            if (entity is not BoundaryStoneEntity { IsLit: false } stone || !stone.IsTileValidForEntity(tile.X, tile.Y))
                continue;
            float distance = Vector2.DistanceSquared(origin, StoneCenter(tile));
            if (distance < best || (distance == best && nearest is { } tie
                && (tile.X < tie.X || (tile.X == tie.X && tile.Y < tie.Y))))
            {
                best = distance;
                nearest = tile;
            }
        }
        return nearest;
    }
}
