using System;
using System.IO;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed class ZunSnakeMarkVisual : ModProjectile
{
    private const int IdentityGrace = 30;
    private ulong targetToken;
    private int targetType = -1;
    private int age;
    private int identityWait;
    private bool targetValidForDraw;

    public override string Texture => "Terraria/Images/Projectile_1";
    public int OwnerId => (int)Projectile.ai[0];
    private int TargetIndex => (int)Projectile.ai[1];
    internal ulong TargetToken => targetToken;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 80;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.timeLeft = 228;
        Projectile.friendly = Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    internal void Bind(NPC target, ulong token)
    {
        targetToken = token;
        targetType = target.type;
        Projectile.Center = target.Center;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(targetToken);
        writer.Write((short)targetType);
        writer.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        ulong token = reader.ReadUInt64();
        int type = reader.ReadInt16();
        int receivedAge = reader.ReadInt16();
        if (!MartialCombatMath.Authority)
        {
            targetToken = token;
            targetType = type;
            age = receivedAge;
        }
    }

    public override void AI()
    {
        targetValidForDraw = false;
        if ((uint)OwnerId >= Main.maxPlayers || (uint)TargetIndex >= Main.maxNPCs)
        {
            if (MartialCombatMath.Authority)
                Projectile.Kill();
            return;
        }

        NPC target = Main.npc[TargetIndex];
        if (!target.active || (targetType >= 0 && target.type != targetType))
        {
            if (MartialCombatMath.Authority)
                Projectile.Kill();
            return;
        }

        ulong identity = target.GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().Identity;
        if (identity == 0 || identity != targetToken)
        {
            if (!MartialCombatMath.Authority && identityWait++ < IdentityGrace)
                return;

            if (MartialCombatMath.Authority)
                Projectile.Kill();
            return;
        }

        age++;
        targetValidForDraw = true;
        Projectile.Center = target.Center + new Vector2(0f, -target.height * .5f - 8f);
        if (!Main.dedServ)
            Lighting.AddLight(Projectile.Center, new Vector3(.22f, .38f, .34f));
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!targetValidForDraw || targetToken == 0 || age <= 0
            || (uint)TargetIndex >= Main.maxNPCs || !Main.npc[TargetIndex].active
            || Main.npc[TargetIndex].type != targetType
            || Main.npc[TargetIndex].GetGlobalNPC<ZunSnakeIdentityGlobalNPC>().Identity != targetToken)
            return false;

        float fade = MathHelper.Clamp(Math.Min(Projectile.timeLeft / 18f, 1f), 0f, 1f);
        ZunSnakeArt.DrawMark(Projectile.Center, age, fade);
        if (age < 9)
            PixelFxArt.Draw(PixelFxCue.HitSpark, Projectile.Center, age / 9f, .28f,
                age * .08f, new Color(188, 230, 214) * fade);
        return false;
    }
}
