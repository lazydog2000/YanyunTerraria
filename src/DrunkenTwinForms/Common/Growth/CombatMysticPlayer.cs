using System;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Common.Growth;

internal readonly record struct MysticLoadout(ushort Ranks, CombatMystic First, CombatMystic Second, byte Selected)
{
    internal int Rank(CombatMystic art) => MysticRules.Known(art) ? (Ranks >> Shift(art)) & 3 : 0;
    internal CombatMystic At(int slot) => slot == 0 ? First : Second;
    private static int Shift(CombatMystic art) => ((int)art - 1) * 2;

    internal MysticLoadout Learn(CombatMystic art)
    {
        var learned = this with { Ranks = (ushort)(Ranks + (1 << Shift(art))) };
        if (First == art || Second == art)
            return learned;
        if (First == CombatMystic.None)
            return learned with { First = art };
        if (Second == CombatMystic.None && CombatMysticPlayer.SlotCount == 2)
            return learned with { Second = art };
        return learned;
    }

    internal bool IsValid()
    {
        if (Ranks >= 1 << 12 || Selected > 1 || !ValidSlot(First) || !ValidSlot(Second)
            || (First != CombatMystic.None && First == Second))
            return false;
        for (CombatMystic art = CombatMystic.ToadLeap; art <= CombatMystic.GoldenBody; art++)
            if (Rank(art) > 2)
                return false;
        return true;
    }

    private bool ValidSlot(CombatMystic art) => art == CombatMystic.None || Rank(art) > 0;
}

public sealed partial class CombatMysticPlayer : ModPlayer
{
    private MysticLoadout loadout;
    private bool ready, dirty;
    private ulong nextProfile, nextAction;
    private MysticResult feedback;
    private CombatMystic feedbackArt;

    public static int SlotCount => DustProgression.Stage >= 3 ? 2 : 1;
    public int SelectedSlot => Math.Min(loadout.Selected, SlotCount - 1);
    public int LearnedRank(CombatMystic art) => loadout.Rank(art);
    public CombatMystic Equipped(int slot) => (uint)slot < SlotCount ? loadout.At(slot) : CombatMystic.None;
    public int EffectiveRank(CombatMystic art)
    {
        var rules = MysticRules.For(art);
        int stage = DustProgression.Stage;
        return stage < rules.LearnStage ? 0 : Math.Min(LearnedRank(art), stage >= rules.RefineStage ? 2 : 1);
    }

    internal MysticLoadout Loadout => loadout;
    private bool ProfileReady => Main.netMode == NetmodeID.SinglePlayer || ready;
    private bool CanAct => MartialCombatMath.Available(Player) && !Player.CCed && !Player.noItems;

    public override void SaveData(TagCompound tag)
    {
        tag["version"] = 1;
        tag["ranks"] = (int)loadout.Ranks;
        tag["first"] = (byte)loadout.First;
        tag["second"] = (byte)loadout.Second;
        tag["selected"] = loadout.Selected;
    }

    public override void LoadData(TagCompound tag)
    {
        if (tag.GetInt("version") != 1)
            return;
        int ranks = tag.GetInt("ranks");
        var saved = new MysticLoadout((ushort)ranks, (CombatMystic)tag.GetByte("first"),
            (CombatMystic)tag.GetByte("second"), tag.GetByte("selected"));
        if (ranks is >= 0 and < (1 << 12) && saved.IsValid())
            loadout = saved;
    }

    public override void OnEnterWorld()
    {
        ready = dirty = false;
        feedback = MysticResult.None;
        nextProfile = nextAction = 0;
        ResetCombat();
    }

