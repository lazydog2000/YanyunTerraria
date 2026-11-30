using System;
using System.IO;
using System.Numerics;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.NPCs.Bosses;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DrunkenTwinForms.Common;

public sealed class DustTraining : ModPlayer
{
    private const byte Hello = 64, Request = 65, Snapshot = 66;
    private readonly int[] surveys = new int[9];
    private int firstBossBits, pendingBossBits, fieldCooldown, surveyTicks, lastSurvey = -1, joinTimer, lastStage = -1, identitySyncTicks;
    private ushort nextRequestId, latestRequestId, lastRequestId;
    private bool receivedProfile, gotReply, hasLastRequestId;

    // Preserve the old journal fields when an existing character is saved again.
    private int[] legacyRanks, legacyEquipped;
    private int legacyNotes;

    public bool Opened { get; private set; }
    public int Level { get; private set; } = 1;
    public int Experience { get; private set; }
    public int Pattern { get; private set; }
    public int EffectiveLevel => Math.Min(Level, DustProgression.Ceiling[DustProgression.Stage]);

    private bool Authority => Main.netMode != NetmodeID.MultiplayerClient &&
        (Main.netMode != NetmodeID.Server || receivedProfile);

    public override void Load() => ShadowPuppetEncounter.FirstVictoryExperienceEarned += AwardShadowPuppetVictory;
    public override void Unload() => ShadowPuppetEncounter.FirstVictoryExperienceEarned -= AwardShadowPuppetVictory;

    private static void AwardShadowPuppetVictory(Player player, int xp)
    {
        var training = player.GetModPlayer<DustTraining>();
        if (training.Authority && training.Opened)
            training.Award(xp);
    }

    public override void SaveData(TagCompound tag)
    {
        if (!Opened)
            return;

        tag["journalVersion"] = 2;
        tag["level"] = Level;
        tag["xp"] = Experience;
        tag["pattern"] = Pattern;
        tag["bosses"] = firstBossBits;
        tag["surveys"] = (int[])surveys.Clone();
        if (legacyRanks != null)
            tag["ranks"] = (int[])legacyRanks.Clone();
        if (legacyEquipped != null)
            tag["equipped"] = (int[])legacyEquipped.Clone();
        if (legacyNotes > 0)
            tag["notes"] = legacyNotes;
    }

    public override void LoadData(TagCompound tag)
    {
        if (!tag.ContainsKey("journalVersion"))
            return;

        Opened = true;
        Level = tag.GetInt("level");
        Experience = tag.GetInt("xp");
        Pattern = tag.GetInt("pattern");
        firstBossBits = tag.GetInt("bosses");
        legacyNotes = tag.GetInt("notes");
        legacyRanks = tag.ContainsKey("ranks") ? tag.GetIntArray("ranks") : null;
        legacyEquipped = tag.ContainsKey("equipped") ? tag.GetIntArray("equipped") : null;
        var savedSurveys = tag.GetIntArray("surveys");
        Array.Copy(savedSurveys, surveys, Math.Min(savedSurveys.Length, surveys.Length));
        Normalize();
    }

    private void Normalize()
    {
        Level = Math.Clamp(Level, 1, 100);
        Experience = Math.Clamp(Experience, 0, 200);
        Pattern = Math.Clamp(Pattern, 0, DustProgression.MaxTier);
        firstBossBits &= (1 << 14) - 1;
        for (int i = 0; i < surveys.Length; i++)
            surveys[i] &= byte.MaxValue;
    }

    public override void OnEnterWorld()
    {
        gotReply = false;
        joinTimer = fieldCooldown = surveyTicks = pendingBossBits = identitySyncTicks = 0;
        nextRequestId = latestRequestId = lastRequestId = 0;
        hasLastRequestId = false;
        lastStage = lastSurvey = -1;
        if (Main.netMode == NetmodeID.SinglePlayer && Opened)
            CatchUp();
    }

    public override void PlayerDisconnect()
    {
        receivedProfile = gotReply = false;
        pendingBossBits = 0;
        hasLastRequestId = false;
        lastStage = -1;
    }

    public override void SyncPlayer(int toWho, int fromWho, bool newPlayer)
    {
        if (Main.netMode == NetmodeID.Server && receivedProfile)
            SendState(toWho);
    }

