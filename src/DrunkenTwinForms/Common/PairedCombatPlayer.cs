using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public sealed class PairedCombatPlayer : ModPlayer
{
    private const int ResourceLifetime = 480;
    private const int BleedLifetime = 300;
    private const int BleedInterval = 45;

    private readonly int[] resources = new int[Enum.GetValues<PairedSchool>().Length];
    private readonly int[] lifetimes = new int[Enum.GetValues<PairedSchool>().Length];
    private readonly Dictionary<int, Bleed> bleeds = new();
    private readonly List<int> expiredBleeds = new();
    private TargetMark windMark;
    private TargetMark hawkMark;
    private int displayedWindNpc = -1;
    private int displayedHawkNpc = -1;
    private ulong displayedWindIdentity;
    private ulong displayedHawkIdentity;
    private int lastBleedTarget = -1;
    private int guardTier;
    internal int WindMarkTicks { get; private set; }
    internal int HawkMarkTicks { get; private set; }
    private int parryTier = -1;

    internal bool HeavyStance { get; private set; }
    internal int EdgeTicks { get; private set; }
    internal int FervorTicks { get; private set; }
    internal int GuardTicks { get; private set; }
    internal PairedSchool GuardSchool { get; private set; }
    internal int ChallengeTicks { get; private set; }

    private readonly record struct TargetMark(NPC Root, ulong Identity, int Ticks)
    {
        internal static TargetMark On(NPC npc, int ticks)
        {
            NPC root = MartialCombatMath.Root(npc);
            return new TargetMark(root, root.GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().EnsureIdentity(), ticks);
        }

        internal bool Current => Ticks > 0 && Root is { active: true, life: > 0 }
            && ReferenceEquals(Main.npc[Root.whoAmI], Root)
            && Root.GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().Identity == Identity;

        internal bool Matches(NPC npc) => Current && MartialCombatMath.Root(npc) == Root;
        internal TargetMark Tick() => Current ? this with { Ticks = Ticks - 1 } : default;
    }

    private sealed class Bleed
    {
        internal TargetMark Target;
        internal int Stacks;
        internal MartialAttack Attack;
        internal int Interval = BleedInterval;
    }

    internal int Count(PairedSchool school) => resources[(int)school];

    internal static int Capacity(PairedSchool school, int tier) => school == PairedSchool.Ying
        ? (tier >= DustTempering.PlanteraTier ? 6 : 4) : 4;

    internal bool TrySpend(PairedSchool school, int cost)
    {
        if (Count(school) < cost)
            return false;

        resources[(int)school] -= cost;
        Sync();
        return true;
    }

    internal void Gain(PairedSchool school, int count)
    {
        int index = (int)school;
        resources[index] = Math.Min(Capacity(school, 0), resources[index] + count);
        lifetimes[index] = ResourceLifetime;
        Sync();
    }

    internal void ChangeStance(int tier)
    {
        HeavyStance = !HeavyStance;
        if (TrySpend(PairedSchool.Ting, tier >= DustTempering.DungeonTier ? 1 : 2))
            EdgeTicks = 210;
        Sync();
    }

    internal bool SpendEdge()
    {
        if (EdgeTicks == 0)
            return false;
        EdgeTicks = 0;
        Sync();
        return true;
    }

    internal bool StartFervor(int tier)
    {
        if (FervorTicks == 0 && TrySpend(PairedSchool.Feng, 3))
        {
            FervorTicks = tier >= DustTempering.PlanteraTier ? 360 : 270;
            Sync();
        }
        return FervorTicks > 0;
    }

    internal void RaiseGuard(PairedSchool school, int tier)
    {
        GuardSchool = school;
        guardTier = tier;
        GuardTicks = school == PairedSchool.Wei ? (tier >= DustTempering.DungeonTier ? 150 : 110) : 19;
        Sync();
    }

    internal bool GuardApplies => GuardTicks > 0 &&
        (GuardSchool == PairedSchool.Wei || Player.HeldItem.ModItem is TingSpear);

    internal float GuardDamage => GuardSchool == PairedSchool.Ting ? .30f
        : guardTier >= DustTempering.PlanteraTier ? .40f : .55f;

    internal void ConsumeGuard()
    {
        if (!GuardApplies)
            return;

        GuardTicks = 0;
        if (!MartialCombatMath.Authority)
            return;

        if (GuardSchool == PairedSchool.Ting)
            EdgeTicks = 210;
        Gain(GuardSchool, 2);
    }

    internal void Challenge(int tier)
    {
        ChallengeTicks = tier >= DustTempering.PlanteraTier ? 360 : 240;
        Sync();
    }

    internal void ArmJunParry(int tier) => parryTier = tier;

    internal void FinishJunParry(bool contested)
    {
        int tier = parryTier;
        parryTier = -1;
        if (tier >= 0 && contested && MartialCombatMath.Authority)
            Gain(PairedSchool.Jun, tier >= DustTempering.DungeonTier ? 3 : 2);
    }

    internal void MarkWind(NPC npc)
    {
        WindMarkTicks = 360;
        windMark = TargetMark.On(npc, WindMarkTicks);
        Gain(PairedSchool.Feng, 1);
    }

    internal void MarkHawk(NPC npc)
    {
        HawkMarkTicks = 360;
        hawkMark = TargetMark.On(npc, HawkMarkTicks);
        Gain(PairedSchool.Yuan, 1);
    }

    internal bool IsWindTarget(NPC npc) => windMark.Matches(npc);
    internal bool IsHawkTarget(NPC npc) => hawkMark.Matches(npc);

    internal bool ShowsMark(PairedSchool school, NPC npc)
    {
        if (MartialCombatMath.Authority)
            return school == PairedSchool.Feng ? windMark.Current && windMark.Root == npc : hawkMark.Current && hawkMark.Root == npc;

        ulong identity = npc.GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().Identity;
        return school == PairedSchool.Feng
            ? WindMarkTicks > 0 && displayedWindNpc == npc.whoAmI && displayedWindIdentity == identity
            : HawkMarkTicks > 0 && displayedHawkNpc == npc.whoAmI && displayedHawkIdentity == identity;
    }

    internal NPC CompanionTarget(PairedSchool school, Vector2 origin, float reach)
    {
        TargetMark mark = school == PairedSchool.Feng ? windMark : hawkMark;
        if (!mark.Current)
            return null;

        NPC best = null;
        float distance = reach * reach;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            float candidate = Vector2.DistanceSquared(origin, npc.Center);
            if (candidate > distance || !mark.Matches(npc) || !MartialCombatMath.CanStrike(npc)
                || !MartialCombatMath.Visible(origin, npc))
                continue;

            best = npc;
            distance = candidate;
        }

        return best;
    }

    internal int BleedStacks(NPC npc)
    {
        NPC root = MartialCombatMath.Root(npc);
        return bleeds.TryGetValue(root.whoAmI, out Bleed bleed) && bleed.Target.Matches(npc) ? bleed.Stacks : 0;
    }

    internal void ApplyBleed(NPC npc, MartialAttack attack, int stacks, bool refreshOnly = false)
    {
        NPC root = MartialCombatMath.Root(npc);
        if (!root.active || root.life <= 0)
            return;

        if (!bleeds.TryGetValue(root.whoAmI, out Bleed bleed) || !bleed.Target.Matches(npc))
        {
            if (refreshOnly)
                return;

            bleed = new Bleed { Attack = attack with { Crit = 0 } };
            bleeds[root.whoAmI] = bleed;
        }

        bleed.Stacks = Math.Min(Math.Max(bleed.Stacks, Capacity(PairedSchool.Ying, attack.Tier)), bleed.Stacks + stacks);
        bleed.Target = TargetMark.On(root, BleedLifetime);
        lastBleedTarget = root.whoAmI;
        SetBleedDisplay(bleed.Stacks);
    }

    internal void ConsumeBleed(NPC npc)
    {
        int index = MartialCombatMath.Root(npc).whoAmI;
        bleeds.Remove(index);
        if (lastBleedTarget == index)
            SetBleedDisplay(0);
    }

    private void TickBleeds()
    {
        foreach (var (index, bleed) in bleeds)
        {
            bleed.Target = bleed.Target.Tick();
            if (!bleed.Target.Current)
            {
                expiredBleeds.Add(index);
                continue;
            }

            if (--bleed.Interval != 0)
                continue;

            bleed.Interval = BleedInterval;
            NPC root = bleed.Target.Root;
            if (root.type != Terraria.ID.NPCID.TargetDummy && Vector2.DistanceSquared(Player.Center, root.Center) <= 1000f * 1000f)
                MartialCombatMath.Strike(Player, root, Player.Center, bleed.Attack, bleed.Stacks * .12f, 0f);
        }

        foreach (int index in expiredBleeds)
        {
            bleeds.Remove(index);
            if (index == lastBleedTarget)
                SetBleedDisplay(0);
        }
        expiredBleeds.Clear();
    }

    private void SetBleedDisplay(int count)
    {
        if (resources[0] == count)
            return;

        resources[0] = count;
        Sync();
    }

    public override void PreUpdate()
    {
        for (int index = 1; index < lifetimes.Length; index++)
            if (lifetimes[index] > 0 && --lifetimes[index] == 0)
                resources[index] = 0;

        EdgeTicks = Math.Max(0, EdgeTicks - 1);
        FervorTicks = Math.Max(0, FervorTicks - 1);
        ChallengeTicks = Math.Max(0, ChallengeTicks - 1);
        GuardTicks = Math.Max(0, GuardTicks - 1);
        WindMarkTicks = Math.Max(0, WindMarkTicks - 1);
        HawkMarkTicks = Math.Max(0, HawkMarkTicks - 1);
        if (MartialCombatMath.Authority)
        {
            windMark = windMark.Tick();
            hawkMark = hawkMark.Tick();
            if (WindMarkTicks != windMark.Ticks || HawkMarkTicks != hawkMark.Ticks)
            {
                WindMarkTicks = windMark.Ticks;
                HawkMarkTicks = hawkMark.Ticks;
                Sync();
            }
            if (bleeds.Count > 0)
                TickBleeds();
        }
    }

    public override void PostUpdateEquips()
    {
        if (ChallengeTicks > 0)
            Player.aggro += 450;
    }

    public override void OnEnterWorld() => Reset();
    public override void PlayerDisconnect() => Reset();
    public override void UpdateDead() => Reset();

    private void Reset()
    {
        Array.Clear(resources);
        Array.Clear(lifetimes);
        bleeds.Clear();
        expiredBleeds.Clear();
        windMark = hawkMark = default;
        lastBleedTarget = parryTier = displayedWindNpc = displayedHawkNpc = -1;
        displayedWindIdentity = displayedHawkIdentity = 0;
        EdgeTicks = FervorTicks = GuardTicks = ChallengeTicks = guardTier = WindMarkTicks = HawkMarkTicks = 0;
        HeavyStance = false;
    }

    private void Sync() => Player.GetModPlayer<MartialCombatPlayer>().SendPairedState();

    internal void Write(BinaryWriter writer)
    {
        for (int index = 0; index < resources.Length; index++)
        {
            writer.Write((byte)resources[index]);
            writer.Write((ushort)lifetimes[index]);
        }

        writer.Write(HeavyStance);
        writer.Write((ushort)EdgeTicks);
        writer.Write((ushort)FervorTicks);
        writer.Write((ushort)GuardTicks);
        writer.Write((byte)GuardSchool);
        writer.Write((byte)guardTier);
        writer.Write((ushort)ChallengeTicks);
        writer.Write((ushort)WindMarkTicks);
        writer.Write((ushort)HawkMarkTicks);
        writer.Write((short)(windMark.Root?.whoAmI ?? -1));
        writer.Write(windMark.Identity);
        writer.Write((short)(hawkMark.Root?.whoAmI ?? -1));
        writer.Write(hawkMark.Identity);
    }

    internal void Read(BinaryReader reader)
    {
        for (int index = 0; index < resources.Length; index++)
        {
            resources[index] = reader.ReadByte();
            lifetimes[index] = reader.ReadUInt16();
        }

        HeavyStance = reader.ReadBoolean();
        EdgeTicks = reader.ReadUInt16();
        FervorTicks = reader.ReadUInt16();
        GuardTicks = reader.ReadUInt16();
        GuardSchool = (PairedSchool)reader.ReadByte();
        guardTier = reader.ReadByte();
        ChallengeTicks = reader.ReadUInt16();
        WindMarkTicks = reader.ReadUInt16();
        HawkMarkTicks = reader.ReadUInt16();
        displayedWindNpc = reader.ReadInt16();
        displayedWindIdentity = reader.ReadUInt64();
        displayedHawkNpc = reader.ReadInt16();
        displayedHawkIdentity = reader.ReadUInt64();
    }
}
