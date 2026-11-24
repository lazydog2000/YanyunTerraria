using DrunkenTwinForms.Common;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Items;

internal enum MartialWeaponKind : byte
{
    ZunKnuckles,
    ZunBlades,
    DustUmbrella,
    DustDart,
    LinFan,
    LinUmbrella,
    YuFan,
    YuUmbrella,
    YiFan,
    YiDrum,
    HongSword,
    HongSpear
}

/// <summary>The shared, direct-use weapon controls for every supported martial art.</summary>
public abstract class MartialWeapon : ModItem
{
    internal abstract MartialWeaponKind Kind { get; }

    public sealed override void SetDefaults()
    {
        Item.DamageType = DamageClass.MeleeNoSpeed;
        Item.noMelee = true;
        Item.noUseGraphic = true;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.useTime = 14;
        Item.useAnimation = 14;
        Item.useLimitPerAnimation = 1;
        Item.autoReuse = true;
        Item.shootSpeed = 1f;
        Item.shoot = ModContent.ProjectileType<MartialTechnique>();
        Item.rare = ItemRarityID.White;
        SetWeaponDefaults();
    }

    protected virtual void SetWeaponDefaults()
    {
        Item.width = 40;
        Item.height = 40;
        Item.damage = 15;
        Item.knockBack = 2.4f;
        Item.value = Item.sellPrice(silver: 18);
    }

    public sealed override bool AltFunctionUse(Player player) => Kind == MartialWeaponKind.YuFan
        && (player.whoAmI != Main.myPlayer
            || player.GetModPlayer<MartialCombatPlayer>().CanUseYuFollowUpAt(Main.MouseWorld));

    public sealed override bool CanUseItem(Player player)
    {
        if (player.whoAmI != Main.myPlayer)
            return true;
        var combat = player.GetModPlayer<MartialCombatPlayer>();
        return player.altFunctionUse == 2 ? combat.CanUseYuFollowUpAt(Main.MouseWorld) : combat.CanUsePrimaryFromItem;
    }

    public sealed override bool? CanAutoReuseItem(Player player) =>
        Kind is MartialWeaponKind.DustUmbrella or MartialWeaponKind.YuFan or MartialWeaponKind.YuUmbrella ? false : null;

    public sealed override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
        Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI == Main.myPlayer)
        {
            Vector2 aim = Main.dedServ ? velocity : Main.MouseWorld - player.MountedCenter;
            var combat = player.GetModPlayer<MartialCombatPlayer>();
            if (player.altFunctionUse == 2 && Kind == MartialWeaponKind.YuFan)
                combat.TryUseYuFollowUp(aim);
            else
                combat.TryUsePrimaryFromItem(aim);
        }

        return false;
    }
}

