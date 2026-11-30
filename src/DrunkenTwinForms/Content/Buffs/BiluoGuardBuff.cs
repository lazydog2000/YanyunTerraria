using DrunkenTwinForms.Content.Items;
using Terraria;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Buffs;

public sealed class BiluoGuardBuff : ModBuff
{
    internal const int Duration = 3 * 60;
    internal const float DamageMultiplier = 0.85f;

    public override string Texture => ModContent.GetInstance<BiluoMedicineBox>().Texture;

    public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;
}
