using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Content.NPCs.Bosses;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Common.Systems;

internal enum TrialWarden : byte
{
    ShadowPuppet, RampartWarden, RimeArbiter, ShaleveilWarden, BreakwaterHelmsmith
}

public sealed class WardenTrials : ModSystem
{
    internal const string Text = "Mods.DrunkenTwinForms.WardenTrials.";
    internal const int WardenCount = 5;
    internal const byte ResultOpcode = 147;
    private static readonly Color MessageColor = new(238, 175, 123);
    private static WardenTrialRun current;

    internal static int LimitSeconds(TrialWarden warden) => 120 + 30 * (int)warden;

    internal static bool Unlocked(TrialWarden warden) => warden switch
    {
        TrialWarden.ShadowPuppet => ModContent.GetInstance<ShadowPuppetEncounter>().FirstVictory,
        TrialWarden.RampartWarden => ModContent.GetInstance<RampartWardenEncounter>().FirstVictory,
        TrialWarden.RimeArbiter => ModContent.GetInstance<RimeArbiterEncounter>().FirstVictory,
        TrialWarden.ShaleveilWarden => ModContent.GetInstance<ShaleveilWardenEncounter>().FirstVictory,
        TrialWarden.BreakwaterHelmsmith => ModContent.GetInstance<BreakwaterHelmsmithEncounter>().FirstVictory,
        _ => false
    };

    internal static void Request(Player player, TrialWarden warden)
    {
        if (!MartialCombatMath.Authority || !MartialCombatMath.Available(player))
            return;
        if (!Unlocked(warden))
        {
            Tell(player, "Locked");
            return;
        }
        if (BoundaryStoneTravelSystem.HasActiveBoss())
        {
            Tell(player, "BossActive");
            return;
        }

        switch (warden)
        {
            case TrialWarden.ShadowPuppet: ShadowPuppetEncounter.RequestChallenge(player, retry: false, trial: true); break;
            case TrialWarden.RampartWarden: RampartWardenEncounter.RequestChallenge(player, retry: false, trial: true); break;
            case TrialWarden.RimeArbiter: RimeArbiterEncounter.RequestChallenge(player, retry: false, trial: true); break;
            case TrialWarden.ShaleveilWarden: ShaleveilWardenEncounter.RequestChallenge(player, retry: false, trial: true); break;
            case TrialWarden.BreakwaterHelmsmith: BreakwaterHelmsmithEncounter.RequestChallenge(player, retry: false, trial: true); break;
        }
    }

    internal static void Begin(TrialWarden warden, NPC boss, Player challenger, Func<Player, bool> inArena, Action withdraw)
    {
        var run = new WardenTrialRun(warden, boss, challenger, inArena, withdraw);
        current = run;
        boss.lifeMax += boss.lifeMax / 4;
        boss.life = boss.lifeMax;
        boss.netUpdate = true;
        foreach (Player player in Main.ActivePlayers)
            if (run.Find(player) != null)
                Tell(player, "Started", NetworkText.FromKey(Text + "Boss." + warden), LimitSeconds(warden));
    }

    internal static WardenTrialRun For(NPC npc) =>
        current is { } run && ReferenceEquals(npc.ModNPC, run.Boss) ? run : null;

    internal static int ScaleDamage(NPC npc, int damage) => For(npc) != null ? damage + damage / 5 : damage;

    internal static void CountHurt(Player player)
    {
        if (current is { } run && run.Npc.active && run.Find(player) is { } entrant)
            entrant.Hits++;
    }

    internal static void Forfeit(Player player) => current?.Forfeit(player);

    internal static void Complete(WardenTrialRun run)
    {
        if (current != run)
            return;
        current = null;
        ulong elapsed = Main.GameUpdateCount - run.StartTick;
        int ticks = (int)Math.Clamp(elapsed, 1UL, (ulong)int.MaxValue);
        foreach (Player player in Main.ActivePlayers)
        {
            if (run.Find(player) is not { } entrant || !run.Npc.playerInteraction[player.whoAmI])
                continue;
            if (Main.netMode == NetmodeID.SinglePlayer)
            {
                player.GetModPlayer<WardenTrialPlayer>().Award(run.Warden, ticks, entrant.Hits);
                continue;
            }
            using var packet = SharedEntryProtocol.BeginOwnerResponse(ResultOpcode, player);
            if (packet == null)
                continue;
            packet.Write((byte)run.Warden);
            packet.Write(ticks);
            packet.Write(entrant.Hits);
            packet.Send(player.whoAmI);
        }
    }

    internal static Action ReadResult(BinaryReader reader)
    {
        if (!SharedEntryProtocol.ExactLength(reader, 9))
            return null;
        byte warden = reader.ReadByte();
        int ticks = reader.ReadInt32();
        int hits = reader.ReadInt32();
        return warden < WardenCount && ticks > 0 && hits >= 0
            ? () => Main.LocalPlayer.GetModPlayer<WardenTrialPlayer>().Award((TrialWarden)warden, ticks, hits)
            : null;
    }

