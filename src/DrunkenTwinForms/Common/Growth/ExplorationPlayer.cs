using System;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Common.Growth;

internal enum ExplorationSkill : byte { WindSense, StarGrasp, Taiji }
internal enum ExplorationRequestKind : byte { Profile, Learn, Cast }
internal enum ExplorationResult : byte
{
    None, Learned, Locked, AlreadyLearned, NoTarget, Cooldown, LowJingyuan, NeedsServer,
    Pull, Switch, BreakGuard, Tree, Fish, Push, Reflect
}

internal readonly record struct ExplorationRequest(ExplorationRequestKind Kind, ExplorationSkill Skill, byte Slot, Vector2 Aim);
internal readonly record struct ExplorationSnapshot(byte Learned, ExplorationSkill Skill, ExplorationResult Result, Vector2 Impact);

public sealed class ExplorationPlayer : ModPlayer
{
    private const string LearnedTag = "learnedTechniques";
    private const byte LearnableMask = (1 << (int)ExplorationSkill.StarGrasp) | (1 << (int)ExplorationSkill.Taiji);
    internal const int StarGraspCost = 10;
    internal const int TaijiCost = 12;
    internal const string Text = "Mods.DrunkenTwinForms.Exploration.";

    internal static event Action<ExplorationRequest> RequestToServer;
    internal static event Action<Player, ExplorationSnapshot> SnapshotToOwner;

    private byte learned;
    private bool profileReady;
    private ulong nextProfileRequest;
    private ulong nextInput;
    private ulong starGraspReady;
    private ulong taijiReady;
    private ExplorationManual clickedManual;
    private byte clickedSlot;

    internal ExplorationSkill Selected { get; set; }
    internal ExplorationSkill? Hovered { get; set; }
    internal bool WheelOpen { get; set; }
    internal Vector2 WheelCenter { get; set; }
    private Vector2 wheelPointerStart;
    internal ExplorationSnapshot LastResult { get; private set; }
    internal ulong LastResultTick { get; private set; }

    internal static void UnloadRoutes()
    {
        RequestToServer = null;
        SnapshotToOwner = null;
    }

    public override void SaveData(TagCompound tag)
    {
        if (learned != 0)
            tag[LearnedTag] = learned;
    }

    public override void LoadData(TagCompound tag) => learned = (byte)(tag.GetByte(LearnedTag) & LearnableMask);

    public override void OnEnterWorld() => ResetSession();

    public override void PlayerDisconnect()
    {
        ResetSession();
        if (Main.netMode == NetmodeID.Server)
            learned = 0;
    }

    private void ResetSession()
    {
        profileReady = WheelOpen = false;
        Hovered = null;
        Selected = ExplorationSkill.WindSense;
        LastResult = default;
        clickedManual = null;
        nextProfileRequest = nextInput = starGraspReady = taijiReady = 0;
    }

    public override void UpdateDead()
    {
        WheelOpen = false;
        Hovered = null;
        clickedManual = null;
        LastResult = default;
    }

    internal static bool IsSkill(ExplorationSkill skill) => skill is >= ExplorationSkill.WindSense and <= ExplorationSkill.Taiji;
    internal static int Cost(ExplorationSkill skill) => skill switch
    {
        ExplorationSkill.StarGrasp => StarGraspCost,
        ExplorationSkill.Taiji => TaijiCost,
        _ => 0
    };

    private static bool MeetsProgress(ExplorationSkill skill) => skill switch
    {
        ExplorationSkill.StarGrasp => NPC.downedBoss3,
        ExplorationSkill.Taiji => NPC.downedBoss2,
        _ => true
    };

    private bool Knows(ExplorationSkill skill) =>
        skill == ExplorationSkill.WindSense || (learned & (1 << (int)skill)) != 0;

    internal bool CanSelect(ExplorationSkill skill) => Knows(skill) && MeetsProgress(skill);

    internal void SelectForJournal(ExplorationSkill skill)
    {
        if (CanSelect(skill))
            Selected = skill;
    }

    private bool CanAct => MartialCombatMath.Available(Player) && !Player.CCed && !Player.noItems;

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (!CanAct || Main.gameMenu || Main.mapFullscreen || Main.playerInventory
            || Main.drawingPlayerChat || Main.editSign || Main.editChest || Main.ingameOptionsWindow
            || Player.talkNPC >= 0)
        {
            WheelOpen = false;
            Hovered = null;
            return;
        }

        if (ExplorationWheel.WheelKey?.JustPressed == true)
        {
            WheelOpen = true;
            wheelPointerStart = Main.MouseScreen;
            WheelCenter = ExplorationWheel.ClampCenter(wheelPointerStart);
        }

        if (WheelOpen)
        {
            Hovered = Vector2.DistanceSquared(Main.MouseScreen, wheelPointerStart) >= 20 * 20
                ? ExplorationWheel.SkillAt(Main.MouseScreen - WheelCenter) : null;
            if (ExplorationWheel.WheelKey.Current)
                Player.mouseInterface = true;
            else
            {
                if (Hovered is { } choice && CanSelect(choice))
                    Selected = choice;
                WheelOpen = false;
                Hovered = null;
            }
            return;
        }

