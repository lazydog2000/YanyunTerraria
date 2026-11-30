using Terraria;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Buffs;

public sealed class MightyLandingGuard : ModBuff
{
    internal const int Duration = 90;
    internal const float DamageReduction = .25f;

    public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;

    public override void Update(Player player, ref int buffIndex) => player.endurance += DamageReduction;
}
