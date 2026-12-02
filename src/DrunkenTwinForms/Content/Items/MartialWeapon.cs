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
    HongSpear,
    YingSword,
    YingSpear,
    TingSpear,
    WeiGreatblade,
    WeiSpear,
    JunSabre,
    JunGreatblade,
    FengBlades,
    FengDart,
    YuanGauntlets,
    YuanDart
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

    public sealed override bool AltFunctionUse(Player player) => Kind switch
    {
        MartialWeaponKind.YuFan => player.whoAmI != Main.myPlayer
            || player.GetModPlayer<MartialCombatPlayer>().CanUseYuFollowUpAt(Main.MouseWorld),
        MartialWeaponKind.TingSpear => true,
        MartialWeaponKind.YiFan or MartialWeaponKind.YiDrum => player.whoAmI != Main.myPlayer
            || player.GetModPlayer<YiCombatPlayer>().CanRequest(YiInput.FollowUp),
        _ => false
    };

    public sealed override bool CanUseItem(Player player)
    {
        if (player.whoAmI != Main.myPlayer)
            return true;
        var combat = player.GetModPlayer<MartialCombatPlayer>();
        if (Kind is MartialWeaponKind.YiFan or MartialWeaponKind.YiDrum)
            return player.GetModPlayer<YiCombatPlayer>().CanRequest(player.altFunctionUse == 2 ? YiInput.FollowUp : YiInput.Primary);
        if (Kind == MartialWeaponKind.TingSpear && player.altFunctionUse == 2)
            return combat.CanChangeTingStance;
        return player.altFunctionUse == 2 ? combat.CanUseYuFollowUpAt(Main.MouseWorld) : combat.CanUsePrimaryFromItem;
    }

    public sealed override bool? CanAutoReuseItem(Player player) =>
        Kind is MartialWeaponKind.DustUmbrella or MartialWeaponKind.DustDart or MartialWeaponKind.YuFan or MartialWeaponKind.YuUmbrella
            or MartialWeaponKind.YiFan or MartialWeaponKind.YiDrum ? false : null;

    public sealed override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
        Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI == Main.myPlayer)
        {
            Vector2 aim = Main.dedServ ? velocity : Main.MouseWorld - player.MountedCenter;
            var combat = player.GetModPlayer<MartialCombatPlayer>();
            if (player.altFunctionUse == 2)
            {
                if (Kind == MartialWeaponKind.TingSpear)
                    combat.TryChangeTingStance(aim);
                else if (Kind == MartialWeaponKind.YuFan)
                    combat.TryUseYuFollowUp(aim);
                else if (Kind is MartialWeaponKind.YiFan or MartialWeaponKind.YiDrum)
                    player.GetModPlayer<YiCombatPlayer>().Submit(YiInput.FollowUp, aim);
            }
            else
                combat.TryUsePrimaryFromItem(aim);
        }

        return false;
    }
}

