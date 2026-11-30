using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

internal enum SwallowStepTier { None, Swallow, Cloud, Wind, Moon }

public sealed class SwallowStepPlayer : ModPlayer
{
    private const int DashTicks = 10;
    private const int ImmuneTicks = 6;
    private const float DashSpeed = 12f;
    private const int ConfirmationTimeout = 30;
    private const int DodgeJingyuan = 8;
    private const int LandingJingyuan = 12;
    private const int MoonParryReduction = 15;

    private static ModKeybind stepKey;

    private bool usedThisAirborne;
    private bool creditedDodge;
    private bool restoreSpeed;
    private bool protectedThisTick;
    private int queuedDirection;
    private int dashDirection;
    private int dashTicksLeft;
    private float entrySpeed;
    private int confirmationTicks;
    private ushort nextRequest;
    private ushort queuedRequest;
    private ushort lastServerRequest;
    private ushort activeDashRequest;
    private ushort pendingRefresh;

    internal SwallowStepTier Tier { get; private set; }
    internal int SwallowJumpsUsed { get; set; }

    // Integration point for the shared V action when it starts its cooldown.
    internal int ParryCooldownReductionTicks => Tier == SwallowStepTier.Moon ? MoonParryReduction : 0;

    public override void Load() => stepKey = KeybindLoader.RegisterKeybind(Mod, "SwallowStep", "Z");
    public override void Unload() => stepKey = null;

    internal void Enable(SwallowStepTier tier = SwallowStepTier.Swallow)
    {
        if (tier > Tier)
            Tier = tier;
    }

    public override void ResetEffects() => Tier = SwallowStepTier.None;

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (Player.whoAmI != Main.myPlayer || !stepKey.JustPressed)
            return;