        if (ExplorationWheel.CastKey?.JustPressed == true && !Player.mouseInterface)
        {
            if (Selected == ExplorationSkill.WindSense)
                Player.GetModPlayer<WindSensePlayer>().RequestPulse();
            else
                Submit(new(ExplorationRequestKind.Cast, Selected, 0, Main.MouseWorld));
        }
    }

    internal void QueueManual(ExplorationManual manual)
    {
        int slot = Array.IndexOf(Player.inventory, manual.Item, 0, DustProgression.BackpackSlots);
        if (slot < 0)
            return;
        clickedManual = manual;
        clickedSlot = (byte)slot;
    }

    public override void PostUpdate()
    {
        if (Main.netMode != NetmodeID.Server && Player.whoAmI != Main.myPlayer)
            return;

        if (Main.netMode == NetmodeID.MultiplayerClient && !profileReady && RequestToServer is { } send
            && Main.GameUpdateCount >= nextProfileRequest
            && BoundaryStoneTravelSystem.Instance.WorldSession != Guid.Empty)
        {
            nextProfileRequest = Main.GameUpdateCount + 120;
            send(new(ExplorationRequestKind.Profile, 0, learned, default));
        }

        if (clickedManual is not { } manual)
            return;
        clickedManual = null;
        if (ReferenceEquals(manual.Item, Player.inventory[clickedSlot]))
            Submit(new(ExplorationRequestKind.Learn, manual.Skill, clickedSlot, default));
    }

    private void Submit(ExplorationRequest request)
    {
        if (MartialCombatMath.Authority)
            ExecuteRequest(request);
        else if (profileReady && RequestToServer is { } send)
            send(request);
        else
            Publish(request.Skill, ExplorationResult.NeedsServer);
    }

    // The shared router binds this request to the active sender, world session and increasing sequence.
    internal void ReceiveRequest(ExplorationRequest request)
    {
        if (Main.netMode != NetmodeID.Server || !Player.active)
            return;
        if (request.Kind == ExplorationRequestKind.Profile)
        {
            if (request.Skill != ExplorationSkill.WindSense || request.Aim != default || (request.Slot & ~LearnableMask) != 0)
                return;
            if (!profileReady)
            {
                learned = request.Slot;
                profileReady = true;
            }
            Publish(ExplorationSkill.WindSense, ExplorationResult.None);
        }
        else if (profileReady)
            ExecuteRequest(request);
    }

    private void ExecuteRequest(ExplorationRequest request)
    {
        ulong now = Main.GameUpdateCount;
        if (!CanAct || now < nextInput || !IsSkill(request.Skill) || request.Skill == ExplorationSkill.WindSense)
            return;
        switch (request.Kind)
        {
            case ExplorationRequestKind.Learn when request.Aim == default:
                nextInput = now + 8;
                Publish(request.Skill, TryLearn(request.Skill, request.Slot));
                break;
            case ExplorationRequestKind.Cast when request.Slot == 0:
                nextInput = now + 8;
                ExplorationResult result = ExecuteCast(request.Skill, request.Aim, out Vector2 impact);
                Publish(request.Skill, result, impact);
                break;
        }
    }

    internal ExplorationResult TryLearn(ExplorationSkill skill, byte slot)
    {
        if (!MartialCombatMath.Authority || !CanAct || !IsSkill(skill) || skill == ExplorationSkill.WindSense
            || slot >= DustProgression.BackpackSlots
            || Player.inventory[slot] is not { ModItem: ExplorationManual manual, stack: > 0 } item || manual.Skill != skill)
            return ExplorationResult.NoTarget;
        if (!MeetsProgress(skill))
            return ExplorationResult.Locked;
        if (Knows(skill))
            return ExplorationResult.AlreadyLearned;

        learned |= (byte)(1 << (int)skill);
        GrowthItemReceipt.Consume(Player, slot);
        return ExplorationResult.Learned;
    }

    internal ExplorationResult ExecuteCast(ExplorationSkill skill, Vector2 aim, out Vector2 impact)
    {
        impact = default;
        if (!MartialCombatMath.Authority || !CanAct || !IsSkill(skill) || skill == ExplorationSkill.WindSense)
            return ExplorationResult.NoTarget;
        if (!CanSelect(skill))
            return ExplorationResult.Locked;

        ulong now = Main.GameUpdateCount;
        ref ulong ready = ref (skill == ExplorationSkill.StarGrasp ? ref starGraspReady : ref taijiReady);
        if (now < ready)
            return ExplorationResult.Cooldown;
        if (ExplorationTargets.Find(Player, skill, aim) is not { } target)
            return ExplorationResult.NoTarget;
        var jingyuan = Player.GetModPlayer<JingyuanPlayer>();
        if (!jingyuan.IsReady)
            return ExplorationResult.NeedsServer;
        int cost = Cost(skill);
        if (!jingyuan.TrySpend(cost))
            return ExplorationResult.LowJingyuan;

        ready = now + (skill == ExplorationSkill.StarGrasp ? 120u : 180u);
        impact = target.Position;
        ExplorationTargets.Apply(Player, target);
        Player.GetModPlayer<InnerWayPlayer>().RefundMysticCast(cost);
        return target.Action;
    }

    private void Publish(ExplorationSkill skill, ExplorationResult result, Vector2 impact = default)
    {
        ExplorationSnapshot snapshot = new(learned, skill, result, impact);
        if (Main.netMode == NetmodeID.Server)
            SnapshotToOwner?.Invoke(Player, snapshot);
        else if (Player.whoAmI == Main.myPlayer)
            RecordResult(snapshot);
    }

    internal void ApplyServerSnapshot(ExplorationSnapshot snapshot)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient || Player.whoAmI != Main.myPlayer
            || (snapshot.Learned & ~LearnableMask) != 0 || !IsSkill(snapshot.Skill)
            || snapshot.Result > ExplorationResult.Reflect
            || !float.IsFinite(snapshot.Impact.X) || !float.IsFinite(snapshot.Impact.Y))
            return;
        learned = snapshot.Learned;
        profileReady = true;
        RecordResult(snapshot);
    }

    private void RecordResult(ExplorationSnapshot snapshot)
    {
        if (snapshot.Result == ExplorationResult.None)
            return;
        LastResult = snapshot;
        LastResultTick = Main.GameUpdateCount;
    }
}
