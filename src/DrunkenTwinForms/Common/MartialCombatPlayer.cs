using System;
using System.IO;
using DrunkenTwinForms.Content.Buffs;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public sealed class MartialCombatPlayer : ModPlayer
{
    private enum Action : byte { Primary, Martial, Special, Parry, FollowUp }

    private const byte Request = 80;
    private const byte State = 81;
    private const byte Movement = 82;
    private const byte Healing = 83;
    private const byte DefenseUsed = 84;
    private const byte WindHaste = 85;
    private const byte DustCatch = 86;
    private const byte MovementPosition = 87;
    private const byte YuMana = 88;
    private const byte NamelessShieldUsed = 89;
    private const byte SwordAim = 90;
    private const byte ParryDefense = 1;
    private const byte UmbrellaDefense = 2;
    private const byte DrumDefense = 4;
    private const byte PairedGuardDefense = 8;
    private const byte JunParryDefense = 16;
    private const int OpportunityDuration = 228;
    private const int DustQuickThrowDuration = 210;
    private const int DustReturnPacketGrace = 18;
    private const int DustCatchResponseWait = 45;
    internal const int PrimaryBufferTicks = 12;
    private const int SwordFollowupWindow = 90;
    private const float MaximumAimDistance = 1500f;

    private readonly int[] martialCooldowns = new int[Enum.GetValues<MartialWeaponKind>().Length];
    private readonly int[] specialCooldowns = new int[Enum.GetValues<MartialWeaponKind>().Length];
    private int actionTicks;
    private bool recoveringSkill;
    private int parryCooldown;
    private MartialUmbrella umbrella;
    private DustAfterimage dustAfterimage;
    private bool primaryInputHeld;
    private MartialTechnique swordAction;
    private Vector2? lastSentSwordAim;
    private int swordFollowupTicks;
    private int swordFollowupSlot = -1;
    private uint? nativeDustInputFlight;
    private uint requestedDustCatch;
    private int dustCatchResponseTicks;
    private int namelessShieldTicks;
    private int namelessShieldHealTicks;
    private uint returnedDustFlight;
    private int returnedDustGraceTicks;
    private PendingAction? pendingAction;
    private ulong lastRequestTick = ulong.MaxValue;
    private NPC zunSnakeMarkedNpc;
    private ulong zunSnakeMarkedNpcToken;
    private int zunSnakeMarkTicks;
    private int zunSnakeMarkProjectile = -1;

    private readonly record struct PendingAction(Action Input, Vector2 Aim, int Slot, int ItemType,
        bool WorldAim);

    private MartialWeapon Held => Player.HeldItem.ModItem as MartialWeapon;
    public int MartialCooldownTicks => Held is MartialWeapon weapon ? martialCooldowns[(int)weapon.Kind] : 0;
    internal int SwordFollowupTicks => Held is HongSword && Player.selectedItem == swordFollowupSlot
        ? swordFollowupTicks : 0;
    internal bool CanUseSwordMartial => CanAct() && actionTicks == 0
        && (SwordFollowupTicks > 0 || MartialCooldownTicks == 0);
    public int SpecialCooldownTicks => Held is MartialWeapon weapon
        ? Math.Max(specialCooldowns[(int)weapon.Kind], DustFlightCooldown(weapon.Kind)) : 0;
    public int ParryCooldownTicks => parryCooldown;
    public int ZunEmpowerTicks { get; private set; }
    public int ParryWindowTicks { get; private set; }
    public int ShieldTicks { get; private set; }
    public int NamelessShield { get; private set; }
    public int NamelessShieldTicks => namelessShieldTicks;
    public bool NamelessShieldRegeneratesLife { get; private set; }
    public bool HasNamelessFlow => Player.HasBuff(ModContent.BuffType<NamelessFlowBuff>());
    public int NamelessFlowTicks
    {
        get
        {
            int index = Player.FindBuffIndex(ModContent.BuffType<NamelessFlowBuff>());
            return index < 0 ? 0 : Player.buffTime[index];
        }
    }
    public int YuInvulnerabilityTicks { get; private set; }
    public int WindHasteTicks { get; private set; }
    public int DrumHasteTicks { get; private set; }
    public bool DrumKnockbackReady { get; private set; }
    public MartialUmbrella DeployedUmbrella => umbrella?.Projectile.active == true ? umbrella : null;
    public bool DustCatchReady => HoldingDustUmbrella && DustFlightForInput is { CatchReady: true, FlightId: not 0 };
    public int DustQuickThrowTicks { get; private set; }
    internal bool HasZunSnakeMark => zunSnakeMarkTicks > 0 && IsZunSnakeMarkCurrent();
    public bool CanUsePrimary => CanAct() && (Held?.Kind is (MartialWeaponKind.YiFan or MartialWeaponKind.YiDrum)
        ? Player.GetModPlayer<YiCombatPlayer>().CanRequest(YiInput.Primary) : DustCatchReady || CanRequestPrimary);
    internal bool CanChangeTingStance => !Player.mouseInterface && !Main.mapFullscreen
        && CanAct() && actionTicks == 0 && Held is TingSpear;
    internal bool CanUsePrimaryFromItem => CanUsePrimary && (!HoldingDustUmbrella || nativeDustInputFlight.HasValue);
    internal bool DustQuickThrowQueued { get; private set; }
    internal DustAfterimage DeployedDustAfterimage => dustAfterimage?.Projectile.active == true ? dustAfterimage : null;
    private bool HoldingDustUmbrella => Held?.Kind == MartialWeaponKind.DustUmbrella;
    private bool CanRequestPrimary => pendingAction == null && (!HoldingDustUmbrella || DustFlightForInput == null)
        && (actionTicks == 0 || (recoveringSkill && actionTicks <= PrimaryBufferTicks));
    private MartialUmbrella DustFlightForInput => DeployedUmbrella is { Kind: MartialUmbrellaKind.Dust } flight
        && (MartialCombatMath.Authority || requestedDustCatch == 0 || flight.FlightId != requestedDustCatch) ? flight : null;

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (Held == null || Player.mouseInterface)
            return;

        Vector2 aim = Main.MouseWorld - Player.MountedCenter;
        if (global::DrunkenTwinForms.DrunkenTwinForms.ParryKey.JustPressed)
            TryUseParry(aim);
        else if (global::DrunkenTwinForms.DrunkenTwinForms.MartialKey.JustPressed)
            TryUseMartial(aim);
        else if (global::DrunkenTwinForms.DrunkenTwinForms.SpecialKey.JustPressed)
            TryUseSpecial(aim);
    }

    public bool TryUsePrimary(Vector2 aim) => HoldingDustUmbrella && DustFlightForInput is MartialUmbrella flight
        ? SubmitDustCatch(flight.FlightId) : Submit(Action.Primary, aim);
    public bool TryUseMartial(Vector2 aim) => Submit(Action.Martial, aim);
    public bool TryUseSpecial(Vector2 aim) => Submit(Action.Special, aim);
    public bool TryUseParry(Vector2 aim) =>
        CanAct() && (Systems.BossPostureSystem.Instance.RouteLocalV(Player, aim) || Submit(Action.Parry, aim));

    internal void ReceivePosturePress(ulong encounter, ulong attack, int slot, int expectedItem, Vector2 aim)
    {
        if (lastRequestTick == Main.GameUpdateCount || !CanAct()
            || Player.selectedItem != slot || Player.HeldItem.type != expectedItem)
            return;
        var result = Systems.BossPostureSystem.ResolvePress(Player, encounter, attack);
        if (result == Systems.PosturePressResult.Parried)
            lastRequestTick = Main.GameUpdateCount;
        else if (result == Systems.PosturePressResult.OutsideWindow)
            ReceiveRequest(Action.Parry, slot, expectedItem, aim, false);
    }
    public bool TryUseYuFollowUp(Vector2 aim) => Submit(Action.FollowUp, aim);
    internal bool TryChangeTingStance(Vector2 aim) => CanChangeTingStance && Submit(Action.FollowUp, aim);

    internal bool CanUseYuFollowUpAt(Vector2 worldTarget) => !Player.mouseInterface && !Main.mapFullscreen
        && CanAct() && IsReady(Action.FollowUp) && MartialCombatMath.Finite(worldTarget)
        && YuFanCombat.CanFollowUp(Player, worldTarget);

    public override bool PreItemCheck()
    {
        if (Player.whoAmI != Main.myPlayer)
            return true;

        bool pressed = Player.controlUseItem && !primaryInputHeld;
        primaryInputHeld = Player.controlUseItem;
        UpdateSwordAim();
        nativeDustInputFlight = null;
        // Preserve the intent of this press through the vanilla item-use hooks.
        if (pressed && HoldingDustUmbrella && !Player.mouseInterface && !Main.mapFullscreen)
        {
            if (DustFlightForInput == null)
                nativeDustInputFlight = 0;
            else if (DustCatchReady)
                nativeDustInputFlight = DustFlightForInput.FlightId;
        }
        return true;
    }

    private void UpdateSwordAim()
    {
        if (actionTicks == 0 || Held is not HongSword || Player.mouseInterface || Main.mapFullscreen)
        {
            lastSentSwordAim = null;
            return;
        }

        Vector2 aim = Main.MouseWorld;
        if (!MartialCombatMath.Finite(aim) || lastSentSwordAim == aim)
            return;

        lastSentSwordAim = aim;
        if (MartialCombatMath.Authority)
        {
            ReceiveSwordAim(Player.selectedItem, aim);
            return;
        }

        ModPacket packet = Mod.GetPacket();
        packet.Write(SwordAim);
        packet.Write((byte)Player.selectedItem);
        packet.WriteVector2(aim);
        packet.Send();
    }

    internal bool TryUsePrimaryFromItem(Vector2 aim)
    {
        if (!HoldingDustUmbrella)
            return TryUsePrimary(aim);
        if (nativeDustInputFlight is not uint flightId)
            return false;

        nativeDustInputFlight = null;
        return flightId == 0 ? Submit(Action.Primary, aim) : SubmitDustCatch(flightId);
    }

    public override void PreUpdate()
    {
        if (MartialCombatMath.Authority && zunSnakeMarkTicks > 0)
        {
            if (!IsZunSnakeMarkCurrent())
                ClearZunSnakeMark();
            else if (--zunSnakeMarkTicks == 0)
                ClearZunSnakeMark();
        }

        TickDown(ref actionTicks);
        if (swordFollowupTicks > 0 && SwordFollowupTicks == 0)
            ClearSwordFollowup();
        else
            TickDown(ref swordFollowupTicks);
        TickDown(ref parryCooldown);
        TickDown(ref returnedDustGraceTicks);
        TickDown(ref dustCatchResponseTicks);
        if (dustCatchResponseTicks == 0)
            requestedDustCatch = 0;
        if (actionTicks == 0)
            DustQuickThrowQueued = false;
        for (int i = 0; i < martialCooldowns.Length; i++)
        {
            TickDown(ref martialCooldowns[i]);
            TickDown(ref specialCooldowns[i]);
        }

        ZunEmpowerTicks = Math.Max(0, ZunEmpowerTicks - 1);
        ParryWindowTicks = Math.Max(0, ParryWindowTicks - 1);
        ShieldTicks = Math.Max(0, ShieldTicks - 1);
        if (NamelessShield > 0 && --namelessShieldTicks <= 0)
        {
            NamelessShield = 0;
            NamelessShieldRegeneratesLife = false;
            namelessShieldHealTicks = 0;
            SendState();
        }
        if (NamelessShield > 0 && NamelessShieldRegeneratesLife && ++namelessShieldHealTicks >= 30)
        {
            namelessShieldHealTicks = 0;
            Heal(1);
        }
        YuInvulnerabilityTicks = Math.Max(0, YuInvulnerabilityTicks - 1);
        WindHasteTicks = Math.Max(0, WindHasteTicks - 1);
        DrumHasteTicks = Math.Max(0, DrumHasteTicks - 1);
        DustQuickThrowTicks = Math.Max(0, DustQuickThrowTicks - 1);
        if (DrumHasteTicks == 0)
            DrumKnockbackReady = false;

        if (MartialCombatMath.Authority && actionTicks == 0 && pendingAction is PendingAction request)
        {
            pendingAction = null;
            bool releasedCharge = request.Input == Action.Primary && !Player.controlUseItem
                && Held is HongSpear;
            if (Player.selectedItem == request.Slot && Player.HeldItem.type == request.ItemType && !releasedCharge)
                Accept(request.Input, request.Aim, request.WorldAim);
        }
    }

    public override void OnEnterWorld() => ResetCombat();
    public override void PlayerDisconnect() => ResetCombat();

    public override void UpdateDead()
    {
        ZunEmpowerTicks = ShieldTicks = ParryWindowTicks = WindHasteTicks = DrumHasteTicks = 0;
        NamelessShield = namelessShieldTicks = namelessShieldHealTicks = 0;
        NamelessShieldRegeneratesLife = false;
        YuInvulnerabilityTicks = 0;
        DustQuickThrowTicks = 0;
        DustQuickThrowQueued = false;
        primaryInputHeld = false;
        swordAction = null;
        lastSentSwordAim = null;
        ClearSwordFollowup();
        nativeDustInputFlight = null;
        requestedDustCatch = returnedDustFlight = 0;
        dustCatchResponseTicks = returnedDustGraceTicks = 0;
        DrumKnockbackReady = false;
        pendingAction = null;
        actionTicks = 0;
        recoveringSkill = false;
        if (MartialCombatMath.Authority)
        {
            ClearZunSnakeMark();
            DeployedUmbrella?.Projectile.Kill();
            DeployedDustAfterimage?.Projectile.Kill();
        }
    }

    public override void PostUpdateRunSpeeds()
    {
        float speed = DrumHasteTicks > 0 ? 1.28f : WindHasteTicks > 0 ? 1.23f : 1f;
        Player.maxRunSpeed *= speed;
        Player.accRunSpeed *= speed;
        Player.runAcceleration *= speed;
    }

    public override bool ImmuneTo(PlayerDeathReason damageSource, int cooldownCounter, bool dodgeable)
        => YuInvulnerabilityTicks > 0;

    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (modifiers.PvP)
            return;

            if (NamelessShield > 0)
        {
            modifiers.ModifyHurtInfo += (ref Player.HurtInfo info) =>
            {
                if (Player.whoAmI != Main.myPlayer)
                    return;

                int absorbed = Math.Min(NamelessShield, Math.Max(0, info.Damage - 1));
                if (absorbed <= 0)
                    return;

                info.Damage -= absorbed;
                if (MartialCombatMath.Authority)
                    ConsumeNamelessShield(absorbed);
                else
                {
                    NamelessShield -= absorbed;
                    if (NamelessShield == 0)
                    {
                        namelessShieldTicks = namelessShieldHealTicks = 0;
                        NamelessShieldRegeneratesLife = false;
                    }
                    ModPacket packet = Mod.GetPacket();
                    packet.Write(NamelessShieldUsed);
                    packet.Write((ushort)absorbed);
                    packet.Send();
                }
            };
        }

        var paired = Player.GetModPlayer<PairedCombatPlayer>();
        bool hostileAttack = modifiers.DamageSource.SourceNPCIndex >= 0 || modifiers.DamageSource.SourceProjectileLocalIndex >= 0;
        byte consumed = 0;
        if (ParryWindowTicks > 0)
        {
            modifiers.FinalDamage *= .3f;
            modifiers.Knockback *= 0f;
            consumed |= ParryDefense;
            if (hostileAttack)
                consumed |= JunParryDefense;
        }
        else if (hostileAttack && paired.GuardApplies)
        {
            modifiers.FinalDamage *= paired.GuardDamage;
            modifiers.Knockback *= .35f;
            consumed |= PairedGuardDefense;
        }
        else if (ShieldTicks > 0)
        {
            modifiers.FinalDamage *= .55f;
            consumed |= UmbrellaDefense;
        }

        if (DrumHasteTicks > 0 && DrumKnockbackReady)
        {
            modifiers.Knockback *= .35f;
            consumed |= DrumDefense;
        }

        if (consumed == 0)
            return;
        ConsumeDefense(consumed);
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write(DefenseUsed);
            packet.Write(consumed);
            packet.Send();
        }
    }

    private void ResetCombat()
    {
        UpdateDead();
        ClearZunSnakeMark();
        parryCooldown = 0;
        umbrella = null;
        dustAfterimage = null;
        lastRequestTick = ulong.MaxValue;
        Array.Clear(martialCooldowns);
        Array.Clear(specialCooldowns);
    }

    private static void TickDown(ref int value)
    {
        if (value > 0)
            value--;
    }

    private bool CanAct() => Player.active && !Player.dead && !Player.ghost && !Player.noItems && !Player.CCed
        && Held != null && Player.GetModPlayer<YuUmbrellaPlayer>().AllowsCombatWithHeldItem(Player.HeldItem);

    private int DustFlightCooldown(MartialWeaponKind kind) => kind == MartialWeaponKind.DustUmbrella
        && DeployedUmbrella is { Kind: MartialUmbrellaKind.Dust } active ? Math.Max(1, active.EstimatedReturnTicks) : 0;

    private bool IsReady(Action action) => action switch
    {
        Action.Primary => CanRequestPrimary,
        Action.Martial => Held is HongSword ? CanUseSwordMartial : MartialCooldownTicks == 0,
        Action.Special => SpecialCooldownTicks == 0,
        Action.Parry => parryCooldown == 0,
        Action.FollowUp => Held is YuFan or TingSpear && actionTicks == 0,
        _ => false
    };

    private bool Submit(Action action, Vector2 aim)
    {
        if (action != Action.Parry && Held?.Kind is (MartialWeaponKind.YiFan or MartialWeaponKind.YiDrum))
        {
            YiInput input = action switch
            {
                Action.Primary => YiInput.Primary,
                Action.Martial => YiInput.Martial,
                Action.Special => YiInput.Special,
                _ => YiInput.FollowUp
            };
            return CanAct() && Player.GetModPlayer<YiCombatPlayer>().Submit(input, aim);
        }
        if (!CanAct() || !IsReady(action) || !MartialCombatMath.Finite(aim))
            return false;

        if (MartialCombatMath.Authority)
            return Accept(action, aim);
        if (Player.whoAmI != Main.myPlayer)
            return false;
        if (action == Action.FollowUp && Held is YuFan && !CanUseYuFollowUpAt(Player.MountedCenter + aim))
            return false;

        // Terraria's controls packet carries the selected slot. Send it before the action when the player has just switched.
        NetMessage.SendData(MessageID.PlayerControls, number: Player.whoAmI);
        ModPacket packet = Mod.GetPacket();
        packet.Write(Request);
        packet.Write((byte)action);
        packet.Write((byte)Player.selectedItem);
        packet.Write(Player.HeldItem.type);
        bool worldAim = IsWorldTargetSpecial(action) && (HoldingDustUmbrella || ZunEmpowerTicks > 0 || actionTicks > 0);
        packet.Write(worldAim);
        packet.WriteVector2(worldAim ? Player.MountedCenter + aim : aim);
        packet.Send();
        return true;
    }

    private bool SubmitDustCatch(uint flightId)
    {
        if (!CanAct() || !HoldingDustUmbrella || flightId == 0
            || DustFlightForInput is not { CatchReady: true } flight || flight.FlightId != flightId)
            return false;
        if (MartialCombatMath.Authority)
            return AcceptDustCatch(flightId);
        if (Player.whoAmI != Main.myPlayer)
            return false;

        NetMessage.SendData(MessageID.PlayerControls, number: Player.whoAmI);
        ModPacket packet = Mod.GetPacket();
        packet.Write(DustCatch);
        packet.Write((byte)Player.selectedItem);
        packet.Write(Player.HeldItem.type);
        packet.Write(flightId);
        packet.Send();
        // The next click can request a throw while the server is still confirming this catch.
        requestedDustCatch = flightId;
        dustCatchResponseTicks = DustCatchResponseWait;
        return true;
    }

    private bool AcceptDustCatch(uint flightId)
    {
        if (!CanAct() || !HoldingDustUmbrella || flightId == 0)
            return false;
        if (DeployedUmbrella is MartialUmbrella flight)
        {
            if (flight.Kind != MartialUmbrellaKind.Dust || flight.FlightId != flightId || !flight.CatchReady)
                return false;
            flight.Projectile.Kill();
        }
        // A packet sent during the prompt can arrive just after its umbrella returned.
        else if (flightId != returnedDustFlight || returnedDustGraceTicks == 0)
            return false;

        returnedDustFlight = 0;
        returnedDustGraceTicks = 0;
        DustQuickThrowTicks = DustQuickThrowDuration;
        MartialSupport.ShowDustCatch(Player);
        SendState();
        return true;
    }

    private bool Accept(Action action, Vector2 aim, bool worldAim = false)
    {
        if (!CanAct() || !IsReady(action) || !MartialCombatMath.Finite(aim))
            return false;
        if (action != Action.Parry && Held.Kind is (MartialWeaponKind.YiFan or MartialWeaponKind.YiDrum))
            return false;

        bool worldTargetSpecial = IsWorldTargetSpecial(action);
        bool aimIsWorldPoint = worldAim && worldTargetSpecial;
        if (actionTicks > 0 && action != Action.Parry)
        {
            if (pendingAction != null)
                return false;
            Vector2 queuedAim = worldTargetSpecial
                ? aimIsWorldPoint ? aim : Player.MountedCenter + aim
                : aim;
            pendingAction = new PendingAction(action, queuedAim,
                Player.selectedItem, Player.HeldItem.type, worldTargetSpecial);
            return true;
        }

        Vector2 worldTarget = aimIsWorldPoint ? aim : Player.MountedCenter + aim;
        Vector2 aimOffset = worldTarget - Player.MountedCenter;
        float largestComponent = Math.Max(Math.Abs(aimOffset.X), Math.Abs(aimOffset.Y));
        Vector2 facing = Vector2.UnitX * Player.direction;
        Vector2 direction = largestComponent > 1f
            ? (aimOffset / largestComponent).SafeNormalize(facing) : aimOffset.SafeNormalize(facing);
        if (!(action == Action.Special && HoldingDustUmbrella)
            && aimOffset.LengthSquared() > MaximumAimDistance * MaximumAimDistance)
        {
            aimOffset = direction * MaximumAimDistance;
            worldTarget = Player.MountedCenter + aimOffset;
        }

        MartialWeaponKind weapon = Held.Kind;
        if (action != Action.Parry && Held is PairedWeapon paired)
            return AcceptPaired(action, paired, direction);
        if (action != Action.Parry && weapon is (MartialWeaponKind.YuFan or MartialWeaponKind.YuUmbrella))
            return AcceptYu(action, direction, worldTarget, weapon);

        bool empowered = action == Action.Special && ZunEmpowerTicks > 0
            && weapon is MartialWeaponKind.ZunKnuckles or MartialWeaponKind.ZunBlades;
        MartialTechniqueKind kind = action switch
        {
            Action.Primary => MartialTechnique.Basic(weapon),
            Action.Martial when weapon == MartialWeaponKind.HongSword && SwordFollowupTicks > 0
                => MartialTechniqueKind.HongSwordMartialFollowup,
            Action.Martial => MartialTechnique.Martial(weapon),
            Action.Special => MartialTechnique.Special(weapon, empowered),
            _ => MartialTechniqueKind.Parry
        };
        MartialAttack attack = MartialAttack.From(Player, action == Action.Primary);
        MartialTechnique technique = MartialTechnique.Spawn(Player.GetSource_ItemUse(Player.HeldItem), Player,
            Player.MountedCenter, direction, kind, attack, worldTarget, empowered);
        if (technique == null)
            return false;

        if (action != Action.Parry)
        {
            actionTicks = technique.Duration;
            recoveringSkill = action != Action.Primary;
        }
        if (kind is MartialTechniqueKind.HongSwordBasic or MartialTechniqueKind.HongSwordSpecial)
        {
            swordAction = technique;
            lastSentSwordAim = null;
        }
        if (weapon == MartialWeaponKind.DustUmbrella && action is Action.Primary or Action.Special)
        {
            returnedDustFlight = 0;
            returnedDustGraceTicks = 0;
            DustQuickThrowQueued = action == Action.Primary && DustQuickThrowTicks > 0;
        }
        switch (action)
        {
            case Action.Martial:
                if (kind == MartialTechniqueKind.HongSwordMartialFollowup)
                    ClearSwordFollowup();
                martialCooldowns[(int)weapon] = MartialTechnique.MartialCooldown(kind);
                break;
            case Action.Special:
                specialCooldowns[(int)weapon] = MartialTechnique.SpecialCooldown(kind);
                if (empowered)
                    ZunEmpowerTicks = 0;
                break;
            case Action.Parry:
                int parryCooldownReduction = Player.GetModPlayer<SwallowStepPlayer>().ParryCooldownReductionTicks;
                parryCooldown = Math.Max(0, 165 - parryCooldownReduction);
                ParryWindowTicks = 18;
                bool jun = Held is JunSabre or JunGreatblade;
                Player.GetModPlayer<PairedCombatPlayer>().ArmJunParry(jun ? attack.Tier : -1);
                if (jun)
                {
                    if (!Player.mount.Active && Player.grapCount == 0)
                        SetVelocity(new Vector2(7f * (direction.X < 0 ? -1f : 1f), Player.velocity.Y));
                }
                break;
        }

        SendState();
        return true;
    }

    private bool AcceptPaired(Action action, PairedWeapon weapon, Vector2 direction)
    {
        if (action == Action.FollowUp)
        {
            Player.GetModPlayer<PairedCombatPlayer>().ChangeStance(DustTempering.EffectiveTier(Player.HeldItem));
            return true;
        }

        int duration = PairedTechnique.Start(Player, weapon, (PairedInput)action, direction, out int cooldown);
        if (duration == 0)
            return false;

        actionTicks = duration;
        recoveringSkill = action != Action.Primary;
        if (action == Action.Martial)
            martialCooldowns[(int)weapon.Kind] = cooldown;
        if (action == Action.Special)
            specialCooldowns[(int)weapon.Kind] = cooldown;
        SendState();
        return true;
    }

    internal void CancelPairedCharge()
    {
        actionTicks = Math.Min(actionTicks, 8);
        SendState();
    }

    internal void OpenSwordFollowup(int slot)
    {
        if (Player.selectedItem != slot || Held is not HongSword || !CanAct())
            return;

        swordFollowupSlot = slot;
        swordFollowupTicks = SwordFollowupWindow;
        SendState();
    }

    private void ClearSwordFollowup()
    {
        swordFollowupSlot = -1;
        swordFollowupTicks = 0;
    }

    private bool AcceptYu(Action action, Vector2 direction, Vector2 worldTarget, MartialWeaponKind weapon)
    {
        YuMove move = action switch
        {
            Action.Primary => YuMove.Primary,
            Action.Martial => YuMove.Martial,
            Action.Special => YuMove.Special,
            _ => YuMove.FollowUp
        };
        MartialAttack attack = MartialAttack.From(Player, action == Action.Primary);
        int lockTicks;
        bool started = weapon == MartialWeaponKind.YuFan
            ? YuFanCombat.TryCast(Player, move, direction, worldTarget, attack, out lockTicks)
            : YuUmbrellaCombat.TryCast(Player, move, direction, worldTarget, attack, out lockTicks);
        if (!started)
            return false;

        actionTicks = lockTicks;
        recoveringSkill = action != Action.Primary;
        if (weapon == MartialWeaponKind.YuFan)
        {
            if (action == Action.Martial)
                martialCooldowns[(int)weapon] = 180;
            else if (action == Action.Special)
                specialCooldowns[(int)weapon] = 240;
        }
        SendState();
        return true;
    }

    internal void GrantZunOpportunity()
    {
        ZunEmpowerTicks = OpportunityDuration;
        SendState();
    }

    internal void ApplyZunSnakeMark(NPC target)
    {
        if (!MartialCombatMath.Authority || !MartialCombatMath.Available(Player)
            || !MartialCombatMath.CanStrike(target))
            return;

        NPC root = MartialCombatMath.Root(target);
        ClearZunSnakeMark();
        zunSnakeMarkedNpc = root;
        zunSnakeMarkedNpcToken = root.GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().EnsureIdentity();
        zunSnakeMarkTicks = OpportunityDuration;
        int index = Projectile.NewProjectile(Player.GetSource_Misc("ZunSnakeMark"), root.Center, Vector2.Zero,
            ModContent.ProjectileType<ZunSnakeMarkVisual>(), 0, 0f, Main.myPlayer, Player.whoAmI, root.whoAmI);
        if ((uint)index < Main.maxProjectiles
            && Main.projectile[index].ModProjectile is ZunSnakeMarkVisual mark)
        {
            zunSnakeMarkProjectile = index;
            mark.Bind(root, zunSnakeMarkedNpcToken);
            Main.projectile[index].netUpdate = true;
        }
    }

    internal bool TryConsumeZunSnakeMark(NPC target, out NPC markedTarget, out ulong markedToken)
    {
        markedTarget = null;
        markedToken = 0;
        if (!MartialCombatMath.Authority || !HasZunSnakeMark || !MartialCombatMath.CanStrike(target))
            return false;

        NPC root = MartialCombatMath.Root(target);
        if (root != zunSnakeMarkedNpc
            || root.GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().EnsureIdentity() != zunSnakeMarkedNpcToken)
            return false;

        markedTarget = root;
        markedToken = zunSnakeMarkedNpcToken;
        ClearZunSnakeMark();
        return true;
    }

    private bool IsZunSnakeMarkCurrent()
    {
        if (zunSnakeMarkedNpc == null || !zunSnakeMarkedNpc.active || zunSnakeMarkedNpc.life <= 0
            || (uint)zunSnakeMarkedNpc.whoAmI >= Main.maxNPCs
            || !ReferenceEquals(Main.npc[zunSnakeMarkedNpc.whoAmI], zunSnakeMarkedNpc))
            return false;

        return zunSnakeMarkedNpc.GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().EnsureIdentity() == zunSnakeMarkedNpcToken;
    }

    private void ClearZunSnakeMark()
    {
        if (MartialCombatMath.Authority && (uint)zunSnakeMarkProjectile < Main.maxProjectiles)
        {
            Projectile visual = Main.projectile[zunSnakeMarkProjectile];
            if (visual.active && visual.ModProjectile is ZunSnakeMarkVisual mark
                && mark.OwnerId == Player.whoAmI && mark.TargetToken == zunSnakeMarkedNpcToken)
                visual.Kill();
        }

        zunSnakeMarkedNpc = null;
        zunSnakeMarkedNpcToken = 0;
        zunSnakeMarkTicks = 0;
        zunSnakeMarkProjectile = -1;
    }

    private bool IsWorldTargetSpecial(Action action) => action == Action.Special
        && Held?.Kind is MartialWeaponKind.DustUmbrella or MartialWeaponKind.ZunBlades;

    internal void GrantShield()
    {
        ShieldTicks = 300;
        SendState();
    }

    internal void GrantYuInvulnerability(int ticks)
    {
        if (ticks <= YuInvulnerabilityTicks)
            return;
        YuInvulnerabilityTicks = ticks;
        SendState();
    }

    internal void GrantWindHaste(int duration)
    {
        if (duration <= WindHasteTicks)
            return;

        WindHasteTicks = duration;
        if (HasRemoteClient())
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write(WindHaste);
            packet.Write((ushort)duration);
            packet.Send(Player.whoAmI);
        }
    }

    internal void GrantDrumHaste(bool guard)
    {
        DrumHasteTicks = 290;
        DrumKnockbackReady |= guard;
        SendState();
    }

    private void ConsumeDefense(byte flags)
    {
        if ((flags & ParryDefense) != 0 && ParryWindowTicks > 0)
        {
            ParryWindowTicks = 0;
            Player.GetModPlayer<PairedCombatPlayer>().FinishJunParry((flags & JunParryDefense) != 0);
        }
        if ((flags & PairedGuardDefense) != 0)
            Player.GetModPlayer<PairedCombatPlayer>().ConsumeGuard();
        if ((flags & UmbrellaDefense) != 0)
            ShieldTicks = 0;
        if ((flags & DrumDefense) != 0)
            DrumKnockbackReady = false;
    }

    internal void ObserveUmbrella(MartialUmbrella current) => umbrella = current;

    internal void ClearUmbrella(MartialUmbrella current)
    {
        if (umbrella == current)
            umbrella = null;
        if (requestedDustCatch != 0 && current.FlightId == requestedDustCatch)
        {
            requestedDustCatch = 0;
            dustCatchResponseTicks = 0;
        }
    }

    internal void RecordDustAutoReturn(MartialUmbrella flight)
    {
        if (umbrella != flight || flight.FlightId == 0)
            return;
        returnedDustFlight = flight.FlightId;
        returnedDustGraceTicks = DustReturnPacketGrace;
    }

    internal void ConsumeDustQuickThrow()
    {
        DustQuickThrowQueued = false;
        DustQuickThrowTicks = 0;
        SendState();
    }

    internal void ObserveDustAfterimage(DustAfterimage current) => dustAfterimage = current;

    internal void ClearDustAfterimage(DustAfterimage current)
    {
        if (dustAfterimage == current)
            dustAfterimage = null;
    }

    internal void SetVelocity(Vector2 desired)
    {
        ApplySafeVelocity(desired);
        if (HasRemoteClient())
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write(Movement);
            packet.WriteVector2(desired);
            packet.Send(Player.whoAmI);
        }
    }

    internal void SyncPositionAndStop()
    {
        ApplySafeVelocity(Vector2.Zero);
        if (!HasRemoteClient())
            return;

        ModPacket packet = Mod.GetPacket();
        packet.Write(MovementPosition);
        packet.WriteVector2(Player.position);
        packet.WriteVector2(Player.velocity);
        packet.Send(Player.whoAmI);
    }

    internal void CompleteEmpoweredBladeDive()
    {
        actionTicks = Math.Min(actionTicks, 8);
        SendState();
    }

    internal void EndHeldPrimaryAction()
    {
        if (!MartialCombatMath.Authority && Player.whoAmI != Main.myPlayer)
            return;
        if (actionTicks <= 0 || recoveringSkill)
            return;

        actionTicks = 0;
        if (MartialCombatMath.Authority)
            SendState();
    }

    internal void FinishSwordPrimary(MartialTechnique technique)
    {
        if (!ReferenceEquals(swordAction, technique))
            return;

        swordAction = null;
        EndHeldPrimaryAction();
    }

    internal void GrantNamelessShield(int amount, int duration = 300, bool regeneratesLife = false)
    {
        if (!MartialCombatMath.Authority || !MartialCombatMath.Available(Player) || amount <= 0)
            return;

        NamelessShield = Math.Min(ushort.MaxValue, NamelessShield + amount);
        namelessShieldTicks = Math.Max(namelessShieldTicks, duration);
        NamelessShieldRegeneratesLife |= regeneratesLife;
        namelessShieldHealTicks = 0;
        SendState();
    }

    private void ConsumeNamelessShield(int amount)
    {
        if (!MartialCombatMath.Authority || amount <= 0 || NamelessShield <= 0)
            return;

        NamelessShield = Math.Max(0, NamelessShield - amount);
        if (NamelessShield == 0)
        {
            namelessShieldTicks = 0;
            namelessShieldHealTicks = 0;
            NamelessShieldRegeneratesLife = false;
        }
        SendState();
    }

    internal void GrantNamelessFlow(int duration = 180)
    {
        if (!MartialCombatMath.Authority || !MartialCombatMath.Available(Player) || duration <= 0)
            return;

        Player.AddBuff(ModContent.BuffType<NamelessFlowBuff>(), duration);
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.PlayerBuffs, number: Player.whoAmI);
    }

    internal bool ConsumeNamelessFlow()
    {
        if (!MartialCombatMath.Authority)
            return false;

        int buff = Player.FindBuffIndex(ModContent.BuffType<NamelessFlowBuff>());
        if (buff < 0)
            return false;

        Player.DelBuff(buff);
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.PlayerBuffs, number: Player.whoAmI);
        return true;
    }

    private void ApplySafeVelocity(Vector2 desired)
    {
        if (MartialCombatMath.Finite(desired))
            Player.velocity = Collision.TileCollision(Player.position, desired, Player.width, Player.height,
                gravDir: (int)Player.gravDir);
    }

    internal void Heal(int amount)
    {
        if (!MartialCombatMath.Authority || !MartialCombatMath.Available(Player))
            return;
        int restored = Math.Min(amount, Player.statLifeMax2 - Player.statLife);
        if (restored <= 0)
            return;

        Player.statLife += restored;
        MartialSupportEffect.ShowHealing(Player);
        if (Main.netMode == NetmodeID.Server)
        {
            NetMessage.SendData(MessageID.PlayerLifeMana, -1, Player.whoAmI, number: Player.whoAmI);
            if (HasRemoteClient())
            {
                ModPacket packet = Mod.GetPacket();
                packet.Write(Healing);
                packet.Write((ushort)restored);
                packet.Send(Player.whoAmI);
            }
        }
        else
            Player.HealEffect(restored, broadcast: false);
    }

    internal bool HasRemoteClient() => Main.netMode == NetmodeID.Server
        && (uint)Player.whoAmI < Main.maxPlayers
        && Netplay.Clients != null
        && Netplay.Clients[Player.whoAmI] is { State: >= 10, Socket: not null } client
        && client.IsConnected();

    internal void SyncYuMana(int restored, bool spent)
    {
        if (!HasRemoteClient())
            return;

        ModPacket packet = Mod.GetPacket();
        packet.Write(YuMana);
        packet.Write((ushort)Player.statMana);
        packet.Write((ushort)restored);
        packet.Write(spent);
        packet.Send(Player.whoAmI);
    }

    internal void SendPairedState() => SendState();

    private void SendState()
    {
        if (!HasRemoteClient())
            return;

        ModPacket packet = Mod.GetPacket();
        packet.Write(State);
        packet.Write((ushort)actionTicks);
        packet.Write(recoveringSkill);
        packet.Write((ushort)parryCooldown);
        packet.Write((ushort)ZunEmpowerTicks);
        packet.Write((ushort)ParryWindowTicks);
        packet.Write((ushort)ShieldTicks);
        packet.Write((ushort)NamelessShield);
        packet.Write((ushort)namelessShieldTicks);
        packet.Write(NamelessShieldRegeneratesLife);
        packet.Write((ushort)YuInvulnerabilityTicks);
        packet.Write((ushort)DrumHasteTicks);
        packet.Write(DrumKnockbackReady);
        packet.Write((ushort)DustQuickThrowTicks);
        packet.Write((ushort)swordFollowupTicks);
        packet.Write((sbyte)swordFollowupSlot);
        Player.GetModPlayer<PairedCombatPlayer>().Write(packet);
        for (int i = 0; i < martialCooldowns.Length; i++)
        {
            packet.Write((ushort)martialCooldowns[i]);
            packet.Write((ushort)specialCooldowns[i]);
        }
        packet.Send(Player.whoAmI);
    }

    private void ReadState(BinaryReader reader)
    {
        actionTicks = reader.ReadUInt16();
        lastSentSwordAim = null;
        recoveringSkill = reader.ReadBoolean();
        parryCooldown = reader.ReadUInt16();
        ZunEmpowerTicks = reader.ReadUInt16();
        ParryWindowTicks = reader.ReadUInt16();
        ShieldTicks = reader.ReadUInt16();
        NamelessShield = reader.ReadUInt16();
        namelessShieldTicks = reader.ReadUInt16();
        NamelessShieldRegeneratesLife = reader.ReadBoolean();
        YuInvulnerabilityTicks = reader.ReadUInt16();
        DrumHasteTicks = reader.ReadUInt16();
        DrumKnockbackReady = reader.ReadBoolean();
        DustQuickThrowTicks = reader.ReadUInt16();
        swordFollowupTicks = reader.ReadUInt16();
        swordFollowupSlot = reader.ReadSByte();
        Player.GetModPlayer<PairedCombatPlayer>().Read(reader);
        for (int i = 0; i < martialCooldowns.Length; i++)
        {
            martialCooldowns[i] = reader.ReadUInt16();
            specialCooldowns[i] = reader.ReadUInt16();
        }
    }

    public static void Receive(byte opcode, BinaryReader reader, int sender)
    {
        if (Main.netMode == NetmodeID.Server && (uint)sender < Main.maxPlayers)
        {
            if (opcode == Request)
            {
                Action action = (Action)reader.ReadByte();
                int slot = reader.ReadByte();
                int itemType = reader.ReadInt32();
                bool worldAim = reader.ReadBoolean();
                Vector2 aim = reader.ReadVector2();
                if (action <= Action.FollowUp && slot < 59 && MartialCombatMath.Finite(aim))
                    Main.QueueMainThreadAction(() => Main.player[sender].GetModPlayer<MartialCombatPlayer>()
                        .ReceiveRequest(action, slot, itemType, aim, worldAim));
            }
            else if (opcode == DefenseUsed)
            {
                byte flags = reader.ReadByte();
                Main.QueueMainThreadAction(() =>
                {
                    if (Main.player[sender].active)
                        Main.player[sender].GetModPlayer<MartialCombatPlayer>().ConsumeDefense(flags);
                });
            }
            else if (opcode == DustCatch)
            {
                int slot = reader.ReadByte();
                int itemType = reader.ReadInt32();
                uint flightId = reader.ReadUInt32();
                if (slot < 59 && flightId != 0)
                    Main.QueueMainThreadAction(() => Main.player[sender].GetModPlayer<MartialCombatPlayer>()
                        .ReceiveDustCatch(slot, itemType, flightId));
            }
            else if (opcode == NamelessShieldUsed)
            {
                int amount = reader.ReadUInt16();
                Main.QueueMainThreadAction(() => Main.player[sender].GetModPlayer<MartialCombatPlayer>()
                    .ConsumeNamelessShield(amount));
            }
            else if (opcode == SwordAim)
            {
                int slot = reader.ReadByte();
                Vector2 aim = reader.ReadVector2();
                if (MartialCombatMath.Finite(aim))
                    Main.QueueMainThreadAction(() => Main.player[sender].GetModPlayer<MartialCombatPlayer>()
                        .ReceiveSwordAim(slot, aim));
            }
            return;
        }

        if (Main.netMode != NetmodeID.MultiplayerClient)
            return;
        MartialCombatPlayer local = Main.LocalPlayer.GetModPlayer<MartialCombatPlayer>();
        switch (opcode)
        {
            case State:
                local.ReadState(reader);
                break;
            case Movement:
                Vector2 velocity = reader.ReadVector2();
                if (MartialCombatMath.Available(local.Player))
                    local.ApplySafeVelocity(velocity);
                break;
            case MovementPosition:
                Vector2 position = reader.ReadVector2();
                Vector2 stoppedVelocity = reader.ReadVector2();
                if (MartialCombatMath.Available(local.Player) && MartialCombatMath.Finite(position)
                    && MartialCombatMath.Finite(stoppedVelocity))
                {
                    local.Player.position = position;
                    local.ApplySafeVelocity(stoppedVelocity);
                }
                break;
            case Healing:
                int restored = Math.Min((int)reader.ReadUInt16(), local.Player.statLifeMax2 - local.Player.statLife);
                if (restored > 0 && MartialCombatMath.Available(local.Player))
                {
                    local.Player.statLife += restored;
                    local.Player.HealEffect(restored, broadcast: false);
                }
                break;
            case WindHaste:
                local.WindHasteTicks = reader.ReadUInt16();
                break;
            case YuMana:
                int mana = reader.ReadUInt16();
                int restoredMana = reader.ReadUInt16();
                bool spent = reader.ReadBoolean();
                if (MartialCombatMath.Available(local.Player))
                    YuCasting.ApplyManaUpdate(local.Player, mana, restoredMana, spent);
                break;
        }
    }

    private void ReceiveRequest(Action action, int slot, int itemType, Vector2 aim, bool worldAim)
    {
        if (lastRequestTick == Main.GameUpdateCount || !CanAct()
            || Player.selectedItem != slot || Player.HeldItem.type != itemType)
            return;
        lastRequestTick = Main.GameUpdateCount;
        if (worldAim && !IsWorldTargetSpecial(action))
            return;
        Accept(action, aim, worldAim);
    }

    private void ReceiveDustCatch(int slot, int itemType, uint flightId)
    {
        if (Player.selectedItem == slot && Player.HeldItem.type == itemType)
            AcceptDustCatch(flightId);
    }

    private void ReceiveSwordAim(int slot, Vector2 aim)
    {
        if (Player.selectedItem == slot && Held is HongSword && CanAct()
            && swordAction?.Projectile.active == true)
            swordAction.UpdateSwordTarget(slot, aim);
    }
}
