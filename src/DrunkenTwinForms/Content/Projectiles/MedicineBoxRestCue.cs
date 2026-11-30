using System;
using System.IO;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class MedicineBoxRestCue : ModProjectile
{
    private Guid instanceId;
    private bool applied;

    public override string Texture => "Terraria/Images/Projectile_1";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 30;
        Projectile.hide = true;
    }

    internal static void Send(Player player, Guid boxId)
    {
        // The server owns this cue. SyncEquipment updates sent by a vanilla server
        // cannot overwrite the owner's local inventory in a client-side character world.
        Projectile.NewProjectile(new RestSource(boxId), player.Center, Vector2.Zero,
            ModContent.ProjectileType<MedicineBoxRestCue>(), 0, 0f, Main.maxPlayers, player.whoAmI);
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (source is RestSource rest)
            instanceId = rest.InstanceId;
    }

    public override void SendExtraAI(BinaryWriter writer) => writer.Write(instanceId.ToByteArray());
    public override void ReceiveExtraAI(BinaryReader reader) => instanceId = new Guid(reader.ReadBytes(16));

    public override void AI()
    {
        if (applied || Main.netMode != NetmodeID.MultiplayerClient || Projectile.owner != Main.maxPlayers
            || Projectile.ai[0] != Main.myPlayer || instanceId == Guid.Empty)
            return;

        applied = true;
        MedicineBoxPlayer.ApplyRestReceipt(Main.LocalPlayer, instanceId);
    }

    private sealed record RestSource(Guid InstanceId) : IEntitySource
    {
        public string Context => "BoundaryStoneRest";
    }
}
