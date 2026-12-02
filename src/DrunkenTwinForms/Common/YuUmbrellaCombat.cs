using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using DrunkenTwinForms.Content.Projectiles;

namespace DrunkenTwinForms.Common;

internal static class YuUmbrellaCombat
{
    private const int PrimaryMana = 4;
    internal const int MartialMana = 10;
    internal const int SpecialMana = 6;
    internal const int MinimumBlossom = 30;
    private const float CannonRadius = 104f;
    private const float DungeonCannonRadius = 156f;

    internal static int PrimaryManaFor(MartialAttack attack) => attack.Dungeon ? PrimaryMana / 2 : PrimaryMana;

    internal static bool TryCast(Player owner, YuMove move, Vector2 direction, Vector2 target,
        MartialAttack attack, out int lockTicks)
    {
        lockTicks = 0;
        if (!MartialCombatMath.Authority || !MartialCombatMath.Available(owner)
            || owner.HeldItem.ModItem is not Content.Items.YuUmbrella || attack.Damage <= 0)
            return false;

        YuUmbrellaPlayer state = owner.GetModPlayer<YuUmbrellaPlayer>();
        if (state.ActivePrimary != null)
            return false;
        if (state.HasDeployedUmbrella && state.UsingBorrowedShortsword && move != YuMove.Primary)
            return false;
        direction = direction.SafeNormalize(Vector2.UnitX * owner.direction);
        IEntitySource source = owner.GetSource_ItemUse(owner.HeldItem);

        if (move == YuMove.Primary && state.HasDeployedUmbrella && state.UsingBorrowedShortsword)
        {
            Item copperSword = new();
            copperSword.SetDefaults(Terraria.ID.ItemID.CopperShortsword);
            MartialAttack borrowedAttack = new(owner.GetWeaponDamage(copperSword),
                owner.GetWeaponKnockback(copperSword, copperSword.knockBack),
                owner.GetWeaponCrit(copperSword), 0);
            if (borrowedAttack.Damage <= 0)
                return false;

            if (!YuUmbrellaAttack.Spawn(source, owner, YuUmbrellaAttackKind.ProxyStab,
                owner.MountedCenter, direction * 11f, borrowedAttack, power: 1f))
                return false;

            lockTicks = YuUmbrellaAttack.ProxyStabTicks;
            owner.itemTime = Math.Max(owner.itemTime, lockTicks);
            owner.itemAnimation = Math.Max(owner.itemAnimation, lockTicks);
            return true;
        }

        switch (move)
        {
            case YuMove.Primary:
                if (!owner.controlUseItem)
                    return false;
                int primaryMana = PrimaryManaFor(attack);
                int paidForPrimary = YuCasting.ManaCost(owner, primaryMana);
                if (!YuCasting.Pay(owner, primaryMana))
                    return false;
                Vector2? primaryAim = Vector2.DistanceSquared(owner.MountedCenter, target) >= 48f * 48f
                    ? target : null;
                if (!YuUmbrellaAttack.Spawn(source, owner, YuUmbrellaAttackKind.PrimaryCharge,
                    owner.MountedCenter, direction, attack, power: 0f, primaryAim: primaryAim))
                {
                    YuCasting.Restore(owner, paidForPrimary);
                    return false;
                }
                // The projectile releases this lock when the player finishes their descent.
                lockTicks = ushort.MaxValue;
                return true;

            case YuMove.Martial:
                int paidForMartial = YuCasting.ManaCost(owner, MartialMana);
                if (!YuCasting.Pay(owner, MartialMana))
                    return false;
                bool spawned = false;
                uint castId = unchecked((uint)Main.GameUpdateCount);
                float blastRadius = attack.Dungeon ? DungeonCannonRadius : CannonRadius;
                if (attack.Plantera)
                {
                    NPC first = MartialCombatMath.NearestEnemy(owner.MountedCenter, 650f, target, 300f)
                        ?? MartialCombatMath.NearestEnemy(owner.MountedCenter, 560f, owner.MountedCenter);
                    for (int shot = 0; shot < 3; shot++)
                    {
                        Vector2 shotDirection = direction.RotatedBy((shot - 1) * .12f);
                        NPC aim = shot == 0 ? first
                            : MartialCombatMath.NearestEnemy(owner.MountedCenter, 650f, target, 360f)
                                ?? first;
                        spawned |= YuUmbrellaAttack.Spawn(source, owner, YuUmbrellaAttackKind.Cannon,
                            owner.MountedCenter, shotDirection * 12f, attack, power: .38f,
                            targetNpc: aim, castId: castId, blastRadius: blastRadius);
                    }
                }
                else
                {
                    spawned = YuUmbrellaAttack.Spawn(source, owner, YuUmbrellaAttackKind.Cannon,
                        owner.MountedCenter, direction * 13f, attack, power: 1f,
                        castId: castId, blastRadius: blastRadius);
                }
                if (!spawned)
                {
                    YuCasting.Restore(owner, paidForMartial);
                    return false;
                }
                lockTicks = 12;
                return true;

            case YuMove.Special:
                if (state.HasDeployedUmbrella || state.Blossom < MinimumBlossom
                    || !YuCasting.CanPay(owner, SpecialMana))
                    return false;
                int specialMana = YuCasting.ManaCost(owner, SpecialMana);
                if (!YuCasting.Pay(owner, SpecialMana))
                    return false;
                lockTicks = 14;
                if (!MartialUmbrella.Deploy(source, owner, owner.MountedCenter, direction,
                    MartialUmbrellaKind.Yu, attack))
                {
                    YuCasting.Restore(owner, specialMana);
                    return false;
                }
                return true;

            default:
                return false;
        }
    }
}
