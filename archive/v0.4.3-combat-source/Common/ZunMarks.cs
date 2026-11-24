using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public abstract class CombatMark : ModBuff
{
    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
        BuffID.Sets.LongerExpertDebuff[Type] = false;
    }
}

public sealed class Wildstride : CombatMark { }
public sealed class Strayhunt : CombatMark { }

public sealed class ZunMarks : GlobalNPC
{
    public override bool InstancePerEntity => true;
    private const int MarkLifetime = 20 * 60;
    private enum DebtorEvent : byte { Open, Hit }
    private sealed class Debt
    {
        public ulong Due;
        public long Damage;
    }
    private Dictionary<int, Debt> debts;
    private List<int> expired;

    public static void ApplyWild(NPC npc, int owner) => npc.AddBuff(ModContent.BuffType<Wildstride>(), MarkLifetime);
    public static void ApplyHunt(NPC npc, int owner) => npc.AddBuff(ModContent.BuffType<Strayhunt>(), MarkLifetime);

    public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
    {
        if (npc.HasBuff(ModContent.BuffType<Strayhunt>()))
            modifiers.FinalDamage *= 1.02f;
    }

    public static void ApplyDrunkslay(NPC npc, int owner) => Notify(npc, owner, DebtorEvent.Open, 0);
    public static void RecordEnhanced(NPC npc, int owner, int damageDone)
    {
        if (damageDone > 0 && (uint)owner < Main.maxPlayers && Main.player[owner].GetModPlayer<DrunkenFormPlayer>().FlyingRank >= 6)
            Notify(npc, owner, DebtorEvent.Hit, damageDone);
    }

    private static void Notify(NPC npc, int owner, DebtorEvent kind, int amount)
    {
        if ((uint)owner >= Main.maxPlayers || !npc.active || npc.friendly) return;
        if (Main.netMode != NetmodeID.MultiplayerClient)
        {
            Apply(npc, owner, kind, amount);
            return;
        }
        if (owner != Main.myPlayer) return;
        var packet = ModContent.GetInstance<global::DrunkenTwinForms.DrunkenTwinForms>().GetPacket();
        packet.Write((byte)kind);
        packet.Write((short)npc.whoAmI);
        packet.Write(npc.netID);
        if (kind == DebtorEvent.Hit) packet.Write(amount);
        packet.Send();
    }

    internal static void Receive(byte opcode, BinaryReader reader, int owner)
    {
        var kind = (DebtorEvent)opcode;
        int target = reader.ReadInt16();
        int netId = reader.ReadInt32();
        if ((uint)target >= Main.maxNPCs || kind is not (DebtorEvent.Open or DebtorEvent.Hit)) return;
        var npc = Main.npc[target];
        if (!npc.active || npc.netID != netId || npc.friendly || Main.player[owner].dead) return;
        if (Main.player[owner].GetModPlayer<DrunkenFormPlayer>().FlyingRank < 6) return;
        int damage = kind == DebtorEvent.Hit ? reader.ReadInt32() : 0;
        if (damage < 0 || damage > 100000) return;
        Apply(npc, owner, kind, damage);
    }

    private static void Apply(NPC npc, int owner, DebtorEvent kind, int amount)
    {
        var marks = npc.GetGlobalNPC<ZunMarks>();
        if (kind == DebtorEvent.Open)
        {
            marks.debts ??= new Dictionary<int, Debt>();
            if (marks.debts.Remove(owner, out var previous)) Settle(npc, owner, previous);
            if (npc.active) marks.debts[owner] = new Debt { Due = Main.GameUpdateCount + MarkLifetime };
        }
        else if (marks.debts != null && marks.debts.TryGetValue(owner, out var debt))
            debt.Damage += amount;
    }

    public override void PostAI(NPC npc)
    {
        if (debts == null || debts.Count == 0 || Main.netMode == NetmodeID.MultiplayerClient) return;
        expired ??= new List<int>();
        foreach (var pair in debts)
            if (Main.GameUpdateCount >= pair.Value.Due) expired.Add(pair.Key);
        foreach (int owner in expired)
        {
            var debt = debts[owner];
            debts.Remove(owner);
            if (npc.active) Settle(npc, owner, debt);
        }
        expired.Clear();
    }

    private static void Settle(NPC npc, int owner, Debt debt)
    {
        bool paired = npc.HasBuff(ModContent.BuffType<Wildstride>()) && npc.HasBuff(ModContent.BuffType<Strayhunt>());
        // Twenty percent is paid once, with one extra fifth for the two marks together.
        int amount = (int)Math.Min(int.MaxValue, debt.Damage * (paired ? 24 : 20) / 100);
        if (amount <= 0 || npc.dontTakeDamage || npc.life <= 0) return;
        var hit = new NPC.HitInfo { Damage = amount, SourceDamage = amount, HitDirection = 0,
            Knockback = 0f, DamageType = DamageClass.MeleeNoSpeed };
        npc.lastInteraction = owner;
        npc.StrikeNPC(hit);
        if (Main.netMode == NetmodeID.Server) NetMessage.SendStrikeNPC(npc, in hit);
    }
}
