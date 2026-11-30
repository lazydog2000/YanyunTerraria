using System;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common.Growth;

internal readonly record struct ExplorationTarget(ExplorationResult Action, Vector2 Position, int Index = -1);

internal static class ExplorationTargets
{
    internal const int StarGraspRange = 24 * 16;
    internal const int TaijiRange = 12 * 16;
    internal const int TaijiCombatRange = 6 * 16;

    internal static ExplorationTarget? Find(Player player, ExplorationSkill skill, Vector2 aim)
    {
        if (!float.IsFinite(aim.X) || !float.IsFinite(aim.Y) || aim.X < 16 || aim.Y < 16
            || aim.X >= (Main.maxTilesX - 1) * 16 || aim.Y >= (Main.maxTilesY - 1) * 16)
            return null;

        int range = skill == ExplorationSkill.StarGrasp ? StarGraspRange : TaijiRange;
        if (Vector2.DistanceSquared(player.Center, aim) > range * range)
            return null;

        Point location = aim.ToTileCoordinates();
        if (!WorldGen.InWorld(location.X, location.Y, 2))
            return null;
        Tile tile = Main.tile[location.X, location.Y];
        Vector2 tileCenter = location.ToWorldCoordinates();
        return skill == ExplorationSkill.StarGrasp
            ? FindStarGrasp(player, aim, tile, tileCenter)
            : FindTaiji(player, aim, tile, tileCenter);
    }

    private static ExplorationTarget? FindStarGrasp(Player player, Vector2 aim, Tile tile, Vector2 tileCenter)
    {
        if (tile.HasUnactuatedTile && tile.TileType is TileID.Switches or TileID.Lever
            && CanReach(player, tileCenter, StarGraspRange))
            return new(ExplorationResult.Switch, tileCenter);

        ExplorationTarget? best = null;
        float bestDistance = float.MaxValue;
        for (int index = 0; index < Main.maxItems; index++)
        {
            Item item = Main.item[index];
            if (!CanPull(player, item) || !UnderCursor(item, aim)
                || !CanReach(player, item.Center, StarGraspRange))
                continue;
            float distance = Vector2.DistanceSquared(item.Center, aim);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = new(ExplorationResult.Pull, item.Center, index);
            }
        }
        if (best.HasValue)
            return best;

