using System;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.NPCs.Bosses;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common.Growth;

// These values are character save and packet IDs. Keep them stable.
public enum InnerWay : byte
{
    None,
    YizuiQianqiu,
    WumingXinfa,
    QianyingYihu,
    HuashangYueling,
    JunchenYao,
    XiangheGe,
    ChangshengWuxiang,
    MinghuiTongchen,
    YishuiGe,
    SishiWuchang,
    GuiyanJing,
    ZhengrenGui,
    NuzhanMa
}

public static class InnerWayCatalog
{
    public const int BookCount = (int)InnerWay.NuzhanMa;
    public const int MaxSlots = 4;
    public const int MaxRank = 6;
    internal const string Text = "Mods.DrunkenTwinForms.InnerWays.";
    internal const int NotesPerBreakthrough = 2;

    private static readonly MaterialCost[] BreakthroughMaterials =
    {
        new(3, ItemID.DemoniteBar, ItemID.CrimtaneBar),
        new(5, ItemID.Bone, ItemID.BeeWax),
        new(4, ItemID.CobaltBar, ItemID.PalladiumBar),
        new(4, ItemID.HallowedBar, ItemID.SoulofMight, ItemID.SoulofSight, ItemID.SoulofFright),
        new(4, ItemID.ChlorophyteBar, ItemID.Ectoplasm),
        new(3, ItemID.BeetleHusk, ItemID.FragmentSolar, ItemID.FragmentVortex, ItemID.FragmentNebula, ItemID.FragmentStardust)
    };

    public static bool IsBook(InnerWay way) => way is >= InnerWay.YizuiQianqiu and <= InnerWay.NuzhanMa;
    public static int SlotsAtStage(int stage) => stage >= 5 ? 4 : stage >= 2 ? 3 : 2;
    public static int RankAtStage(int stage) => stage switch
    {
        >= 7 => 6, >= 5 => 5, >= 3 => 4, 2 => 3, 1 => 2, _ => 1
    };

    public static int BookItemType(InnerWay way) => way switch
    {
        InnerWay.YizuiQianqiu => ModContent.ItemType<YizuiQianqiu>(),
        InnerWay.WumingXinfa => ModContent.ItemType<WumingXinfa>(),
        InnerWay.QianyingYihu => ModContent.ItemType<QianyingYihu>(),
        InnerWay.HuashangYueling => ModContent.ItemType<HuashangYueling>(),
        InnerWay.JunchenYao => ModContent.ItemType<JunchenYao>(),
        InnerWay.XiangheGe => ModContent.ItemType<XiangheGe>(),
        InnerWay.ChangshengWuxiang => ModContent.ItemType<ChangshengWuxiang>(),
        InnerWay.MinghuiTongchen => ModContent.ItemType<MinghuiTongchen>(),
        InnerWay.YishuiGe => ModContent.ItemType<YishuiGe>(),
        InnerWay.SishiWuchang => ModContent.ItemType<SishiWuchang>(),
        InnerWay.GuiyanJing => ModContent.ItemType<GuiyanJing>(),
        InnerWay.ZhengrenGui => ModContent.ItemType<ZhengrenGui>(),
        InnerWay.NuzhanMa => ModContent.ItemType<NuzhanMa>(),
        _ => ItemID.None
    };

    public static string BreakthroughCostText(int rank) =>
        rank is >= 1 and <= MaxRank ? DustProgression.ListCost(BreakthroughCost(rank)) : string.Empty;

    internal static MaterialCost BreakthroughMaterial(int rank) => BreakthroughMaterials[rank - 1];

    internal static MaterialCost[] BreakthroughCost(int rank) => new[]
    {
        new MaterialCost(NotesPerBreakthrough, ModContent.ItemType<InnerWayNotes>(),
            ModContent.ItemType<ShadowPuppetTrainingNotes>()),
        BreakthroughMaterial(rank)
    };

    internal static (int Stage, MaterialCost Material) StudyRecipe(InnerWay way) => way switch
    {
        InnerWay.YizuiQianqiu => (0, new(3, ItemID.Silk)),
        InnerWay.WumingXinfa => (0, new(4, ItemID.IronBar, ItemID.LeadBar)),
        InnerWay.QianyingYihu => (0, new(8, ItemID.Cobweb)),
        InnerWay.HuashangYueling => (0, new(3, ItemID.Daybloom)),
        InnerWay.JunchenYao => (0, new(3, ItemID.Mushroom)),
        InnerWay.XiangheGe => (0, new(3, ItemID.FallenStar)),
        InnerWay.ChangshengWuxiang => (1, new(4, ItemID.DemoniteBar, ItemID.CrimtaneBar)),
        InnerWay.MinghuiTongchen => (2, new(6, ItemID.Bone, ItemID.BeeWax)),
        InnerWay.YishuiGe => (5, new(5, ItemID.HallowedBar)),
        InnerWay.SishiWuchang => (5, new(5, ItemID.SoulofMight, ItemID.SoulofSight, ItemID.SoulofFright)),
        InnerWay.GuiyanJing => (6, new(5, ItemID.ChlorophyteBar, ItemID.Ectoplasm)),
        InnerWay.ZhengrenGui => (0, new(3, ItemID.FallenStar)),
        InnerWay.NuzhanMa => (3, new(5, ItemID.CobaltBar, ItemID.PalladiumBar)),
        _ => throw new ArgumentOutOfRangeException(nameof(way))
    };

    internal static Condition RequiresStage(int stage) =>
        new(Language.GetText(Text + "Stage" + stage), () => DustProgression.Stage >= stage);
}
