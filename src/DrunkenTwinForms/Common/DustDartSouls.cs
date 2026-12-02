using System;
using System.IO;
using DrunkenTwinForms.Content.Buffs;
using DrunkenTwinForms.Content.Projectiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Common;

public sealed class DustDartSouls : GlobalNPC
{
    private const int CombatTicks = 360;
    private const int SoulThreshold = 5;
    [ThreadStatic]
    internal static Player DirectAttacker;

    private ulong lastContact;
    private int lastObservedLife;
    private int mark;
    private int nextMark;
    private int poisonOwner = -1;
    private ulong poisonSession;
    private Player poisonCaster;

    public override bool InstancePerEntity => true;
    internal int Stacks { get; private set; }
    internal int Mark => mark;

    public override void OnSpawn(NPC npc, IEntitySource source)
    {
        Stacks = mark = 0;
        poisonOwner = -1;
        lastContact = 0;
        lastObservedLife = npc.life;
        poisonCaster = null;
    }

    internal static bool IsBoss(NPC npc)
    {
        NPC root = MartialCombatMath.Root(npc);
        return root.boss || NPCID.Sets.ShouldBeCountedAsBoss[root.type]
            || root.type is NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail or NPCID.SkeletronHand
                or NPCID.PrimeCannon or NPCID.PrimeSaw or NPCID.PrimeVice or NPCID.PrimeLaser;
    }

    internal static NPC Root(NPC npc)
    {
        NPC root = MartialCombatMath.Root(npc);
        int parent = npc.type switch
        {
            NPCID.SkeletronHand => (int)npc.ai[1],
            NPCID.PrimeCannon or NPCID.PrimeSaw or NPCID.PrimeVice or NPCID.PrimeLaser => (int)npc.ai[1],
            _ => -1
        };
        if ((uint)parent < Main.maxNPCs && Main.npc[parent] is { active: true, boss: true } head)
            return head;
        return root;
    }

    internal void Add(NPC npc, int amount)
    {
        Expire(npc);
        Stacks += Math.Min(amount, int.MaxValue - Stacks);
        Touch(npc);
    }

    internal void PrimaryHit(NPC npc, Player owner, MartialAttack attack, bool recalled, IEntitySource source)
    {
        Add(npc, 1);
        if (Stacks >= SoulThreshold && Summon(npc, owner, attack, source))
        {
            Stacks -= SoulThreshold;
            if (Stacks == 0)
                SetBuff<DustDartLostSoul>(npc, false);
        }
        if (recalled)
            Summon(npc, owner, attack, source);
    }

    private bool Summon(NPC npc, Player owner, MartialAttack attack, IEntitySource source)
    {
        int generation = mark == 0 ? ++nextMark : mark;
        if (!DustDartGhost.Spawn(source, owner, attack, npc.Center, npc, generation))
            return false;

        mark = generation;
        SetBuff<DustDartSoulShock>(npc, true);
        return true;
    }

    internal void ClearMark(NPC npc, int generation)
    {
        if (mark == 0 || mark != generation)
            return;
        mark = 0;
        SetBuff<DustDartSoulShock>(npc, false);
    }

    internal void Poison(NPC npc, Player owner)
    {
        Expire(npc);
        int index = owner.whoAmI;
        if (poisonOwner != index)
            npc.netUpdate = true;
        poisonOwner = index;
        poisonCaster = owner;
        poisonSession = owner.GetModPlayer<DustDartPlayer>().Session;
        Touch(npc);
    }

    private void Touch(NPC npc)
    {
        lastContact = Main.GameUpdateCount;
        lastObservedLife = npc.life;
        if (!npc.active || npc.life <= 0)
            return;
        if (Stacks > 0)
            SetBuff<DustDartLostSoul>(npc, true);
        if (mark != 0)
            SetBuff<DustDartSoulShock>(npc, true);
        if (poisonOwner >= 0)
            SetBuff<DustDartSoulPoison>(npc, true);
    }

    private bool HasState => Stacks > 0 || mark != 0 || poisonOwner >= 0;

    private void Expire(NPC npc)
    {
        if (!HasState || Main.GameUpdateCount - lastContact < CombatTicks)
            return;

        Stacks = mark = 0;
        if (poisonOwner >= 0)
            npc.netUpdate = true;
        poisonOwner = -1;
        poisonCaster = null;
        SetBuff<DustDartLostSoul>(npc, false);
        SetBuff<DustDartSoulShock>(npc, false);
        SetBuff<DustDartSoulPoison>(npc, false);
    }