    public override void PlayerDisconnect()
    {
        if (Main.netMode == NetmodeID.Server || Player.whoAmI != Main.myPlayer)
            loadout = default;
        OnEnterWorld();
    }

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (Player.whoAmI != Main.myPlayer || Player.mouseInterface || Main.mapFullscreen || Main.playerInventory || Main.drawingPlayerChat
            || Player.talkNPC >= 0)
            return;
        if (CombatMysticProtocol.CastKey?.JustPressed == true)
            Request(MysticAction.Cast, aim: Main.MouseWorld - Player.Center);
        if (CombatMysticProtocol.SwitchKey?.JustPressed == true)
        {
            bool arrange = Main.keyState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.LeftShift)
                || Main.keyState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.RightShift);
            Request(arrange ? MysticAction.Cycle : MysticAction.Switch);
        }
    }

    internal void ReadScroll(int slot) => Request(MysticAction.Learn, slot);

    /// <summary>Requests an explicit slot change through the same boundary-stone checks as Shift-switch.</summary>
    public void RequestEquip(int slot, CombatMystic art)
    {
        if ((uint)slot < SlotCount && (art == CombatMystic.None || MysticRules.Known(art)))
            Request(MysticAction.Equip, slot, art);
    }

    private void Request(MysticAction action, int slot = 0, CombatMystic art = CombatMystic.None, Vector2 aim = default)
    {
        if (Player.whoAmI != Main.myPlayer)
            return;
        if (Main.netMode == NetmodeID.SinglePlayer)
            ReceiveAction(action, slot, art, aim);
        else if (!ProfileReady || !CombatMysticProtocol.SendAction(action, slot, art, aim))
            Show(MysticResult.Joining, CombatMystic.None);
    }

    internal void ReceiveAction(MysticAction action, int slot, CombatMystic art, Vector2 aim)
    {
        ulong now = Main.GameUpdateCount;
        if (!MartialCombatMath.Authority || !CanAct || now < nextAction)
            return;
        nextAction = now + 6;
        if (!ProfileReady)
        {
            Report(MysticResult.Joining);
            return;
        }
        MysticResult result = action switch
        {
            MysticAction.Learn => Learn(slot, out art),
            MysticAction.Switch => Switch(out art),
            MysticAction.Cycle => Cycle(out art),
            MysticAction.Equip => Equip(slot, art),
            MysticAction.Cast => TryCast(aim, out art),
            _ => MysticResult.None
        };
        Report(result, art);
    }

    private MysticResult Learn(int slot, out CombatMystic art)
    {
        art = CombatMystic.None;
        if ((uint)slot >= 10 || Player.selectedItem != slot
            || Player.inventory[slot] is not { IsAir: false, ModItem: CombatMysticScroll scroll } item)
            return MysticResult.Empty;

        art = scroll.Art;
        int rank = LearnedRank(art);
        var rules = MysticRules.For(art);
        if (rank >= 2)
            return MysticResult.AlreadyRefined;
        if (DustProgression.Stage < (rank == 0 ? rules.LearnStage : rules.RefineStage))
            return MysticResult.Stage;
        if (cast != null)
            return MysticResult.Busy;

        loadout = loadout.Learn(art);
        if (item.stack == 1)
            Player.inventory[slot] = new Item();
        else
            item.stack--;
        DustProgression.SyncSlot(Player, slot);
        return rank == 0 ? MysticResult.Learned : MysticResult.Refined;
    }

    private MysticResult Switch(out CombatMystic art)
    {
        art = Equipped(SelectedSlot);
        if (SlotCount < 2)
            return MysticResult.OnlyOneSlot;
        if (cast != null)
            return MysticResult.Busy;
        loadout = loadout with { Selected = (byte)(1 - SelectedSlot) };
        art = Equipped(SelectedSlot);
        return MysticResult.Selected;
    }

    private MysticResult Cycle(out CombatMystic art)
    {
        int slot = SelectedSlot;
        art = Equipped(slot);
        int current = (int)art;
        for (int step = 1; step <= (int)CombatMystic.GoldenBody; step++)
        {
            CombatMystic candidate = (CombatMystic)((current + step - 1) % (int)CombatMystic.GoldenBody + 1);
            if (EffectiveRank(candidate) != 0 && candidate != art && candidate != Equipped(1 - slot))
            {
                art = candidate;
                return Equip(slot, art);
            }
        }
        return MysticResult.Empty;
    }

    private MysticResult Equip(int slot, CombatMystic art)
    {
        if ((uint)slot >= SlotCount)
            return MysticResult.OnlyOneSlot;
        if (cast != null)
            return MysticResult.Busy;
        if (BoundaryStoneTravelSystem.Instance.NearbyStone(Player) == null)
            return MysticResult.AtStone;
        if (BoundaryStoneTravelSystem.HasActiveBoss())
            return MysticResult.BossActive;
        if (art != CombatMystic.None && (EffectiveRank(art) == 0 || art == loadout.At(1 - slot)))
            return MysticResult.Empty;
        loadout = slot == 0 ? loadout with { First = art } : loadout with { Second = art };
        return MysticResult.Equipped;
    }

    private void Report(MysticResult result, CombatMystic art = CombatMystic.None)
    {
        if (result == MysticResult.None)
            return;
        if (Main.netMode == NetmodeID.Server)
        {
            dirty = true;
            feedback = result;
            feedbackArt = art;
        }
        else
            Show(result, art);
    }

    internal void AcceptProfile(MysticLoadout saved)
    {
        if (Main.netMode != NetmodeID.Server || !saved.IsValid())
            return;
        // The locally saved Terraria character seeds the server once per connection.
        if (!ready)
        {
            loadout = saved;
            ready = true;
        }
        dirty = true;
    }

    internal void ApplySnapshot(MysticLoadout saved, MysticResult result, CombatMystic art)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient || !saved.IsValid())
            return;
        loadout = saved;
        ready = true;
        Show(result, art);
    }

    public override void PostUpdate()
    {
        ulong now = Main.GameUpdateCount;
        if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI == Main.myPlayer && !ready
            && now >= nextProfile && CombatMysticProtocol.SendProfile(this))
            nextProfile = now + 120;
        if (Main.netMode == NetmodeID.Server && dirty && CombatMysticProtocol.SendSnapshot(this, feedback, feedbackArt))
        {
            dirty = false;
            feedback = MysticResult.None;
            feedbackArt = CombatMystic.None;
        }
    }

    private static void Show(MysticResult result, CombatMystic art)
    {
        if (!Main.dedServ && result != MysticResult.None)
            Main.NewText(MysticRules.Text("Results." + result, MysticRules.Name(art)), new Color(232, 207, 153));
    }
}
