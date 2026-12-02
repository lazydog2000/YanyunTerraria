using System.Collections.Generic;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

internal enum DustDartEffectKind { Recall, Snap, GhostBurst }

public sealed class DustDartEffect : ModProjectile
{
    private const int FieldTicks = 180;
    private const int CueTicks = 18;
    private readonly HashSet<int> inside = new();
    private readonly HashSet<int> entered = new();
    private int age;
    private Player caster;
    private ulong session;
    private MartialAttack attack;

    private DustDartEffectKind Kind => (DustDartEffectKind)(int)Projectile.ai[0];
    private int CasterId => (int)Projectile.ai[1];
    private int Tier => (int)Projectile.ai[2];

    internal static float RecallRadius(MartialAttack snapshot) => snapshot.Plantera ? 170f : snapshot.Hardmode ? 135f : 100f;
    internal const float SnapRadius = 120f;

    public override string Texture => "DrunkenTwinForms/Assets/DustDart";
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.timeLeft = CueTicks;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
    }

    internal static void Spawn(IEntitySource source, Player owner, MartialAttack attack, Vector2 center, DustDartEffectKind kind)
    {
        int index = Projectile.NewProjectile(source, center, Vector2.Zero, ModContent.ProjectileType<DustDartEffect>(),
            0, 0f, Main.myPlayer, (int)kind, owner.whoAmI, attack.Tier);

        if ((uint)index >= Main.maxProjectiles || Main.projectile[index].ModProjectile is not DustDartEffect effect)
            return;
        effect.attack = attack;
        effect.caster = owner;
        effect.session = owner.GetModPlayer<DustDartPlayer>().Session;
    }

    public override void AI()
    {
        age++;
        bool field = Kind == DustDartEffectKind.Recall && Tier >= DustTempering.HardmodeTier;
        if (field && age < FieldTicks)
            Projectile.timeLeft = 2;
        if (!Main.dedServ && age == 1)
        {
            SoundStyle sound = Kind == DustDartEffectKind.Recall ? SoundID.Item29 : SoundID.Item14;
            SoundEngine.PlaySound(sound with { Volume = Kind == DustDartEffectKind.GhostBurst ? .25f : .57f }, Projectile.Center);
        }

        if (!field || !MartialCombatMath.Authority)
            return;
        if (Projectile.owner != Main.myPlayer || (uint)CasterId >= Main.maxPlayers
            || Main.player[CasterId] != caster || !MartialCombatMath.Available(caster)
            || caster.GetModPlayer<DustDartPlayer>().Session != session)
        {
            Projectile.Kill();
            return;
        }

        if (age < FieldTicks)
            UpdateField(caster);
    }

    private void UpdateField(Player caster)
    {
        Vector2 center = Projectile.Center;
        float radius = RecallRadius(attack);
        if (age % 15 == 1)
        {
            bool stackTick = age % 30 == 1;
            var touched = new HashSet<int>();
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!MartialCombatMath.CanStrike(npc) || !MartialCombatMath.Near(center, radius, npc.Hitbox)
                    || !MartialCombatMath.Visible(center, npc))
                    continue;
                NPC root = DustDartSouls.Root(npc);
                if (stackTick && touched.Add(root.whoAmI))
                    root.GetGlobalNPC<DustDartSouls>().Add(root, 1);
                Gather(npc, center, 21f);
            }
        }

        bool bossFight = false;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (MartialCombatMath.CanStrike(npc) && DustDartSouls.IsBoss(npc)
                && Vector2.DistanceSquared(npc.Center, center) <= 1600f * 1600f)
            {
                bossFight = true;
                break;
            }
        }

        entered.Clear();
        foreach (Player ally in MartialCombatMath.Allies(caster))
        {
            if (!MartialCombatMath.Near(center, radius, ally.Hitbox))
                continue;
            if (bossFight && !inside.Contains(ally.whoAmI))
                ally.GetModPlayer<DustDartPlayer>().GrantRecall();
            entered.Add(ally.whoAmI);
        }
        inside.Clear();
        inside.UnionWith(entered);
    }

    internal static void Gather(NPC npc, Vector2 center, float maxStep)
    {
        Vector2 offset = center - npc.Center;
        float distance = offset.Length();
        if (distance > 9f && MartialCombatMath.CanControl(npc))
            MartialCombatMath.Pull(npc, npc.Center + offset * (System.Math.Min(maxStep, distance - 9f) / distance));
    }

    public override bool PreDraw(ref Color lightColor)
    {
        var snapshot = new MartialAttack(0, 0f, 0, Tier);
        float radius = Kind switch
        {
            DustDartEffectKind.Recall => RecallRadius(snapshot),
            DustDartEffectKind.Snap => SnapRadius,
            _ => 56f
        };
        int duration = Kind == DustDartEffectKind.Recall && snapshot.Hardmode ? FieldTicks : CueTicks;
        float progress = MathHelper.Clamp(age / (float)duration, 0f, 1f);
        float size = Kind == DustDartEffectKind.Recall
            ? MathHelper.Lerp(.76f, 1f, MathHelper.Clamp(age / 10f, 0f, 1f))
            : MathHelper.Lerp(.2f, 1f, progress);
        MartialTechniqueSprites.Pulse(TechniqueSprite.DustGather, Projectile.Center, radius * size,
            MartialTechniqueSprites.Loop(age, 3), (1f - progress) * .85f, age * .018f);
        return false;
    }
}
