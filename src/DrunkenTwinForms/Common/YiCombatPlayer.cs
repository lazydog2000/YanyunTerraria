using System;
using System.IO;
using DrunkenTwinForms.Content.Buffs;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

internal enum YiInput : byte { Primary, Martial, Special, FollowUp }
internal enum YiAction : byte { Idle, FanCharge, FanThrow, FanRush, FanGust, FanCircle, FanPursuit, DrumWindup, DrumWhips, DrumCharge, DrumBeat }

public sealed partial class YiCombatPlayer : ModPlayer
{
    private const byte RequestPacket = 99;
    private const byte StatePacket = 100;
    private const byte ShieldPacket = 101;

    private YiAction action;
    private int elapsed;
    private int lockTicks;
    private int slot;
    private Item actingItem;
    private MartialAttack attack;
    private Vector2 direction;
    private Vector2 startingPoint;
    private int immunity;
    private int fieldShield;
    private int shield;
    private int shieldTicks;
    private Item flightItem;
    private float wingTimeBeforeFlightMovement;
    private int rocketTimeBeforeFlightMovement;
    private ulong requestTick = ulong.MaxValue;

    internal YiAction CurrentAction => action;
    internal int ActionAge => elapsed;
    internal Vector2 ActionDirection => direction;
    private MartialCombatPlayer Combat => Player.GetModPlayer<MartialCombatPlayer>();
    private bool HoldingFan => Player.HeldItem.ModItem is YiFan;
    private bool HoldingDrum => Player.HeldItem.ModItem is YiDrum;
    private bool CanAct => MartialCombatMath.Available(Player) && !Player.noItems && !Player.CCed
        && (HoldingFan || HoldingDrum) && Player.GetModPlayer<YuUmbrellaPlayer>().AllowsCombatWithHeldItem(Player.HeldItem);
    internal bool HasFavor => Player.HasBuff(ModContent.BuffType<YiFavorBuff>());
    public int FlowStacks { get; private set; }
    public int Rhythm { get; private set; }
    public int FlightTicks { get; private set; }
    public int FlightBeatsLeft { get; private set; }
    public int WindCharges { get; private set; }
    public int YiShield => shield;
    public bool HasFlowShield => fieldShield > 0;
    public bool HasOrdinaryBeat => ordinaryBeat > 0;
    public bool HasMartialBinding => martialBinding.Expiry > 0;
    public bool HasFollowUpBinding => followUpBinding.Expiry > 0;
    internal bool CanPlayFlightBeat => FlightTicks > 0 && beatRecovery == 0 && FlightBeatsLeft > 0;
    internal int MartialDelay => HoldingFan ? fanMartialDelay : drumMartialDelay;
    internal int SpecialDelay => HoldingFan ? (WindCharges > 0 ? 0 : fanSpecialDelay) : beatRecovery;

    internal bool CanRequest(YiInput input)
    {
        if (!CanAct)
            return false;
        if (HoldingDrum && FlightTicks > 0)
            return input == YiInput.FollowUp || (input == YiInput.Primary && CanPlayFlightBeat);
        if (action != YiAction.Idle)
            return false;
        return HoldingFan ? CanUseFan(input) : CanUseDrum(input);
    }

    private bool HasMana(int baseCost) => Player.statMana >= YuCasting.ManaCost(Player, baseCost);
    private bool PayMana(int baseCost) => YuCasting.Pay(Player, baseCost);
    private IEntitySource Source() => Player.GetSource_Misc("YiMartialArts");

