using System;
using System.Collections.Generic;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using ArmStretch = Terraria.Player.CompositeArmStretchAmount;

namespace DrunkenTwinForms.Content.Projectiles;

internal enum YuUmbrellaAttackKind : byte
{
    PrimaryCharge,
    PrimaryDart,
    Cannon,
    HoverBolt,
    ProxyStab
}

public sealed class YuUmbrellaAttack : ModProjectile
{
    internal const int PrimaryWindupTicks = 18;
    internal const int PrimaryShots = 5;
    internal const int PrimaryShotInterval = 6;
    internal const int PrimaryFirstVolleyEnd = PrimaryWindupTicks + (PrimaryShots - 1) * PrimaryShotInterval;
    internal const int PrimaryDescentTicks = 18;
    internal const int ProxyStabTicks = 12;

    private const int BlossomPerPrimaryHit = 3;
    private const int BlossomPerChainedPrimaryHit = 5;
    private const int BlossomPerChainHoverHit = 2;
    private const int CannonBlossomReward = 120;
    private const int HoverShotInterval = 42;
    private const int PlanteraManaReturn = 3;
    private const int PlanteraLifeReturn = 2;
    private const float PrimarySpeed = 16f;
    private const float PrimaryPower = .31f;
    private const float HoverPower = .44f;
    private const float CannonPower = .56f;
    private const float ProxyPower = .76f;
    private const int CannonTileSize = 22;
    private static readonly Color Pink = new(244, 143, 249);
    private static readonly Color PalePink = new(255, 221, 251);

    private readonly HashSet<int> hitRoots = new();
    private MartialAttack attack;
    private int age;
    private Vector2? primaryAim;
    private int primarySlot;
    private int initialManaPaid;
    private float takeoffY;
    private bool primaryStarted;
    private bool descentCuePlayed;
    private float blastRadius;
    private uint castId;
    private bool initialized;

    internal static string SharedTexture => "Terraria/Images/Projectile_" + ProjectileID.PinkLaser;

    public override string Texture => SharedTexture;

