using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public enum MartialTrailKind : byte
{
    ZunFalcon,
    ZunBladeWave,
    HongSwordWave,
    HongSpearWind,
    ZunTigerHead
}

public sealed class MartialTrail : ModProjectile
{
    private static readonly Color SpearRed = new(255, 148, 78);
    private static readonly Color TigerGold = new(255, 183, 82);
    private static readonly Color FeatherGold = new(255, 225, 161);
    private readonly HashSet<int> struck = new();
    private MartialAttack attack;

    public override string Texture => "DrunkenTwinForms/Assets/Wave";
    public MartialTrailKind Kind => (MartialTrailKind)(int)Projectile.ai[1];
    public int OwnerId => (int)Projectile.ai[0];
    public int Age { get; private set; }
    public float Distance { get; private set; }
    public int AttackCrit => attack.Crit;
    private int Tier => (int)Projectile.ai[2];
    private bool IsFalcon => Kind == MartialTrailKind.ZunFalcon;
    private bool IsTiger => Kind == MartialTrailKind.ZunTigerHead;
    private bool IsHongSwordWave => Kind == MartialTrailKind.HongSwordWave;

    public float MaximumDistance => Kind switch
    {
        MartialTrailKind.ZunFalcon => 340f,
        MartialTrailKind.ZunBladeWave => 380f,
        MartialTrailKind.HongSwordWave => Tier >= DustTempering.DungeonTier ? 520f : 370f,
        MartialTrailKind.ZunTigerHead => 334f,
        _ => 320f
    };

    private static float Speed(MartialTrailKind kind) => kind switch
    {
        MartialTrailKind.ZunFalcon => 11f,
        MartialTrailKind.ZunBladeWave => 17f,
        MartialTrailKind.HongSwordWave => 18f,
        MartialTrailKind.ZunTigerHead => 15f,
        _ => 16f
    };

    internal static void Spawn(IEntitySource source, Player owner, Vector2 origin, Vector2 direction,
        MartialTrailKind kind, MartialAttack attack, int targetId = -1, float speedMultiplier = 1f)
    {
        if (!MartialCombatMath.Authority || attack.Damage <= 0)
            return;

        Vector2 velocity = direction.SafeNormalize(Vector2.UnitX * owner.direction)
            * (Speed(kind) * MathHelper.Clamp(speedMultiplier, .5f, 3f));
        int detail = kind switch
        {
            MartialTrailKind.ZunFalcon => targetId + 1,
            MartialTrailKind.ZunTigerHead => owner.gravDir < 0f ? 1 : 0,
            _ => attack.Tier
        };
        int index = Projectile.NewProjectile(source, origin, velocity, ModContent.ProjectileType<MartialTrail>(),
            0, 0f, Main.myPlayer, owner.whoAmI, (int)kind, detail);
        if ((uint)index < Main.maxProjectiles && Main.projectile[index].ModProjectile is MartialTrail trail)
        {
            trail.attack = attack;
            if (trail.IsTiger)
                trail.SetTigerSize();
        }
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 6;
        Projectile.timeLeft = 66;
        Projectile.friendly = Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.noEnchantmentVisuals = true;
    }

    public override bool ShouldUpdatePosition() => false;

    public override bool? CanDamage() => false;

    private void SetTigerSize()
    {
        Projectile.Resize(14, 14);
        Projectile.scale = MartialTechnique.FinisherTigerScale;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((byte)Age);
        writer.Write(Distance);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        int age = reader.ReadByte();
        float distance = reader.ReadSingle();
        if (!MartialCombatMath.Authority)
        {
            Age = age;
            Distance = distance;
        }
    }