    internal bool Submit(YiInput input, Vector2 aim)
    {
        if (!CanRequest(input) || !MartialCombatMath.Finite(aim))
            return false;

        Vector2 view = ReferenceView;
        if (!Main.dedServ && Main.screenWidth > 0 && Main.screenHeight > 0)
            view = LimitView(new Vector2(Main.screenWidth, Main.screenHeight) * .5f / Main.GameViewMatrix.Zoom);
        if (MartialCombatMath.Authority)
            return Accept(input, aim, view);

        NetMessage.SendData(MessageID.PlayerControls, number: Player.whoAmI);
        ModPacket packet = Mod.GetPacket();
        packet.Write(RequestPacket);
        packet.Write((byte)input);
        packet.Write((byte)Player.selectedItem);
        packet.Write(Player.HeldItem.type);
        packet.WriteVector2(aim);
        packet.WriteVector2(view);
        packet.Send();
        return true;
    }

    private static readonly Vector2 ReferenceView = new(960f, 540f);
    private static Vector2 LimitView(Vector2 view) =>
        Vector2.Clamp(view, new Vector2(240f, 160f), new Vector2(1500f, 850f));

    private bool Accept(YiInput input, Vector2 aim, Vector2 view)
    {
        if (!CanRequest(input))
            return false;

        Vector2 facing = Vector2.UnitX * Player.direction;
        Vector2 heading = Vector2.Clamp(aim, new Vector2(-4000f), new Vector2(4000f)).SafeNormalize(facing);
        MartialAttack snapshot = MartialAttack.From(Player, input == YiInput.Primary);
        bool accepted = HoldingFan ? UseFan(input, heading, view, snapshot) : UseDrum(input, heading, snapshot);
        if (accepted)
            SendState();
        return accepted;
    }

    private void Begin(YiAction next, Vector2 heading, MartialAttack snapshot, int duration = 0)
    {
        action = next;
        elapsed = 0;
        lockTicks = duration;
        slot = Player.selectedItem;
        actingItem = Player.HeldItem;
        attack = snapshot;
        direction = heading;
        startingPoint = Player.MountedCenter;
        if (Math.Abs(heading.X) > .05f)
            Player.ChangeDir(heading.X < 0f ? -1 : 1);
    }

    private void Continue(YiAction next, int duration = 0)
    {
        action = next;
        elapsed = 0;
        lockTicks = duration;
        SendState();
    }

    private void EndAction()
    {
        action = YiAction.Idle;
        actingItem = null;
        lockTicks = 0;
        pursuitTargets.Clear();
        rushTarget = default;
        SendState();
    }

    public override void PreUpdate()
    {
        Tick(ref immunity);
        Tick(ref fieldShield);
        if (Tick(ref shieldTicks))
            shield = 0;
        UpdateFanTimers();
        UpdateDrumTimers();
        if (FlightTicks > 0)
        {
            wingTimeBeforeFlightMovement = Player.wingTime;
            rocketTimeBeforeFlightMovement = Player.rocketTime;
        }
        if (action != YiAction.Idle)
            elapsed++;

        if (!MartialCombatMath.Authority)
            return;
        if (action == YiAction.Idle)
            return;
        if (!CanAct || Player.selectedItem != slot || Player.HeldItem != actingItem)
        {
            if (action == YiAction.FanPursuit && MartialCombatMath.Available(Player))
                ReturnFromPursuit(strike: false);
            EndAction();
            return;
        }

        if (HoldingFan)
            UpdateFan();
        else
            UpdateDrum();
        if (lockTicks > 0 && elapsed >= lockTicks)
            EndAction();
    }

    private static bool Tick(ref int ticks) => ticks > 0 && --ticks == 0;

    public override void OnEnterWorld() => UpdateDead();
    public override void PlayerDisconnect() => UpdateDead();

    public override void UpdateDead()
    {
        action = YiAction.Idle;
        actingItem = flightItem = null;
        elapsed = lockTicks = immunity = fieldShield = shield = shieldTicks = 0;
        requestTick = ulong.MaxValue;
        ResetFan();
        ResetDrum();
    }

