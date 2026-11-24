using System;
using System.Collections.Generic;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

internal enum DustMotion
{
    UmbrellaCharge, RopeCharge, RopeLight, RopeHeavy, RopeMartial, RopeSnap, UmbrellaWhirl, Resonance, Parry, Catch
}

public sealed class DustManeuver : ModProjectile
{
    internal const float SnapRadius = 228f;
    private readonly HashSet<int> struck = new();
    private readonly DustHitGroup hits = new();
    private DustAttack attack;
    private int sourceSlot;
    private int age;

    public override string Texture => "DrunkenTwinForms/Assets/DustDart";
    public int OwnerId => (int)Projectile.ai[0];
    private DustMotion Motion => (DustMotion)(int)Projectile.ai[1];
    private float Variant => Projectile.ai[2];
    private bool Charging => Motion is DustMotion.UmbrellaCharge or DustMotion.RopeCharge;
    private bool RopeSwing => Motion is DustMotion.RopeLight or DustMotion.RopeHeavy or DustMotion.RopeMartial;
    private bool Follows => Charging || RopeSwing || Motion == DustMotion.Parry;
    private bool WantsDart => Motion == DustMotion.RopeCharge || RopeSwing;
    private bool RequiresHeldItem => WantsDart || Motion is DustMotion.UmbrellaCharge or DustMotion.Parry;
    private int Duration => Motion switch
    {
        DustMotion.UmbrellaCharge => 61,
        DustMotion.RopeCharge => 67,
        DustMotion.RopeLight => 19,
        DustMotion.RopeHeavy => 25,
        DustMotion.RopeMartial => 24,
        DustMotion.RopeSnap => 23,
        DustMotion.UmbrellaWhirl => 25,
        DustMotion.Resonance => 16,
        DustMotion.Parry => 15,
        _ => 13
    };

    internal void Configure(DustAttack profile, int slot)
    {
        attack = profile;
        sourceSlot = slot;
    }

    public override void SetDefaults()
    {
        Projectile.width = 12;
        Projectile.height = 12;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.friendly = false;
        Projectile.hostile = false;
        Projectile.timeLeft = 80;
    }

    public override bool ShouldUpdatePosition() => false;

    public override void AI()
    {
        if ((uint)OwnerId >= Main.maxPlayers || !Main.player[OwnerId].active || Main.player[OwnerId].dead
            || age >= Duration)
        {
            Projectile.Kill();
            return;
        }
        Player owner = Main.player[OwnerId];
        bool authoritative = DustCombatMath.Authority;
        if (authoritative && (Projectile.owner != Main.myPlayer || attack.Damage <= 0
            || (RequiresHeldItem && !SourceHeld(owner))))
        {
            Projectile.Kill();
            return;
        }

        age++;
        if (Follows)
            Projectile.Center = owner.MountedCenter - new Vector2(0f, 3f * owner.gravDir);
        if (authoritative)
            RunMotion(owner.GetModPlayer<DustCombatPlayer>());
        if (!Main.dedServ)
            Animate();
    }

    private bool SourceHeld(Player owner)
    {
        if (owner.selectedItem != sourceSlot || owner.CCed || owner.noItems)
            return false;
        if (WantsDart)
            return owner.HeldItem.ModItem is CloudRopeDart;
        return owner.HeldItem.ModItem is DustWeapon;
    }

    private void RunMotion(DustCombatPlayer combat)
    {
        if (RopeSwing && age >= 4 && age <= Duration - 5)
        {
            Vector2 center = Projectile.Center;
            Vector2 tip = Tip(age, out _);
            Vector2 lastTip = Tip(age - 1, out _);
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (struck.Count >= 8)
                    break;
                float collisionPoint = 0f;
                if (DustCombatMath.CanStrike(npc) && DustCombatMath.InRadius(center, Reach + 28f, npc.Hitbox)
                    && (Collision.CheckAABBvLineCollision(npc.position, npc.Size, center, tip, 20f, ref collisionPoint)
                        || Collision.CheckAABBvLineCollision(npc.position, npc.Size, lastTip, tip, 18f, ref collisionPoint)))
                    Hit(npc, combat);
            }
            return;
        }

