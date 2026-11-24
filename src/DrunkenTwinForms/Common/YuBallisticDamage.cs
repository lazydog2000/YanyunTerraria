using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

// Yu's manually resolved projectiles use the magic bonuses of their equipped weapon.
public sealed class YuBallisticDamage : DamageClass
{
    public override StatInheritanceData GetModifierInheritance(DamageClass damageClass) =>
        damageClass == Magic ? StatInheritanceData.Full : base.GetModifierInheritance(damageClass);

    public override bool GetEffectInheritance(DamageClass damageClass) => damageClass == Magic;
}
