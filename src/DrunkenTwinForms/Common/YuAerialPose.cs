using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using ArmStretch = Terraria.Player.CompositeArmStretchAmount;

namespace DrunkenTwinForms.Common;

internal readonly record struct YuAerialPose(
    float Body, float Front, float Back, ArmStretch Stretch, float WeaponTilt = 0f)
{
    internal void Apply(Player owner)
    {
        owner.GetModPlayer<YuAerialDrawPlayer>().SetRotation(Body);
        owner.SetCompositeArmFront(true, Stretch, ArmRotation(owner, Front));
        owner.SetCompositeArmBack(true, ArmStretch.ThreeQuarters, ArmRotation(owner, Back));
    }

    internal void DrawWeapon(Player owner, Texture2D texture, Color tint)
    {
        Vector2 hand = owner.RotatedRelativePoint(owner.GetFrontHandPosition(Stretch, ArmRotation(owner, Front)));
        hand = owner.Center + (hand - owner.Center).RotatedBy(Body);
        MartialTechniqueSprites.DrawHeldItem(texture, hand, Front + Body + WeaponTilt,
            owner.direction * owner.gravDir < 0f, tint);
    }

    private static float ArmRotation(Player owner, float heading) => owner.gravDir * heading - MathHelper.PiOver2;
}

public sealed class YuAerialDrawPlayer : ModPlayer
{
    private ulong poseTick;
    private float rotation;

    internal float Rotation => Main.GameUpdateCount - poseTick < 2 ? rotation : 0f;

    internal void SetRotation(float angle)
    {
        poseTick = Main.GameUpdateCount;
        rotation = angle;
    }

    public override void ModifyDrawInfo(ref PlayerDrawSet drawInfo)
    {
        if (Rotation != 0f)
        {
            drawInfo.rotation += Rotation;
            drawInfo.rotationOrigin = Player.Size * .5f;
        }
    }
}
