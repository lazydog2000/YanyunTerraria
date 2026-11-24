using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public sealed class DustFieldRewards : GlobalNPC
{
    public override void OnKill(NPC npc)
    {
        if(Main.netMode==NetmodeID.MultiplayerClient || npc.friendly || npc.lifeMax<10 ||
           npc.SpawnedFromStatue || npc.type==NPCID.TargetDummy || npc.value<=0f && !npc.boss) return;
        int boss=npc.type switch {
            NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail => npc.boss?0:-1,
            NPCID.BrainofCthulhu=>0, NPCID.SkeletronHead=>1, NPCID.WallofFlesh=>2,
            NPCID.TheDestroyer=>3, NPCID.Retinazer or NPCID.Spazmatism=>OtherTwinAlive(npc)?-1:4,
            NPCID.SkeletronPrime=>5, NPCID.Plantera=>6, NPCID.Golem=>7, NPCID.MoonLordCore=>8,
            NPCID.EyeofCthulhu=>9, NPCID.KingSlime=>10, NPCID.QueenBee=>11, NPCID.QueenSlimeBoss=>12, NPCID.DukeFishron=>13,
            _ => -1
        };
        for(int i=0;i<Main.maxPlayers;i++) {
            var player=Main.player[i];
            if(player.active && !player.dead && npc.playerInteraction[i])
                player.GetModPlayer<DustTraining>().FieldVictory(boss);
        }
    }
    private static bool OtherTwinAlive(NPC npc) =>
        NPC.AnyNPCs(npc.type==NPCID.Retinazer?NPCID.Spazmatism:NPCID.Retinazer);
}