    public override void AI()
    {
        bool authority = MartialCombatMath.Authority;
        if ((uint)OwnerId >= Main.maxPlayers || !MartialCombatMath.Available(Main.player[OwnerId])
            || (authority && (Projectile.owner != Main.myPlayer || attack.Damage <= 0)))
        {
            Projectile.Kill();
            return;
        }

        Age++;
        if (IsTiger && Projectile.width != 14)
            SetTigerSize();
        if (IsFalcon)
            SteerFalcon();

        Vector2 start = Projectile.Center;
        Vector2 heading = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        float left = MaximumDistance - Distance;
        if (left <= .01f)
        {
            Projectile.Kill();
            return;
        }
        if (Collision.SolidCollision(Projectile.position, Projectile.width, Projectile.height))
        {
            if (authority && IsTiger)
                TigerImpact(start, heading, terrain: true);
            if (authority && IsHongSwordWave)
                HongImpact(start, heading, terrain: true);
            Projectile.Kill();
            return;
        }

        Vector2 desired = heading * Math.Min(left, Projectile.velocity.Length());
        Vector2 end = StopAtTerrain(start, desired);
        float distance = Vector2.Distance(start, end);
        Projectile.Center = end;
        Projectile.rotation = heading.ToRotation();

        bool fell = authority && distance > .01f && StrikeAlong(Main.player[OwnerId], start, end, heading);
        Distance += distance;
        bool blocked = distance + .01f < desired.Length();
        if (blocked && authority && IsTiger)
            TigerImpact(end, heading, terrain: true);
        if (blocked && authority && IsHongSwordWave)
            HongImpact(end, heading, terrain: true);
        if (fell || blocked || Distance >= MaximumDistance - .01f)
        {
            Projectile.Kill();
            return;
        }

        if (!Main.dedServ)
            Animate(heading);
        if (authority && IsFalcon && Age % 8 == 0)
            Projectile.netUpdate = true;
    }

    private void SteerFalcon()
    {
        int index = (int)Projectile.ai[2] - 1;
        if ((uint)index >= Main.maxNPCs)
            return;

        NPC npc = Main.npc[index];
        if (!MartialCombatMath.CanAutoTarget(npc) || !MartialCombatMath.Visible(Projectile.Center, npc))
            return;

        float speed = Speed(Kind);
        Vector2 current = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 aim = (npc.Center - Projectile.Center).SafeNormalize(current);
        Projectile.velocity = Vector2.Lerp(current, aim, .28f).SafeNormalize(current) * speed;
    }

    private Vector2 StopAtTerrain(Vector2 start, Vector2 desired)
    {
        Vector2 permitted = Collision.TileCollision(Projectile.position, desired, Projectile.width, Projectile.height,
            fallThrough: true, fall2: true);
        float fraction = 1f;
        if (MathF.Abs(desired.X) > .01f)
            fraction = Math.Min(fraction, permitted.X / desired.X);
        if (MathF.Abs(desired.Y) > .01f)
            fraction = Math.Min(fraction, permitted.Y / desired.Y);
        // Clip the original line before the tile so a diagonal beam never slides around it.
        return MartialCombatMath.KeepInWorld(start + desired * MathHelper.Clamp(fraction, 0f, 1f), 10f);
    }