    public override void PostAI(NPC npc)
    {
        if (!MartialCombatMath.Authority || !HasState)
            return;

        Expire(npc);
        if (HasState && npc.life < lastObservedLife)
            Touch(npc);
        lastObservedLife = npc.life;
    }

    public override void OnHitByItem(NPC npc, Player player, Item item, NPC.HitInfo hit, int damageDone) =>
        RegisterHit(npc, damageDone);

    public override void OnHitByProjectile(NPC npc, Projectile projectile, NPC.HitInfo hit, int damageDone)
    {
        if ((uint)projectile.owner < Main.maxPlayers)
            RegisterHit(npc, damageDone);
    }

    private static void RegisterHit(NPC target, int damage)
    {
        if (!MartialCombatMath.Authority || damage <= 0)
            return;
        NPC npc = Root(target);
        var state = npc.GetGlobalNPC<DustDartSouls>();
        state.Expire(npc);
        if (state.HasState)
            state.Touch(npc);
    }

    public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
    {
        NPC root = Root(npc);
        var state = root.GetGlobalNPC<DustDartSouls>();
        if (MartialCombatMath.Authority)
            state.Expire(root);
        if (DirectAttacker != null)
            state.ApplyPoisonBonus(DirectAttacker, ref modifiers);
    }

    public override void ModifyHitByItem(NPC npc, Player player, Item item, ref NPC.HitModifiers modifiers) =>
        Root(npc).GetGlobalNPC<DustDartSouls>().ApplyPoisonBonus(player, ref modifiers);

    public override void ModifyHitByProjectile(NPC npc, Projectile projectile, ref NPC.HitModifiers modifiers)
    {
        if ((uint)projectile.owner < Main.maxPlayers)
            Root(npc).GetGlobalNPC<DustDartSouls>().ApplyPoisonBonus(Main.player[projectile.owner], ref modifiers);
    }

    private void ApplyPoisonBonus(Player attacker, ref NPC.HitModifiers modifiers)
    {
        if (poisonOwner >= 0 && MartialCombatMath.Allied(Main.player[poisonOwner], attacker))
            modifiers.FinalDamage *= PoisonMultiplier();
    }

    internal float PoisonMultiplier()
    {
        if (poisonOwner < 0)
            return 1f;
        Player owner = Main.player[poisonOwner];
        if (!MartialCombatMath.Available(owner) || (MartialCombatMath.Authority
            && (owner != poisonCaster || owner.GetModPlayer<DustDartPlayer>().Session != poisonSession)))
            return 1f;

        int ghosts = 0;
        foreach (Projectile projectile in Main.ActiveProjectiles)
        {
            if (projectile.ModProjectile is DustDartGhost ghost && ghost.BelongsToAlly(owner) && ++ghosts == 20)
                break;
        }
        return 1f + .005f * ghosts;
    }

    public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter writer)
    {
        bitWriter.WriteBit(poisonOwner >= 0);
        if (poisonOwner >= 0)
            writer.Write((byte)poisonOwner);
    }

    public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader reader) =>
        poisonOwner = bitReader.ReadBit() ? reader.ReadByte() : -1;

    private static void SetBuff<T>(NPC npc, bool active) where T : ModBuff
    {
        int type = ModContent.BuffType<T>();
        int index = npc.FindBuffIndex(type);
        if (!npc.active || npc.life <= 0)
            return;
        if (active)
        {
            if (index < 0 || npc.buffTime[index] < CombatTicks - 60)
                YiCombatMath.BuffEnemy<T>(npc, CombatTicks);
        }
        else if (index >= 0)
        {
            npc.DelBuff(index);
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.NPCBuffs, number: npc.whoAmI);
        }
    }
}

// Skill hits call ApplyDamageToNPC instead of the item/projectile hit hooks.
public sealed class DustDartDamageHooks : ModSystem
{
    public override void Load() => On_Player.ApplyDamageToNPC += TrackHit;
    public override void Unload() => On_Player.ApplyDamageToNPC -= TrackHit;

    private static void TrackHit(On_Player.orig_ApplyDamageToNPC original, Player attacker, NPC target,
        int damage, float knockback, int direction, bool crit, DamageClass damageClass, bool variation)
    {
        Player previous = DustDartSouls.DirectAttacker;
        DustDartSouls.DirectAttacker = attacker;
        try
        {
            original(attacker, target, damage, knockback, direction, crit, damageClass, variation);
        }
        finally
        {
            DustDartSouls.DirectAttacker = previous;
        }
    }
}
