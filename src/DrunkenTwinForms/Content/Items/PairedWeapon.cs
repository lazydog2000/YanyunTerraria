using Terraria.ID;

namespace DrunkenTwinForms.Content.Items;

internal enum PairedSchool : byte { Ying, Ting, Wei, Jun, Feng, Yuan }
internal enum PairedWeaponForm : byte { Sword, Spear, Greatblade, Sabre, Blades, Dart, Gauntlet }

public abstract class PairedWeapon : MartialWeapon
{
    internal abstract PairedSchool School { get; }
    internal abstract PairedWeaponForm Form { get; }
    internal abstract (int Damage, float Knockback, int Bars, int Gem, int Gems) WeaponStats { get; }

    protected sealed override void SetWeaponDefaults()
    {
        base.SetWeaponDefaults();
        Item.damage = WeaponStats.Damage;
        Item.knockBack = WeaponStats.Knockback;
        Item.width = Item.height = Form is PairedWeaponForm.Spear or PairedWeaponForm.Greatblade ? 48 : 40;
        Item.useTime = Item.useAnimation = 10;
    }

    public sealed override void AddRecipes()
    {
        var (_, _, bars, gem, gems) = WeaponStats;
        CreateRecipe().AddRecipeGroup(RecipeGroupID.IronBar, bars).AddIngredient(ItemID.Silk, 2)
            .AddIngredient(gem, gems).AddTile(TileID.Anvils).Register();
    }
}

public sealed class YingSword : PairedWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.YingSword;
    internal override PairedSchool School => PairedSchool.Ying;
    internal override PairedWeaponForm Form => PairedWeaponForm.Sword;
    internal override (int, float, int, int, int) WeaponStats => (18, 2.8f, 7, ItemID.Amethyst, 2);
}

public sealed class YingSpear : PairedWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.YingSpear;
    internal override PairedSchool School => PairedSchool.Ying;
    internal override PairedWeaponForm Form => PairedWeaponForm.Spear;
    internal override (int, float, int, int, int) WeaponStats => (17, 3.3f, 8, ItemID.Amethyst, 2);
}

public sealed class TingSpear : PairedWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.TingSpear;
    internal override PairedSchool School => PairedSchool.Ting;
    internal override PairedWeaponForm Form => PairedWeaponForm.Spear;
    internal override (int, float, int, int, int) WeaponStats => (17, 3.6f, 9, ItemID.Sapphire, 2);
}

public sealed class WeiGreatblade : PairedWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.WeiGreatblade;
    internal override PairedSchool School => PairedSchool.Wei;
    internal override PairedWeaponForm Form => PairedWeaponForm.Greatblade;
    internal override (int, float, int, int, int) WeaponStats => (23, 5f, 10, ItemID.Topaz, 2);
}

public sealed class WeiSpear : PairedWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.WeiSpear;
    internal override PairedSchool School => PairedSchool.Wei;
    internal override PairedWeaponForm Form => PairedWeaponForm.Spear;
    internal override (int, float, int, int, int) WeaponStats => (18, 4.2f, 8, ItemID.Topaz, 2);
}

public sealed class JunSabre : PairedWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.JunSabre;
    internal override PairedSchool School => PairedSchool.Jun;
    internal override PairedWeaponForm Form => PairedWeaponForm.Sabre;
    internal override (int, float, int, int, int) WeaponStats => (19, 3.2f, 7, ItemID.Diamond, 1);
}

public sealed class JunGreatblade : PairedWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.JunGreatblade;
    internal override PairedSchool School => PairedSchool.Jun;
    internal override PairedWeaponForm Form => PairedWeaponForm.Greatblade;
    internal override (int, float, int, int, int) WeaponStats => (25, 5.4f, 10, ItemID.Diamond, 1);
}

public sealed class FengBlades : PairedWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.FengBlades;
    internal override PairedSchool School => PairedSchool.Feng;
    internal override PairedWeaponForm Form => PairedWeaponForm.Blades;
    internal override (int, float, int, int, int) WeaponStats => (15, 2.2f, 7, ItemID.Ruby, 2);
}

public sealed class FengDart : PairedWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.FengDart;
    internal override PairedSchool School => PairedSchool.Feng;
    internal override PairedWeaponForm Form => PairedWeaponForm.Dart;
    internal override (int, float, int, int, int) WeaponStats => (16, 2.1f, 5, ItemID.Ruby, 2);
}

public sealed class YuanGauntlets : PairedWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.YuanGauntlets;
    internal override PairedSchool School => PairedSchool.Yuan;
    internal override PairedWeaponForm Form => PairedWeaponForm.Gauntlet;
    internal override (int, float, int, int, int) WeaponStats => (18, 3.8f, 8, ItemID.Emerald, 2);
}

public sealed class YuanDart : PairedWeapon
{
    internal override MartialWeaponKind Kind => MartialWeaponKind.YuanDart;
    internal override PairedSchool School => PairedSchool.Yuan;
    internal override PairedWeaponForm Form => PairedWeaponForm.Dart;
    internal override (int, float, int, int, int) WeaponStats => (16, 2.6f, 5, ItemID.Emerald, 2);
}
