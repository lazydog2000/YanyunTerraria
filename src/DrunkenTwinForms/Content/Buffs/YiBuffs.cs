using System;
using System.Collections.Generic;
using DrunkenTwinForms.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DrunkenTwinForms.Content.Buffs;

public sealed class YiFavorBuff : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Swiftness;
    public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;
    public override void Update(Player player, ref int buffIndex) => player.GetDamage(DamageClass.Generic) += .12f;
}

public sealed class YiSongBuff : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Wrath;
    public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;
    public override void Update(Player player, ref int buffIndex) => player.GetDamage(DamageClass.Generic) += .15f;
}

public sealed class YiFlowBuff : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Featherfall;
    public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;
}

public sealed class YiInkBuff : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Confused;
    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
    }
    public override void Update(NPC npc, ref int buffIndex) =>
        YuMarkDust.Emit(npc, buffIndex, new Color(101, 114, 172));
}

public sealed class YiRootBuff : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Webbed;
    public override void SetStaticDefaults() => Main.debuff[Type] = true;
}

public sealed class YiRibbonBuff : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Webbed;
    public override void SetStaticDefaults() => Main.debuff[Type] = true;
}

public sealed class YiWindburnBuff : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.OnFire;
    public override void SetStaticDefaults() => Main.debuff[Type] = true;
    public override void Update(NPC npc, ref int buffIndex) =>
        YuMarkDust.Emit(npc, buffIndex, new Color(148, 229, 211));
}

public sealed class YiStatusNPC : GlobalNPC
{
    private Vector2 beforeAI;
    private readonly Dictionary<object, ulong> ribbons = new();

    public override bool InstancePerEntity => true;

    public override void OnSpawn(NPC npc, IEntitySource source) => ribbons.Clear();

    internal void BindRibbon(NPC npc, object binding, int duration)
    {
        ribbons[binding] = Main.GameUpdateCount + (ulong)duration;
        YiCombatMath.BuffEnemy<YiRibbonBuff>(npc, duration);
    }

    internal void ReleaseRibbon(NPC npc, object binding)
    {
        ribbons.Remove(binding);
        int index = npc.FindBuffIndex(ModContent.BuffType<YiRibbonBuff>());
        if (index < 0)
            return;

        ulong now = Main.GameUpdateCount;
        ulong until = now;
        foreach (ulong end in ribbons.Values)
            until = Math.Max(until, end);
        if (until <= now)
            npc.DelBuff(index);
        else
            npc.buffTime[index] = (int)(until - now);
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.NPCBuffs, number: npc.whoAmI);
    }

    public override bool PreAI(NPC npc)
    {
        beforeAI = npc.position;
        if (CanFreeze(npc))
            npc.velocity = Vector2.Zero;
        return true;
    }

    public override void PostAI(NPC npc)
    {
        if (!CanFreeze(npc))
            return;
        npc.position = beforeAI;
        npc.velocity = Vector2.Zero;
    }

    public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
    {
        if (YiCombatMath.HasInk(npc))
            modifiers.FinalDamage *= 1.15f;
    }

    public override void UpdateLifeRegen(NPC npc, ref int damage)
    {
        if (!npc.HasBuff(ModContent.BuffType<YiWindburnBuff>()))
            return;
        npc.lifeRegen = System.Math.Min(0, npc.lifeRegen) - 24;
        damage = System.Math.Max(damage, 4);
    }

    private static bool CanFreeze(NPC npc) =>
        (npc.HasBuff(ModContent.BuffType<YiRootBuff>()) || npc.HasBuff(ModContent.BuffType<YiRibbonBuff>()))
        && MartialCombatMath.CanImmobilize(npc);

    public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (!npc.HasBuff(ModContent.BuffType<YiRibbonBuff>()))
            return;
        Vector2 center = npc.Center + Main.screenPosition - screenPos;
        float halfWidth = Math.Clamp(npc.width * .45f, 11f, 35f);
        Vector2 span = new(halfWidth, Math.Clamp(npc.height * .24f, 4f, 15f));
        MartialTechniqueSprites.Textile(TechniqueSprite.YiSilk, center - span, center + span, 6f, 0f, Color.White);
        var cross = new Vector2(span.X, -span.Y);
        MartialTechniqueSprites.Textile(TechniqueSprite.YiSilk, center - cross, center + cross, 4f, .5f, Color.White);
    }
}