        foreach (NPC npc in Main.ActiveNPCs)
        {
            // Vanilla's Granite Golem winds up its defensive curl with negative ai[2].
            if (npc.type == NPCID.GraniteGolem && npc.ai[2] < 0 && npc.dontTakeDamage
                && UnderCursor(npc, aim) && CanReach(player, npc.Center, StarGraspRange))
                return new(ExplorationResult.BreakGuard, npc.Center, npc.whoAmI);
        }
        return null;
    }

    internal static bool CanPull(Player player, Item item) =>
        item.active && !item.IsAir && !item.instanced && !item.beingGrabbed && !item.shimmered
        && item.noGrabDelay == 0 && item.shimmerTime == 0
        && (item.playerIndexTheItemIsReservedFor == Main.maxPlayers
            || item.playerIndexTheItemIsReservedFor == player.whoAmI)
        && !player.Hitbox.Intersects(item.Hitbox)
        && player.CanAcceptItemIntoInventory(item) && ItemLoader.CanPickup(item, player);

    private static ExplorationTarget? FindTaiji(Player player, Vector2 aim, Tile tile, Vector2 tileCenter)
    {
        foreach (Projectile projectile in Main.ActiveProjectiles)
        {
            if (CanReflect(player, projectile) && UnderCursor(projectile, aim)
                && CanReach(player, projectile.Center, TaijiCombatRange))
                return new(ExplorationResult.Reflect, projectile.Center, projectile.whoAmI);
        }
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (CanPush(npc) && UnderCursor(npc, aim) && CanReach(player, npc.Center, TaijiCombatRange))
                return new(ExplorationResult.Push, npc.Center, npc.whoAmI);
        }
        if (BoundaryStoneTravelSystem.HasActiveBoss())
            return null;

        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (IsThreat(npc) && CanReach(player, npc.Center, TaijiCombatRange))
                return null;
        }
        if (tile.HasUnactuatedTile && tile.TileType is TileID.Trees or TileID.PalmTree
            && TileID.Sets.IsShakeable[tile.TileType] && CanReach(player, tileCenter, TaijiRange))
            return new(ExplorationResult.Tree, tileCenter);

        foreach (NPC npc in Main.ActiveNPCs)
        {
            if ((npc.type is NPCID.Goldfish or NPCID.GoldGoldfish or NPCID.Pupfish)
                && npc.wet && !npc.lavaWet && !npc.honeyWet && !npc.shimmerWet
                && UnderCursor(npc, aim) && CanReach(player, npc.Center, TaijiRange))
                return new(ExplorationResult.Fish, npc.Center, npc.whoAmI);
        }
        return null;
    }

    internal static bool CanReflect(Player player, Projectile projectile) =>
        projectile.active && projectile.hostile && !projectile.friendly && projectile.damage > 0
        && projectile.owner == Main.myPlayer && projectile.tileCollide
        && projectile.type is ProjectileID.SkeletonBone or ProjectileID.JavelinHostile
        && Vector2.Dot(projectile.velocity, player.Center - projectile.Center) > 0;

    private static bool IsThreat(NPC npc) => !npc.friendly && npc.damage > 0 && npc.life > 0;

    private static bool CanPush(NPC npc) => IsThreat(npc) && !npc.boss && npc.realLife < 0
        && !npc.dontTakeDamage && !npc.noTileCollide && npc.knockBackResist > 0 && npc.width <= 40 && npc.height <= 48;

    private static bool UnderCursor(Entity entity, Vector2 aim)
    {
        Rectangle area = entity.Hitbox;
        area.Inflate(7, 7);
        return area.Contains(aim.ToPoint());
    }

    private static bool CanReach(Player player, Vector2 point, int range) =>
        Vector2.DistanceSquared(player.Center, point) <= range * range
        && Collision.CanHitLine(player.Center, 1, 1, point, 1, 1);

    internal static void Apply(Player player, ExplorationTarget target)
    {
        switch (target.Action)
        {
            case ExplorationResult.Pull:
                Item item = Main.item[target.Index];
                item.Center = player.Center;
                item.velocity = Vector2.Zero;
                item.playerIndexTheItemIsReservedFor = player.whoAmI;
                item.timeSinceTheItemHasBeenReservedForSomeone = 0;
                if (Main.netMode == NetmodeID.Server)
                {
                    NetMessage.SendData(MessageID.SyncItem, number: target.Index);
                    NetMessage.SendData(MessageID.ItemOwner, number: target.Index);
                }
                break;
            case ExplorationResult.Switch:
                Point switchTile = target.Position.ToTileCoordinates();
                Wiring.SetCurrentUser(player.whoAmI);
                try
                {
                    Wiring.HitSwitchAndSync(switchTile.X, switchTile.Y);
                }
                finally
                {
                    Wiring.SetCurrentUser(Main.myPlayer);
                }
                break;
            case ExplorationResult.BreakGuard:
                NPC golem = Main.npc[target.Index];
                golem.ai[2] = 0;
                golem.dontTakeDamage = false;
                golem.netUpdate = true;
                break;
            case ExplorationResult.Tree:
                Point treeTile = target.Position.ToTileCoordinates();
                // A failed chop invokes the vanilla one-shake-per-tree rules and retains the tile.
                WorldGen.KillTile(treeTile.X, treeTile.Y, fail: true);
                break;
            case ExplorationResult.Fish:
            case ExplorationResult.Push:
                NPC npc = Main.npc[target.Index];
                float direction = npc.Center.X >= player.Center.X ? 1f : -1f;
                float strength = target.Action == ExplorationResult.Fish ? 4f : 4f + 4f * Math.Min(1f, npc.knockBackResist);
                npc.velocity = new Vector2(direction * strength, -3f);
                npc.netUpdate = true;
                break;
            case ExplorationResult.Reflect:
                Projectile incoming = Main.projectile[target.Index];
                Vector2 position = incoming.Center;
                Vector2 velocity = -incoming.velocity.SafeNormalize(Vector2.UnitX * player.direction)
                    * Math.Clamp(incoming.velocity.Length(), 5f, 12f);
                int damage = Math.Clamp(incoming.damage, 1, 45);
                int art = incoming.type == ProjectileID.JavelinHostile ? 1 : 0;
                incoming.Kill();
                int returned = Projectile.NewProjectile(player.GetSource_FromThis("Taiji"), position, velocity,
                    ModContent.ProjectileType<TaijiReturn>(), damage, 2f, player.whoAmI, art);
                if (Main.netMode == NetmodeID.Server && (uint)returned < Main.maxProjectiles)
                {
                    // The native spawn initializes these arguments only on the projectile owner's machine.
                    Main.projectile[returned].ai[0] = art;
                    NetMessage.SendData(MessageID.SyncProjectile, number: returned);
                }
                break;
        }
    }
}