    private bool StrikeAlong(Player owner, Vector2 start, Vector2 end, Vector2 direction)
    {
        float width = IsTiger ? 42f : IsFalcon ? 17f : 27f;
        MartialHitPath path = MartialHitPath.Line(start, end, width);
        path.CutTiles();
        float step = Vector2.Distance(start, end);
        bool paintedTigerImpact = false;
        bool paintedHongImpact = false;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc) || !path.Intersects(npc.Hitbox))
                continue;
            int root = MartialCombatMath.Root(npc).whoAmI;
            if (struck.Contains(root) || !MartialCombatMath.Visible(start, npc))
                continue;

            float strikeDistance = Distance + MathHelper.Clamp(Vector2.Dot(npc.Center - start, direction), 0f, step);
            float power = Kind switch
            {
                MartialTrailKind.ZunFalcon => .92f,
                MartialTrailKind.ZunBladeWave => 1.03f,
                MartialTrailKind.ZunTigerHead => 1.48f,
                MartialTrailKind.HongSwordWave when attack.Plantera && strikeDistance >= MaximumDistance * .68f => 1.82f,
                MartialTrailKind.HongSwordWave => 1.24f,
                _ => .97f
            };
            float knockback = IsTiger ? 1.1f : IsFalcon ? .55f
                : IsHongSwordWave && attack.Hardmode ? .9f : .48f;
            if (!MartialCombatMath.Strike(owner, npc, start, attack, power, knockback))
                continue;

            struck.Add(root);
            if (IsFalcon)
                return true;
            if (IsTiger && !paintedTigerImpact)
            {
                // One burst can represent enemies overlapping the same swept step.
                paintedTigerImpact = true;
                TigerImpact(start + direction * (strikeDistance - Distance), direction, terrain: false);
            }
            if (IsHongSwordWave && !paintedHongImpact)
            {
                // Emit one visual hit cue for this swept step, even when several hitboxes overlap.
                paintedHongImpact = true;
                HongImpact(start + direction * (strikeDistance - Distance), direction, terrain: false);
            }
        }

        return false;
    }

    private void TigerImpact(Vector2 position, Vector2 direction, bool terrain) =>
        ZunTigerImpact.Spawn(Projectile.GetSource_FromThis(), position, direction, terrain);

    private void HongImpact(Vector2 position, Vector2 direction, bool terrain) =>
        HongSwordWaveImpact.Spawn(Projectile.GetSource_FromThis(), position, direction, terrain);

    private void Animate(Vector2 direction)
    {
        if (IsTiger || IsFalcon)
        {
            EmitFollowParticles(direction);
            return;
        }

        if (IsHongSwordWave)
        {
            bool distal = Tier >= DustTempering.PlanteraTier && Distance >= MaximumDistance * .68f;
            HongSwordWaveArt.EmitFlightParticles(Projectile.Center, direction, Age, distal);
            return;
        }

        Color color = Kind == MartialTrailKind.HongSpearWind ? SpearRed : DustArt.Gold;
        Lighting.AddLight(Projectile.Center, color.ToVector3() * .33f);
        if (Age % 3 == 0)
            Dust.NewDustPerfect(Projectile.Center, DustID.FireworkFountain_Red, -Projectile.velocity * .14f,
                138, color, .72f).noGravity = true;
    }

    private void EmitFollowParticles(Vector2 direction)
    {
        Color glow = IsTiger ? TigerGold : FeatherGold;
        float light = IsTiger ? .82f : .22f;
        Lighting.AddLight(Projectile.Center, glow.ToVector3() * light);

        if (Age % (IsTiger ? 2 : 3) != 0)
            return;

        Vector2 center = Projectile.Center - direction * (IsTiger ? 18f : 9f);
        Vector2 across = new(-direction.Y, direction.X);
        float angle = Projectile.velocity.ToRotation();
        if (IsTiger)
            ZunTigerParticle.Emit(ZunTigerParticle.Frame.Streak, center, -direction * 2.7f, angle,
                Color.Lerp(glow, Color.White, .18f), 1.18f);

        float edge = Age % 4 < 2 ? 1f : -1f;
        Vector2 scatter = across * edge * (IsTiger ? 2.3f : 1.05f);
        ZunTigerParticle.Emit(ZunTigerParticle.Frame.Ember, center + scatter * 3.8f, -direction * 1.4f + scatter,
            angle, IsTiger ? Color.Lerp(glow, Color.White, .16f) : glow, IsTiger ? .88f : .57f);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        switch (Kind)
        {
            case MartialTrailKind.ZunFalcon:
                ZunCombatArt.DrawFalcon(Projectile, Distance, MaximumDistance);
                break;
            case MartialTrailKind.ZunBladeWave:
                ZunCombatArt.DrawWave(Projectile);
                break;
            case MartialTrailKind.ZunTigerHead:
                ZunCombatArt.DrawFlyingTiger(Projectile.Center, Projectile.velocity.SafeNormalize(Vector2.UnitX),
                    MartialTechnique.FinisherTigerScale, Distance, MaximumDistance, Projectile.ai[2] != 0f);
                break;
            case MartialTrailKind.HongSwordWave:
                DrawHongTrail();
                break;
            case MartialTrailKind.HongSpearWind:
                DrawHongSpearTrail();
                break;
        }
        return false;
    }

    private void DrawHongTrail()
    {
        Vector2 center = Projectile.Center;
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        bool distal = Tier >= DustTempering.PlanteraTier && Distance >= MaximumDistance * .68f;
        HongSwordWaveArt.DrawFlight(center, direction, Age, Distance, MaximumDistance, distal);
    }

    private void DrawHongSpearTrail()
    {
        Vector2 center = Projectile.Center;
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 perpendicular = new(-direction.Y, direction.X);
        Color edge = SpearRed;
        Color core = new(255, 227, 212);
        float fade = MathHelper.Clamp((MaximumDistance - Distance) / 32f, .18f, 1f);
        const float spread = 8f;
        Vector2 point = center + direction * 22f;
        Vector2 upper = center - direction * 11f + perpendicular * spread;
        Vector2 lower = center - direction * 11f - perpendicular * spread;
        DustArt.Line(upper, point, edge * (.86f * fade), 5f);
        DustArt.Line(lower, point, edge * (.86f * fade), 5f);
        DustArt.Line(upper, point, core * (.89f * fade), 2.1f);
        DustArt.Line(lower, point, core * (.71f * fade), 1.9f);
        DustArt.Line(center - direction * 42f, point, edge * (.54f * fade), 3.4f);
    }
}
