using System;
using System.IO;
using DrunkenTwinForms.Content.Items;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common.Growth;

internal static class GrowthItemReceipt
{
    internal const byte Opcode = 125;
    internal const byte Payment = 139;

    internal static void Consume(Player player, int slot, int amount = 1)
    {
        Item item = player.inventory[slot];
        int type = item.type;
        item.stack -= amount;
        if (item.stack == 0)
            player.inventory[slot] = new Item();
        DustProgression.SyncSlot(player, slot);

        bool legacy = IsLegacyItem(type);
        using var packet = SharedEntryProtocol.BeginOwnerResponse(legacy ? Opcode : Payment, player);
        if (packet == null)
            return;
        packet.Write((byte)slot);
        packet.Write(type);
        if (!legacy)
            packet.Write((ushort)amount);
        packet.Send(player.whoAmI);
    }

    internal static void TrackPayment(Player player, MaterialCost[] costs)
    {
        var session = player.GetModPlayer<SharedEntryPlayer>();
        for (int slot = 0; slot < DustProgression.BackpackSlots; slot++)
        {
            var item = player.inventory[slot];
            if (!item.IsAir && Array.Exists(costs, cost => cost.Matches(item.type)))
                session.TrackPendingItem(slot);
        }
    }

    private static bool IsLegacyItem(int type) => type == ModContent.ItemType<WindSenseWhistle>()
        || type == ModContent.ItemType<JuyuanDraught>() || type == ModContent.ItemType<NingshenDraught>();

    internal static Action Read(BinaryReader reader, bool payment = false)
    {
        if (!SharedEntryProtocol.ExactLength(reader, payment ? 7 : 5))
            return null;
        int slot = reader.ReadByte();
        int type = reader.ReadInt32();
        int amount = payment ? reader.ReadUInt16() : 1;
        if (slot >= DustProgression.BackpackSlots || type <= ItemID.None || type >= ItemLoader.ItemCount
            || amount == 0 || !payment && !IsLegacyItem(type))
            return null;
        return () =>
        {
            var player = Main.LocalPlayer;
            // Without server-side characters, vanilla SyncEquipment skips the owner's inventory.
            var session = player.GetModPlayer<SharedEntryPlayer>();
            Item item = payment ? session.PendingItem(slot, type) : session.TakePendingItem(slot, type);
            if (item is { IsAir: false } && item.type == type && !Main.ServerSideCharacter)
            {
                item.stack -= amount;
                if (item.stack <= 0)
                {
                    item.TurnToAir();
                    session.TakePendingItem(slot, type);
                }
                if (Main.playerInventory)
                    Recipe.FindRecipes();
            }
        };
    }
}
