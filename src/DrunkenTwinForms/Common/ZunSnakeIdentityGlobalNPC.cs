using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Common;

public sealed class ZunSnakeIdentityGlobalNPC : GlobalNPC
{
    private static ulong nextIdentity;

    internal ulong Identity { get; private set; }

    public override bool InstancePerEntity => true;

    public override void OnSpawn(NPC npc, IEntitySource source) => Identity = NextIdentity();

    public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter binaryWriter) =>
        binaryWriter.Write(EnsureIdentity());

    public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader binaryReader) =>
        Identity = binaryReader.ReadUInt64();

    internal ulong EnsureIdentity()
    {
        if (Identity == 0)
            Identity = NextIdentity();
        return Identity;
    }

    private static ulong NextIdentity()
    {
        nextIdentity++;
        if (nextIdentity == 0)
            nextIdentity++;
        return nextIdentity;
    }
}
