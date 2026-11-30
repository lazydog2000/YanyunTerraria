using System;
using System.Collections.Generic;
using System.IO;
using DrunkenTwinForms.Common;
using DrunkenTwinForms.Common.Growth;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Content.Items;

public abstract class MedicineBox : ModItem
{
    private const string ChargesKey = "charges";
    private const string InstanceKey = "instance";
    private const string Text = "Mods.DrunkenTwinForms.MedicineBox.";

    protected abstract int HealAmount { get; }
    protected abstract int Capacity { get; }
    public int Charges { get; private set; }
    internal int MaxCharges => Capacity;
    internal Guid InstanceId { get; private set; }

    public override void SetDefaults()
    {
        Item.width = 28;
        Item.height = 24;
        Item.useStyle = ItemUseStyleID.DrinkLiquid;
        Item.UseSound = SoundID.Item3;
        Item.useAnimation = Item.useTime = 24;
        Item.useLimitPerAnimation = 1;
        Item.rare = ItemRarityID.White;
        Charges = Capacity;
    }

    protected static Recipe InWorld(Recipe recipe) => recipe.AddCondition(
        Language.GetOrRegister(Text + "CraftInWorld"), () => MedicineBoxPlayer.IsInWorld(Main.LocalPlayer));

    public override bool CanUseItem(Player player) => MedicineBoxPlayer.ActiveBox(player) == this
        && !player.noItems && !player.CCed && Charges > 0 && player.statLife > 0 && player.statLife < player.statLifeMax2
        && player.GetModPlayer<MedicineBoxPlayer>() is { IsReady: true, CooldownTicks: 0 };

    public override bool? UseItem(Player player)
    {
        if (Main.netMode == NetmodeID.Server || player.whoAmI != Main.myPlayer)
            return null;
        if (!CanUseItem(player))
            return false;

        if (EnsureInstanceId())
            MedicineBoxPlayer.SyncSlot(player, player.selectedItem);
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            MedicineBoxProtocol.SendUse(player, InstanceId);
            return true;
        }
        return TryHeal(player, out _);
    }

    internal bool TryHeal(Player player, out int healed)
    {
        healed = 0;
        if (!MartialCombatMath.Authority || !CanUseItem(player))
            return false;
        int lifeBefore = player.statLife;
        healed = Math.Min(HealAmount, player.statLifeMax2 - lifeBefore);
        Charges--;
        player.GetModPlayer<MedicineBoxPlayer>().StartCooldown();
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            player.Heal(healed);
        }
        else
        {
            player.statLife += healed;
            bool credited = false;
            player.GetModPlayer<JingyuanPlayer>().RewardHealing(lifeBefore, ref credited);
        }

        OnDoseTaken(player, lifeBefore);
        return true;
    }

    protected virtual void OnDoseTaken(Player player, int lifeBefore) { }

    public override void UpdateInventory(Player player)
    {
        if (Main.netMode == NetmodeID.Server || player.whoAmI != Main.myPlayer || !EnsureInstanceId())
            return;

        int slot = Array.IndexOf(player.inventory, Item);
        if (slot >= 0)
            MedicineBoxPlayer.SyncSlot(player, slot);
    }

    private bool EnsureInstanceId()
    {
        if (InstanceId != Guid.Empty)
            return false;
        InstanceId = Guid.NewGuid();
        return true;
    }

    internal void Refill() => Charges = Capacity;
    internal void ApplyCharges(int charges) => Charges = Math.Clamp(charges, 0, Capacity);
    internal bool IsFull => Charges == Capacity;

    public override void SaveData(TagCompound tag)
    {
        if (!IsFull)
            tag[ChargesKey] = Charges;
        if (InstanceId != Guid.Empty)
            tag[InstanceKey] = InstanceId.ToString("D");
    }

    public override void LoadData(TagCompound tag)
    {
        Charges = tag.ContainsKey(ChargesKey) ? Math.Clamp(tag.GetInt(ChargesKey), 0, Capacity) : Capacity;
        InstanceId = Guid.TryParse(tag.GetString(InstanceKey), out var id) ? id : Guid.Empty;
        EnsureInstanceId();
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write((byte)Charges);
        writer.Write(InstanceId.ToByteArray());
    }

    public override void NetReceive(BinaryReader reader)
    {
        Charges = Math.Min((int)reader.ReadByte(), Capacity);
        InstanceId = new Guid(reader.ReadBytes(16));
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        tooltips.Add(new TooltipLine(Mod, "MedicineBoxDetails", Language.GetTextValue(Text + "Details",
            Charges, Capacity, HealAmount, MedicineBoxPlayer.CooldownSeconds)));
        int remaining = Main.LocalPlayer.GetModPlayer<MedicineBoxPlayer>().CooldownTicks;
        if (remaining > 0)
            tooltips.Add(new TooltipLine(Mod, "MedicineBoxCooldown",
                Language.GetTextValue(Text + "Cooldown", (remaining + 59) / 60)));
    }
}
