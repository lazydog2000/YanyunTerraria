using System;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ModLoader;
using ZunMod = global::DrunkenTwinForms.DrunkenTwinForms;

namespace DrunkenTwinForms.Common;

public sealed class ZunCombatPlayer : ModPlayer
{
    private const int BladeRechargeDuration = 480;
    private const int BladeRestartDuration = 180;
    private const int LightChainDuration = 44;
    private const int DragonChainDuration = 40;

    private enum Input
    {
        Light,
        Heavy,
        Martial,
        Special,
        Parry
    }

    private readonly record struct Command(Input Input, Vector2 Aim, IEntitySource Source, int Damage,
        float Knockback, bool Perfect = false);

    private ZunAction activeAction;
    private Command? nextCommand;
    private Input? triggerInput;
    private Vector2 triggerAim;
    private Item lastHeld;
    private int lastSlot = -1;
    private int lightStage;
    private int lightTicks;
    private int dragonStage;
    private int dragonTicks;
    private int shoulderTicks;
    private bool drunkShoulder;
    private int slamTicks;
    private int groundTicks;
    private int quickTicks;
    private int perfectTicks;
    private int bladeQuickTicks;
    private bool postSkillDrink;
    private int poiseTicks;
    private int shoulderCooldown;
    private int lieCooldown;
    private int rushCooldown;
    private int parryCooldown;

    private DrunkenFormPlayer Form => Player.GetModPlayer<DrunkenFormPlayer>();
    private bool Local => Player.whoAmI == Main.myPlayer;
    private bool Fists => Player.HeldItem.ModItem is KilnKnuckles;
    private bool Blades => Player.HeldItem.ModItem is CrescentPair;
    private bool CarriesFists => Fists || Player.HasItem(ModContent.ItemType<KilnKnuckles>());
    private bool CanFight => Local && Player.active && !Player.dead && !Player.CCed && !Player.noItems
        && Player.HeldItem.ModItem is DrunkenWeapon;
    private bool TracksAction => activeAction is { Projectile.active: true }
        && ReferenceEquals(activeAction.Projectile.ModProjectile, activeAction);

    public ZunAction ActiveAction => TracksAction && activeAction.SourceStillHeld ? activeAction : null;
    public ZunMove? ActiveMove => ActiveAction?.Move;
    public int ActiveStage => ActiveAction?.Stage ?? 0;
    public int BladeCharges { get; private set; } = 2;
    public int BladeRechargeTicks { get; private set; }
    public int BladeRestartTicks { get; private set; }
    public int MartialCooldownTicks => Fists ? shoulderCooldown : BladeRestartTicks;
    public int SpecialCooldownTicks => Fists ? lieCooldown : Form.FinisherReady ? 0 : rushCooldown;
    public int ParryCooldownTicks => parryCooldown;
    public bool ShoulderFollowReady => Fists && shoulderTicks > 0;
    public bool SlamReady => Blades && slamTicks > 0 &&
        (ActiveMove == ZunMove.Rise || !IsGrounded(Player));
    public bool GroundBranchReady => Blades && groundTicks > 0 && Form.Tipsy && IsGrounded(Player);
    public bool LyingDown => ActiveAction is { CanLeaveLieDown: true };
    public bool QuickDrinkReady => ((bladeQuickTicks > 0 && CarriesFists && (Blades || Fists)) || (Fists && quickTicks > 0))
        || ActiveAction is { CanBufferDrink: true };

    // The held action owns the button after Terraria starts its alternate use animation.
    internal bool HeavyHeld => Player.controlUseTile ||
        (!Main.dedServ && Main.mouseRight && !Player.mouseInterface && !Main.mapFullscreen);

    public override void OnEnterWorld() => ResetCombat();

    public override void UpdateDead()
    {
        if (Local)
            ResetCombat();
    }

