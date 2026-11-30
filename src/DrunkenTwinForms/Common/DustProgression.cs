using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;

namespace DrunkenTwinForms.Common;

internal enum JournalAction : byte { Open, Forge }
internal enum JournalResult : byte { None, Forged, NeedMaterials, AtLimit, NeedAnvil, NeedWeapon, NeedBook, SelectionChanged, DuplicateRequest }

internal readonly record struct ForgeSelection(
    int Slot, int ItemType, int Prefix, int Tier, int Stage, Guid InstanceId);

internal sealed class MaterialCost
{
    public readonly int Count;
    public readonly int[] Types;

    public MaterialCost(int count, params int[] types)
    {
        Count = count;
        Types = types;
    }

    public bool Matches(int type) => Array.IndexOf(Types, type) >= 0;
    public override string ToString() => string.Join("/", Array.ConvertAll(Types, Lang.GetItemNameValue)) + " ×" + Count;
}

internal static class DustProgression
{
    internal const int BackpackSlots = 50;
    internal const int MaxTier = 8;
    internal const int FirstHardAnvilTier = 4;
    internal static readonly int[] Floor = { 1, 11, 23, 35, 51, 61, 73, 83, 93 };
    internal static readonly int[] Ceiling = { 10, 22, 34, 50, 60, 72, 82, 92, 100 };
    internal static readonly float[] TemperPower = { 1f, 1.42f, 1.92f, 2.65f, 3.35f, 4.25f, 5.3f, 6.55f, 8.1f };

    internal static string T(string name, params object[] values) =>
        Language.GetTextValue("Mods.DrunkenTwinForms.Dust." + name, values);

    internal static string Skill(string weapon, string effect) =>
        Language.GetTextValue($"Mods.DrunkenTwinForms.WeaponSkills.{weapon}.{effect}");

    internal static int Stage => NPC.downedMoonlord ? 8 : NPC.downedGolemBoss ? 7 : NPC.downedPlantBoss ? 6 :
        NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3 ? 5 :
        NPC.downedMechBoss1 || NPC.downedMechBoss2 || NPC.downedMechBoss3 ? 4 :
        Main.hardMode ? 3 : NPC.downedBoss3 ? 2 : NPC.downedBoss2 ? 1 : 0;

    private static readonly MaterialCost[][] ForgeCost = {
        Array.Empty<MaterialCost>(),
        new[]{ new MaterialCost(8, ItemID.DemoniteBar, ItemID.CrimtaneBar), new MaterialCost(4, ItemID.ShadowScale, ItemID.TissueSample) },
        new[]{ new MaterialCost(15, ItemID.Bone), new MaterialCost(3, ItemID.Silk) },
        new[]{ new MaterialCost(8, ItemID.CobaltBar, ItemID.PalladiumBar) },
        new[]{ new MaterialCost(6, ItemID.HallowedBar) },
        new[]{ new MaterialCost(2, ItemID.SoulofMight), new MaterialCost(2, ItemID.SoulofSight), new MaterialCost(2, ItemID.SoulofFright) },
        new[]{ new MaterialCost(6, ItemID.ChlorophyteBar), new MaterialCost(4, ItemID.JungleSpores) },
        new[]{ new MaterialCost(2, ItemID.BeetleHusk), new MaterialCost(4, ItemID.ChlorophyteBar) },
        new[]{ new MaterialCost(4, ItemID.LunarBar), new MaterialCost(8, ItemID.FragmentSolar, ItemID.FragmentVortex, ItemID.FragmentNebula, ItemID.FragmentStardust) }
    };

    internal static MaterialCost[] ForgePrice(int stage, int known) =>
        stage == 0 || stage > known ? ForgeCost[stage] : new[] { new MaterialCost(2, ForgeCost[stage][0].Types) };

    internal static string ListCost(MaterialCost[] costs) => string.Join(" + ", (IEnumerable<MaterialCost>)costs);

    // Recipes use disjoint ingredient groups. Check every group before changing any stack.
    internal static bool Pay(Player player, MaterialCost[] cost, bool sendGrowthReceipt = false)
    {
        foreach (MaterialCost ingredient in cost)
        {
            int available = 0;
            for (int slot = 0; slot < BackpackSlots; slot++)
            {
                Item item = player.inventory[slot];
                if (!item.IsAir && ingredient.Matches(item.type))
                    available += item.stack;
            }

            if (available < ingredient.Count)
                return false;
        }

        foreach (MaterialCost ingredient in cost)
        {
            int remaining = ingredient.Count;
            for (int slot = 0; slot < BackpackSlots && remaining > 0; slot++)
            {
                Item item = player.inventory[slot];
                if (item.IsAir || !ingredient.Matches(item.type))
                    continue;

                int used = Math.Min(item.stack, remaining);
                remaining -= used;
                if (sendGrowthReceipt)
                    Growth.GrowthItemReceipt.Consume(player, slot, used);
                else
                {
                    item.stack -= used;
                    if (item.stack == 0)
                        item.TurnToAir();
                    SyncSlot(player, slot);
                }
            }
        }

        return true;
    }

    internal static void SyncSlot(Player player, int slot)
    {
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncEquipment, -1, -1, null, player.whoAmI, slot, player.inventory[slot].prefix);
    }

    internal static bool NearAnvil(Player player, int stage)
    {
        Point center = player.Center.ToTileCoordinates();
        for (int x = center.X - 5; x <= center.X + 5; x++)
        {
            for (int y = center.Y - 4; y <= center.Y + 4; y++)
            {
                if (!WorldGen.InWorld(x, y, 2))
                    continue;

                var tile = Main.tile[x, y];
                if (tile.HasUnactuatedTile && (tile.TileType == TileID.MythrilAnvil ||
                    stage < FirstHardAnvilTier && tile.TileType == TileID.Anvils))
                    return true;
            }
        }

        return false;
    }
}
