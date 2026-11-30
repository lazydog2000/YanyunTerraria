using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class SwallowStepEcho : ModProjectile
{
    internal const int Refresh = 0;
    internal const int JingyuanGain = 2;
    private const int FrameWidth = 48;
    private const int FrameHeight = 32;
    private const int FeedbackSize = 32;
    private const int Lifetime = 15;
    private int age;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 64;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.timeLeft = Lifetime;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    internal static bool SendRequest(Player player, int direction, ushort request)
    {
        // NewProjectile syncs immediately. Send native player controls before the intent.
        NetMessage.SendData(MessageID.PlayerControls, number: player.whoAmI);
        int index = NewEcho(player, player.whoAmI, direction, 0, request);
        if ((uint)index >= Main.maxProjectiles)
            return false;

        Main.projectile[index].active = false;
        return true;
    }

    internal static bool Spawn(Player player, int direction, ushort request) =>
        (uint)NewEcho(player, Main.myPlayer, direction, player.whoAmI + 1, request) < Main.maxProjectiles;

    private static int NewEcho(Player player, int owner, int direction, int actor, ushort request) =>
        Projectile.NewProjectile(player.GetSource_Misc("SwallowStep"), player.Center, Vector2.Zero,
            ModContent.ProjectileType<SwallowStepEcho>(), 0, 0f, owner, direction, actor, request);

    public override void AI()
    {
        float direction = Projectile.ai[0];
        float request = Projectile.ai[2];
        if (direction is not (-1f or Refresh or 1f or JingyuanGain) || request < 0f || request > ushort.MaxValue
            || request != (ushort)request)
        {
            Projectile.active = false;
            return;
        }

        if (Main.netMode != NetmodeID.SinglePlayer && Projectile.owner != Main.maxPlayers)
        {
            // Terraria binds client-created projectiles to the connection's player slot.
            if (Main.netMode == NetmodeID.Server && (uint)Projectile.owner < Main.maxPlayers
                && (direction is -1f or 1f) && Projectile.ai[1] == 0f && Main.player[Projectile.owner].active)
            {
                Main.player[Projectile.owner].GetModPlayer<SwallowStepPlayer>()
                    .QueueServerIntent((int)direction, (ushort)request);
            }

            // Intent markers have no client visuals and live for only one server update.
            Projectile.active = false;
            return;
        }

        int actor = (int)Projectile.ai[1] - 1;
        if ((uint)actor >= Main.maxPlayers || !MartialCombatMath.Available(Main.player[actor]))
        {
            Projectile.active = false;
            return;
        }

        Player player = Main.player[actor];
        if (age++ == 0 && Main.netMode == NetmodeID.MultiplayerClient && actor == Main.myPlayer)
        {
            if (direction == Refresh)
                player.GetModPlayer<SwallowStepPlayer>().ConfirmRefresh((ushort)request);
            else if (direction != JingyuanGain)
                player.GetModPlayer<SwallowStepPlayer>().Confirm((int)direction, (ushort)request);
        }

        Projectile.Center = player.Center + new Vector2(0f, player.gfxOffY);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (age == 0 || Main.netMode != NetmodeID.SinglePlayer && Projectile.owner != Main.maxPlayers)
            return false;

        int actor = (int)Projectile.ai[1] - 1;
        if ((uint)actor >= Main.maxPlayers || Main.player[actor].invis)
            return false;

        int frame = age <= 3 ? 0 : age <= 7 ? 1 : age <= 10 ? 2 : 3;
        if (Projectile.ai[0] is Refresh or JingyuanGain)
        {
            bool gain = Projectile.ai[0] == JingyuanGain;
            var feedbackSource = new Rectangle(gain ? FeedbackSize : 0, frame * FeedbackSize, FeedbackSize, FeedbackSize);
            var texture = ModContent.Request<Texture2D>("DrunkenTwinForms/Content/Projectiles/SwallowStepRewards").Value;
            Vector2 abovePlayer = new(0f, -(24f + age * .55f) * Main.player[actor].gravDir);
            Main.EntitySpriteDraw(texture, Projectile.Center + abovePlayer - Main.screenPosition, feedbackSource,
                Color.White, 0f, new Vector2(FeedbackSize / 2f), 1f, SpriteEffects.None);
            return false;
        }
        var source = new Rectangle(0, frame * FrameHeight, FrameWidth, FrameHeight);
        bool right = Projectile.ai[0] > 0f;
        var origin = new Vector2(right ? 36f : 12f, 16f);
        SpriteEffects flip = right ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
        if (Main.player[actor].gravDir < 0f)
            flip |= SpriteEffects.FlipVertically;

        var color = Color.Lerp(lightColor, Color.White, .7f);
        Main.EntitySpriteDraw(TextureAssets.Projectile[Type].Value, Projectile.Center - Main.screenPosition, source,
            color, 0f, origin, 1f, flip);
        return false;
    }
}
