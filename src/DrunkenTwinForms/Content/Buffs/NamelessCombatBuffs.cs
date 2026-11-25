using System.IO;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Content.Buffs;

public sealed class NamelessFlowBuff : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Swiftness;

    public override void SetStaticDefaults()
    {
        Main.buffNoSave[Type] = true;
    }
}

public sealed class NamelessImbalanceBuff : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.BrokenArmor;

    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
    }
}

public sealed class NamelessCombatGlobalNPC : GlobalNPC
{
    private const int MaxImbalanceStacks = 5;
    private int imbalanceStacks;
    private int imbalanceTicks;
    private int snareTicks;
    private int slowTicks;

    public override bool InstancePerEntity => true;
    public int ImbalanceStacks => imbalanceStacks;
    public int SnareTicks => snareTicks;
    public int SlowTicks => slowTicks;

    public override void OnSpawn(NPC npc, IEntitySource source)
    {
        imbalanceStacks = 0;
        imbalanceTicks = 0;
        snareTicks = 0;
        slowTicks = 0;
    }

    public override void PostAI(NPC npc)
    {
        if (imbalanceTicks > 0 && --imbalanceTicks == 0)
        {
            imbalanceStacks = 0;
            npc.netUpdate = true;
        }

        if (snareTicks > 0)
        {
            snareTicks--;
            if (npc.velocity.LengthSquared() > .01f)
            {
                npc.velocity = Vector2.Zero;
                npc.netUpdate = true;
            }
            if (snareTicks % 15 == 0)
                npc.netUpdate = true;
        }
        else if (slowTicks > 0)
        {
            slowTicks--;
            npc.velocity *= .68f;
            if (slowTicks % 15 == 0)
                npc.netUpdate = true;
        }
    }

    public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
    {
        if (imbalanceStacks > 0 && modifiers.DamageType.CountsAsClass(DamageClass.Melee))
            modifiers.FinalDamage *= 1f + .06f * imbalanceStacks;
    }

    public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter binaryWriter)
    {
        binaryWriter.Write((byte)imbalanceStacks);
        binaryWriter.Write((ushort)imbalanceTicks);
        binaryWriter.Write((ushort)snareTicks);
        binaryWriter.Write((ushort)slowTicks);
    }

    public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader binaryReader)
    {
        imbalanceStacks = binaryReader.ReadByte();
        imbalanceTicks = binaryReader.ReadUInt16();
        snareTicks = binaryReader.ReadUInt16();
        slowTicks = binaryReader.ReadUInt16();
    }

    internal static void ApplyImbalance(NPC npc, int stacks = 1, int duration = 240)
    {
        NPC target = MartialCombatMath.Root(npc);
        if (!MartialCombatMath.Authority || !target.active)
            return;

        NamelessCombatGlobalNPC state = target.GetGlobalNPC<NamelessCombatGlobalNPC>();
        state.imbalanceStacks = System.Math.Min(MaxImbalanceStacks, state.imbalanceStacks + stacks);
        state.imbalanceTicks = System.Math.Max(state.imbalanceTicks, duration);
        target.buffImmune[ModContent.BuffType<NamelessImbalanceBuff>()] = false;
        target.AddBuff(ModContent.BuffType<NamelessImbalanceBuff>(), duration);
        target.netUpdate = true;
    }

    internal static void ApplyRootOrSlow(NPC npc, int duration)
    {
        NPC target = MartialCombatMath.Root(npc);
        if (!MartialCombatMath.Authority || !target.active)
            return;

        NamelessCombatGlobalNPC state = target.GetGlobalNPC<NamelessCombatGlobalNPC>();
        if (target.boss || NPCID.Sets.ShouldBeCountedAsBoss[target.type])
        {
            state.slowTicks = System.Math.Max(state.slowTicks, duration);
            target.buffImmune[BuffID.Slow] = false;
            target.AddBuff(BuffID.Slow, duration);
        }
        else
        {
            state.snareTicks = System.Math.Max(state.snareTicks, duration);
            target.buffImmune[BuffID.Stoned] = false;
            target.AddBuff(BuffID.Stoned, duration);
        }
        target.netUpdate = true;
    }
}