    private YuUmbrellaAttackKind Kind => (YuUmbrellaAttackKind)(int)Projectile.ai[1];
    private int OwnerId => (int)Projectile.ai[0];
    private int TargetId => (int)Projectile.ai[2] - 1;
    private int DescentStart => (int)Projectile.ai[2];
    internal bool Channeling => Kind == YuUmbrellaAttackKind.PrimaryCharge && DescentStart == 0;
    private int Tier => attack.Tier;
    private bool Plantera => Tier >= DustTempering.PlanteraTier;
    private bool Homing => Kind == YuUmbrellaAttackKind.HoverBolt
        || Kind == YuUmbrellaAttackKind.Cannon && Plantera;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.timeLeft = 48;
        Projectile.friendly = false;
        Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.noEnchantmentVisuals = true;
        Projectile.DamageType = DamageClass.Magic;
    }

    public override bool ShouldUpdatePosition() => false;

    public override bool? CanDamage() => false;

    internal static bool Spawn(IEntitySource source, Player owner, YuUmbrellaAttackKind kind,
        Vector2 position, Vector2 velocity, MartialAttack weaponAttack, float power,
        NPC targetNpc = null, uint castId = 0, float blastRadius = 0f, Vector2? primaryAim = null)
    {
        if (!MartialCombatMath.Authority || !MartialCombatMath.Available(owner))
            return false;

        int damage = kind == YuUmbrellaAttackKind.PrimaryCharge
            ? weaponAttack.Damage
            : power <= 0f ? 0 : Math.Max(1, (int)MathF.Round(weaponAttack.Damage * power));
        int projectileDamage = kind == YuUmbrellaAttackKind.PrimaryCharge ? 0 : damage;
        int index = Projectile.NewProjectile(source, position, velocity,
            ModContent.ProjectileType<YuUmbrellaAttack>(), projectileDamage, weaponAttack.Knockback,
            Main.myPlayer, owner.whoAmI, (float)kind, targetNpc == null ? 0 : targetNpc.whoAmI + 1);
        if ((uint)index >= Main.maxProjectiles
            || Main.projectile[index] is not { active: true, ModProjectile: YuUmbrellaAttack attackProjectile })
            return false;

        attackProjectile.attack = weaponAttack with { Damage = damage };
        attackProjectile.blastRadius = blastRadius;
        attackProjectile.castId = castId;
        if (kind == YuUmbrellaAttackKind.PrimaryCharge)
        {
            attackProjectile.primaryAim = primaryAim;
            attackProjectile.primarySlot = owner.selectedItem;
            attackProjectile.initialManaPaid = YuCasting.ManaCost(owner, YuUmbrellaCombat.PrimaryManaFor(weaponAttack));
            owner.GetModPlayer<YuUmbrellaPlayer>().ObservePrimary(attackProjectile);
        }
        attackProjectile.initialized = true;
        attackProjectile.Projectile.netUpdate = true;
        return true;
    }

    internal static void SpawnHoverBolt(IEntitySource source, Player owner, Vector2 position,
        Vector2 velocity, MartialAttack weaponAttack, NPC targetNpc) =>
        Spawn(source, owner, YuUmbrellaAttackKind.HoverBolt, position, velocity,
            weaponAttack, HoverPower, targetNpc);

    public override void AI()
    {
        if (!MartialCombatMath.Authority && !initialized)
            initialized = true;
        if ((uint)OwnerId >= Main.maxPlayers)
        {
            Projectile.Kill();
            return;
        }

        Player owner = Main.player[OwnerId];
        if (!MartialCombatMath.Available(owner))
        {
            if (MartialCombatMath.Authority)
                Projectile.Kill();
            return;
        }

        if (MartialCombatMath.Authority
            && (Projectile.owner != Main.myPlayer
                || attack.Damage <= 0 && Kind != YuUmbrellaAttackKind.PrimaryCharge))
        {
            Projectile.Kill();
            return;
        }

        age++;
        if (!Main.dedServ && age == 1 && Kind != YuUmbrellaAttackKind.PrimaryCharge)
        {
            var cue = Kind switch
            {
                YuUmbrellaAttackKind.Cannon => SoundID.Item61 with { Volume = .62f, Pitch = Plantera ? .15f : -.2f, MaxInstances = 2 },
                YuUmbrellaAttackKind.HoverBolt => SoundID.Item12 with { Volume = .27f, Pitch = .56f },
                YuUmbrellaAttackKind.ProxyStab => SoundID.Item1 with { Volume = .37f, Pitch = .35f },
                _ => SoundID.Item12 with { Volume = .39f, Pitch = .24f, MaxInstances = 3 }
            };
            SoundEngine.PlaySound(cue, Projectile.Center);
        }
        switch (Kind)
        {
            case YuUmbrellaAttackKind.PrimaryCharge:
                UpdatePrimaryCharge(owner);
                break;
            case YuUmbrellaAttackKind.PrimaryDart:
            case YuUmbrellaAttackKind.Cannon:
            case YuUmbrellaAttackKind.HoverBolt:
                UpdateFlyingAttack(owner);
                break;
            case YuUmbrellaAttackKind.ProxyStab:
                UpdateProxyStab(owner);
                break;
        }

        if (Projectile.active && !Main.dedServ)
            Animate();
    }

    private void UpdatePrimaryCharge(Player owner)
    {
        Projectile.timeLeft = 2;
        Projectile.Center = owner.MountedCenter;
        owner.GetModPlayer<YuUmbrellaPlayer>().ObservePrimary(this);
        if (!MartialCombatMath.Authority)
            return;

        if (owner.selectedItem != primarySlot || owner.HeldItem.ModItem is not YuUmbrella || owner.CCed || owner.noItems)
        {
            Projectile.Kill();
            return;
        }

        if (age == 1)
            takeoffY = owner.Center.Y;

        if (Channeling)
        {
            if (!owner.controlUseItem)
                BeginDescent();
            else if (age >= PrimaryWindupTicks && (age - PrimaryWindupTicks) % PrimaryShotInterval == 0)
                FirePrimaryDart(owner);
        }

        if (!Channeling)
        {
            int elapsed = age - DescentStart;
            if (elapsed >= PrimaryDescentTicks)
            {
                Projectile.Kill();
                return;
            }
            float fallSpeed = MathHelper.Lerp(2.2f, 7f, elapsed / (float)PrimaryDescentTicks);
            owner.GetModPlayer<MartialCombatPlayer>().SetVelocity(
                new Vector2(Facing(owner) * 2.8f, owner.gravDir * fallSpeed));
            return;
        }

        float rise = MathHelper.SmoothStep(0f, attack.Dungeon ? 50f : 36f,
            MathHelper.Clamp(age / (float)PrimaryWindupTicks, 0f, 1f));
        float hoverY = takeoffY - owner.gravDir * rise;
        float lift = MathHelper.Clamp((hoverY - owner.Center.Y) * .55f - .35f * owner.gravDir, -5.5f, 5.5f);
        owner.GetModPlayer<MartialCombatPlayer>().SetVelocity(new Vector2(owner.velocity.X, lift));
    }

    internal void UpdatePrimaryAim(Vector2 aim) => primaryAim = MartialCombatMath.KeepInWorld(aim);

    private void BeginDescent()
    {
        Projectile.ai[2] = age;
        Projectile.netUpdate = true;
    }

    private int Facing(Player owner) => MathF.Abs(Projectile.velocity.X) < .08f
        ? owner.direction : Math.Sign(Projectile.velocity.X);

    private void FirePrimaryDart(Player owner)
    {
        int shotIndex = (age - PrimaryWindupTicks) / PrimaryShotInterval % PrimaryShots;
        if (shotIndex == 0 && age > PrimaryWindupTicks && !YuCasting.Pay(owner, YuUmbrellaCombat.PrimaryManaFor(attack)))
        {
            BeginDescent();
            return;
        }

        Vector2 facing = Projectile.velocity.SafeNormalize(Vector2.UnitX * owner.direction);
        if (primaryAim is Vector2 aim)
            Projectile.velocity = (aim - owner.MountedCenter).SafeNormalize(facing);
        float spread = (shotIndex - (PrimaryShots - 1) * .5f) * .085f;
        Vector2 velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX * owner.direction)
            .RotatedBy(spread) * PrimarySpeed;
        if (!Spawn(Projectile.GetSource_FromAI(), owner, YuUmbrellaAttackKind.PrimaryDart,
            owner.MountedCenter + velocity.SafeNormalize(Vector2.UnitX) * 26f,
            velocity, attack, PrimaryPower))
        {
            if (shotIndex == 0 && age > PrimaryWindupTicks)
                YuCasting.Restore(owner, YuCasting.ManaCost(owner, YuUmbrellaCombat.PrimaryManaFor(attack)));
            BeginDescent();
            return;
        }
        initialManaPaid = 0;
        Projectile.netUpdate = true;
    }

    public override void OnKill(int timeLeft)
    {
        if (Kind != YuUmbrellaAttackKind.PrimaryCharge || (uint)OwnerId >= Main.maxPlayers)
            return;
        Player owner = Main.player[OwnerId];
        if (MartialCombatMath.Authority && initialManaPaid > 0)
            YuCasting.Restore(owner, initialManaPaid);
        owner.GetModPlayer<YuUmbrellaPlayer>().EndPrimary(this);
    }

    private void UpdateFlyingAttack(Player owner)
    {
        if (Homing)
            SteerTowardTarget(owner);

        Vector2 start = Projectile.Center;
        Vector2 requested = Projectile.velocity;
        bool cannon = Kind == YuUmbrellaAttackKind.Cannon;
        int tileWidth = cannon ? CannonTileSize : Projectile.width;
        int tileHeight = cannon ? CannonTileSize : Projectile.height;
        float tileOffset = cannon ? CannonTileSize * .5f : 4f;
        Vector2 safeVelocity = Collision.TileCollision(start - new Vector2(tileOffset), requested,
            tileWidth, tileHeight, fallThrough: true);
        Vector2 end = MartialCombatMath.KeepInWorld(start + safeVelocity);
        bool blocked = Vector2.DistanceSquared(end - start, requested) > .1f;
        NPC impacted = FindFirstTarget(start, end);
        if (impacted != null)
            end = ClosestPointOnSegment(start, end, impacted.Hitbox.Center.ToVector2());
        Projectile.Center = end;
        if (MartialCombatMath.Authority)
            MartialHitPath.Line(start, end, FlightHitWidth).CutTiles();

        if (MartialCombatMath.Authority && impacted != null)
        {
            HitTarget(owner, impacted);
            if (cannon)
                BurstAt(owner, impacted.Center);
            Projectile.Kill();
            return;
        }

        if (blocked || Vector2.DistanceSquared(end, start) < .01f)
        {
            if (cannon && MartialCombatMath.Authority)
                BurstAt(owner, end);
            Projectile.Kill();
        }
    }

    private void UpdateProxyStab(Player owner)
    {
        Projectile.timeLeft = ProxyStabTicks - age + 1;
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX * owner.direction);
        Vector2 origin = owner.MountedCenter + new Vector2(owner.direction * 8f, -5f * owner.gravDir);
        float reach = MathHelper.Lerp(34f, 68f, MathHelper.Clamp(age / 5f, 0f, 1f));
        Projectile.Center = origin + direction * (reach * .58f);

        if (MartialCombatMath.Authority && age is >= 3 and <= 7)
        {
            MartialHitPath path = MartialHitPath.Line(origin, origin + direction * reach, 24f);
            path.CutTiles();
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (MartialCombatMath.CanStrike(npc)
                    && path.Intersects(npc.Hitbox))
                    MartialSupport.StrikeOnce(owner, npc, origin, attack, ProxyPower, .35f, hitRoots);
            }
        }

        if (age >= ProxyStabTicks)
            Projectile.Kill();
    }

    private void SteerTowardTarget(Player owner)
    {
        NPC target = (uint)TargetId < Main.maxNPCs && MartialCombatMath.CanAutoTarget(Main.npc[TargetId])
            ? Main.npc[TargetId]
            : MartialCombatMath.NearestEnemy(Projectile.Center, Kind == YuUmbrellaAttackKind.HoverBolt
                ? 480f : 680f, Projectile.Center);
        if (target == null || !MartialCombatMath.Visible(Projectile.Center, target))
            return;

        Vector2 current = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 desired = (target.Center - Projectile.Center).SafeNormalize(current);
        float speed = Math.Max(14f, Projectile.velocity.Length());
        float rotation = MathHelper.WrapAngle(desired.ToRotation() - current.ToRotation());
        Vector2 steered = current.RotatedBy(MathHelper.Clamp(rotation, -.12f, .12f)) * speed;
        Projectile.velocity = steered;
    }

    private float FlightHitWidth => Kind == YuUmbrellaAttackKind.Cannon ? 34f : 15f;

    private NPC FindFirstTarget(Vector2 start, Vector2 end)
    {
        NPC first = null;
        float closestAlong = float.MaxValue;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc)
                || hitRoots.Contains(MartialCombatMath.Root(npc).whoAmI)
                || !MartialCombatMath.Along(start, end, FlightHitWidth, npc.Hitbox)
                || (Kind == YuUmbrellaAttackKind.Cannon && !MartialCombatMath.Visible(start, npc)))
                continue;

            float along = Vector2.DistanceSquared(start, ClosestPointOnSegment(start, end, npc.Center));
            if (along < closestAlong)
            {
                closestAlong = along;
                first = npc;
            }
        }
        return first;
    }

    private void HitTarget(Player owner, NPC npc)
    {
        if (!MartialSupport.StrikeOnce(owner, npc, Projectile.Center, attack, 1f, .42f,
            hitRoots, ballistic: true))
            return;

        if (Kind == YuUmbrellaAttackKind.PrimaryDart)
        {
            YuLinks.ApplyBone(npc, Tier);
            int blossomReward = YuLinks.HasChain(npc)
                ? BlossomPerChainedPrimaryHit
                : BlossomPerPrimaryHit;
            owner.GetModPlayer<YuUmbrellaPlayer>().AddBlossom(blossomReward);
            return;
        }

        if (Kind == YuUmbrellaAttackKind.Cannon)
        {
            YuLinks.ApplyChain(npc);
            owner.GetModPlayer<YuUmbrellaPlayer>()
                .AwardMartialBlossomOnce(castId);
            if (Tier >= DustTempering.DungeonTier)
                owner.GetModPlayer<MartialCombatPlayer>().GrantYuInvulnerability(90);
            return;
        }

        if (Kind == YuUmbrellaAttackKind.HoverBolt && YuLinks.HasChain(npc))
            owner.GetModPlayer<YuUmbrellaPlayer>().AddBlossom(BlossomPerChainHoverHit);

        if (Kind == YuUmbrellaAttackKind.HoverBolt && Plantera)
        {
            YuCasting.Restore(owner, PlanteraManaReturn);
            owner.GetModPlayer<MartialCombatPlayer>().Heal(PlanteraLifeReturn);
        }
    }

    private void BurstAt(Player owner, Vector2 center)
    {
        float radius = blastRadius;
        MartialSupportEffect.Spawn(Projectile.GetSource_FromThis(), owner, MartialSupportEffectKind.YuCannonBloom,
            center, Vector2.Zero, attack, (int)radius);

        if (radius <= 0f)
            return;

        MartialHitPath.Circle(center, radius).CutTiles();
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc) || !MartialCombatMath.Near(center, radius, npc.Hitbox)
                || !MartialCombatMath.Visible(center, npc))
                continue;

            if (!MartialSupport.StrikeOnce(owner, npc, center, attack, .36f, .25f,
                hitRoots, ballistic: true))
                continue;

            YuLinks.ApplyChain(npc);
            owner.GetModPlayer<YuUmbrellaPlayer>().AwardMartialBlossomOnce(castId);
            if (Tier >= DustTempering.DungeonTier)
                owner.GetModPlayer<MartialCombatPlayer>().GrantYuInvulnerability(90);
        }
    }

    private static Vector2 ClosestPointOnSegment(Vector2 start, Vector2 end, Vector2 point)
    {
        Vector2 delta = end - start;
        float lengthSquared = delta.LengthSquared();
        if (lengthSquared <= .001f)
            return start;

        float amount = MathHelper.Clamp(Vector2.Dot(point - start, delta) / lengthSquared, 0f, 1f);
        return start + delta * amount;
    }

    public override void SendExtraAI(System.IO.BinaryWriter writer)
    {
        writer.Write(attack.Damage);
        writer.Write(attack.Knockback);
        writer.Write(attack.Crit);
        writer.Write(attack.Tier);
        writer.Write(blastRadius);
        writer.Write(castId);
        if (Kind == YuUmbrellaAttackKind.PrimaryCharge)
            writer.Write(age);
    }

    public override void ReceiveExtraAI(System.IO.BinaryReader reader)
    {
        attack = new MartialAttack(reader.ReadInt32(), reader.ReadSingle(), reader.ReadInt32(), reader.ReadInt32());
        blastRadius = reader.ReadSingle();
        castId = reader.ReadUInt32();
        if (Kind == YuUmbrellaAttackKind.PrimaryCharge)
        {
            int replicatedAge = reader.ReadInt32();
            if (!MartialCombatMath.Authority)
                age = Math.Max(age, replicatedAge);
        }
        initialized = true;
    }

    private YuAerialPose PrimaryPose(Player owner)
    {
        float side = Facing(owner);
        float mirror = side * owner.gravDir;
        float aim = Projectile.velocity.ToRotation();
        if (Channeling && age < PrimaryWindupTicks)
        {
            float turn = MathHelper.SmoothStep(0f, 1f, age / (float)PrimaryWindupTicks);
            return new(-MathHelper.TwoPi * mirror * turn, aim - 1.25f * mirror * MathF.Sin(MathHelper.Pi * turn),
                aim + 1.45f * mirror, ArmStretch.ThreeQuarters, -.55f * mirror);
        }

        if (!Channeling)
        {
            float tuck = MathHelper.SmoothStep(0f, 1f,
                MathHelper.Clamp((age - DescentStart) / (float)PrimaryDescentTicks, 0f, 1f));
            float rise = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((DescentStart - 1f) / PrimaryWindupTicks, 0f, 1f));
            float entry = MathHelper.WrapAngle(-MathHelper.TwoPi * rise);
            return new(MathHelper.Lerp(entry, MathHelper.TwoPi, tuck) * mirror, aim + 1.28f * mirror,
                aim + 2.15f * mirror, ArmStretch.Quarter, 1.08f * mirror);
        }

        float recoil = 1f - (age - PrimaryWindupTicks) % PrimaryShotInterval / (float)PrimaryShotInterval;
        return new(-.13f * mirror * recoil, aim - .18f * mirror * recoil,
            aim + 1.28f * mirror, ArmStretch.Full, -.12f * mirror);
    }

    private void Animate()
    {
        Color color = Kind == YuUmbrellaAttackKind.ProxyStab ? PalePink : Pink;
        Lighting.AddLight(Projectile.Center, color.ToVector3() * (Kind == YuUmbrellaAttackKind.PrimaryCharge ? .12f : .3f));

        if (Kind == YuUmbrellaAttackKind.PrimaryCharge)
        {
            PrimaryPose(Main.player[OwnerId]).Apply(Main.player[OwnerId]);
            if (!primaryStarted && Channeling)
            {
                primaryStarted = true;
                SoundEngine.PlaySound(SoundID.Item29 with { Volume = .48f, Pitch = .4f }, Projectile.Center);
            }
            if (!Channeling && !descentCuePlayed)
            {
                descentCuePlayed = true;
                SoundEngine.PlaySound(SoundID.Item1 with { Volume = .40f, Pitch = -.25f }, Projectile.Center);
            }
            if (age % 3 == 0)
            {
                Dust spark = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(14f, 14f),
                    DustID.PinkTorch, -Projectile.velocity * .05f, 75, Pink, .5f);
                spark.noGravity = true;
            }
            return;
        }

        if (Kind == YuUmbrellaAttackKind.ProxyStab)
        {
            if (age % 2 == 0)
            {
                Dust shard = Dust.NewDustPerfect(Projectile.Center, DustID.PinkTorch,
                    -Projectile.velocity * .08f, 90, PalePink, .52f);
                shard.noGravity = true;
            }
            return;
        }

        if (age % 2 == 0)
        {
            Dust streak = Dust.NewDustPerfect(Projectile.Center, DustID.PinkTorch,
                -Projectile.velocity * .12f, 75, color, .7f);
            streak.noGravity = true;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        if (Kind == YuUmbrellaAttackKind.ProxyStab)
        {
            Texture2D sword = TextureAssets.Item[ItemID.CopperShortsword].Value;
            Color tint = Color.Lerp(lightColor, PalePink, .35f);
            DustArt.Sprite(sword, Projectile.Center, direction.ToRotation() + MathHelper.PiOver4,
                .92f, tint);
            DustArt.Line(Projectile.Center - direction * 15f, Projectile.Center + direction * 32f,
                PalePink * .42f, 1.5f);
            return false;
        }

        if (Kind == YuUmbrellaAttackKind.PrimaryCharge)
        {
            float progress = MathHelper.Clamp(age / (float)PrimaryWindupTicks, 0f, 1f);
            if ((uint)OwnerId < Main.maxPlayers && !Main.player[OwnerId].invis)
            {
                Player owner = Main.player[OwnerId];
                int item = ModContent.ItemType<YuUmbrella>();
                Main.instance.LoadItem(item);
                PrimaryPose(owner).DrawWeapon(owner, TextureAssets.Item[item].Value, Color.Lerp(lightColor, Color.White, .48f));
            }
            if (!Channeling)
                progress *= 1f - MathHelper.Clamp((age - DescentStart) / (float)PrimaryDescentTicks, 0f, 1f);
            MartialTechniqueSprites.Pulse(TechniqueSprite.YuBlossom, Projectile.Center,
                8f + 19f * progress, progress, .44f + progress * .44f);
            return false;
        }

        float ageFade = MathHelper.Clamp(1f - age / 48f, .3f, 1f);
        Vector2 size = Kind == YuUmbrellaAttackKind.Cannon ? new(58f, 66f) : new(39f, 28f);
        MartialTechniqueSprites.Draw(TechniqueSprite.YuBolt, Projectile.Center,
            MartialTechniqueSprites.Loop(age, 2), size, direction.ToRotation(), Color.White * ageFade,
            new Vector2(42f / 64f, .5f));
        if (Homing)
            DustArt.Ring(Projectile.Center, 8f, 8, Pink * (.62f * ageFade), 1.1f, age * .18f);
        return false;
    }
}
