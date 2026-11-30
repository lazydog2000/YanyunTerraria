using System;
using System.Collections.Generic;
using DrunkenTwinForms.Common.Systems;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common.Growth;

public sealed partial class CombatMysticPlayer
{
    private sealed class Cast(CombatMystic art, int rank, int direction, int power, NPC target)
    {
        internal readonly CombatMystic Art = art;
        internal readonly int Rank = rank, Direction = direction, Power = power;
        internal readonly NPC Target = target;
        internal readonly int TargetType = target?.type ?? 0;
        internal int Age, LandedAt;
    }

    private readonly ulong[] cooldownUntil = new ulong[(int)CombatMystic.GoldenBody + 1];
    private Cast cast;
    private ulong roarUntil, shieldUntil;
    private int roarRank, shield;
    private object markOwner = new();

    private MysticResult TryCast(Vector2 aim, out CombatMystic art)
    {
        art = Equipped(SelectedSlot);
        if (art == CombatMystic.None)
            return MysticResult.Empty;
        int rank = EffectiveRank(art);
        if (rank == 0)
            return MysticResult.Stage;
        if (cast != null || Player.itemAnimation > 0
            || ((art is CombatMystic.ToadLeap or CombatMystic.VoidFinger)
                && (Player.mount.Active || Player.grapCount > 0)))
            return MysticResult.Busy;
        if (Main.GameUpdateCount < cooldownUntil[(int)art])
            return MysticResult.Cooldown;
        if (!MartialCombatMath.Finite(aim) || Math.Abs(aim.X) > 4096 || Math.Abs(aim.Y) > 4096)
            return MysticResult.NoTarget;

        NPC target = null;
        if (art == CombatMystic.VoidFinger)
        {
            Vector2 point = Player.Center + (aim.LengthSquared() > 224 * 224 ? aim.SafeNormalize(Vector2.Zero) * 224 : aim);
            target = MartialCombatMath.NearestEnemy(Player.Center, 224, point, 100);
            if (target == null || (!TryBackPosition(target, out _) && !InFrontStrikeRange(target)))
                return MysticResult.NoTarget;
        }

        var rules = MysticRules.For(art);
        if (!Player.GetModPlayer<JingyuanPlayer>().TrySpend(rules.Cost))
            return MysticResult.NeedJingyuan;
        Player.GetModPlayer<InnerWayPlayer>().RefundMysticCast(rules.Cost);

        int direction = aim.X == 0 ? (Player.direction < 0 ? -1 : 1) : Math.Sign(aim.X);
        int basePower = art switch
        {
            CombatMystic.ToadLeap => 38,
            CombatMystic.VoidFinger => 55,
            CombatMystic.WineFlame => 36,
            CombatMystic.DrunkenMoon => 31,
            CombatMystic.LionRoar => 62,
            _ => 0
        };
        int power = (int)Player.GetTotalDamage(DamageClass.Generic).ApplyTo(basePower);
        cast = new Cast(art, rank, direction, power, target);
        cooldownUntil[(int)art] = Main.GameUpdateCount + (ulong)rules.Cooldown;
        CombatMysticCue.Spawn(Player, art, phase: 0, art == CombatMystic.ToadLeap ? Feet : Player.Center, direction);
        return MysticResult.None;
    }

    public override void PreUpdate()
    {
        if (!MartialCombatMath.Authority || cast is not { } action)
            return;
        if (!CanAct || (action.Art is CombatMystic.ToadLeap or CombatMystic.VoidFinger
            && (Player.mount.Active || Player.grapCount > 0)))
        {
            Finish(action, Player.Center);
            return;
        }

        action.Age++;
        switch (action.Art)
        {
            case CombatMystic.ToadLeap:
                UpdateLeap(action);
                return;
            case CombatMystic.VoidFinger when action.Age == 8:
                BackStrike(action);
                break;
            case CombatMystic.WineFlame when action.Age == 10:
                Impact(action, Player.Center);
                HitArea(action, Player.Center, action.Rank == 2 ? 152 : 128, 24, 1f, 1.5f);
                break;
            case CombatMystic.DrunkenMoon when action.Age is 7 or 14 or 22 || action.Age == 30 && action.Rank == 2:
                Impact(action, Player.Center);
                HitArea(action, Player.Center, 73, 28, Player.HasBuff(BuffID.Tipsy) ? 1.18f : 1f, 0);
                break;
            case CombatMystic.LionRoar when action.Age == 12:
                roarRank = action.Rank;
                roarUntil = Main.GameUpdateCount + (action.Rank == 2 ? 150u : 120u);
                Impact(action, Player.Center);
                HitArea(action, Player.Center, 124, 43, 1f, action.Rank == 2 ? 11 : 8);
                break;
            case CombatMystic.GoldenBody when action.Age == 6:
                shield = action.Rank == 2 ? 120 : 80;
                shieldUntil = Main.GameUpdateCount + (action.Rank == 2 ? 180u : 150u);
                Impact(action, Player.Center);
                break;
        }
        if (action.Age == EndTick(action))
            Finish(action, Player.Center);
    }

