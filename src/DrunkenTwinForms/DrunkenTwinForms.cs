using System.IO;
using System.Runtime.CompilerServices;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Growth;
using Terraria.ModLoader;

[assembly: InternalsVisibleTo("YanyunVerification")]

namespace DrunkenTwinForms;

public sealed class DrunkenTwinForms : Mod
{
    public static ModKeybind MartialKey { get; private set; }
    public static ModKeybind SpecialKey { get; private set; }
    public static ModKeybind ParryKey { get; private set; }
    public static ModKeybind TestItemsKey { get; private set; }

    public override void Load()
    {
        MartialKey = KeybindLoader.RegisterKeybind(this, "Martial", "X");
        SpecialKey = KeybindLoader.RegisterKeybind(this, "Special", "C");
        ParryKey = KeybindLoader.RegisterKeybind(this, "Parry", "V");
        TestItemsKey = KeybindLoader.RegisterKeybind(this, "TestItems", "F6");
        Terraria.On_MessageBuffer.GetData += SharedEntryProtocol.WithPacketBounds;
        JingyuanProtocol.RoutingEnabled = true;
        InnerWayProtocol.RoutingEnabled = CombatMysticProtocol.RoutingEnabled = true;
        WindSensePlayer.RequestToServer += WindSenseProtocol.SendRequest;
        WindSensePlayer.SnapshotToOwner += WindSenseProtocol.SendSnapshot;
        ExplorationPlayer.RequestToServer += ExplorationProtocol.SendRequest;
        ExplorationPlayer.SnapshotToOwner += ExplorationProtocol.SendSnapshot;
    }

    public override void Unload()
    {
        Terraria.On_MessageBuffer.GetData -= SharedEntryProtocol.WithPacketBounds;
        JingyuanProtocol.RoutingEnabled = false;
        InnerWayProtocol.RoutingEnabled = CombatMysticProtocol.RoutingEnabled = false;
        WindSensePlayer.RequestToServer -= WindSenseProtocol.SendRequest;
        WindSensePlayer.SnapshotToOwner -= WindSenseProtocol.SendSnapshot;
        ExplorationPlayer.RequestToServer -= ExplorationProtocol.SendRequest;
        ExplorationPlayer.SnapshotToOwner -= ExplorationProtocol.SendSnapshot;
        MartialKey = null;
        SpecialKey = null;
        ParryKey = null;
        TestItemsKey = null;
    }

    public override void HandlePacket(BinaryReader reader, int whoAmI)
    {
        byte opcode = reader.ReadByte();
        if (opcode is >= 64 and <= 66)
            DustTraining.Receive(opcode, reader, whoAmI);
        else if (opcode is >= 80 and <= 95)
            MartialCombatPlayer.Receive(opcode, reader, whoAmI);
        else if (opcode is 96 or 97)
            HeavyLandingPlayer.Receive(opcode, reader, whoAmI);
        else if (opcode == 98)
            YuUmbrellaPlayer.Receive(reader, whoAmI);
        else if (opcode is >= 99 and <= 101)
            YiCombatPlayer.Receive(opcode, reader, whoAmI);
        else if (opcode is >= SharedEntryProtocol.Activate and <= SharedEntryProtocol.LastOpcode)
            SharedEntryProtocol.Receive(opcode, reader, whoAmI);
    }
}
