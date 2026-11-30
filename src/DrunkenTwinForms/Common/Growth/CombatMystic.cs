using Terraria;
using Terraria.Localization;

namespace DrunkenTwinForms.Common.Growth;

public enum CombatMystic : byte
{
    None, ToadLeap, VoidFinger, WineFlame, DrunkenMoon, LionRoar, GoldenBody
}

internal readonly record struct MysticRules(int Cost, int LearnStage, int RefineStage, int Cooldown)
{
    internal static MysticRules For(CombatMystic art) => art switch
    {
        CombatMystic.ToadLeap => new(25, 1, 2, 120),
        CombatMystic.VoidFinger => new(25, 2, 3, 120),
        CombatMystic.WineFlame => new(30, 2, 3, 150),
        CombatMystic.DrunkenMoon => new(25, 4, 5, 120),
        CombatMystic.LionRoar => new(35, 6, 7, 300),
        CombatMystic.GoldenBody => new(40, 6, 7, 360),
        _ => default
    };

    internal static bool Known(CombatMystic art) => art is >= CombatMystic.ToadLeap and <= CombatMystic.GoldenBody;

    internal static string Text(string key, params object[] args) =>
        Language.GetTextValue("Mods.DrunkenTwinForms.CombatMystics." + key, args);

    internal static string Name(CombatMystic art) => Text("Names." + art);
}

internal enum MysticResult : byte
{
    None, Learned, Refined, Selected, Equipped, Empty, Stage, AlreadyRefined, AtStone,
    BossActive, Busy, Cooldown, NeedJingyuan, NoTarget, Miss, FrontalStrike, OnlyOneSlot, Joining
}
