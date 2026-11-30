using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public sealed class SwallowStepPlayer : ModPlayer
{
    private const int DashTicks = 10;
    private const int ImmuneTicks = 6;
    private const float DashSpeed = 12f;
    private const int ConfirmationTimeout = 30;

    private static ModKeybind stepKey;

    private bool equipped;
    private bool usedThisAirborne;
    private bool restoreSpeed;
    private bool protectedThisTick;
    private int queuedDirection;
    private int dashDirection;
    private int dashTicksLeft;
    private float entrySpeed;
    private int confirmationTicks;
    private ushort nextRequest;
    private ushort queuedRequest;

    public override void Load() => stepKey = KeybindLoader.RegisterKeybind(Mod, "SwallowStep", "Z");
    public override void Unload() => stepKey = null;
    internal void Enable() => equipped = true;
    public override void ResetEffects() => equipped = false;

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
        if (!equipped && !usedThisAirborne && !restoreSpeed && dashTicksLeft == 0
            && queuedDirection == 0 && confirmationTicks == 0)
            return;

        bool grounded = IsGrounded();
        if (grounded)
        {
            usedThisAirborne = false;
            confirmationTicks = 0;
        }
        else if (confirmationTicks > 0)
            confirmationTicks--;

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
        return damageSource.SourceNPCIndex >= 0 && damageSource.SourcePlayerIndex < 0
            || (uint)projectile < Main.maxProjectiles
                && Main.projectile[projectile] is { active: true, hostile: true, friendly: false };
    }

    public override void UpdateDead()
    {
        usedThisAirborne = restoreSpeed = protectedThisTick = false;
        queuedDirection = dashTicksLeft = confirmationTicks = 0;
        queuedRequest = 0;
    }

    public override void OnEnterWorld() => UpdateDead();
    public override void PlayerDisconnect() => UpdateDead();

    private bool IsGrounded()
    {
        if (Player.velocity.Y * Player.gravDir < 0f)
            return false;

        Vector2 probe = new(0f, Player.gravDir);
        return Collision.TileCollision(Player.position, probe, Player.width, Player.height,
            fallThrough: false, fall2: false, gravDir: (int)Player.gravDir).Y * Player.gravDir <= 0f;
    }

    private bool CanMove() => equipped && MartialCombatMath.Available(Player) && !Player.CCed
        && !Player.mount.Active && !Player.pulley && Player.grapCount == 0
        && !Player.GetModPlayer<HeavyLandingPlayer>().SlamActive;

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
            StartDash(direction);
    }

    internal void QueueServerIntent(int direction, ushort request)
    {
        if (Main.netMode != NetmodeID.Server || request == 0 || direction is not (-1 or 1)
            || queuedDirection != 0)
            return;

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
            StartDash(direction);
    }

    private void StartDash(int direction)
    {
        usedThisAirborne = true;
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
