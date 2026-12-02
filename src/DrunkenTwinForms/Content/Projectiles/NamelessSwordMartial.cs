using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace DrunkenTwinForms.Content.Projectiles;

public sealed partial class MartialTechnique
{
    private const int SwordDashFirst = 4;
    private const int SwordDashLast = 13;
    private const float SwordDashSpeed = 16f;
    private const int SwordCutFirst = 6;
    private const int SwordCutSpacing = 15;
    private const int SwordCutLength = 8;
    private const float SwordCutReach = 112f;
    private const float SwordCutAngle = 1.02f;

    private int SwordCutIndex => Math.Clamp((Age - SwordCutFirst) / SwordCutSpacing, 0, 2);
    private int SwordCutStart => SwordCutFirst + SwordCutIndex * SwordCutSpacing;
    private int SwordCutEnd => SwordCutStart + SwordCutLength - 1;
    private bool SwordCutDown => SwordCutIndex != 1;
    private float SwordCutFrom => SwordCutDown ? -SwordCutAngle : SwordCutAngle;

    private float SwordSwingAngle(Player owner) =>
        SwingAngle(owner, Age, SwordCutStart, SwordCutEnd, Forward, SwordCutFrom, -SwordCutFrom);

    private void NamelessSwordDash(Player owner)
    {
        if (Age is >= SwordDashFirst and <= SwordDashLast)
            Move(owner, Direction * SwordDashSpeed);
        else if (Age == SwordDashLast + 1)
            Move(owner, Vector2.Zero);

        Thrust(owner, SwordDashFirst, SwordDashLast, Direction, 103f, 25f, .82f, .85f);
    }

    private void NamelessSwordFollowup(Player owner)
    {
        if (Age == SwordCutFirst - 3)
        {
            Vector2 down = Vector2.UnitY * (2f * owner.gravDir);
            if (Collision.TileCollision(owner.position, down, owner.width, owner.height,
                gravDir: (int)owner.gravDir).Y != down.Y)
                Move(owner, new Vector2(owner.velocity.X * .4f, -5.4f * owner.gravDir));
        }

        if (Age == SwordCutEnd + 1)
            Move(owner, owner.velocity * .4f);
        if (Age < SwordCutStart || Age > SwordCutEnd)
            return;

        float lift = SwordCutDown ? 5.6f : -6.4f;
        Move(owner, new Vector2(2.5f * Facing, lift * owner.gravDir));
        float power = SwordCutIndex switch { 0 => .70f, 1 => .67f, _ => .75f };
        Sweep(owner, SwordCutStart, SwordCutEnd, Forward, SwordCutFrom, -SwordCutFrom,
            SwordCutReach, 29f, power, phase: SwordCutIndex + 1);
    }
}