    public override void PostUpdate()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            if (Player.whoAmI == Main.myPlayer && !gotReply && joinTimer-- <= 0)
            {
                joinTimer = 120;
                SendHello();
            }
            return;
        }

        if (!Opened || !Player.active || !Authority)
            return;

        if (Main.netMode == NetmodeID.Server && ++identitySyncTicks >= 60)
        {
            identitySyncTicks = 0;
            EnsureJournalInstances();
        }

        int stage = DustProgression.Stage;
        if (lastStage != stage)
        {
            lastStage = stage;
            lastSurvey = -1;
            surveyTicks = 0;
            CatchUp();
            SendState();
        }

        int earned = pendingBossBits & ~firstBossBits;
        pendingBossBits = 0;
        if (earned != 0)
        {
            firstBossBits |= earned;
            Award(200 * BitOperations.PopCount((uint)earned));
        }

        if (Player.dead)
        {
            surveyTicks = 0;
            return;
        }

        if (fieldCooldown > 0)
            fieldCooldown--;
        int biome = SurveyBiome();
        if (biome != lastSurvey)
        {
            lastSurvey = biome;
            surveyTicks = 0;
        }
        if (biome >= 0 && ++surveyTicks == 360 && BitOperations.PopCount((uint)surveys[stage]) < 4 &&
            (surveys[stage] & 1 << biome) == 0)
        {
            surveys[stage] |= 1 << biome;
            Award(100);
        }
    }

    private int SurveyBiome()
    {
        if (Player.ZoneDungeon) return 0;
        if (Player.ZoneUnderworldHeight) return 1;
        if (Player.ZoneGlowshroom) return 2;
        if (Player.ZoneUndergroundDesert || Player.ZoneDesert) return 3;
        if (Player.ZoneJungle) return 4;
        if (Player.ZoneSnow) return 5;
        if (Player.ZoneBeach) return 6;
        if (Player.ZoneCorrupt || Player.ZoneCrimson) return 7;
        return -1;
    }

    internal void FieldVictory(int boss)
    {
        if (!Authority || !Opened || Player.dead)
            return;

        if (boss >= 0 && (firstBossBits & 1 << boss) == 0)
            pendingBossBits |= 1 << boss;
        if (fieldCooldown == 0)
        {
            fieldCooldown = 90 * 60;
            Award(40);
        }
    }

    private void CatchUp()
    {
        Level = Math.Max(Level, DustProgression.Floor[DustProgression.Stage]);
        AddExperience(0);
    }

    private void AddExperience(int amount)
    {
        int cap = DustProgression.Ceiling[DustProgression.Stage];
        if (Level > cap || Level == 100)
            return;

        Experience += amount;
        while (Experience >= 100 && Level < cap)
        {
            Experience -= 100;
            Level++;
        }
        Experience = Level == 100 ? 0 : Math.Min(200, Experience);
    }

    private void Award(int xp)
    {
        AddExperience(xp);
        SendState();
    }

    internal void Ask(JournalAction action, ForgeSelection selection = default)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient)
        {
            JournalResult result = Act(action, selection);
            if (!Main.dedServ && result != JournalResult.None)
                DustJournalSystem.ShowResult(result);
            return;
        }

        if (!gotReply)
            SendHello();

        NetMessage.SendData(MessageID.PlayerControls, number: Player.whoAmI);
        ushort requestId = unchecked(++nextRequestId);
        if (requestId == 0)
            requestId = unchecked(++nextRequestId);
        latestRequestId = requestId;
        ModPacket packet = Mod.GetPacket();
        packet.Write(Request);
        packet.Write(requestId);
        packet.Write((byte)action);
        if (action == JournalAction.Forge)
        {
            packet.Write((byte)selection.Slot);
            packet.Write(selection.ItemType);
            packet.Write(selection.Prefix);
            packet.Write((byte)selection.Tier);
            packet.Write((byte)selection.Stage);
            packet.Write(selection.InstanceId.ToByteArray());
        }
        packet.Send();
    }

    internal JournalResult Act(JournalAction action, ForgeSelection selection)
    {
        if (!Authority || !Player.active || Player.dead || Player.HeldItem.ModItem is not DustCodex)
            return JournalResult.NeedBook;

        if (action == JournalAction.Open)
        {
            Opened = true;
            CatchUp();
            EnsureJournalInstances();
            return JournalResult.None;
        }

        if (action != JournalAction.Forge || !Opened)
            return JournalResult.NeedBook;

        if ((uint)selection.Slot >= DustProgression.BackpackSlots)
            return JournalResult.NeedWeapon;

        Item item = Player.inventory[selection.Slot];
        if (item.IsAir || item.ModItem is not MartialWeapon)
        {
            DustProgression.SyncSlot(Player, selection.Slot);
            return JournalResult.NeedWeapon;
        }

        int stage = DustProgression.Stage;
        var temper = item.GetGlobalItem<DustTempering>();
        if (!temper.EnsureJournalInstanceId())
        {
            if (temper.JournalInstanceId == Guid.Empty)
                return JournalResult.SelectionChanged;
        }
        else
        {
            DustProgression.SyncSlot(Player, selection.Slot);
            return JournalResult.SelectionChanged;
        }

        if (item.type != selection.ItemType || item.prefix != selection.Prefix ||
            temper.Tier != selection.Tier || stage != selection.Stage ||
            temper.JournalInstanceId != selection.InstanceId)
        {
            DustProgression.SyncSlot(Player, selection.Slot);
            return JournalResult.SelectionChanged;
        }
        if (temper.Tier >= stage)
            return JournalResult.AtLimit;
        if (!DustProgression.NearAnvil(Player, stage))
            return JournalResult.NeedAnvil;
        if (!DustProgression.Pay(Player, DustProgression.ForgePrice(stage, Pattern)))
            return JournalResult.NeedMaterials;

        temper.Tier = stage;
        Pattern = Math.Max(Pattern, stage);
        DustProgression.SyncSlot(Player, selection.Slot);
        return JournalResult.Forged;
    }

    private void EnsureJournalInstances()
    {
        if (!Authority)
            return;

        for (int slot = 0; slot < DustProgression.BackpackSlots; slot++)
        {
            Item item = Player.inventory[slot];
            if (item.IsAir || item.ModItem is not MartialWeapon)
                continue;

            if (item.GetGlobalItem<DustTempering>().EnsureJournalInstanceId())
                DustProgression.SyncSlot(Player, slot);
        }
    }

    private void SendHello()
    {
        ModPacket packet = Mod.GetPacket();
        packet.Write(Hello);
        WriteState(packet);
        packet.Send();
    }

    private void WriteState(BinaryWriter writer)
    {
        writer.Write(Opened);
        writer.Write((byte)Level);
        writer.Write((byte)Experience);
        writer.Write((byte)Pattern);
        writer.Write((ushort)firstBossBits);
        foreach (int survey in surveys)
            writer.Write((byte)survey);
    }

    private void ReadState(BinaryReader reader)
    {
        Opened = reader.ReadBoolean();
        Level = reader.ReadByte();
        Experience = reader.ReadByte();
        Pattern = reader.ReadByte();
        firstBossBits = reader.ReadUInt16();
        for (int i = 0; i < surveys.Length; i++)
            surveys[i] = reader.ReadByte();
        Normalize();
    }

    private void SendState(int to = -1, JournalResult result = JournalResult.None, ushort requestId = 0)
    {
        if (Main.netMode != NetmodeID.Server)
            return;
        if (to >= 0 && ((uint)to >= Main.maxPlayers || Netplay.Clients == null ||
            Netplay.Clients[to] is not { State: >= 10, Socket: not null } client || !client.IsConnected()))
            return;

        ModPacket packet = Mod.GetPacket();
        packet.Write(Snapshot);
        packet.Write((byte)Player.whoAmI);
        packet.Write(requestId);
        packet.Write((byte)result);
        WriteState(packet);
        packet.Send(to);
    }

    private bool AcceptRequest(ushort requestId)
    {
        if (requestId == 0)
            return false;
        if (hasLastRequestId && unchecked((short)(requestId - lastRequestId)) <= 0)
            return false;

        lastRequestId = requestId;
        hasLastRequestId = true;
        return true;
    }

    internal static void Receive(byte opcode, BinaryReader reader, int sender)
    {
        if (Main.netMode == NetmodeID.Server && (uint)sender < Main.maxPlayers)
        {
            var player = Main.player[sender];
            var profile = player.GetModPlayer<DustTraining>();
            if (opcode == Hello)
            {
                if (!profile.receivedProfile)
                {
                    profile.ReadState(reader);
                    profile.receivedProfile = true;
                    if (profile.Opened)
                        profile.CatchUp();
                    profile.SendState();
                }
                else
                {
                    profile.SendState(sender);
                }
            }
            else if (opcode == Request && player.active)
            {
                ushort requestId = reader.ReadUInt16();
                JournalAction action = (JournalAction)reader.ReadByte();
                ForgeSelection selection = action == JournalAction.Forge
                    ? new ForgeSelection(reader.ReadByte(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadByte(), reader.ReadByte(), ReadGuid(reader))
                    : default;
                JournalResult result;
                if (!profile.AcceptRequest(requestId))
                    result = JournalResult.DuplicateRequest;
                else if (!profile.receivedProfile)
                    result = JournalResult.NeedBook;
                else
                    result = profile.Act(action, selection);
                profile.SendState(sender, result, requestId);
            }
        }
        else if (Main.netMode == NetmodeID.MultiplayerClient && opcode == Snapshot)
        {
            int who = reader.ReadByte();
            ushort requestId = reader.ReadUInt16();
            JournalResult result = (JournalResult)reader.ReadByte();
            if ((uint)who >= Main.maxPlayers)
                return;

            var profile = Main.player[who].GetModPlayer<DustTraining>();
            profile.ReadState(reader);
            if (who == Main.myPlayer)
            {
                profile.gotReply = true;
                if (requestId != 0 && requestId == profile.latestRequestId && result != JournalResult.None)
                    DustJournalSystem.ShowResult(result);
            }
        }
    }

    private static Guid ReadGuid(BinaryReader reader)
    {
        byte[] bytes = reader.ReadBytes(16);
        return bytes.Length == 16 ? new Guid(bytes) : Guid.Empty;
    }
}
