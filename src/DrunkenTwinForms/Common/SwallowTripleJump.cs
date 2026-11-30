using DrunkenTwinForms.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Common;

public sealed class SwallowTripleJump : ExtraJump
{
    private const int AirJumps = 2;

    public override Position GetDefaultPosition() => AfterBottleJumps;
    public override float GetDurationMultiplier(Player player) => .75f;
    public override bool CanStart(Player player) => SwallowStepPlayer.CanUseAirMovement(player);

    public override void OnRefreshed(Player player) => player.GetModPlayer<SwallowStepPlayer>().SwallowJumpsUsed = 0;

    public override void OnStarted(Player player, ref bool playSound)
    {
        var step = player.GetModPlayer<SwallowStepPlayer>();
        int jump = ++step.SwallowJumpsUsed;
        player.GetJumpState(this).Available = jump < AirJumps;
        if (player.whoAmI != Main.myPlayer || Main.netMode == NetmodeID.Server || player.invis)
            return;

        Vector2 feet = player.Center + new Vector2(0f, player.height * .5f * player.gravDir);
        Projectile.NewProjectile(player.GetSource_Misc("SwallowTripleJump"), feet, Vector2.Zero,
            ModContent.ProjectileType<SwallowJumpFlare>(), 0, 0f, player.whoAmI, player.gravDir, jump);
    }
}
