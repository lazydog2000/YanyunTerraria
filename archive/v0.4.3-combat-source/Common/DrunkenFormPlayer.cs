using System;
using Terraria;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public sealed class DrunkenFormPlayer : ModPlayer
{
    public const int Maximum = 200;
    public const int TipsyThreshold = 100;
    public const int OpeningBinge = 60;
    public const int MaximumStamina = 100;
    public int Binge { get; private set; } = OpeningBinge;
    public int Marks { get; private set; }
    public int MarkTicks { get; private set; }
    public int DeepTicks { get; private set; }
    public int CarouseTicks { get; private set; }
    public int BreathTicks { get; private set; }
    public int Stamina { get; private set; } = MaximumStamina;
    public int FlyingRank { get; internal set; } = -1;
    public bool HasFistManual { get; internal set; }
    public bool Deep => DeepTicks > 0;
    public bool Tipsy => Binge >= TipsyThreshold || Deep;
    public bool FinisherReady => Deep && FlyingRank >= 0 && !usedFinisher;
    private bool usedFinisher;
    private int staminaRecovery, parryInterval, dodgeInterval;

    public override void ResetEffects()
    {
        HasFistManual = false;
        FlyingRank = -1;
    }

    private bool Owner => Player.whoAmI == Main.myPlayer && !Player.dead;

    public override void OnEnterWorld() => ResetCombat();
    public override void OnRespawn() => ResetCombat();

    private void ResetCombat()
    {
        Binge = Player.hostile ? 30 : OpeningBinge;
        Marks = MarkTicks = DeepTicks = CarouseTicks = BreathTicks = 0;
        parryInterval = dodgeInterval = staminaRecovery = 0;
        Stamina = MaximumStamina;
        usedFinisher = false;
    }

    // Accessories have already refreshed their ranks when we settle the timer.
    public override void PostUpdate()
    {
        if (!Owner) return;
        if (MarkTicks > 0 && --MarkTicks == 0) Marks = 0;
        if (CarouseTicks > 0) CarouseTicks--;
        if (BreathTicks > 0) BreathTicks--;
        if (parryInterval > 0) parryInterval--;
        if (dodgeInterval > 0) dodgeInterval--;
        if (DeepTicks > 0 && --DeepTicks == 0)
        {
            Binge = FlyingRank >= 1 ? OpeningBinge : 0;
            usedFinisher = false;
        }
        if (staminaRecovery > 0) staminaRecovery--;
        else if (Stamina < MaximumStamina)
        {
            Stamina++;
            staminaRecovery = 3;
        }
    }

    private void AddBinge(int amount, bool canEnterDeep)
    {
        if (!Owner || Deep || amount <= 0) return;
        Binge = Math.Min(canEnterDeep ? Maximum : Maximum - 1, Binge + amount);
        if (Binge == Maximum)
        {
            DeepTicks = FlyingRank >= 3 ? 600 : 300;
            usedFinisher = false;
        }
    }

    public void AddMark()
    {
        if (!Owner || Deep) return;
        Marks = Math.Min(50, Marks + (CarouseTicks > 0 ? 5 : 2));
        MarkTicks = 600;
    }

    public int DrinkMarks()
    {
        if (!Owner || Deep) return 0;
        int before = Binge;
        AddBinge(Marks, true);
        Marks = MarkTicks = 0;
        return Binge - before;
    }

    public int DrinkAfterSkill()
    {
        if (!Owner || Deep) return 0;
        int before = Binge;
        AddBinge(CarouseTicks > 0 ? 50 : 25, true);
        return Binge - before;
    }

    public bool SipContinuously()
    {
        if (!Owner || Deep || Stamina < 7) return false;
        Stamina -= 7;
        staminaRecovery = 45;
        AddBinge(5, true);
        return true;
    }

    public void StartCarouse() { if (Owner) CarouseTicks = 1200; }
    public void StartBreathHold() { if (Owner && !Player.hostile) BreathTicks = 24; }
    public void GainRush() => AddBinge(40, true);

    public bool TrySpendFinisher()
    {
        if (!Owner || !FinisherReady) return false;
        usedFinisher = true;
        return true;
    }

    public bool PayLieDown()
    {
        if (!Owner || !Tipsy) return false;
        if (Player.hostile)
        {
            if (Binge < 30) return false;
            Binge -= 30;
        }
        return true;
    }

    public void ParryReward()
    {
        if (!Owner || Player.hostile || parryInterval != 0) return;
        parryInterval = 60;
        AddBinge(5, false);
    }

    public void GiveDodgeReward()
    {
        if (!Owner || CarouseTicks == 0 || dodgeInterval != 0) return;
        dodgeInterval = 60;
        AddBinge(5, false);
    }
}