    internal static void Tell(Player player, string key, params object[] args)
    {
        NetworkText message = NetworkText.FromKey(Text + key, args);
        if (Main.netMode == NetmodeID.SinglePlayer)
            Main.NewText(message.ToString(), MessageColor);
        else if (Main.netMode == NetmodeID.Server && Netplay.Clients[player.whoAmI] is { } client && client.IsConnected())
            ChatHelper.SendChatMessageToClient(message, MessageColor, player.whoAmI);
    }

    internal static bool CheckContinues(WardenTrialRun run)
    {
        if (run.HasFighter())
            return true;
        run.Withdraw();
        Fail(run);
        return false;
    }

    private static void Fail(WardenTrialRun run)
    {
        if (current != run)
            return;
        current = null;
        foreach (Player player in Main.ActivePlayers)
            if (run.WasNotified(player))
                Tell(player, "Failed");
    }

    public override void PostUpdateNPCs()
    {
        if (current is { } run && (!run.Npc.active || !ReferenceEquals(run.Npc.ModNPC, run.Boss)))
            Fail(run);
    }

    public override void ClearWorld() => current = null;
}

internal sealed class WardenTrialRun
{
    internal sealed class Entrant(Player player)
    {
        internal object Connection { get; } = player.GetModPlayer<SharedEntryPlayer>().ConnectionToken;
        internal bool Forfeited { get; set; }
        internal int Hits { get; set; }
    }

    private readonly Dictionary<int, Entrant> entrants = new();
    private readonly Func<Player, bool> inArena;
    private readonly int challengerSlot;
    internal TrialWarden Warden { get; }
    internal ModNPC Boss { get; }
    internal NPC Npc => Boss.NPC;
    internal ulong StartTick { get; } = Main.GameUpdateCount;
    internal Action Withdraw { get; }

    internal WardenTrialRun(TrialWarden warden, NPC npc, Player challenger, Func<Player, bool> inArena, Action withdraw)
    {
        Warden = warden;
        Boss = npc.ModNPC;
        this.inArena = inArena;
        Withdraw = withdraw;
        challengerSlot = challenger.whoAmI;
        foreach (Player player in Main.ActivePlayers)
            if (inArena(player))
                entrants.Add(player.whoAmI, new Entrant(player));
    }

    private Entrant Match(Player player) =>
        entrants.TryGetValue(player.whoAmI, out var entrant)
        && ReferenceEquals(entrant.Connection, player.GetModPlayer<SharedEntryPlayer>().ConnectionToken) ? entrant : null;

    internal Entrant Find(Player player) =>
        Match(player) is { Forfeited: false } entrant && inArena(player) ? entrant : null;

    internal bool WasNotified(Player player) =>
        Match(player) != null && (player.whoAmI == challengerSlot || Npc.playerInteraction[player.whoAmI]);

    internal void Forfeit(Player player)
    {
        if (entrants.TryGetValue(player.whoAmI, out var entrant))
            entrant.Forfeited = true;
    }

    internal bool HasFighter()
    {
        bool hasFighter = false;
        foreach (var (slot, entrant) in entrants)
        {
            if (entrant.Forfeited)
                continue;
            if (Find(Main.player[slot]) == null)
                entrant.Forfeited = true;
            else if (slot == challengerSlot || Npc.playerInteraction[slot])
                hasFighter = true;
        }
        return hasFighter;
    }
}

public sealed class WardenTrialNPC : GlobalNPC
{
    public override bool InstancePerEntity => true;
    private int normalLifeMax;

    public override bool AppliesToEntity(NPC entity, bool lateInstantiation) => lateInstantiation
        && entity.ModNPC is ShadowPuppetBoss or RampartWardenBoss or RimeArbiterBoss
            or ShaleveilWardenBoss or BreakwaterHelmsmithBoss;

    public override bool PreAI(NPC npc) => WardenTrials.For(npc) is not { } run || WardenTrials.CheckContinues(run);

    public override bool PreKill(NPC npc)
    {
        if (WardenTrials.For(npc) is not { } run)
            return true;

        // PreKill false suppresses the entire vanilla loot pass. Run the warden's own combat cleanup first.
        npc.ModNPC.OnKill();
        WardenTrials.Complete(run);
        return false;
    }

    public override void SendExtraAI(NPC npc, BitWriter bits, BinaryWriter writer)
    {
        bool trial = WardenTrials.For(npc) != null;
        bits.WriteBit(trial);
        if (trial)
            writer.Write(npc.lifeMax);
    }

    public override void ReceiveExtraAI(NPC npc, BitReader bits, BinaryReader reader)
    {
        if (bits.ReadBit())
        {
            if (normalLifeMax == 0)
                normalLifeMax = npc.lifeMax;
            int scaledLife = reader.ReadInt32();
            if (npc.life == npc.lifeMax && normalLifeMax == npc.lifeMax)
                npc.life = scaledLife;
            npc.lifeMax = scaledLife;
        }
        else if (normalLifeMax > 0)
        {
            npc.lifeMax = normalLifeMax;
            normalLifeMax = 0;
        }
    }
}