        queuedDirection = Player.controlLeft == Player.controlRight
            ? Player.direction : Player.controlLeft ? -1 : 1;
    }

    public override void PreUpdateMovement()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI != Main.myPlayer)
            return;

        protectedThisTick = false;
        if (Tier == SwallowStepTier.None && !usedThisAirborne && !restoreSpeed && dashTicksLeft == 0
            && queuedDirection == 0 && confirmationTicks == 0 && pendingRefresh == 0)
            return;

        bool grounded = IsGrounded();
        if (grounded)
        {
            usedThisAirborne = false;
            confirmationTicks = 0;
            pendingRefresh = 0;
        }
        else if (confirmationTicks > 0)
            confirmationTicks--;

        if (pendingRefresh != 0 && SwallowStepEcho.Spawn(Player, SwallowStepEcho.Refresh, pendingRefresh))
            pendingRefresh = 0;

        if (queuedDirection != 0)
        {
            if (CanStart(grounded))
                RequestOrStart(queuedDirection, queuedRequest);
            queuedDirection = 0;
            queuedRequest = 0;
        }

        if (restoreSpeed || dashTicksLeft > 0 && (grounded || !CanMove()))
        {
            FinishDash();
            return;
        }

        if (dashTicksLeft == 0)
            return;

        protectedThisTick = dashTicksLeft > DashTicks - ImmuneTicks;
        Player.ChangeDir(dashDirection);
        Player.velocity.X = DashSpeed * dashDirection;
    }

    public override void PostUpdate()
    {
        if (dashTicksLeft == 0 || --dashTicksLeft != 0)
            return;

        // Let Terraria finish applying the last movement tick and its tile collision.
        restoreSpeed = true;
    }

    public override bool ImmuneTo(PlayerDeathReason damageSource, int cooldownCounter, bool dodgeable)
    {
        if (!protectedThisTick || !dodgeable || !CanMove())
            return false;

        int projectile = damageSource.SourceProjectileLocalIndex;
        int npc = damageSource.SourceNPCIndex;
        bool hostileProjectile = (uint)projectile < Main.maxProjectiles
            && Main.projectile[projectile] is { active: true, hostile: true, friendly: false };
        if (!hostileProjectile && (npc < 0 || damageSource.SourcePlayerIndex >= 0))
            return false;

        // In multiplayer only an authoritative Hurt call can credit the prevented hit.
        if (MartialCombatMath.Authority && Tier == SwallowStepTier.Moon && !creditedDodge
            && !Player.creativeGodMode && Player.GetModPlayer<MartialCombatPlayer>().YuInvulnerabilityTicks == 0
            && (cooldownCounter < 0 ? !Player.immune
                : (uint)cooldownCounter < Player.hurtCooldowns.Length && Player.hurtCooldowns[cooldownCounter] == 0)
            && (hostileProjectile || (uint)npc < Main.maxNPCs && Main.npc[npc] is { active: true, friendly: false }))
        {
            creditedDodge = true;
            RestoreJingyuan(DodgeJingyuan);
        }
        return true;
    }

    public override void UpdateDead()
    {
        usedThisAirborne = restoreSpeed = protectedThisTick = creditedDodge = false;
        queuedDirection = dashTicksLeft = confirmationTicks = 0;
        queuedRequest = activeDashRequest = pendingRefresh = 0;
        SwallowJumpsUsed = 0;
    }

    public override void OnEnterWorld()
    {
        UpdateDead();
        nextRequest = lastServerRequest = 0;
    }

    public override void PlayerDisconnect() => OnEnterWorld();

    private bool IsGrounded()
    {
        if (Player.velocity.Y * Player.gravDir < 0f)
            return false;

        Vector2 probe = new(0f, Player.gravDir);
        return Collision.TileCollision(Player.position, probe, Player.width, Player.height,
            fallThrough: false, fall2: false, gravDir: (int)Player.gravDir).Y * Player.gravDir <= 0f;
    }

    private bool CanMove() => Tier != SwallowStepTier.None && CanUseAirMovement(Player);

    internal static bool CanUseAirMovement(Player player) => MartialCombatMath.Available(player) && !player.CCed
        && !player.mount.Active && !player.pulley && player.grapCount == 0
        && !player.GetModPlayer<HeavyLandingPlayer>().SlamActive;

    private bool CanStart(bool grounded) => CanMove() && !grounded && !usedThisAirborne
        && dashTicksLeft == 0 && !restoreSpeed && confirmationTicks == 0 && !Player.controlDown;

    private void RequestOrStart(int direction, ushort request)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            if (++nextRequest == 0)
                nextRequest++;
            if (SwallowStepEcho.SendRequest(Player, direction, nextRequest))
                confirmationTicks = ConfirmationTimeout;
            return;
        }

        if (SwallowStepEcho.Spawn(Player, direction, request) || Main.netMode == NetmodeID.SinglePlayer)
            StartDash(direction, request);
    }

    internal void QueueServerIntent(int direction, ushort request)
    {
        if (Main.netMode != NetmodeID.Server || request == 0 || direction is not (-1 or 1)
            || queuedDirection != 0)
            return;
        ushort advance = unchecked((ushort)(request - lastServerRequest));
        if (lastServerRequest != 0 && (advance == 0 || advance > short.MaxValue))
            return;
        lastServerRequest = request;

        queuedDirection = direction;
        queuedRequest = request;
    }

    internal void Confirm(int direction, ushort request)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient || Player.whoAmI != Main.myPlayer
            || request == 0 || request != nextRequest || confirmationTicks == 0)
            return;

        confirmationTicks = 0;
        if (CanStart(IsGrounded()))
            StartDash(direction, request);
    }

    internal void RewardPerfectParry() => RefreshDash(Tier);

    internal void RewardLandingHit(SwallowStepTier tier)
    {
        if (Tier < tier)
            tier = Tier;
        RefreshDash(tier);
        if (MartialCombatMath.Authority && tier == SwallowStepTier.Moon)
            RestoreJingyuan(LandingJingyuan);
    }

    private void RestoreJingyuan(int amount)
    {
        if (Player.GetModPlayer<JingyuanPlayer>().Restore(amount) > 0)
            SwallowStepEcho.Spawn(Player, SwallowStepEcho.JingyuanGain, 0);
    }

    private void RefreshDash(SwallowStepTier tier)
    {
        if (!MartialCombatMath.Authority || tier < SwallowStepTier.Wind || !usedThisAirborne)
            return;
        usedThisAirborne = false;
        if (!SwallowStepEcho.Spawn(Player, SwallowStepEcho.Refresh, activeDashRequest)
            && Main.netMode == NetmodeID.Server)
            pendingRefresh = activeDashRequest;
    }

    internal void ConfirmRefresh(ushort request)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI == Main.myPlayer
            && request != 0 && request == activeDashRequest)
            usedThisAirborne = false;
    }

    private void StartDash(int direction, ushort request)
    {
        usedThisAirborne = true;
        creditedDodge = false;
        activeDashRequest = request;
        pendingRefresh = 0;
        dashDirection = direction;
        dashTicksLeft = DashTicks;
        entrySpeed = MathHelper.Max(0f, Player.velocity.X * direction);
    }

    private void FinishDash()
    {
        dashTicksLeft = 0;
        restoreSpeed = false;
        // A wall collision or an opposing impulse takes precedence over the stored run speed.
        if (Player.velocity.X * dashDirection > 0f)
            Player.velocity.X = MathHelper.Min(entrySpeed, Player.velocity.X * dashDirection) * dashDirection;
    }
}
