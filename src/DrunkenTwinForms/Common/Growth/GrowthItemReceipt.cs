using System;
using System.IO;
using DrunkenTwinForms.Content.Items;
using Terraria;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common.Growth;

internal static class GrowthItemReceipt
{
    internal const byte Opcode = 125;

    internal static void Consume(Player player, int slot)
    {
        Item item = player.inventory[slot];
        int type = item.type;
        if (--item.stack == 0)
            player.inventory[slot] = new Item();
        DustProgression.SyncSlot(player, slot);

        using var packet = SharedEntryProtocol.BeginOwnerResponse(Opcode, player);
        if (packet == null)
            return;
        packet.Write((byte)slot);
        packet.Write(type);
        packet.Send(player.whoAmI);
    }

    internal static Action Read(BinaryReader reader)
    {
        if (!SharedEntryProtocol.ExactLength(reader, 5))
            return null;
        int slot = reader.ReadByte();
        int type = reader.ReadInt32();
        if (slot >= DustProgression.BackpackSlots
            || (ItemLoader.GetItem(type) is not WindSenseWhistle && type != ModContent.ItemType<JuyuanDraught>()
                && type != ModContent.ItemType<NingshenDraught>()))
            return null;
        return () =>
        {
            var player = Main.LocalPlayer;
            // Without server-side characters, vanilla SyncEquipment skips the owner's inventory.
            if (player.GetModPlayer<SharedEntryPlayer>().TakePendingItem(slot, type) is { } item && !Main.ServerSideCharacter
                && !item.IsAir && item.type == type)
            {
                if (--item.stack == 0)
                    item.TurnToAir();
            }
        };
    }
}
