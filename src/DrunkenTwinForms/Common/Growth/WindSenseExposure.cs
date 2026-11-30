using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common.Growth;

public sealed class WindSenseExposure : GlobalNPC
{
    private readonly record struct Mark(object Owner, ulong PulseTick, ulong ExpiresAt);
    private Dictionary<int, Mark> marks;

    public override bool InstancePerEntity => true;

    public override void SetDefaults(NPC entity) => marks = null;

    internal static void Sweep(WindSensePlayer caster)
    {
        ulong now = Main.GameUpdateCount;
        int age = caster.PulseAge;
        float radius = WindSensePlayer.SecondRange * age / (float)WindSensePlayer.SweepTicks;
        float previous = WindSensePlayer.SecondRange * (age - 1) / (float)WindSensePlayer.SweepTicks;
        Vector2 origin = caster.PulseOrigin;
        Player player = caster.Player;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!npc.CanBeChasedBy())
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

            var exposure = Root(npc).GetGlobalNPC<WindSenseExposure>();
            exposure.marks ??= new();
            ulong pulseTick = now - (uint)age;
            if (exposure.marks.TryGetValue(player.whoAmI, out var mark)
                && mark.Owner == caster.ExposureOwner && mark.PulseTick == pulseTick)
                continue;
            exposure.marks[player.whoAmI] = new(caster.ExposureOwner, pulseTick, now + WindSensePlayer.ExposureTicks);
        }
    }

    // Call once at the authoritative, player-attributed Qi loss. HP damage and cue state are independent.
    internal static int ScalePostureDamage(NPC target, Player attacker, int baseQiDamage)
    {
        if (!MartialCombatMath.Authority || baseQiDamage <= 0 || target is not { active: true, life: > 0 }
            || attacker == null || !MartialCombatMath.Available(attacker))
            return baseQiDamage;

        var exposure = Root(target).GetGlobalNPC<WindSenseExposure>();
        var owner = attacker.GetModPlayer<WindSensePlayer>().ExposureOwner;
        if (exposure.marks?.TryGetValue(attacker.whoAmI, out var mark) != true
            || mark.Owner != owner || Main.GameUpdateCount >= mark.ExpiresAt)
            return baseQiDamage;

        return (int)Math.Min(int.MaxValue, ((long)baseQiDamage * 11 + 5) / 10);
    }

    private static NPC Root(NPC npc) => (uint)npc.realLife < Main.maxNPCs
        && Main.npc[npc.realLife] is { active: true, life: > 0 } root ? root : npc;
}
