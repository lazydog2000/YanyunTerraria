using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Buffs;

public sealed class DustDartRecall : ModBuff
{
    internal const int PersistenceTicks = 3600;

    public override string Texture => "Terraria/Images/Buff_" + BuffID.MagicPower;

    public override void SetStaticDefaults()
    {
        Main.buffNoSave[Type] = true;
        Main.buffNoTimeDisplay[Type] = true;
    }

    public override void Update(Player player, ref int buffIndex) => player.buffTime[buffIndex] = PersistenceTicks;
}

public abstract class DustDartNpcBuff : ModBuff
{
    protected abstract Color Color { get; }
    public override string Texture => "Terraria/Images/Buff_" + BuffID.ShadowFlame;

    public override void SetStaticDefaults() => Main.debuff[Type] = true;

    public override void Update(NPC npc, ref int buffIndex) => YuMarkDust.Emit(npc, buffIndex, Color);
}

public sealed class DustDartLostSoul : DustDartNpcBuff
{
    protected override Color Color => new(142, 156, 245);
}

public sealed class DustDartSoulShock : DustDartNpcBuff
{
    protected override Color Color => new(206, 173, 253);
}

public sealed class DustDartSoulPoison : DustDartNpcBuff
{
    protected override Color Color => new(236, 114, 238);
}
