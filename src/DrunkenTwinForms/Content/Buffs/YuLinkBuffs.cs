using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Buffs;

public sealed class YuBoneBuff : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Webbed;

    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
    }

    public override void Update(NPC npc, ref int buffIndex) =>
        YuMarkDust.Emit(npc, buffIndex, new Color(144, 221, 251));
}

public sealed class YuAirborneBuff : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Featherfall;

    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
    }

    public override void Update(NPC npc, ref int buffIndex) =>
        YuMarkDust.Emit(npc, buffIndex, new Color(208, 238, 255));
}

public sealed class YuChainBuff : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Ichor;

    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
    }

    public override void Update(NPC npc, ref int buffIndex) =>
        YuMarkDust.Emit(npc, buffIndex, new Color(248, 147, 214));
}

public sealed class YuSilenceBuff : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Silenced;

    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
    }
}

internal static class YuMarkDust
{
    internal static void Emit(NPC npc, int buffIndex, Color color)
    {
        if (Main.dedServ || npc.buffTime[buffIndex] % 18 != 0)
            return;

        float horizontal = Main.rand.NextFloat(-.32f, .32f) * npc.width;
        Dust mote = Dust.NewDustPerfect(npc.Top + new Vector2(horizontal, 2f), DustID.Cloud,
            new Vector2(horizontal * .04f, -1.8f), 45, color, .8f);
        mote.noGravity = true;
    }
}
