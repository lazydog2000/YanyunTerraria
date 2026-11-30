using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common.Systems;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Common.Growth;

public interface IWindSenseRevealTarget
{
    /// <summary>Reports whether the authoritative pulse can identify this NPC as the real target in its current state.</summary>
    bool CanRevealWithWindSense(Player caster);
}

public sealed class WindSenseExposure : GlobalNPC
{
    private const int RevealTicks = 3 * 60;
    private const int RevealPressure = 15;
    private readonly record struct Mark(object Owner, ulong PulseTick, ulong ExpiresAt, ulong BreachExpiresAt);
    private Dictionary<int, Mark> marks;
    private ulong breachVisualEnd;
    private ulong revealVisualEnd;

    public override bool InstancePerEntity => true;

    public override void SetDefaults(NPC entity)
    {
        marks = null;
        breachVisualEnd = revealVisualEnd = 0;
    }

    internal int BreachVisualTicks => Remaining(breachVisualEnd);
    internal int RevealVisualTicks => Remaining(revealVisualEnd);

    private static int Remaining(ulong end) => end > Main.GameUpdateCount ? (int)(end - Main.GameUpdateCount) : 0;

    public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter writer)
    {
        int breach = BreachVisualTicks;
        int reveal = RevealVisualTicks;
        bitWriter.WriteBit(breach > 0);
        bitWriter.WriteBit(reveal > 0);
        if (breach > 0)
            writer.Write((ushort)breach);
        if (reveal > 0)
            writer.Write((byte)reveal);
    }

    public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader reader)
    {
        int breach = bitReader.ReadBit() ? reader.ReadUInt16() : 0;
        int reveal = bitReader.ReadBit() ? reader.ReadByte() : 0;
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            breachVisualEnd = Main.GameUpdateCount + (uint)Math.Min(breach, WindSensePlayer.BreachTicks);
            revealVisualEnd = Main.GameUpdateCount + (uint)Math.Min(reveal, RevealTicks);
        }
    }

    internal static void Sweep(WindSensePlayer caster)
    {
        ulong now = Main.GameUpdateCount;
        int age = caster.PulseAge;
        byte rank = caster.ActiveRank;
        float step = WindSensePlayer.Range(rank) / (float)WindSensePlayer.SweepTicks;
        float radius = step * age;
        float previous = step * (age - 1);
        Vector2 origin = caster.PulseOrigin;
        Player player = caster.Player;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.friendly || npc.life <= 0)
                continue;
            var hitbox = npc.Hitbox;
            float nearX = Math.Clamp(origin.X, hitbox.Left, hitbox.Right) - origin.X;
            float nearY = Math.Clamp(origin.Y, hitbox.Top, hitbox.Bottom) - origin.Y;
            if (nearX * nearX + nearY * nearY > radius * radius)
                continue;
            float farX = Math.Max(Math.Abs(hitbox.Left - origin.X), Math.Abs(hitbox.Right - origin.X));
            float farY = Math.Max(Math.Abs(hitbox.Top - origin.Y), Math.Abs(hitbox.Bottom - origin.Y));
            if (previous > 0 && farX * farX + farY * farY < previous * previous)
                continue;

            NPC target = MartialCombatMath.Root(npc);
            bool reveal = rank >= 3 && (target.ModNPC is IWindSenseRevealTarget registered
                ? registered.CanRevealWithWindSense(player) : target.type == NPCID.Psycho && target.Opacity < .6f);
            if (!npc.CanBeChasedBy() && !reveal)
                continue;
            var exposure = target.GetGlobalNPC<WindSenseExposure>();
            ulong pulseTick = now - (uint)age;
            exposure.marks ??= new();
            bool sameOwner = exposure.marks.TryGetValue(player.whoAmI, out var mark) && mark.Owner == caster.ExposureOwner;
            if (sameOwner && mark.PulseTick == pulseTick)
                continue;

            bool breach = rank == 4 && (target.boss || NPCID.Sets.ShouldBeCountedAsBoss[target.type]
                || BossPostureSystem.IsRegistered(target) || target.type is NPCID.Paladin or NPCID.IceGolem
                    or NPCID.SandElemental or NPCID.Mothron);
            ulong breachEnd = breach ? now + WindSensePlayer.BreachTicks : sameOwner ? mark.BreachExpiresAt : 0;
            exposure.marks[player.whoAmI] = new(caster.ExposureOwner, pulseTick, now + WindSensePlayer.ExposureTicks, breachEnd);

            if (breach)
                exposure.breachVisualEnd = breachEnd;
            if (reveal)
            {
                exposure.revealVisualEnd = now + RevealTicks;
                BossPostureSystem.TryApplyMysticPressure(player, target, RevealPressure);
            }
            if (breach || reveal)
                target.netUpdate = true;
        }
    }

    // Call once at the authoritative, player-attributed Qi loss. HP damage and cue state are independent.
    internal static int ScalePostureDamage(NPC target, Player attacker, int baseQiDamage)
    {
        int percent = TryGetMark(target, attacker, out var mark) ? mark.BreachExpiresAt > Main.GameUpdateCount ? 20 : 10 : 0;
        return Scale(baseQiDamage, percent);
    }

    internal static int ScaleExecutionDamage(NPC target, Player attacker, int baseDamage) =>
        TryGetMark(target, attacker, out var mark) && mark.BreachExpiresAt > Main.GameUpdateCount
            ? Scale(baseDamage, 15) : baseDamage;

    private static int Scale(int amount, int percent) => amount <= 0 || percent == 0 ? amount
        : (int)Math.Min(int.MaxValue, ((long)amount * (100 + percent) + 50) / 100);

    private static bool TryGetMark(NPC target, Player attacker, out Mark mark)
    {
        mark = default;
        if (!MartialCombatMath.Authority || target is not { active: true, life: > 0 }
            || attacker == null || !MartialCombatMath.Available(attacker))
            return false;

        var exposure = MartialCombatMath.Root(target).GetGlobalNPC<WindSenseExposure>();
        var owner = attacker.GetModPlayer<WindSensePlayer>().ExposureOwner;
        return exposure.marks?.TryGetValue(attacker.whoAmI, out mark) == true && mark.Owner == owner
            && Main.GameUpdateCount < mark.ExpiresAt;
    }
}
