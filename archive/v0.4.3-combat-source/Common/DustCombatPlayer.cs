using System;
using System.IO;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using DustMod = global::DrunkenTwinForms.DrunkenTwinForms;

namespace DrunkenTwinForms.Common;

public sealed class DustCombatPlayer : ModPlayer
{
    private const byte InputPacket = 32;
    private const byte StatePacket = 33;
    private const int CatchBonusDuration = 260;
    private const int ParryDuration = 13;
    public const int MaxRopeTokens = 3;

    private enum Input : byte { Light, Charge, Release, Martial, Special, Parry, CancelCharge }
    private enum Weapon : byte { None, Umbrella, Dart }

    private DustUmbrellaFlight activeFlight;
    private DustPhantom phantom;
    private DustManeuver chargeEffect;
    private Weapon charging;
    private int chargingSlot;
    private float chargeAngle;
    private bool holdingChargeLocally;
    private Weapon localChargeWeapon;
    private Weapon trackedWeapon;
    private int trackedSlot = -1;
    private int lightDirection;
    private int actionLock;
    private int chainDelay;
    private float chainAngle;
    private int catchBuffer;
    private int catchGrace;
    private int resonanceLock;
    private int throwsUntilPhantom;
    private int umbrellaMartial;
    private int ropeMartial;
    private int umbrellaSpecial;
    private int ropeSpecial;
    private int parryWindow;
    private int predictedParry;
    private int tokenReturnLock;
    private int RopeRank => Rank(DustHeart.RopeAndWood);
    private bool resetWhileDead;
    private bool stateSent;
    private ulong nextInputAt;

    private bool Local => Player.whoAmI == Main.myPlayer && !Main.dedServ;
    private bool CanFight => Player.active && !Player.dead && !Player.CCed && !Player.noItems && Held != Weapon.None;
    private Weapon Held => Player.HeldItem.ModItem switch
    {
        SpringUmbrella => Weapon.Umbrella,
        CloudRopeDart => Weapon.Dart,
        _ => Weapon.None
    };
    private bool UsingUmbrella => Held == Weapon.Umbrella;
    private bool HeavyHeld => Player.controlUseTile || Main.mouseRight;
    private bool ClientOnly => Main.netMode == NetmodeID.MultiplayerClient;

    public bool CatchReady { get; private set; }
    public int CatchBonusTicks { get; private set; }
    public int UmbrellasInFlight { get; private set; }
    public bool HasPhantom { get; private set; }
    public int UmbrellaChainRemaining { get; private set; }
    public int ChargeTicks { get; private set; }
    public int ChargeDuration => Held == Weapon.Dart ? 40 : 34;
    public bool IsCharging => ClientOnly ? holdingChargeLocally : charging != Weapon.None;
    public int RopeTokens { get; private set; } = 2;
    public int CaptureTicks { get; private set; }
    public bool RopeComboReady => CaptureTicks > 0;
    public int SoulStacks { get; private set; }
    public bool SoulBroken => SoulStacks >= DustSoulMarks.BrokenStacks;
    public int MartialCooldownTicks => UsingUmbrella ? umbrellaMartial : ropeMartial;
    public int SpecialCooldownTicks => UsingUmbrella ? umbrellaSpecial : ropeSpecial;
    public int ParryCooldownTicks { get; private set; }
    public int TangSongTicks { get; private set; }
    public bool TangSongOffense => TangSongTicks > 0 && Rank(DustHeart.TangSong) >= 0
        && (Rank(DustHeart.TangSong) == 6 || Player.statLife >= Player.statLifeMax2 * .60f);
    public bool TangSongDefense => TangSongTicks > 0 && Rank(DustHeart.TangSong) >= 0
        && (Rank(DustHeart.TangSong) == 6 || Player.statLife < Player.statLifeMax2 * .60f);

    internal int Rank(DustHeart heart) => Player.GetModPlayer<DustTraining>().Rank(heart);
    internal bool HoldsUmbrella => CanFight && UsingUmbrella;
    private float SwapRange => 390f + 24f * Math.Max(0, Rank(DustHeart.ThousandCamps));