    public override void PreUpdateMovement()
    {
        if (!MartialCombatMath.Available(Player) || !MartialCombatMath.Authority && Player.whoAmI != Main.myPlayer)
            return;
        if (FlightTicks > 0 && HoldingDrum)
        {
            Vector2 heading = new((Player.controlRight ? 1 : 0) - (Player.controlLeft ? 1 : 0),
                (Player.controlDown ? 1 : 0) - (Player.controlUp || Player.controlJump ? 1 : 0));
            Player.gravity = 0f;
            Player.fallStart = (int)(Player.position.Y / 16f);
            Player.velocity = heading.SafeNormalize(Vector2.Zero) * 8.4f;
        }
        else if (action == YiAction.DrumCharge && HoldingDrum)
        {
            Player.velocity.X = direction.X * 4.8f;
        }
    }

    public override bool ImmuneTo(PlayerDeathReason damageSource, int cooldownCounter, bool dodgeable) =>
        immunity > 0 || (HoldingFan && action == YiAction.FanRush)
        || (HoldingFan && action == YiAction.FanCharge && DustTempering.EffectiveTier(Player.HeldItem) >= DustTempering.PlanteraTier)
        || (HoldingDrum && FlightTicks > 0 && DustTempering.EffectiveTier(Player.HeldItem) >= DustTempering.PlanteraTier);