    public override void PreUpdate()
    {
        if (!Local || Player.dead)
            return;

        RefreshHeldItem();
        CountDown(ref lightTicks);
        CountDown(ref dragonTicks);
        CountDown(ref shoulderTicks);
        CountDown(ref slamTicks);
        CountDown(ref groundTicks);
        CountDown(ref quickTicks);
        CountDown(ref perfectTicks);
        CountDown(ref bladeQuickTicks);
        CountDown(ref poiseTicks);
        CountDown(ref shoulderCooldown);
        CountDown(ref lieCooldown);
        CountDown(ref rushCooldown);
        CountDown(ref parryCooldown);

        if (BladeRestartTicks > 0)
            BladeRestartTicks--;

        if (BladeRechargeTicks > 0 && --BladeRechargeTicks == 0)
        {
            BladeCharges++;
            if (BladeCharges < 2)
                BladeRechargeTicks = BladeRechargeDuration;
        }
    }

    public override void PostUpdateEquips()
    {
        if (!CanFight)
        {
            triggerInput = null;
            return;
        }

        // The two manuals renew their effects during the equipment update.
        if (ActiveAction == null && nextCommand is Command queued)
        {
            nextCommand = null;
            TryUse(queued);
        }
        if (triggerInput is Input input)
        {
            triggerInput = null;
            TryUse(CreateCommand(input, triggerAim));
        }
    }

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (!CanFight || Player.mouseInterface || Main.mapFullscreen)
            return;

