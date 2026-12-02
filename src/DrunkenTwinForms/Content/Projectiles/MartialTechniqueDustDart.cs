using System;
using System.Collections.Generic;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using static DrunkenTwinForms.Content.Projectiles.MartialTechniqueKind;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed partial class MartialTechnique
{
    private const int ChargeStep = 60;
    private const int MaximumCharge = 3 * ChargeStep;
    private const int DartFirstHit = 6;
    private const int DartHitSpacing = 4;
    private const int DartRetract = 8;
    private const float DartRepelRadius = 43f;

    private byte dartHits;
    private Item chargedDart;
    private int chargedDartSlot;
    private bool recallSpentOnThrow;
    private Vector2 dartOrigin;

    private bool IsDustDart => Kind is DustDartBasic or DustDartMartial or DustDartSpecial;
    private bool IsDartCharging => Kind == DustDartBasic && dartHits == 0;
    private int LastDartHit => DartFirstHit + (dartHits - 1) * DartHitSpacing;
    private float DartReach => Plantera ? 174f : Hardmode ? 143f : 112f;

    private bool StartDustDart(Player owner)
    {
        var combat = owner.GetModPlayer<DustDartPlayer>();
        var source = Projectile.GetSource_FromThis();
        dartOrigin = Pivot;
        if (Kind == DustDartBasic)
        {
            MartialTechnique previous = combat.Primary;
            if (previous?.Projectile is { active: true } oldProjectile && oldProjectile.ModProjectile == previous)
            {
                if (!previous.IsDartCharging)
                    return false;

                if (previous.HoldingChargedDart(owner))
                    dartHits = (byte)(3 + previous.Age / ChargeStep);
                previous.Projectile.Kill();
            }
            chargedDart = owner.HeldItem;
            chargedDartSlot = owner.selectedItem;
            combat.Primary = this;
            return true;
        }

        if (Kind == DustDartMartial)
        {
            if (!YuCasting.Pay(owner, DustDartPlayer.MartialMana))
                return false;

            combat.GrantRecall();
            DustDartEffect.Spawn(source, owner, attack, owner.Center, DustDartEffectKind.Recall);
            DartAreaHit(owner, owner.Center, DustDartEffect.RecallRadius(attack),
                Plantera ? 1.58f : Hardmode ? 1.3f : 1.05f, gather: false);
            return true;
        }

        var snap = combat.Snap;
        if (snap == null && Main.netMode == NetmodeID.SinglePlayer)
            snap = (Main.MouseWorld, DustDartView.Capture());

        if (snap is not { } cast || !YuCasting.Pay(owner, DustDartPlayer.SnapMana))
            return false;

        Vector2 cursor = MartialCombatMath.KeepInWorld(cast.Cursor);
        bool recalled = combat.HasRecall;
        foreach (Projectile projectile in Main.ActiveProjectiles)
        {
            if (projectile.ModProjectile is DustDartGhost ghost && cast.View.Contains(projectile.Center))
                ghost.Snap(owner, attack, recalled);
        }

        DustDartEffect.Spawn(source, owner, attack, cursor, DustDartEffectKind.Snap);
        DartAreaHit(owner, cursor, DustDartEffect.SnapRadius, 1.6f, gather: true);
        return true;
    }

    private bool HoldingChargedDart(Player owner) => owner.selectedItem == chargedDartSlot && owner.HeldItem == chargedDart
        && owner.HeldItem.ModItem is CloudRopeDart && !owner.noItems && !owner.CCed;

    private void UpdateDustDart(Player owner)
    {
        if (MartialCombatMath.Authority && (Projectile.owner != Main.myPlayer || attack.Damage <= 0
            || (IsDartCharging && !HoldingChargedDart(owner))))
        {
            Projectile.Kill();
            return;
        }

        if (Kind != DustDartBasic)
        {
            if (++Age > 14)
                Projectile.Kill();
            else if (!Main.dedServ && Age < 10 && owner.HeldItem.ModItem is CloudRopeDart)
                AnimateDartSkill(owner);
            return;
        }

        Projectile.timeLeft = 2;
        if (IsDartCharging)
        {
            Age = Math.Min(Age + 1, MaximumCharge);
            Projectile.Center = owner.MountedCenter - Vector2.UnitY * (3f * owner.gravDir);
            if (MartialCombatMath.Authority && Main.GameUpdateCount % 18 == 0)
            {
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (MartialCombatMath.Near(Pivot, DartRepelRadius, npc.Hitbox)
                        && MartialCombatMath.Visible(Pivot, npc))
                        MartialCombatMath.Push(npc, Pivot, 2.5f);
                }
            }
            return;
        }

        Age++;
        if (Age > LastDartHit + DartRetract)
        {
            Projectile.Kill();
            return;
        }

        if (Age >= DartFirstHit && Age <= LastDartHit && (Age - DartFirstHit) % DartHitSpacing == 0)
        {
            if (MartialCombatMath.Authority)
                PulseDart(owner);
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item1 with { Volume = .32f, Pitch = -.3f + Age * .015f }, Projectile.Center);
        }
    }

    private void AnimateDartSkill(Player owner)
    {
        float angle = Direction.ToRotation();
        if (Kind == DustDartSpecial)
        {
            float snap = MathHelper.Lerp(-.5f, .22f, MathHelper.Clamp(Age / 4f, 0f, 1f));
            angle += snap * Facing * owner.gravDir;
            if (Age == 1)
                SoundEngine.PlaySound(SoundID.Item37 with { Volume = .6f, Pitch = .46f }, owner.Center);
        }
        owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.ThreeQuarters,
            owner.gravDir * angle - MathHelper.PiOver2);
    }

    private void PulseDart(Player owner)
    {
        Vector2 tip = dartOrigin + Direction * DartReach;
        var path = MartialHitPath.Line(dartOrigin, tip, 18f);
        path.CutTiles();

        struck.Clear();
        var combat = owner.GetModPlayer<DustDartPlayer>();
        bool recalled = !recallSpentOnThrow && combat.HasRecall;
        bool hit = false;
        float power = Plantera ? .48f : Hardmode ? .40f : .34f;
        var source = Projectile.GetSource_FromThis();
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc) || !path.Intersects(npc.Hitbox) || !MartialCombatMath.Visible(dartOrigin, npc))
                continue;

            NPC root = DustDartSouls.Root(npc);
            if (struck.Contains(root.whoAmI) || !MartialCombatMath.Strike(owner, npc, dartOrigin, attack, power, .12f))
                continue;

            struck.Add(root.whoAmI);
            hit = true;
            root.GetGlobalNPC<DustDartSouls>().PrimaryHit(root, owner, attack, recalled, source);
        }

        if (recalled && hit)
        {
            recallSpentOnThrow = true;
            combat.ConsumeRecall();
        }
    }

    private void DartAreaHit(Player owner, Vector2 center, float radius, float power, bool gather)
    {
        struck.Clear();
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc) || !MartialCombatMath.Near(center, radius, npc.Hitbox)
                || !MartialCombatMath.Visible(center, npc))
                continue;

            NPC root = DustDartSouls.Root(npc);
            if (struck.Add(root.whoAmI))
                MartialCombatMath.Strike(owner, npc, center, attack, power, .25f);
            if (gather && npc.active)
                DustDartEffect.Gather(npc, center, radius);
        }
    }

    private void DrawDustDart(Player owner)
    {
        if (Kind != DustDartBasic)
            return;

        Vector2 start = owner.MountedCenter;
        if (IsDartCharging)
        {
            int stage = Age / ChargeStep;
            float orbit = (Main.GameUpdateCount % 90) * MathHelper.TwoPi / 90f;
            DustArt.PartialRing(start, DartRepelRadius, 28, 16 + stage * 4,
                Color.Lerp(DustArt.Violet, DustArt.Gold, stage / 3f) * .7f, 2.5f, orbit);
            DrawRopeDart(start, start + new Vector2(MathF.Cos(orbit) * 38f, MathF.Sin(orbit) * 18f), .85f);
            return;
        }

        float extension = Age <= DartFirstHit ? Age / (float)DartFirstHit
            : 1f - MathHelper.Clamp((Age - LastDartHit) / (float)DartRetract, 0f, 1f);
        Vector2 extended = Projectile.Center + Direction * DartReach;
        Vector2 tip = Vector2.Lerp(start + Direction * 20f, extended, extension);
        DrawRopeDart(start, tip, 1f);
        if (extension >= 1f)
        {
            int phaseAge = (Age - DartFirstHit) % DartHitSpacing;
            MartialTechniqueSprites.Draw(TechniqueSprite.DustSweep, tip, phaseAge / (float)DartHitSpacing,
                new Vector2(59f, 40f), Direction.ToRotation(), Color.White * (1f - phaseAge * .19f));
        }
    }

    private void DrawRopeDart(Vector2 start, Vector2 tip, float opacity)
    {
        Vector2 direction = (tip - start).SafeNormalize(Direction);
        Vector2 tail = tip - direction * Math.Min(22f, Vector2.Distance(tip, start));
        int sections = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(start, tail) / 22f));
        for (int i = 0; i < sections; i++)
        {
            MartialTechniqueSprites.Textile(TechniqueSprite.DustRope, Vector2.Lerp(start, tail, i / (float)sections),
                Vector2.Lerp(start, tail, (i + 1f) / sections), 5f,
                MartialTechniqueSprites.Loop(Age + i * 2, 2), Color.White * opacity);
        }

        Texture2D texture = TextureAssets.Projectile[Type].Value;
        Main.EntitySpriteDraw(texture, tip - Main.screenPosition, null, Color.White * opacity, direction.ToRotation(),
            new Vector2(30f, 9f), .82f, SpriteEffects.None);
    }
}
