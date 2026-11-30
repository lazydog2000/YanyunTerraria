using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Common;

public sealed class DustTempering : GlobalItem
{
    public const int DungeonTier = 2;
    public const int HardmodeTier = 3;
    public const int PlanteraTier = 6;

    public override bool InstancePerEntity => true;
    public int Tier { get; internal set; }
    public Guid JournalInstanceId { get; private set; }

    internal void ApplyJournalInstanceId(Guid instanceId)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient && JournalInstanceId == Guid.Empty)
            JournalInstanceId = instanceId;
    }

    internal bool EnsureJournalInstanceId()
    {
        if (JournalInstanceId != Guid.Empty)
            return false;
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return false;

        JournalInstanceId = Guid.NewGuid();
        return true;
    }

    public static int EffectiveTier(Item item) =>
        item?.ModItem is MartialWeapon ? Math.Min(DustProgression.Stage, item.GetGlobalItem<DustTempering>().Tier) : 0;

    public override bool AppliesToEntity(Item entity, bool lateInstantiation) => entity.ModItem is MartialWeapon;

    public override void SaveData(Item item, TagCompound tag)
    {
        if (Tier > 0)
            tag["forgeTier"] = Tier;
        if (JournalInstanceId != Guid.Empty)
            tag["journalInstance"] = JournalInstanceId.ToString("D");
    }

    public override void LoadData(Item item, TagCompound tag)
    {
        Tier = Math.Clamp(tag.GetInt("forgeTier"), 0, DustProgression.MaxTier);
        JournalInstanceId = Guid.Empty;
        if (tag.ContainsKey("journalInstance") &&
            Guid.TryParse(tag.GetString("journalInstance"), out Guid instanceId))
            JournalInstanceId = instanceId;
    }

    public override void NetSend(Item item, BinaryWriter writer)
    {
        writer.Write((byte)Tier);
        writer.Write(JournalInstanceId.ToByteArray());
    }

    public override void NetReceive(Item item, BinaryReader reader)
    {
        Tier = Math.Min(DustProgression.MaxTier, (int)reader.ReadByte());
        byte[] instanceBytes = reader.ReadBytes(16);
        JournalInstanceId = instanceBytes.Length == 16 ? new Guid(instanceBytes) : Guid.Empty;
    }

    public override void ModifyWeaponDamage(Item item, Player player, ref StatModifier damage)
    {
        var training = player.GetModPlayer<DustTraining>();
        float trainingBonus = training.Opened ? 1f + .0015f * (training.EffectiveLevel - 1) : 1f;
        damage *= DustProgression.TemperPower[EffectiveTier(item)] * trainingBonus;
    }

    public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
    {
        int effective = EffectiveTier(item);
        string text = effective == Tier
            ? DustProgression.T("WeaponTier", DustProgression.T("Stage" + Tier))
            : DustProgression.T("CappedWeaponTier", DustProgression.T("Stage" + Tier), DustProgression.T("Stage" + effective));
        tooltips.Add(new TooltipLine(Mod, "Forging", text) { OverrideColor = new Color(221, 191, 147) });
    }
}
