using System.IO;
using DrunkenTwinForms.Content.Buffs;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public sealed class HeavyLandingPlayer : ModPlayer
{
    private const byte RequestSlam = 96;
    private const byte SlamResponse = 97;
    private const int DoubleTapWindow = 15;
    private const int SlamCooldown = 45;
    private const int SlamTimeout = 180;
    private const float SlamSpeed = 20f;

    private bool equipped;
    private bool downWasHeld;
    private bool slamActive;
    private int downTapTicks;
    private int slamCooldownTicks;
    private int slamTicks;
    private Vector2 positionBeforeMove;
    private float velocityBeforeMoveY;
    private float gravityBeforeMove;
    private uint nextRequestId;
    private uint pendingRequestId;
    private uint lastServerRequestId;
    private SwallowStepTier slamTier;

    public bool SlamActive => slamActive;
    public int SlamCooldownTicks => slamCooldownTicks;

    internal void Enable() => equipped = true;

    public override void ResetEffects() => equipped = false;

    public override void PreUpdateMovement()
    {
        if (slamCooldownTicks > 0)
            slamCooldownTicks--;

        bool downPressed = Player.controlDown && !downWasHeld;
        downWasHeld = Player.controlDown;

        if (!equipped || !CanBeginSlam())
        {
            downTapTicks = 0;
            UpdateSlamMovement();
            return;
        }

        if (downPressed)
        {
            if (downTapTicks > 0)
            {
                downTapTicks = 0;
                TryStartFromInput();
            }
            else
                downTapTicks = DoubleTapWindow;
        }

        if (downTapTicks > 0 && !downPressed)
            downTapTicks--;

        UpdateSlamMovement();
    }

    public override void PostUpdate()
    {
        if (!slamActive || gravityBeforeMove == 0f
            || velocityBeforeMoveY * gravityBeforeMove < SlamSpeed * .5f
            || Player.velocity.Y * gravityBeforeMove > .5f
            || (Player.position.Y - positionBeforeMove.Y) * gravityBeforeMove < 0f || !IsGrounded())
            return;

        slamActive = false;
        if (!MartialCombatMath.Authority)
            return;

        Vector2 impact = Player.Center + new Vector2(0f, Player.height * .5f * Player.gravDir);
        var currentTier = Player.GetModPlayer<SwallowStepPlayer>().Tier;
        var impactTier = currentTier < slamTier ? currentTier : slamTier;
        if (impactTier >= SwallowStepTier.Cloud)
        {
            int buff = ModContent.BuffType<MightyLandingGuard>();
            Player.AddBuff(buff, MightyLandingGuard.Duration);
            if (Main.netMode == NetmodeID.Server && Player.HasBuff(buff))
                NetMessage.SendData(MessageID.AddPlayerBuff, Player.whoAmI, number: Player.whoAmI,
                    number2: buff, number3: MightyLandingGuard.Duration);
        }
        Item charm = ContentSamples.ItemsByType[ModContent.ItemType<ThousandJinCharm>()];
        int type = ModContent.ProjectileType<HeavyLandingImpact>();
        int index = Projectile.NewProjectile(Player.GetSource_Misc("HeavyLanding"), impact, Vector2.Zero, type,
            Player.GetWeaponDamage(charm), Player.GetWeaponKnockback(charm, charm.knockBack), Main.myPlayer,
            Player.whoAmI, Player.gravDir < 0f ? 1f : 0f, (float)impactTier);
        if (index >= 0 && index < Main.maxProjectiles && Main.projectile[index].active)
            Main.projectile[index].netUpdate = true;
    }

    public override void UpdateDead()
    {
        slamActive = false;
        downWasHeld = Player.controlDown;
        downTapTicks = 0;
        slamTicks = 0;
    }

    public override void OnEnterWorld()
    {
        UpdateDead();
        slamCooldownTicks = 0;
        nextRequestId = pendingRequestId = lastServerRequestId = 0;
    }

    public override void PlayerDisconnect() => OnEnterWorld();

    private bool CanBeginSlam() => MartialCombatMath.Available(Player)
        && !slamActive && slamCooldownTicks == 0 && !IsGrounded();

    private bool IsGrounded()
    {
        Vector2 probe = new(0f, Player.gravDir);
        Vector2 result = Collision.TileCollision(Player.position, probe, Player.width, Player.height,
            fallThrough: false, fall2: false, gravDir: (int)Player.gravDir);
        return result.Y * Player.gravDir <= 0f;
    }

    private void TryStartFromInput()
    {
        if (Main.netMode == NetmodeID.SinglePlayer && Player.whoAmI == Main.myPlayer)
        {
            StartSlam();
            return;
        }

        if (Main.netMode != NetmodeID.MultiplayerClient || Player.whoAmI != Main.myPlayer)
            return;

        StartSlam();
        nextRequestId++;
        if (nextRequestId == 0)
            nextRequestId++;
        pendingRequestId = nextRequestId;
        ModPacket packet = Mod.GetPacket();
        packet.Write(RequestSlam);
        packet.Write(pendingRequestId);
        packet.Send();
    }

    private void StartSlam()
    {
        slamActive = true;
        slamTier = Player.GetModPlayer<SwallowStepPlayer>().Tier;
        slamTicks = 0;
        slamCooldownTicks = SlamCooldown;
        Player.velocity.Y = SlamSpeed * Player.gravDir;
        Player.fallStart = (int)(Player.position.Y / 16f);
    }

    private void UpdateSlamMovement()
    {
        if (!slamActive)
            return;

        if (!MartialCombatMath.Available(Player))
        {
            slamActive = false;
            return;
        }

        Player.noFallDmg = true;
        Player.fallStart = (int)(Player.position.Y / 16f);
        float gravityDirection = Player.gravDir;
        Player.velocity.Y = MathHelper.Max(Player.velocity.Y * gravityDirection, SlamSpeed) * gravityDirection;
        positionBeforeMove = Player.position;
        velocityBeforeMoveY = Player.velocity.Y;
        gravityBeforeMove = gravityDirection;
        slamTicks++;
        if (slamTicks < SlamTimeout)
            return;

        slamActive = false;
        slamTicks = 0;
    }

    public static void Receive(byte opcode, BinaryReader reader, int sender)
    {
        if (opcode == RequestSlam && Main.netMode == NetmodeID.Server && (uint)sender < Main.maxPlayers)
        {
            uint requestId = reader.ReadUInt32();
            Main.QueueMainThreadAction(() => Main.player[sender].GetModPlayer<HeavyLandingPlayer>()
                .ReceiveRequest(requestId));
        }
        else if (opcode == SlamResponse && Main.netMode == NetmodeID.MultiplayerClient)
        {
            uint requestId = reader.ReadUInt32();
            bool accepted = reader.ReadBoolean();
            if (Main.myPlayer < 0 || Main.myPlayer >= Main.maxPlayers)
                return;

            HeavyLandingPlayer local = Main.player[Main.myPlayer].GetModPlayer<HeavyLandingPlayer>();
            if (requestId != local.pendingRequestId)
                return;

            local.pendingRequestId = 0;
            if (!accepted)
            {
                local.slamActive = false;
            }
        }
    }

    private void ReceiveRequest(uint requestId)
    {
        bool accepted = requestId > lastServerRequestId && equipped && CanBeginSlam();
        if (requestId > lastServerRequestId)
            lastServerRequestId = requestId;
        if (accepted)
            StartSlam();

        if (Main.netMode == NetmodeID.Server)
        {
            ModPacket response = Mod.GetPacket();
            response.Write(SlamResponse);
            response.Write(requestId);
            response.Write(accepted);
            response.Send(Player.whoAmI);
        }
    }
}