        triggerAim = Main.MouseWorld - Player.MountedCenter;
        if (ZunMod.ParryKey?.JustPressed == true)
            triggerInput = Input.Parry;
        else if (ZunMod.SpecialKey?.JustPressed == true)
            triggerInput = Input.Special;
        else if (ZunMod.MartialKey?.JustPressed == true)
            triggerInput = Input.Martial;
    }

    public override void PreUpdateMovement()
    {
        if (CanFight && !Player.mount.Active && !Player.pulley)
            ActiveAction?.MoveOwner();
    }

    public bool CanUseMouse(bool alternate)
    {
        if (!CanFight)
            return false;

        RefreshHeldItem();
        return ActiveAction is not ZunAction current || current.CanLeaveLieDown ||
            current.CanBufferGeneral || (alternate && current.CanBufferDrink);
    }

    public bool TryUseMouse(bool alternate, Vector2 aim) =>
        TryUse(CreateCommand(alternate ? Input.Heavy : Input.Light, aim));

    internal bool TryUseMouse(bool alternate, Vector2 aim, IEntitySource source, int damage, float knockback) =>
        TryUse(new Command(alternate ? Input.Heavy : Input.Light, aim, source, damage, knockback));

    public bool TryUseMartial(Vector2 aim) => TryUse(CreateCommand(Input.Martial, aim));

    public bool TryUseSpecial(Vector2 aim) => TryUse(CreateCommand(Input.Special, aim));

    public bool TryUseParry(Vector2 aim) => TryUse(CreateCommand(Input.Parry, aim));

    private Command CreateCommand(Input input, Vector2 aim)
    {
        Item item = Player.HeldItem;
        return new Command(input, aim, Player.GetSource_ItemUse(item), Player.GetWeaponDamage(item),
            Player.GetWeaponKnockback(item, item.knockBack));
    }

    private bool TryUse(Command command)
    {
        if (!CanFight)
            return false;

        RefreshHeldItem();
        ZunAction current = ActiveAction;
        if (current is { CanLeaveLieDown: true } && (command.Input is Input.Light or Input.Heavy))
        {
            current.Projectile.Kill();
            return Begin(command, command.Input == Input.Light ? ZunMove.Point : ZunMove.FloorKicks);
        }

        if (current != null)
        {
            bool bufferDrink = command.Input == Input.Heavy && current.CanBufferDrink;
            bool bufferSlam = command.Input == Input.Martial && current.Move == ZunMove.Rise && current.Tick >= 11;
            if (!bufferDrink && !bufferSlam && !current.CanBufferGeneral)
                return false;

            // A deliberate follow-up takes precedence over a held left mouse button.
            if (nextCommand is Command previous)
            {
                if (previous.Input != Input.Light && command.Input == Input.Light)
                    return true;
                if (previous.Input == Input.Heavy && command.Input == Input.Heavy && previous.Perfect)
                    return true;
            }
            nextCommand = command with { Perfect = bufferDrink && current.IsPerfectDrinkTick };
            return true;
        }

        return command.Input switch
        {
            Input.Light => StartLight(command),
            Input.Heavy => StartHeavy(command),
            Input.Martial => StartMartial(command),
            Input.Special => StartSpecial(command),
            Input.Parry => StartParry(command),
            _ => false
        };
    }

    private bool StartLight(Command command)
    {
        if (GroundBranchReady)
        {
            if (!Begin(command, ZunMove.Advance))
                return false;
            groundTicks = 0;
            return true;
        }

        int stages = Fists ? 6 : 4;
        int stage = lightTicks > 0 ? lightStage % stages : 0;
        ZunMove move = Blades ? ZunMove.BladeLight : Form.Tipsy ? ZunMove.DrunkLight : ZunMove.FistLight;
        if (!Begin(command, move, stage))
            return false;

        lightStage = stage + 1;
        lightTicks = LightChainDuration;
        quickTicks = 0;
        perfectTicks = 0;
        return true;
    }

    private bool StartHeavy(Command command)
    {
        if (GroundBranchReady)
        {
            if (!Begin(command, ZunMove.Retreat))
                return false;
            groundTicks = 0;
            return true;
        }

        if (QuickDrinkReady)
        {
            int variant = ((Fists && postSkillDrink) || (bladeQuickTicks > 0 && CarriesFists)) ? ZunAction.SkillDrink : 0;
            if (command.Perfect || perfectTicks > 0)
                variant |= ZunAction.PerfectDrink;

            if (!Begin(command, ZunMove.QuickDrink, variant))
                return false;
            ClearDrinkWindows();
            return true;
        }

        if (Blades)
        {
            ZunMove move = Form.Tipsy ? ZunMove.DrunkBladeHeavy : ZunMove.BladeHeavy;
            return Begin(command, move, move == ZunMove.DrunkBladeHeavy && Form.FlyingRank >= 4 ? 1 : 0);
        }

        if (Form.Deep && Form.HasFistManual)
        {
            int stage = dragonTicks > 0 ? dragonStage % 4 : 0;
            if (!Begin(command, ZunMove.Dragon, stage))
                return false;
            dragonStage = stage + 1;
            dragonTicks = DragonChainDuration;
            return true;
        }

        return Form.Stamina > 0 && Begin(command, ZunMove.Drink);
    }

    private bool StartMartial(Command command)
    {
        if (Fists)
        {
            if (ShoulderFollowReady)
            {
                if (!Begin(command, drunkShoulder ? ZunMove.DrunkKicks : ZunMove.Kicks))
                    return false;
                shoulderTicks = 0;
                return true;
            }

            if (shoulderCooldown > 0 || !Begin(command, Form.Tipsy ? ZunMove.DrunkShoulder : ZunMove.Shoulder))
                return false;
            shoulderCooldown = 600;
            return true;
        }

        if (SlamReady)
        {
            if (!Begin(command, ZunMove.Slam))
                return false;
            slamTicks = 0;
            return true;
        }

        if (BladeCharges == 0 || BladeRestartTicks > 0 || Player.mount.Active)
            return false;
        if (!Begin(command, ZunMove.Rise))
            return false;

        BladeCharges--;
        if (BladeRechargeTicks == 0)
            BladeRechargeTicks = BladeRechargeDuration;
        BladeRestartTicks = BladeRestartDuration;
        slamTicks = 80;
        return true;
    }

    private bool StartSpecial(Command command)
    {
        if (Fists)
        {
            if (!Form.Tipsy || lieCooldown > 0 || Player.mount.Active || !Begin(command, ZunMove.LieDown))
                return false;
            if (Form.PayLieDown())
            {
                lieCooldown = 900;
                return true;
            }
            activeAction.Projectile.Kill();
            return false;
        }

        if (Form.Deep && Form.FlyingRank >= 0 && Form.FinisherReady && !Player.mount.Active)
        {
            if (!Begin(command, ZunMove.Finisher))
                return false;
            if (Form.TrySpendFinisher())
            {
                Form.StartCarouse();
                return true;
            }
            activeAction.Projectile.Kill();
            return false;
        }

        if (rushCooldown > 0 || !Begin(command, ZunMove.Rush))
            return false;
        rushCooldown = 720;
        Form.StartCarouse();
        return true;
    }

    private bool StartParry(Command command)
    {
        if (parryCooldown > 0 || !Begin(command, ZunMove.Parry))
            return false;
        parryCooldown = 60;
        return true;
    }

    private bool Begin(Command command, ZunMove move, int variant = 0)
    {
        float angle = AimAngle(command.Aim, Player.direction);
        int packed = Player.selectedItem * ZunAction.SlotFactor + (Blades ? ZunAction.BladeFlag : 0) + variant;
        int index = Projectile.NewProjectile(command.Source, Player.MountedCenter, Vector2.Zero,
            ModContent.ProjectileType<ZunAction>(), command.Damage, command.Knockback, Player.whoAmI,
            (int)move, angle, packed);

        if (index < 0 || index >= Main.maxProjectiles || Main.projectile[index].ModProjectile is not ZunAction action)
            return false;
        activeAction = action;
        return true;
    }

    internal void FinishAction(ZunAction action)
    {
        if (!Local || !ReferenceEquals(activeAction, action))
            return;

        switch (action.Move)
        {
            case ZunMove.FistLight:
            case ZunMove.DrunkLight:
                OpenQuickDrink(false);
                break;
            case ZunMove.Kicks:
            case ZunMove.DrunkKicks:
            case ZunMove.Point:
            case ZunMove.FloorKicks:
                OpenQuickDrink(true);
                break;
            case ZunMove.Shoulder:
            case ZunMove.DrunkShoulder:
                shoulderTicks = 56;
                drunkShoulder = action.Move == ZunMove.DrunkShoulder;
                break;
            case ZunMove.Slam:
                if (action.Landed && Form.Tipsy)
                    groundTicks = 42;
                break;
            case ZunMove.DrunkBladeHeavy:
                if (action.FullHeavy && action.Variant == 1 && CarriesFists)
                    bladeQuickTicks = 44;
                break;
        }
    }

    internal void NotifyActionKilled(ZunAction action, bool completed)
    {
        if (!ReferenceEquals(activeAction, action))
            return;

        activeAction = null;
        if (completed)
            return;

        nextCommand = null;
        if (action.Move == ZunMove.Rise)
            slamTicks = 0;
    }

    public override bool FreeDodge(Player.HurtInfo info)
    {
        if (!Local || !Player.active || Player.dead || info.Damage <= 0)
            return false;

        if (!info.PvP && !Player.hostile && Form.BreathTicks > 0
            && info.DamageSource.TryGetCausingEntity(out Entity breathSource) && HostileSource(breathSource, false))
            return true;

        if (!CanFight || ActiveAction is not ZunAction action || !action.DodgeWindow)
            return false;
        if (action.Move is ZunMove.Retreat or ZunMove.Finisher)
            return action.Move == ZunMove.Retreat || !info.PvP;

        if (!info.DamageSource.TryGetCausingEntity(out Entity source) || !HostileSource(source, info.PvP))
            return false;

        if (action.RegisterDefense())
        {
            switch (action.Move)
            {
                case ZunMove.Parry:
                    if (!info.PvP && CarriesFists)
                        Form.ParryReward();
                    action.CallFalcon(source as NPC);
                    break;
                case ZunMove.LieDown:
                    poiseTicks = 36;
                    action.CallFalcon(source as NPC);
                    Form.GiveDodgeReward();
                    break;
                case ZunMove.QuickDrink:
                    Form.StartBreathHold();
                    action.CallFalcon(source as NPC);
                    Form.GiveDodgeReward();
                    break;
            }
        }

        return true;
    }

    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (!Local)
            return;

        if (modifiers.PvP && modifiers.DamageSource.TryGetCausingEntity(out Entity source)
            && source is Projectile { ModProjectile: ZunAction { IsFirstFloorKick: true } })
            return;

        if (poiseTicks > 0 || ActiveAction is { Poised: true })
            modifiers.Knockback *= 0f;
    }

    public override void OnHurt(Player.HurtInfo info)
    {
        if (Local && info.PvP && info.DamageSource.TryGetCausingEntity(out Entity source)
            && source is Projectile { ModProjectile: ZunAction { IsFirstFloorKick: true } })
        {
            poiseTicks = 0;
            if (ActiveAction is { Poised: true } action)
                action.Projectile.Kill();
        }
    }

    private bool HostileSource(Entity source, bool pvp) => source switch
    {
        NPC npc => npc.active && !npc.friendly && npc.damage > 0,
        Projectile projectile => projectile.active && (projectile.hostile
            || (pvp && projectile.owner != Player.whoAmI)),
        Player attacker => pvp && attacker.active && attacker.hostile && attacker != Player,
        _ => false
    };

    private void RefreshHeldItem()
    {
        if (Player.selectedItem == lastSlot && ReferenceEquals(lastHeld, Player.HeldItem))
            return;

        CancelAction();
        lastSlot = Player.selectedItem;
        lastHeld = Player.HeldItem;
        nextCommand = null;
        lightTicks = dragonTicks = shoulderTicks = slamTicks = groundTicks = quickTicks = perfectTicks = 0;
        postSkillDrink = false;
    }

    private void ResetCombat()
    {
        CancelAction();
        nextCommand = null;
        triggerInput = null;
        lastSlot = -1;
        lastHeld = null;
        lightTicks = dragonTicks = shoulderTicks = slamTicks = groundTicks = poiseTicks = 0;
        shoulderCooldown = lieCooldown = rushCooldown = parryCooldown = 0;
        ClearDrinkWindows();
        BladeCharges = 2;
        BladeRechargeTicks = BladeRestartTicks = 0;
    }

    private void CancelAction()
    {
        if (TracksAction)
            activeAction.Projectile.Kill();
        activeAction = null;
    }

    private void OpenQuickDrink(bool afterSkill)
    {
        quickTicks = 29;
        perfectTicks = 4;
        postSkillDrink = afterSkill;
    }

    private void ClearDrinkWindows()
    {
        quickTicks = perfectTicks = bladeQuickTicks = 0;
        postSkillDrink = false;
    }

    private static void CountDown(ref int timer)
    {
        if (timer > 0)
            timer--;
    }

    internal static bool IsGrounded(Player player)
    {
        if (player.velocity.Y * player.gravDir < -0.1f)
            return false;
        Vector2 step = new(0f, 2f * player.gravDir);
        return MathF.Abs(Collision.TileCollision(player.position, step, player.width, player.height,
            gravDir: (int)player.gravDir).Y) < 1.5f;
    }

    private static float AimAngle(Vector2 aim, int direction)
    {
        const float maxPitch = MathHelper.Pi * 52f / 180f;
        int facing = MathF.Abs(aim.X) < 0.01f ? direction : Math.Sign(aim.X);
        float pitch = MathHelper.Clamp(MathF.Atan2(aim.Y, MathF.Abs(aim.X)), -maxPitch, maxPitch);
        return facing > 0 ? pitch : MathHelper.Pi - pitch;
    }
}