    public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot) =>
        action != YiAction.FanPursuit || !HoldingFan;

    public override void PostUpdate()
    {
        if (FlightTicks <= 0 || !HoldingDrum)
            return;
        Player.wingTime = Math.Max(Player.wingTime, wingTimeBeforeFlightMovement);
        Player.rocketTime = Math.Max(Player.rocketTime, rocketTimeBeforeFlightMovement);
    }

    internal void Protect(int duration) => immunity = Math.Max(immunity, duration);

    internal void GrantFieldShield()
    {
        fieldShield = 480;
        SendState();
    }

    private void GrantDrumShield(int amount)
    {
        shield = Math.Max(shield, Math.Min(ushort.MaxValue, amount));
        shieldTicks = 480;
        SendState();
    }

    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (Player.HasBuff(ModContent.BuffType<YiInkBuff>()))
            modifiers.FinalDamage *= 1.15f;
        if (modifiers.PvP)
            return;
        if (action == YiAction.DrumCharge && HoldingDrum)
        {
            modifiers.Knockback *= 0f;
            modifiers.FinalDamage *= .7f;
        }
        if (fieldShield == 0 && shield > 0)
        {
            modifiers.ModifyHurtInfo += (ref Player.HurtInfo info) =>
            {
                if (info.Damage <= shield)
                    return;
                int absorbed = shield;
                info.Damage -= absorbed;
                SpendShield(absorbed);
            };
        }
    }

    public override bool ConsumableDodge(Player.HurtInfo info)
    {
        if (info.PvP || (fieldShield <= 0 && shield < info.Damage))
            return false;
        SpendShield(fieldShield > 0 ? 0 : info.Damage);
        return true;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!MartialCombatMath.Authority || damageDone <= 0 || target.type == NPCID.TargetDummy
            || Player.statLife >= Player.statLifeMax2)
            return;
        foreach (Projectile projectile in Main.ActiveProjectiles)
        {
            if (projectile.ModProjectile is not YiField { ProvidesLeech: true } field
                || field.OwnerId != Player.whoAmI || !field.Contains(Player))
                continue;
            Combat.Heal(Math.Clamp(damageDone / 10, 1, 16));
            break;
        }
    }

    private void SpendShield(int amount)
    {
        if (amount == 0)
            fieldShield = 0;
        else
            shield = Math.Max(0, shield - amount);
        if (MartialCombatMath.Authority)
        {
            SendState();
            return;
        }
        ModPacket packet = Mod.GetPacket();
        packet.Write(ShieldPacket);
        packet.Write((ushort)amount);
        packet.Send();
    }

    public override void SyncPlayer(int toWho, int fromWho, bool newPlayer) => SendState(toWho);

    internal void SendState(int toWho = -1)
    {
        if (Main.netMode != NetmodeID.Server || (uint)Player.whoAmI >= Main.maxPlayers)
            return;

        ModPacket packet = Mod.GetPacket();
        packet.Write(StatePacket);
        packet.Write((byte)Player.whoAmI);
        packet.Write((byte)action);
        packet.WriteVector2(direction);
        packet.Write((ushort)elapsed);
        packet.Write((byte)Rhythm);
        packet.Write((byte)FlightBeatsLeft);
        packet.Write((ushort)FlightTicks);
        packet.Write((byte)FlowStacks);
        packet.Write((byte)WindCharges);
        packet.Write((ushort)ordinaryBeat);
        packet.Write((ushort)martialBinding.Expiry);
        packet.Write((ushort)followUpBinding.Expiry);
        packet.Write((ushort)fanMartialDelay);
        packet.Write((ushort)fanSpecialDelay);
        packet.Write((ushort)drumMartialDelay);
        packet.Write((ushort)beatRecovery);
        packet.Write((ushort)immunity);
        packet.Write((ushort)fieldShield);
        packet.Write((ushort)shield);
        packet.Write((ushort)shieldTicks);
        packet.Send(toWho);
    }

    internal static void Receive(byte opcode, BinaryReader reader, int sender)
    {
        if (Main.netMode == NetmodeID.Server && (uint)sender < Main.maxPlayers)
        {
            if (opcode == RequestPacket)
            {
                YiInput input = (YiInput)reader.ReadByte();
                int expectedSlot = reader.ReadByte();
                int itemType = reader.ReadInt32();
                Vector2 aim = reader.ReadVector2();
                Vector2 view = reader.ReadVector2();
                if (input <= YiInput.FollowUp && expectedSlot < 59
                    && MartialCombatMath.Finite(aim) && MartialCombatMath.Finite(view))
                {
                    Main.QueueMainThreadAction(() =>
                    {
                        Player player = Main.player[sender];
                        var yi = player.GetModPlayer<YiCombatPlayer>();
                        if (yi.requestTick == Main.GameUpdateCount || player.selectedItem != expectedSlot
                            || player.HeldItem.type != itemType)
                            return;
                        yi.requestTick = Main.GameUpdateCount;
                        yi.Accept(input, aim, LimitView(view));
                    });
                }
            }
            else if (opcode == ShieldPacket)
            {
                int amount = reader.ReadUInt16();
                Main.QueueMainThreadAction(() =>
                {
                    Player player = Main.player[sender];
                    if (MartialCombatMath.Available(player))
                        player.GetModPlayer<YiCombatPlayer>().SpendShield(amount);
                });
            }
            return;
        }
        if (Main.netMode != NetmodeID.MultiplayerClient || opcode != StatePacket)
            return;

        int playerIndex = reader.ReadByte();
        if (playerIndex < Main.maxPlayers)
            Main.player[playerIndex].GetModPlayer<YiCombatPlayer>().ReadState(reader);
    }

    private void ReadState(BinaryReader reader)
    {
        action = (YiAction)reader.ReadByte();
        direction = reader.ReadVector2();
        elapsed = reader.ReadUInt16();
        Rhythm = reader.ReadByte();
        FlightBeatsLeft = reader.ReadByte();
        FlightTicks = reader.ReadUInt16();
        FlowStacks = reader.ReadByte();
        WindCharges = reader.ReadByte();
        ordinaryBeat = reader.ReadUInt16();
        martialBinding.Expiry = reader.ReadUInt16();
        followUpBinding.Expiry = reader.ReadUInt16();
        fanMartialDelay = reader.ReadUInt16();
        fanSpecialDelay = reader.ReadUInt16();
        drumMartialDelay = reader.ReadUInt16();
        beatRecovery = reader.ReadUInt16();
        immunity = reader.ReadUInt16();
        fieldShield = reader.ReadUInt16();
        shield = reader.ReadUInt16();
        shieldTicks = reader.ReadUInt16();
    }
}