    private static int EndTick(Cast action) => action.Art switch
    {
        CombatMystic.VoidFinger => 19,
        CombatMystic.WineFlame => 24,
        CombatMystic.DrunkenMoon => action.Rank == 2 ? 39 : 31,
        CombatMystic.LionRoar => 28,
        _ => 19
    };

    private Vector2 Feet => Player.gravDir < 0 ? Player.Top : Player.Bottom;

    private void UpdateLeap(Cast action)
    {
        if (action.LandedAt != 0)
        {
            if (action.Age - action.LandedAt >= 8)
                Finish(action, Feet);
            return;
        }
        if (action.Age == 5)
            Move(new Vector2(action.Direction * 8, -8 * Player.gravDir));
        if (action.Age == 17)
            Move(new Vector2(action.Direction * 5, 14 * Player.gravDir));
        if (action.Age < 18)
            return;

        // The same tile collision rules as movement keep the impact on solid ground or a platform.
        Vector2 probe = new(0, Math.Max(2, Player.velocity.Y * Player.gravDir + 1) * Player.gravDir);
        Vector2 allowed = Collision.TileCollision(Player.position, probe, Player.width, Player.height,
            fallThrough: false, gravDir: (int)Player.gravDir);
        if (Math.Abs(allowed.Y) >= Math.Abs(probe.Y))
        {
            if (action.Age >= 49)
            {
                Report(MysticResult.Miss, action.Art);
                Finish(action, Feet);
            }
            return;
        }
        Vector2 ground = Feet + allowed;
        Impact(action, ground);
        HitArea(action, ground, action.Rank == 2 ? 88 : 68, 0, action.Rank == 2 ? 1.16f : 1f, 5);
        action.LandedAt = action.Age;
    }