    public override void OnEnterWorld() => ResetCombat();
    public override void PlayerDisconnect() => ResetCombat();

    public override void UpdateDead()
    {
        if (!resetWhileDead)
        {
            ResetCombat();
            resetWhileDead = true;
        }
    }

    public override void PreUpdate()
    {
        if (!Player.active || Player.dead)
            return;
        resetWhileDead = false;
        if (!DustCombatMath.Authority && !Local)
            return;

        RefreshHeld();
        actionLock = Dec(actionLock);
        chainDelay = Dec(chainDelay);
        catchBuffer = Dec(catchBuffer);
        catchGrace = Dec(catchGrace);
        resonanceLock = Dec(resonanceLock);
        umbrellaMartial = Dec(umbrellaMartial);
        ropeMartial = Dec(ropeMartial);
        umbrellaSpecial = Dec(umbrellaSpecial);
        ropeSpecial = Dec(ropeSpecial);
        tokenReturnLock = Dec(tokenReturnLock);
        parryWindow = Dec(parryWindow);
        predictedParry = Dec(predictedParry);
        CaptureTicks = Dec(CaptureTicks);
        CatchBonusTicks = Dec(CatchBonusTicks);
        TangSongTicks = Dec(TangSongTicks);
        ParryCooldownTicks = Dec(ParryCooldownTicks);
    }

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (!Local || !CanFight || Player.mouseInterface || Main.mapFullscreen)
            return;

