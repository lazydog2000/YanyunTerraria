using System;
using System.Collections.Generic;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class DustDartGhost : ModProjectile
{
    private const int HoverTicks = 150;
    private const int PursuitTicks = 90;
    private const float SearchRange = 500f;
    private const float ExplosionRadius = 56f;

    private NPC markedTarget;
    private DustDartSouls markedState;
    private ulong targetIdentity;
    private Player originalCaster;
    private int mark;
    private int age;
    private int chaseTicks;
    private ulong ownerSession;
    private MartialAttack attack;

    private int CasterId => (int)Projectile.ai[0];
    private Player Caster => Main.player[CasterId];
    internal bool Snapped => Projectile.ai[1] == 2f;
    internal bool RecalledSnap => Projectile.ai[2] == 1f;

    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Wisp;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 18;
        Projectile.netImportant = true;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = HoverTicks + 2 * PursuitTicks + 5;
    }

    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    internal static bool Spawn(IEntitySource source, Player caster, MartialAttack attack, Vector2 center,
        NPC markedTarget = null, int mark = 0)
    {
        float offset = Main.rand.NextFloat(-34f, 34f);
        Vector2 position = center + new Vector2(offset, -29f);
        int index = Projectile.NewProjectile(source, position, Vector2.Zero, ModContent.ProjectileType<DustDartGhost>(),
            0, 0f, Main.myPlayer, caster.whoAmI);

        if ((uint)index >= Main.maxProjectiles || Main.projectile[index].ModProjectile is not DustDartGhost ghost)
            return false;

        ghost.attack = attack with { PrimaryCredit = null };
        ghost.markedTarget = markedTarget;
        ghost.markedState = markedTarget?.GetGlobalNPC<DustDartSouls>();
        ghost.mark = mark;
        ghost.originalCaster = caster;
        ghost.targetIdentity = markedTarget?.GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().EnsureIdentity() ?? 0;
        ghost.ownerSession = caster.GetModPlayer<DustDartPlayer>().Session;
        return true;
    }

    internal bool BelongsToAlly(Player viewer) =>
        (uint)CasterId < Main.maxPlayers && MartialCombatMath.Allied(viewer, Caster)
        && (!MartialCombatMath.Authority || CurrentCaster());

    private bool CurrentCaster() => (uint)CasterId < Main.maxPlayers && MartialCombatMath.Available(Caster)
        && Caster == originalCaster && Caster.GetModPlayer<DustDartPlayer>().Session == ownerSession;

    private bool HasMarkedTarget() => markedTarget is { active: true }
        && Main.npc[markedTarget.whoAmI] == markedTarget
        && markedTarget.GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().EnsureIdentity() == targetIdentity
        && MartialCombatMath.CanStrike(markedTarget);

    internal void Snap(Player caster, MartialAttack snapshot, bool recalled)
    {
        if (Snapped || !CurrentCaster())
            return;

        if (HasMarkedTarget())
            markedState.ClearMark(markedTarget, mark);

        attack = snapshot;
        Projectile.ai[0] = caster.whoAmI;
        originalCaster = caster;
        ownerSession = caster.GetModPlayer<DustDartPlayer>().Session;
        Projectile.ai[1] = 2f;
        Projectile.ai[2] = recalled ? 1f : 0f;
        chaseTicks = 0;
        Projectile.netUpdate = true;
    }

    public override void AI()
    {
        if (!MartialCombatMath.Authority)
        {
            Projectile.Center += Projectile.velocity;
            return;
        }

        if (Projectile.owner != Main.myPlayer || attack.Damage <= 0 || !CurrentCaster())
        {
            Projectile.Kill();
            return;
        }

        age++;
        if (Projectile.ai[1] == 0f && age < HoverTicks)
        {
            Hover();
            return;
        }

        if (Projectile.ai[1] == 0f)
        {
            Projectile.ai[1] = 1f;
            Projectile.netUpdate = true;
        }

        NPC target = HasMarkedTarget() ? markedTarget : FindEnemy();
        if (++chaseTicks >= PursuitTicks || target == null
            || MartialCombatMath.Near(Projectile.Center, 14f, target.Hitbox))
        {
            Explode();
            Projectile.Kill();
            return;
        }

        Move((target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * 15f, .38f);
    }

    private void Hover()
    {
        NPC focus = HasMarkedTarget() ? markedTarget : markedTarget != null ? FindEnemy() : null;
        if (focus != null)
        {
            Vector2 offset = new Vector2(MathF.Cos(age * .065f + Projectile.identity) * 31f,
                -focus.height * .5f - 17f + MathF.Sin(age * .11f) * 10f);
            Move(Vector2.Clamp((focus.Center + offset - Projectile.Center) * .12f,
                new Vector2(-8f), new Vector2(8f)), .28f);
        }
        else
            Move(new Vector2(MathF.Cos(age * .09f), MathF.Sin(age * .12f)), .25f);
    }

    private NPC FindEnemy()
    {
        NPC best = null;
        float distance = SearchRange * SearchRange;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanAutoTarget(npc))
                continue;

            float candidate = Vector2.DistanceSquared(npc.Center, Projectile.Center);
            if (candidate < distance)
            {
                best = npc;
                distance = candidate;
            }
        }
        return best;
    }

    private void Move(Vector2 desired, float smoothing)
    {
        Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, smoothing);
        Projectile.Center += Projectile.velocity;
        if (age % 10 == 0)
            Projectile.netUpdate = true;
    }

    private void Explode()
    {
        Vector2 center = Projectile.Center;
        IEntitySource source = Projectile.GetSource_FromThis();
        var struck = new HashSet<int>();

        foreach (NPC target in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(target) || !MartialCombatMath.Near(center, ExplosionRadius, target.Hitbox))
                continue;

            NPC root = DustDartSouls.Root(target);
            if (!struck.Add(root.whoAmI))
                continue;

            bool boss = DustDartSouls.IsBoss(target);
            bool instantKill = Snapped && attack.Plantera && RecalledSnap
                && !boss && MartialCombatMath.CanAutoTarget(root) && Main.rand.NextBool(10);
            if (instantKill)
            {
                root.PlayerInteraction(CasterId);
                root.StrikeInstantKill();
            }
            else if (!MartialCombatMath.Strike(Caster, target, center, attack, Snapped && attack.Dungeon && boss ? 2.3f : 1.15f, .2f))
                continue;

            if (!Snapped || !attack.Dungeon)
                continue;

            if (boss)
            {
                if (root.active && root.life > 0)
                {
                    var state = root.GetGlobalNPC<DustDartSouls>();
                    state.Add(root, 1);
                    if (attack.Plantera && RecalledSnap)
                        state.Poison(root, Caster);
                }
            }
            else if (!root.active || root.life <= 0)
            {
                Spawn(source, Caster, attack, target.Center);
                if (instantKill)
                    Spawn(source, Caster, attack, target.Center);
            }
            else
                root.GetGlobalNPC<DustDartSouls>().Add(root, 4);
        }

        if (Snapped && attack.Hardmode && Main.rand.NextBool(attack.Plantera ? 3 : 12))
            Item.NewItem(source, center, Main.rand.NextBool() ? ItemID.Heart : ItemID.Star);

        DustDartEffect.Spawn(source, Caster, attack, center, DustDartEffectKind.GhostBurst);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D texture = TextureAssets.Projectile[Type].Value;
        int frames = Math.Max(1, Main.projFrames[ProjectileID.Wisp]);
        int frame = (int)(Main.GameUpdateCount / 5 % (ulong)frames);
        Rectangle source = texture.Frame(1, frames, 0, frame);
        Color glow = Snapped ? Color.Lerp(Color.White, DustArt.Violet, .4f) : Color.White;
        SpriteEffects flip = Projectile.velocity.X < 0f ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, source,
            glow, 0f, source.Size() * .5f, 1f, flip);
        Lighting.AddLight(Projectile.Center, .28f, .18f, .49f);
        return false;
    }
}