    private void Move(Vector2 velocity)
    {
        Player.velocity = velocity;
        Player.fallStart = (int)(Player.position.Y / 16f);
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.PlayerControls, number: Player.whoAmI);
    }

    private void BackStrike(Cast action)
    {
        NPC target = action.Target;
        if (target == null || !ReferenceEquals(Main.npc[target.whoAmI], target) || target.type != action.TargetType
            || !MartialCombatMath.CanAutoTarget(target) || Vector2.DistanceSquared(Player.Center, target.Center) > 224 * 224
            || !MartialCombatMath.Visible(Player.Center, target))
        {
            Report(MysticResult.Miss, action.Art);
            return;
        }
        bool rear = TryBackPosition(target, out Vector2 destination);
        if (rear)
        {
            Player.Teleport(destination, TeleportationStyleID.RodOfDiscord);
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.TeleportEntity, number: 0, number2: Player.whoAmI,
                    number3: destination.X, number4: destination.Y, number5: TeleportationStyleID.RodOfDiscord);
        }
        else if (!InFrontStrikeRange(target))
        {
            Report(MysticResult.Miss, action.Art);
            return;
        }

        int direction = target.Center.X >= Player.Center.X ? 1 : -1;
        CombatMysticCue.Spawn(Player, action.Art, 1, target.Center, direction);
        int penetration = rear ? (action.Rank == 2 ? 42 : 28) : 10;
        NPC root = MartialCombatMath.Root(target);
        target.PlayerInteraction(Player.whoAmI);
        if (root != target)
            root.PlayerInteraction(Player.whoAmI);
        var modifiers = target.GetIncomingStrikeModifiers(DamageClass.Generic, direction);
        modifiers.ArmorPenetration += penetration + Player.GetTotalArmorPenetration(DamageClass.Generic);
        var hit = modifiers.ToHitInfo(action.Power * (rear ? 1f : .65f), false, 2f, false, Player.luck);
        if (target.StrikeNPC(hit, noPlayerInteraction: true) > 0)
        {
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendStrikeNPC(target, hit);
            BossPostureSystem.TryApplyMysticPressure(Player, root, rear ? (action.Rank == 2 ? 27 : 20) : 9);
        }
        if (!rear)
            Report(MysticResult.FrontalStrike, action.Art);
    }

    private bool TryBackPosition(NPC target, out Vector2 destination)
    {
        int facing = target.direction < 0 ? -1 : 1;
        float gap = target.width * .5f + Player.width * .5f + 8;
        Vector2 center = target.Center - new Vector2(facing * gap, 0);
        destination = center - Player.Size * .5f;
        return center == MartialCombatMath.KeepInWorld(center)
            && !Collision.SolidCollision(destination, Player.width, Player.height)
            && Collision.CanHitLine(Player.position, Player.width, Player.height, destination, Player.width, Player.height)
            && Collision.CanHitLine(destination, Player.width, Player.height, target.position, target.width, target.height);
    }

    private bool InFrontStrikeRange(NPC target) => MartialCombatMath.Near(Player.Center, 68, target.Hitbox);

    private void HitArea(Cast action, Vector2 origin, float reach, float halfHeight, float strength, float knockback)
    {
        var hitRoots = new HashSet<int>();
        Vector2 tip = origin + new Vector2(reach * action.Direction, 0);
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!MartialCombatMath.CanStrike(npc))
                continue;
            bool area = halfHeight == 0 ? MartialCombatMath.Near(origin, reach, npc.Hitbox)
                : (npc.Center.X - origin.X) * action.Direction >= -npc.width * .5f
                    && MartialCombatMath.Along(origin, tip, halfHeight, npc.Hitbox);
            Vector2 eye = halfHeight == 0 ? Player.Center : origin;
            if (!area || !MartialCombatMath.Visible(eye, npc))
                continue;
            NPC root = MartialCombatMath.Root(npc);
            if (!hitRoots.Add(root.whoAmI))
                continue;
            var attack = new MartialAttack(action.Power, knockback, 0, 0);
            if (!MartialCombatMath.Strike(Player, npc, origin, attack, strength, 1f))
                continue;
            SettleContact(action, npc, root);
        }
    }

    private void SettleContact(Cast action, NPC npc, NPC root)
    {
        if (!MartialCombatMath.CanAutoTarget(root))
            return;
        switch (action.Art)
        {
            case CombatMystic.ToadLeap:
                BossPostureSystem.TryApplyMysticPressure(Player, root, action.Rank == 2 ? 34 : 26);
                break;
            case CombatMystic.WineFlame:
                int burn = action.Rank == 2 ? 300 : 240;
                root.GetGlobalNPC<CombatMysticMarks>().Ignite(Player.whoAmI, markOwner, burn);
                root.AddBuff(BuffID.OnFire, burn);
                break;
            case CombatMystic.DrunkenMoon when root.GetGlobalNPC<CombatMysticMarks>().Consume(Player.whoAmI, markOwner):
                var burst = new MartialAttack(action.Rank == 2 ? 55 : 40, 2, 0, 0);
                MartialCombatMath.Strike(Player, npc, Player.Center, burst, 1f, 1f);
                CombatMysticCue.Spawn(Player, CombatMystic.WineFlame, 3, npc.Center, action.Direction);
                break;
        }
    }

    private void Impact(Cast action, Vector2 center) =>
        CombatMysticCue.Spawn(Player, action.Art, 1, center, action.Direction);

    private void Finish(Cast action, Vector2 center)
    {
        cast = null;
        CombatMysticCue.Spawn(Player, action.Art, 2, center, action.Direction);
    }

    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (!MartialCombatMath.Authority || modifiers.PvP)
            return;
        ulong now = Main.GameUpdateCount;
        if (now < roarUntil)
            modifiers.FinalDamage *= roarRank == 2 ? .5f : .6f;
        if (now >= shieldUntil)
            return;
        modifiers.Knockback *= 0;
        modifiers.ModifyHurtInfo += (ref Player.HurtInfo info) =>
        {
            int absorbed = Math.Min(shield, Math.Max(0, info.Damage - 1));
            info.Damage -= absorbed;
            shield -= absorbed;
        };
    }

    public override void UpdateDead()
    {
        cast = null;
        roarUntil = shieldUntil = 0;
        shield = 0;
    }

    private void ResetCombat()
    {
        UpdateDead();
        Array.Clear(cooldownUntil);
        markOwner = new object();
    }
}

public sealed class CombatMysticMarks : GlobalNPC
{
    public override bool InstancePerEntity => true;
    private Dictionary<int, (object Owner, ulong Until)> marks;

    public override void SetDefaults(NPC entity) => marks = null;

    internal void Ignite(int player, object owner, int duration) =>
        (marks ??= new())[player] = (owner, Main.GameUpdateCount + (ulong)duration);

    internal bool Consume(int player, object owner)
    {
        if (marks == null || !marks.TryGetValue(player, out var mark) || mark.Owner != owner)
            return false;
        marks.Remove(player);
        return Main.GameUpdateCount < mark.Until;
    }
}