        Vector2 aim = Main.MouseWorld - Player.MountedCenter;
        if (DustMod.ParryKey?.JustPressed == true)
            TryUseParry(aim);
        else if (DustMod.SpecialKey?.JustPressed == true)
            TryUseSpecial(aim);
        else if (DustMod.MartialKey?.JustPressed == true)
            TryUseMartial(aim);
    }

    public override void PostUpdateEquips()
    {
        if (Local && holdingChargeLocally)
        {
            if (!CanFight || Held != localChargeWeapon)
                holdingChargeLocally = false;
            else if (Player.mouseInterface || Main.mapFullscreen)
            {
                holdingChargeLocally = false;
                Dispatch(Input.CancelCharge, Vector2.Zero);
            }
            else if (!HeavyHeld)
                ReleaseCharge(Main.MouseWorld - Player.MountedCenter);
        }

        if (!DustCombatMath.Authority || !Player.active || Player.dead)
            return;
        RefreshFlight();
        if (CanFight)
        {
            if (charging != Weapon.None)
            {
                ChargeTicks++;
                if (ChargeTicks > ChargeDuration + 12)
                    CompleteCharge(chargeAngle);
            }
            if (UsingUmbrella && UmbrellaChainRemaining > 0 && chainDelay == 0 && catchGrace == 0
                && charging == Weapon.None && ThrowUmbrella(DustThrow.Martial, chainAngle, 1f))
            {
                UmbrellaChainRemaining--;
                chainDelay = 46;
            }
        }
        else
        {
            CancelCharge();
            UmbrellaChainRemaining = 0;
        }

        CatchReady = HoldsUmbrella && (catchGrace > 0 || FindCatch() != null);
        HasPhantom = Live(phantom);
        if (Main.GameUpdateCount % 6 == (ulong)(Player.whoAmI % 6))
        {
            SoulStacks = Held == Weapon.None ? 0 : NearbyStacks(380f);
            if (Main.netMode == NetmodeID.Server && (Held != Weapon.None || stateSent))
            {
                SendState();
                stateSent = Held != Weapon.None;
            }
        }
    }

    public bool CanUseMouse(bool alternate)
    {
        if (!CanFight || (Local && (Player.mouseInterface || Main.mapFullscreen)))
            return false;
        RefreshHeld();
        if (alternate)
            return !IsCharging && actionLock == 0 && (!UsingUmbrella ||
                (UmbrellasInFlight == 0 && UmbrellaChainRemaining == 0));
        if (UsingUmbrella)
            return !IsCharging && (CatchReady || UmbrellasInFlight > 0 ||
                (actionLock == 0 && UmbrellaChainRemaining == 0));
        return !IsCharging && actionLock == 0;
    }

    public bool TryUseMouse(bool alternate, Vector2 aim)
    {
        bool accepted = Dispatch(alternate ? Input.Charge : Input.Light, aim);
        if (accepted && alternate && Local && HeavyHeld)
        {
            localChargeWeapon = Held;
            holdingChargeLocally = true;
        }
        return accepted;
    }

    public bool ReleaseCharge(Vector2 aim)
    {
        holdingChargeLocally = false;
        return Dispatch(Input.Release, aim);
    }

    public bool TryUseMartial(Vector2 aim) => Dispatch(Input.Martial, aim);
    public bool TryUseSpecial(Vector2 aim) => Dispatch(Input.Special, aim);

    public bool TryUseParry(Vector2 aim)
    {
        if (ParryCooldownTicks > 0)
            return false;
        bool accepted = Dispatch(Input.Parry, aim);
        if (accepted && ClientOnly)
        {
            predictedParry = ParryDuration;
            ParryCooldownTicks = 95;
        }
        return accepted;
    }

    private bool Dispatch(Input input, Vector2 aim)
    {
        if (!CanFight || !DustCombatMath.Finite(aim))
            return false;
        float angle = aim.SafeNormalize(new Vector2(Player.direction == -1 ? -1f : 1f, 0)).ToRotation();
        if (DustCombatMath.Authority)
            return Apply(input, angle);
        if (!Local || Netplay.Connection?.Socket is not { } socket || !socket.IsConnected())
            return false;
        var packet = ModContent.GetInstance<DustMod>().GetPacket();
        packet.Write(InputPacket);
        packet.Write((byte)input);
        packet.Write((byte)Player.selectedItem);
        packet.Write((byte)Held);
        packet.Write(angle);
        packet.Send();
        return true;
    }

    public static void Receive(byte opcode, BinaryReader reader, int whoAmI)
    {
        if (opcode == InputPacket && Main.netMode == NetmodeID.Server && (uint)whoAmI < Main.maxPlayers)
        {
            if (!CanRead(reader, 7))
                return;
            var input = (Input)reader.ReadByte();
            int slot = reader.ReadByte();
            var weapon = (Weapon)reader.ReadByte();
            float angle = reader.ReadSingle();
            Player player = Main.player[whoAmI];
            if (!player.active || player.dead || !float.IsFinite(angle) || MathF.Abs(angle) > MathHelper.Pi + .001f
                || input > Input.CancelCharge || player.selectedItem != slot)
                return;

            DustCombatPlayer combat = player.GetModPlayer<DustCombatPlayer>();
            if (weapon == Weapon.None || weapon != combat.Held || !combat.CanFight)
                return;

            // A charge and its release can arrive in the same network update.
            if (input is not (Input.Release or Input.CancelCharge))
            {
                if (Main.GameUpdateCount < combat.nextInputAt)
                    return;
                combat.nextInputAt = Main.GameUpdateCount + 2;
            }
            combat.Apply(input, angle);
            return;
        }
        if (opcode == StatePacket && Main.netMode == NetmodeID.MultiplayerClient && (uint)Main.myPlayer < Main.maxPlayers
            && CanRead(reader, 21))
            Main.LocalPlayer.GetModPlayer<DustCombatPlayer>().ReadState(reader);
    }

    private bool Apply(Input input, float angle)
    {
        RefreshHeld();
        RefreshFlight();
        return input switch
        {
            Input.Light => Light(angle),
            Input.Charge => StartCharge(angle),
            Input.Release => CompleteCharge(angle),
            Input.CancelCharge => CancelCharge(),
            Input.Martial => Martial(angle),
            Input.Special => Special(angle),
            Input.Parry => Parry(angle),
            _ => false
        };
    }

    private bool Light(float angle)
    {
        if (charging != Weapon.None)
            return false;
        if (!UsingUmbrella)
        {
            if (actionLock > 0 || !SpawnManeuver(DustMotion.RopeLight, angle, lightDirection, Player.MountedCenter, out _))
                return false;
            lightDirection ^= 1;
            actionLock = 19;
            return true;
        }

        DustUmbrellaFlight catching = FindCatch();
        if (catching != null)
        {
            RewardCatch();
            catching.Projectile.Kill();
            return true;
        }
        if (catchGrace > 0)
        {
            RewardCatch();
            return true;
        }
        if (UmbrellasInFlight > 0)
            catchBuffer = 8;
        if (actionLock > 0 || UmbrellaChainRemaining > 0 || !ThrowUmbrella(DustThrow.Light, angle, .75f))
            return catchBuffer > 0;
        actionLock = 16;
        return true;
    }

    private bool StartCharge(float angle)
    {
        if (actionLock != 0 || charging != Weapon.None || (UsingUmbrella &&
                (UmbrellasInFlight != 0 || UmbrellaChainRemaining > 0)))
            return false;

        DustMotion motion = UsingUmbrella ? DustMotion.UmbrellaCharge : DustMotion.RopeCharge;
        if (!SpawnManeuver(motion, angle, 0f, Player.MountedCenter, out chargeEffect))
            return false;
        charging = Held;
        chargingSlot = Player.selectedItem;
        chargeAngle = angle;
        ChargeTicks = 0;
        return true;
    }

    private bool CompleteCharge(float angle)
    {
        if (charging == Weapon.None || charging != Held || chargingSlot != Player.selectedItem)
            return false;
        float fraction = MathHelper.Clamp(ChargeTicks / (float)ChargeDuration, 0f, 1f);
        float startAngle = chargeAngle;
        CancelCharge();
        if (UsingUmbrella)
        {
            if (!ThrowUmbrella(DustThrow.Charged, startAngle, fraction))
                return false;
            actionLock = 19;
            return true;
        }
        if (!SpawnManeuver(DustMotion.RopeHeavy, angle, fraction, Player.MountedCenter, out _))
            return false;
        if (fraction >= .82f)
            OpenCapture();
        actionLock = 25;
        return true;
    }

    private bool CancelCharge()
    {
        bool wasCharging = charging != Weapon.None;
        charging = Weapon.None;
        ChargeTicks = 0;
        holdingChargeLocally = false;
        if (DustCombatMath.Authority && Live(chargeEffect))
            chargeEffect.Projectile.Kill();
        chargeEffect = null;
        return wasCharging;
    }

    private bool Martial(float angle)
    {
        if (actionLock > 0 || charging != Weapon.None || MartialCooldownTicks > 0)
            return false;
        if (UsingUmbrella)
        {
            if (!ThrowUmbrella(DustThrow.Martial, angle, 1f, firstMartialThrow: true))
                return false;
            chainAngle = angle;
            UmbrellaChainRemaining = 2;
            chainDelay = 46;
            actionLock = 14;
            umbrellaMartial = Discount(300);
            return true;
        }

        int cost = NearbyStacks(330f) >= DustSoulMarks.BrokenStacks ? 1 : 2;
        if (RopeTokens < cost || !SpawnManeuver(DustMotion.RopeMartial, angle, RopeComboReady ? 1f : 0f,
                Player.MountedCenter, out _))
            return false;
        RopeTokens -= cost;
        ropeMartial = Discount(230);
        actionLock = 24;
        OpenCapture();
        return true;
    }

    private bool Special(float angle)
    {
        if (actionLock > 0 || charging != Weapon.None || SpecialCooldownTicks > 0)
            return false;
        Vector2 center = Player.Center;
        if (!UsingUmbrella)
        {
            int stacks = NearbyStacks(DustManeuver.SnapRadius);
            int cost = stacks >= DustSoulMarks.BrokenStacks ? 0 : 1;
            if (stacks == 0 || RopeTokens < cost || !SpawnManeuver(DustMotion.RopeSnap, angle, 0f, center, out _))
                return false;
            RopeTokens -= cost;
            ropeSpecial = Discount(240);
            actionLock = 20;
            return true;
        }

        Vector2 anchor = HasPhantom && Live(phantom) ? phantom.Projectile.Center : center;
        float swapRange = SwapRange;
        bool swap = anchor != center && Vector2.DistanceSquared(anchor, center) <= swapRange * swapRange
            && !Player.mount.Active && !Player.pulley && Player.grapCount == 0
            && DustCombatMath.ClearPlayerPath(Player, anchor)
            && DustCombatMath.OpenBox(center - new Vector2(6), 12, 12);
        if (!SpawnManeuver(DustMotion.UmbrellaWhirl, angle, swap ? 1f : 0f, swap ? anchor : center, out _))
            return false;
        if (swap)
        {
            Vector2 destination = anchor - Player.Size * .5f;
            Player.Teleport(destination, TeleportationStyleID.RodOfDiscord);
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, Player.whoAmI,
                    destination.X, destination.Y, TeleportationStyleID.RodOfDiscord);
            phantom.MoveTo(center);
        }
        umbrellaSpecial = Discount(275);
        actionLock = 20;
        return true;
    }

    private bool Parry(float angle)
    {
        if (ParryCooldownTicks > 0 || charging != Weapon.None
            || !SpawnManeuver(DustMotion.Parry, angle, 0f, Player.MountedCenter, out _))
            return false;
        parryWindow = ParryDuration;
        ParryCooldownTicks = 95;
        return true;
    }

    public override bool ConsumableDodge(Player.HurtInfo info)
    {
        if (!Local || !CanFight || info.PvP || (ClientOnly ? predictedParry : parryWindow) <= 0
            || !info.DamageSource.TryGetCausingEntity(out Entity source)
            || source is not (NPC { friendly: false } or Projectile { hostile: true }))
            return false;
        predictedParry = parryWindow = 0;
        return true;
    }

    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (Local && Held != Weapon.None && !modifiers.PvP && TangSongDefense)
            modifiers.FinalDamage *= 1f - (.08f + .01f * Rank(DustHeart.TangSong));
    }

    private bool ThrowUmbrella(DustThrow style, float angle, float charge, bool firstMartialThrow = false)
    {
        if (!DustCombatMath.Authority || Live(activeFlight))
            return false;
        bool enhanced = CatchBonusTicks > 0;
        float speed = MathHelper.Lerp(10.5f, 13.5f, charge);
        DustAttack attack = DustAttack.From(Player, Player.HeldItem);
        Vector2 origin = DustUmbrellaFlight.FitWithinWorld(Player.MountedCenter);
        int index = Projectile.NewProjectile(Player.GetSource_ItemUse(Player.HeldItem), origin,
            angle.ToRotationVector2() * speed, ModContent.ProjectileType<DustUmbrellaFlight>(), 0, 0f, Main.myPlayer,
            Player.whoAmI, DustUmbrellaFlight.Pack(style, enhanced));
        if (!ValidProjectile(index) || Main.projectile[index].ModProjectile is not DustUmbrellaFlight flight)
            return false;
        int rank = Rank(DustHeart.ThousandCamps);
        int period = rank >= 6 ? 1 : rank >= 3 ? 2 : 3;
        bool phantomRequested = style == DustThrow.Charged && charge >= .82f;
        if (rank >= 0 && (++throwsUntilPhantom >= period || firstMartialThrow || phantomRequested))
        {
            phantomRequested = true;
            throwsUntilPhantom = 0;
        }
        flight.Configure(attack, charge, phantomRequested);
        activeFlight = flight;
        UmbrellasInFlight = 1;
        if (enhanced)
            CatchBonusTicks = 0;
        return true;
    }

    internal void AtTurn(DustUmbrellaFlight flight)
    {
        if (!flight.WantsPhantom)
            return;
        if (flight.ClosestImpact is Vector2 impact && PlaceReachablePhantom(impact, flight.Attack))
            return;
        PlaceReachablePhantom(flight.Projectile.Center, flight.Attack);
    }

    private bool PlaceReachablePhantom(Vector2 preferred, DustAttack attack)
    {
        Vector2 origin = Player.Center;
        Vector2 delta = preferred - origin;
        Vector2 direction = delta.SafeNormalize(Vector2.Zero);
        float distance = Math.Min(SwapRange - 24f, delta.Length());
        for (int inset = 0; inset <= 5 && distance - inset * 14f >= 8f; inset++)
        {
            Vector2 point = origin + direction * (distance - inset * 14f);
            for (int lift = 0; lift <= 3; lift++)
            {
                Vector2 anchor = point - new Vector2(0f, lift * 8f * Player.gravDir);
                if (DustCombatMath.ClearPlayerPath(Player, anchor) && PlacePhantom(anchor, attack))
                    return true;
            }
        }
        return false;
    }

    internal void Arrived(DustUmbrellaFlight flight, bool windowOpened)
    {
        if (!ReferenceEquals(activeFlight, flight) || !HoldsUmbrella || !windowOpened)
            return;
        if (catchBuffer > 0)
            RewardCatch();
        else
            catchGrace = 10;
    }

    internal void EndFlight(DustUmbrellaFlight flight)
    {
        if (!ReferenceEquals(activeFlight, flight))
            return;
        activeFlight = null;
        UmbrellasInFlight = 0;
    }

    private DustUmbrellaFlight FindCatch() =>
        Live(activeFlight) && activeFlight.CanCatch(Player) ? activeFlight : null;

    private void RewardCatch()
    {
        catchBuffer = catchGrace = 0;
        CatchBonusTicks = CatchBonusDuration;
        chainDelay = Math.Min(chainDelay, 7);
        SpawnManeuver(DustMotion.Catch, 0f, 0f, Player.MountedCenter, out _);
        int rank = Rank(DustHeart.ThousandCamps);
        Vector2 center = Live(phantom) && DustCombatMath.Visible(Player.Center, phantom.Projectile.Center)
            && Vector2.DistanceSquared(Player.Center, phantom.Projectile.Center) <= 520f * 520f
            ? phantom.Projectile.Center : Player.Center;
        if ((rank >= 0 && Live(phantom)) || NearbyStacks(135f) > 0)
            Resonate(center, DustAttack.From(Player, Player.HeldItem), rank);
    }

    private bool PlacePhantom(Vector2 center, DustAttack attack)
    {
        if (!DustCombatMath.OpenBox(center - new Vector2(7f), 14, 14))
            return false;
        int rank = Rank(DustHeart.ThousandCamps);
        bool replacing = Live(phantom);
        int lifetime = 310 + 28 * Math.Max(0, rank);
        int index = Projectile.NewProjectile(Player.GetSource_FromThis(), center, Vector2.Zero,
            ModContent.ProjectileType<DustPhantom>(), 0, 0f, Main.myPlayer, Player.whoAmI, lifetime);
        if (!ValidProjectile(index) || Main.projectile[index].ModProjectile is not DustPhantom next)
            return false;
        if (replacing)
            phantom.Projectile.Kill();
        phantom = next;
        HasPhantom = true;
        if (rank >= 0 && (replacing || rank >= 6))
            Resonate(center, attack, rank);
        return true;
    }

    private void Resonate(Vector2 center, DustAttack attack, int rank)
    {
        if (resonanceLock > 0)
            return;
        if (SpawnManeuver(DustMotion.Resonance, 0f, rank, center, out _, attack))
            resonanceLock = 26;
    }

    private bool SpawnManeuver(DustMotion motion, float angle, float variant, Vector2 center,
        out DustManeuver action, DustAttack? attack = null)
    {
        DustAttack profile = attack ?? DustAttack.From(Player, Player.HeldItem);
        int index = Projectile.NewProjectile(Player.GetSource_ItemUse(Player.HeldItem), center,
            angle.ToRotationVector2(), ModContent.ProjectileType<DustManeuver>(), 0, 0f, Main.myPlayer,
            Player.whoAmI, (int)motion, variant);
        action = ValidProjectile(index) ? Main.projectile[index].ModProjectile as DustManeuver : null;
        if (action == null)
            return false;
        action.Configure(profile, Player.selectedItem);
        return true;
    }

    internal bool Strike(NPC npc, Vector2 origin, DustAttack attack, float multiplier, float knockback)
    {
        // The displayed projectiles never apply native contact damage. Only this authority path can strike.
        if (!DustCombatMath.Authority || Player.dead || !Player.active || attack.Damage <= 0
            || !DustCombatMath.CanStrike(npc) || !PlayerLoader.CanHitNPC(Player, npc)
            || !DustSoulMarks.ClaimStrike(npc, Player.whoAmI))
            return false;

        int rank = Rank(DustHeart.Lantern);
        int candles = rank >= 0 ? DustSoulMarks.Candle(npc, Player.whoAmI) : 0;
        if (candles > 0)
        {
            multiplier *= 1f + candles * (.021f + .004f * rank);
            if (rank == 6 && candles == 3 && Vector2.DistanceSquared(Player.Center, npc.Center) >= 150f * 150f)
                multiplier *= 1.09f;
        }
        if (TangSongOffense)
            multiplier *= 1f + (.075f + Rank(DustHeart.TangSong) * .01f);

        int damage = Math.Max(1, (int)MathF.Round(attack.Damage * multiplier));
        bool crit = Main.rand.Next(100) < attack.Crit;
        int side = npc.Center.X >= origin.X ? 1 : -1;
        if (Main.netMode == NetmodeID.Server)
        {
            npc.PlayerInteraction(Player.whoAmI);
            NPC root = DustSoulMarks.Root(npc);
            if (root != npc)
                root.PlayerInteraction(Player.whoAmI);
        }
        Player.ApplyDamageToNPC(npc, damage, attack.Knockback * knockback, side, crit,
            DamageClass.MeleeNoSpeed, damageVariation: true);
        return true;
    }

    internal void MartialHit()
    {
        int rank = Rank(DustHeart.TangSong);
        if (rank >= 0)
            TangSongTicks = 250 + 30 * rank;
    }

    internal void RopeHit(DustMotion motion)
    {
        if (motion == DustMotion.RopeMartial)
            MartialHit();
        if (motion == DustMotion.RopeLight && tokenReturnLock == 0)
        {
            RopeTokens = Math.Min(MaxRopeTokens, RopeTokens + 1);
            tokenReturnLock = 22;
        }
        if (motion == DustMotion.RopeMartial && RopeRank >= 0)
            RopeTokens = Math.Min(MaxRopeTokens, RopeTokens + 1);
        if (motion == DustMotion.RopeSnap && RopeRank >= 6)
            OpenCapture();
    }

    private void OpenCapture() => CaptureTicks = 245 + 18 * Math.Max(0, RopeRank);

    private int Discount(int ticks) => NearbyStacks(330f) >= DustSoulMarks.BrokenStacks ? ticks * 4 / 5 : ticks;

    private int NearbyStacks(float radius)
    {
        int stacks = 0;
        Vector2 center = Player.Center;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!DustCombatMath.CanStrike(npc) || !DustCombatMath.InRadius(center, radius, npc.Hitbox))
                continue;
            int found = DustSoulMarks.Stacks(npc, Player.whoAmI);
            if (found > stacks && DustCombatMath.Visible(center, npc))
                stacks = found;
            if (stacks >= DustSoulMarks.BrokenStacks)
                break;
        }
        return stacks;
    }

    private void RefreshHeld()
    {
        Weapon held = Held;
        if (trackedWeapon == held && trackedSlot == Player.selectedItem)
            return;
        if (charging != Weapon.None || holdingChargeLocally)
            CancelCharge();
        trackedWeapon = held;
        trackedSlot = Player.selectedItem;
        actionLock = Math.Min(actionLock, 6);
        if (held != Weapon.Umbrella)
        {
            chainDelay = UmbrellaChainRemaining = catchBuffer = catchGrace = 0;
            CatchReady = false;
        }
        parryWindow = predictedParry = 0;
    }

    private void RefreshFlight()
    {
        if (!Live(activeFlight))
            activeFlight = null;
        UmbrellasInFlight = activeFlight == null ? 0 : 1;
    }

    private void ResetCombat()
    {
        CancelCharge();
        if (DustCombatMath.Authority)
        {
            if (Live(activeFlight))
                activeFlight.Projectile.Kill();
            if (Live(phantom))
                phantom.Projectile.Kill();
            DustSoulMarks.ClearOwner(Player.whoAmI);
        }
        activeFlight = null;
        phantom = null;
        trackedWeapon = Weapon.None;
        trackedSlot = -1;
        actionLock = chainDelay = catchBuffer = catchGrace = resonanceLock = throwsUntilPhantom = 0;
        umbrellaMartial = ropeMartial = umbrellaSpecial = ropeSpecial = parryWindow = predictedParry = tokenReturnLock = 0;
        CatchBonusTicks = UmbrellasInFlight = UmbrellaChainRemaining = CaptureTicks = SoulStacks = TangSongTicks = ParryCooldownTicks = 0;
        CatchReady = HasPhantom = stateSent = false;
        RopeTokens = 2;
        nextInputAt = 0;
    }

    private void SendState()
    {
        if (Netplay.Clients == null || (uint)Player.whoAmI >= Main.maxPlayers
            || Netplay.Clients[Player.whoAmI] is not { State: >= 10, Socket: not null } client
            || !client.IsConnected())
            return;

        var packet = ModContent.GetInstance<DustMod>().GetPacket();
        packet.Write(StatePacket);
        packet.Write((byte)((CatchReady ? 1 : 0) | (HasPhantom ? 2 : 0)));
        packet.Write((byte)UmbrellasInFlight);
        packet.Write((byte)UmbrellaChainRemaining);
        packet.Write((byte)ChargeTicks);
        packet.Write((byte)RopeTokens);
        packet.Write((byte)SoulStacks);
        packet.Write((ushort)CatchBonusTicks);
        packet.Write((ushort)CaptureTicks);
        packet.Write((ushort)TangSongTicks);
        packet.Write((ushort)umbrellaMartial);
        packet.Write((ushort)ropeMartial);
        packet.Write((ushort)umbrellaSpecial);
        packet.Write((ushort)ropeSpecial);
        packet.Write((byte)ParryCooldownTicks);
        packet.Send(Player.whoAmI);
    }

    private void ReadState(BinaryReader reader)
    {
        int flags = reader.ReadByte();
        CatchReady = (flags & 1) != 0;
        HasPhantom = (flags & 2) != 0;
        UmbrellasInFlight = reader.ReadByte();
        UmbrellaChainRemaining = reader.ReadByte();
        ChargeTicks = reader.ReadByte();
        RopeTokens = reader.ReadByte();
        SoulStacks = reader.ReadByte();
        CatchBonusTicks = reader.ReadUInt16();
        CaptureTicks = reader.ReadUInt16();
        TangSongTicks = reader.ReadUInt16();
        umbrellaMartial = reader.ReadUInt16();
        ropeMartial = reader.ReadUInt16();
        umbrellaSpecial = reader.ReadUInt16();
        ropeSpecial = reader.ReadUInt16();
        int serverParry = reader.ReadByte();
        ParryCooldownTicks = Math.Max(ParryCooldownTicks, serverParry);
    }

    private static int Dec(int value) => Math.Max(0, value - 1);
    private static bool CanRead(BinaryReader reader, int bytes) => !reader.BaseStream.CanSeek
        || reader.BaseStream.Length - reader.BaseStream.Position >= bytes;
    private static bool ValidProjectile(int index) => index >= 0 && index < Main.maxProjectiles && Main.projectile[index].active;
    private static bool Live(ModProjectile value) => value is { Projectile.active: true }
        && ReferenceEquals(value, value.Projectile.ModProjectile);
}