        if (Motion == DustMotion.RopeSnap && age >= 8 && age <= 11)
            HitRadius(combat, SnapRadius, 12);
        else if (Motion == DustMotion.Resonance && age >= 4 && age <= 7)
            HitRadius(combat, 130f + Math.Max(0, Variant) * 3f, 8);
        else if (Motion == DustMotion.UmbrellaWhirl && age >= 4 && age <= 20 && age % 4 == 0)
        {
            HitRadius(combat, 138f, 8);
            foreach (NPC npc in Main.ActiveNPCs)
                if (DustCombatMath.CanStrike(npc) && DustCombatMath.InRadius(Projectile.Center, 149f, npc.Hitbox))
                    DustCombatMath.Pull(npc, Projectile.Center, 1.75f);
        }
    }

    private void HitRadius(DustCombatPlayer combat, float radius, int limit)
    {
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (struck.Count >= limit)
                return;
            if (DustCombatMath.CanStrike(npc) && DustCombatMath.InRadius(Projectile.Center, radius, npc.Hitbox))
                Hit(npc, combat);
        }
    }

    private void Hit(NPC npc, DustCombatPlayer combat)
    {
        int root = DustSoulMarks.Root(npc).whoAmI;
        if (struck.Contains(root) || !DustCombatMath.Visible(Projectile.Center, npc))
            return;

        int stacks = DustSoulMarks.Stacks(npc, OwnerId);
        int ropeRank = combat.Rank(DustHeart.RopeAndWood);
        int add = Motion switch
        {
            DustMotion.RopeLight when combat.RopeComboReady => 1 + (ropeRank >= 3 ? 1 : 0),
            DustMotion.RopeHeavy => (Variant >= .82f ? 2 : 1) + (ropeRank >= 0 ? 1 : 0),
            DustMotion.RopeMartial => 2 + (Variant >= .82f ? 1 : 0) + (ropeRank >= 0 ? 1 : 0),
            _ => 0
        };
        float multiplier = Motion switch
        {
            DustMotion.RopeLight => .96f,
            DustMotion.RopeHeavy => 1.06f + Variant * .53f,
            DustMotion.RopeMartial => 1.20f + Variant * .2f,
            DustMotion.RopeSnap => stacks == 0 ? 0f : .55f + .29f * stacks + (stacks >= DustSoulMarks.BrokenStacks ? .48f : 0f),
            DustMotion.Resonance => Variant < 0f && stacks == 0 ? 0f : .43f + .037f * Math.Max(0, Variant) + .1f * stacks,
            DustMotion.UmbrellaWhirl => (Variant >= .5f ? .95f : .8f) + .06f * stacks,
            _ => 0f
        };
        if (multiplier <= 0f)
            return;
        if (add > 0 && stacks < DustSoulMarks.BrokenStacks && stacks + add >= DustSoulMarks.BrokenStacks)
            multiplier += .28f;
        float impact = Motion switch { DustMotion.RopeSnap => 1.85f, DustMotion.UmbrellaWhirl => .12f, _ => .68f };
        if (!combat.Strike(npc, Projectile.Center, attack, multiplier, impact))
            return;

        struck.Add(root);
        if (Motion == DustMotion.RopeSnap)
            DustSoulMarks.Settle(npc, OwnerId, ropeRank);
        else if (add > 0)
            DustSoulMarks.Add(npc, OwnerId, add, ropeRank);
        if (ropeRank >= 0 && Motion is (DustMotion.RopeHeavy or DustMotion.RopeMartial))
            DustCombatMath.Pull(npc, Projectile.Center, 1.7f + .20f * ropeRank);
        if (hits.Record(npc, combat))
            combat.RopeHit(Motion);
    }

    private float Reach => Motion switch
    {
        DustMotion.RopeLight => 118f,
        DustMotion.RopeHeavy => 132f + Variant * 72f,
        DustMotion.RopeMartial => 178f,
        _ => 44f
    };

    private Vector2 Tip(int tick, out float angle)
    {
        float t = MathHelper.Clamp((tick - 4f) / (Duration - 9f), 0f, 1f);
        float aim = Projectile.velocity.ToRotation();
        int side = Projectile.velocity.X < 0 ? -1 : 1;
        float spread = Motion switch
        {
            DustMotion.RopeHeavy => MathHelper.Lerp(1.05f, MathHelper.Pi, Variant),
            DustMotion.RopeMartial => 1.61f,
            _ => 1.14f
        };
        int direction = Motion == DustMotion.RopeLight && Variant >= .5f ? -side : side;
        angle = aim + direction * MathHelper.Lerp(-spread, spread, t);
        float extension = MathHelper.Lerp(.62f, 1f, MathF.Sin(t * MathF.PI));
        return Projectile.Center + angle.ToRotationVector2() * Reach * extension;
    }

    private void Animate()
    {
        if (age == 1)
        {
            if (Motion == DustMotion.Catch)
                SoundEngine.PlaySound(SoundID.MaxMana with { Volume = .55f, Pitch = .38f }, Projectile.Center);
            else if (!Charging && Motion is not (DustMotion.RopeSnap or DustMotion.Resonance))
                SoundEngine.PlaySound(SoundID.Item1 with { Volume = .60f, Pitch = RopeSwing ? -.22f : .40f },
                    Projectile.Center);
        }
        if ((Motion == DustMotion.RopeSnap && age == 8) || (Motion == DustMotion.Resonance && age == 4))
        {
            SoundEngine.PlaySound(SoundID.Item37 with { Volume = .51f, Pitch = .40f }, Projectile.Center);
            for (int j = 0; j < 13; j++)
            {
                Vector2 speed = (j * MathHelper.TwoPi / 13).ToRotationVector2() * 4.4f;
                var spark = Dust.NewDustPerfect(Projectile.Center, DustID.GoldFlame, speed, 130, DustArt.Gold, .82f);
                spark.noGravity = true;
            }
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        float progress = (float)age / Duration;
        float fade = Math.Clamp((1f - progress) * 3.7f, 0f, 1f);
        Vector2 center = Projectile.Center;
        Color jade = DustArt.Jade;
        Color gold = DustArt.Gold;
        Color violet = DustArt.Violet;
        if (RopeSwing)
        {
            Vector2 tip = Tip(age, out float angle);
            float fullness = Motion == DustMotion.RopeLight ? .62f : .89f;
            Color trace = Motion == DustMotion.RopeMartial ? violet : gold;
            Vector2 hand = center + Projectile.velocity.SafeNormalize(Vector2.UnitX) * 9f;
            Vector2 bow = Vector2.Lerp(hand, tip, .52f) + new Vector2(0, 10f - 16f * fullness);
            DustArt.Line(hand, bow, new Color(40, 25, 36) * fade, 4f);
            DustArt.Line(bow, tip, new Color(40, 25, 36) * fade, 4f);
            DustArt.Line(hand, bow, trace * (fade * .76f), 1.65f);
            DustArt.Line(bow, tip, trace * fade, 2f);
            for (int i = 1; i < 5; i++)
                DustArt.Line(Tip(age - i, out _), Tip(age - i + 1, out _), trace * ((5 - i) * .16f * fade), 3f);
            DustArt.Sprite(TextureAssets.Projectile[Type].Value, tip, angle, .82f, Color.White * fade);
            return false;
        }
        if (Charging)
        {
            float charge = Math.Clamp(age / (Motion == DustMotion.UmbrellaCharge ? 34f : 40f), 0f, 1f);
            Color color = charge >= .82f ? gold : jade;
            Vector2 tip = center + Projectile.velocity * (22f + 9f * charge);
            int count = 3 + (int)(charge * 12);
            DustArt.PartialRing(center, 25f + charge * 12f, 16, count, color * .86f, 2.4f, -MathHelper.PiOver2);
            if (Motion == DustMotion.UmbrellaCharge)
                DustArt.Sprite(DustArt.Canopy, tip, age * .19f, .68f + charge * .13f, Color.White * .93f);
            else
                DustArt.Sprite(TextureAssets.Projectile[Type].Value, tip, Projectile.velocity.ToRotation(),
                    .78f + charge * .11f, Color.White);
            return false;
        }

        switch (Motion)
        {
            case DustMotion.RopeSnap:
                float flare = Math.Clamp((age - 6) / 15f, 0f, 1f);
                DustArt.Ring(center, 14f + SnapRadius * flare, 24, violet * fade, 3.5f - 2f * flare, age * .02f);
                DustArt.Ring(center, 9f + 137f * flare, 19, gold * fade * .6f, 2f, -age * .03f);
                break;
            case DustMotion.UmbrellaWhirl:
                DustArt.Sprite(DustArt.Canopy, center - new Vector2(0f, 9f), age * .42f, .80f, Color.White * fade);
                DustArt.Ring(center, 45f + 93f * progress, 24, jade * fade * .81f, 3f, -age * .12f);
                DustArt.Ring(center, 29f + 78f * progress, 20, gold * fade * .56f, 1.8f, age * .15f);
                break;
            case DustMotion.Resonance:
                DustArt.Ring(center, 12f + 141f * progress, 22, jade * fade, 3.1f, age * -.06f);
                DustArt.Ring(center, 5f + 103f * progress, 14, violet * fade * .61f, 2f, age * .09f);
                break;
            case DustMotion.Parry:
                DustArt.PartialRing(center, 31f, 19, 8, jade * fade, 3f,
                    Projectile.velocity.ToRotation() - MathHelper.PiOver2);
                break;
            case DustMotion.Catch:
                DustArt.Ring(center, 8f + 31f * progress, 12, gold * fade, 3f, age * .11f);
                break;
        }
        return false;
    }
}

internal sealed class DustHitGroup
{
    private readonly List<NPC> roots = new(4);

    // Lamp stacks are awarded once per target when this stroke reaches three distinct enemies.
    internal bool Record(NPC npc, DustCombatPlayer combat)
    {
        NPC root = DustSoulMarks.Root(npc);
        if (roots.Contains(root))
            return false;
        roots.Add(root);
        int rank = combat.Rank(DustHeart.Lantern);
        if (rank >= 0 && roots.Count >= 3)
        {
            if (roots.Count == 3)
            {
                foreach (NPC first in roots)
                    DustSoulMarks.AddCandle(first, combat.Player.whoAmI, rank);
            }
            else
                DustSoulMarks.AddCandle(root, combat.Player.whoAmI, rank);
        }
        return roots.Count == 1;
    }
}
