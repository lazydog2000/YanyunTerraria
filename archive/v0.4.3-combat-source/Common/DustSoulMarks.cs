using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Microsoft.Xna.Framework.Graphics;

namespace DrunkenTwinForms.Common;

public sealed class DustSoulMarks : GlobalNPC
{
    public const int BrokenStacks = 4;
    private const int MarkDuration = 8 * 60;
    private const int BrokenDuration = 10 * 60;
    private const int MaxCandle = 3;

    private sealed class Mark
    {
        public byte Souls;
        public byte Candle;
        public int LanternRank;
        public ulong SoulsUntil;
        public ulong CandleUntil;
        public ulong StrikeUntil;
    }

    private Dictionary<int, Mark> byOwner;
    private List<int> removed;

    public override bool InstancePerEntity => true;

    internal static NPC Root(NPC npc)
    {
        int root = npc.realLife;
        if (root >= 0 && root < Main.maxNPCs && Main.npc[root].active)
            return Main.npc[root];

        // The Eater can split into several worms, each with its own connected head.
        NPC segment = npc;
        for (int i = 0; i < Main.maxNPCs && segment.type is (NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail); i++)
        {
            int previous = (int)segment.ai[1];
            if ((uint)previous >= Main.maxNPCs)
                break;
            NPC link = Main.npc[previous];
            if (!link.active || link == segment || (int)link.ai[0] != segment.whoAmI)
                break;
            if (link.type == NPCID.EaterofWorldsHead)
                return link;
            segment = link;
        }
        return npc;
    }

    public static int Stacks(NPC npc, int owner)
    {
        Mark mark = Find(npc, owner);
        return mark != null && (Main.netMode == NetmodeID.MultiplayerClient || mark.SoulsUntil > Main.GameUpdateCount)
            ? mark.Souls : 0;
    }

    public static bool IsBroken(NPC npc, int owner) => Stacks(npc, owner) >= BrokenStacks;

    internal static int Candle(NPC npc, int owner)
    {
        Mark mark = Find(npc, owner);
        return mark != null && (Main.netMode == NetmodeID.MultiplayerClient || mark.CandleUntil > Main.GameUpdateCount)
            ? mark.Candle : 0;
    }

    private static Mark Find(NPC npc, int owner) =>
        Root(npc).GetGlobalNPC<DustSoulMarks>().byOwner?.GetValueOrDefault(owner);

    private static Mark GetOrCreate(NPC root, int owner)
    {
        DustSoulMarks state = root.GetGlobalNPC<DustSoulMarks>();
        state.byOwner ??= new Dictionary<int, Mark>();
        if (!state.byOwner.TryGetValue(owner, out Mark mark))
            state.byOwner[owner] = mark = new Mark();
        return mark;
    }

    internal static bool ClaimStrike(NPC npc, int owner)
    {
        Mark mark = GetOrCreate(Root(npc), owner);
        if (Main.GameUpdateCount < mark.StrikeUntil)
            return false;
        mark.StrikeUntil = Main.GameUpdateCount + 4;
        return true;
    }

    internal static void Add(NPC npc, int owner, int amount, int ropeRank)
    {
        if (amount <= 0)
            return;
        NPC root = Root(npc);
        if (!root.active || root.life <= 0)
            return;
        int oldStacks = Stacks(root, owner);
        Mark mark = GetOrCreate(root, owner);
        mark.Souls = (byte)Math.Min(BrokenStacks, oldStacks + amount);
        int duration = mark.Souls == BrokenStacks ? BrokenDuration : MarkDuration;
        mark.SoulsUntil = Main.GameUpdateCount + (ulong)(duration + Math.Max(0, ropeRank) * 18);
        if (mark.Souls != oldStacks)
            root.netUpdate = true;
    }

    internal static void Settle(NPC npc, int owner, int ropeRank)
    {
        NPC root = Root(npc);
        Mark mark = Find(root, owner);
        if (mark == null)
            return;
        int remainder = ropeRank >= 6 && mark.Souls >= BrokenStacks ? 2 : 0;
        mark.Souls = (byte)remainder;
        mark.SoulsUntil = Main.GameUpdateCount + (ulong)(remainder > 0 ? MarkDuration : 0);
        root.netUpdate = true;
    }

    internal static void AddCandle(NPC npc, int owner, int rank)
    {
        NPC root = Root(npc);
        if (!root.active || root.life <= 0)
            return;
        int previous = Candle(root, owner);
        Mark mark = GetOrCreate(root, owner);
        mark.Candle = (byte)Math.Min(MaxCandle, previous + 1);
        mark.LanternRank = rank;
        mark.CandleUntil = Main.GameUpdateCount + (ulong)(360 + 24 * rank);
        if (mark.Candle != previous)
            root.netUpdate = true;
    }

    internal static void ClearOwner(int owner)
    {
        foreach (NPC npc in Main.ActiveNPCs)
        {
            DustSoulMarks state = npc.GetGlobalNPC<DustSoulMarks>();
            if (state.byOwner?.Remove(owner, out Mark mark) == true && (mark.Souls > 0 || mark.Candle > 0))
                npc.netUpdate = true;
        }
    }

    public override void SetDefaults(NPC entity)
    {
        byOwner = null;
        removed = null;
    }

    public override void PostAI(NPC npc)
    {
        if (!DustCombatMath.Authority || byOwner == null || byOwner.Count == 0)
            return;

        ulong now = Main.GameUpdateCount;
        float slow = 0f;
        foreach ((int owner, Mark mark) in byOwner)
        {
            bool unavailable = !Main.player[owner].active || Main.player[owner].dead;
            if (mark.Souls > 0 && (unavailable || mark.SoulsUntil <= now))
            {
                mark.Souls = 0;
                npc.netUpdate = true;
            }
            if (mark.Candle > 0 && (unavailable || mark.CandleUntil <= now))
            {
                mark.Candle = 0;
                npc.netUpdate = true;
            }
            slow = Math.Max(slow, mark.Candle * (.009f + .0012f * mark.LanternRank));
            if ((mark.Souls == 0 && mark.Candle == 0 && mark.StrikeUntil <= now) || unavailable)
                (removed ??= new List<int>()).Add(owner);
        }
        if (removed != null)
        {
            foreach (int owner in removed)
                byOwner.Remove(owner);
            removed.Clear();
        }
        if (slow > 0f && DustCombatMath.CanControl(npc))
        {
            npc.velocity.X *= 1f - slow;
            if (npc.noGravity)
                npc.velocity.Y *= 1f - slow;
        }
    }

    public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter writer)
    {
        int count = 0;
        if (byOwner != null)
            foreach (Mark mark in byOwner.Values)
                if (mark.Souls > 0 || mark.Candle > 0)
                    count++;
        writer.Write((byte)count);
        if (count == 0)
            return;
        foreach ((int owner, Mark mark) in byOwner)
        {
            if (mark.Souls == 0 && mark.Candle == 0)
                continue;
            writer.Write((byte)owner);
            writer.Write((byte)(mark.Souls | mark.Candle << 3));
        }
    }

    public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader reader)
    {
        int count = reader.ReadByte();
        if (Main.netMode == NetmodeID.MultiplayerClient)
            byOwner?.Clear();
        for (int i = 0; i < count; i++)
        {
            int owner = reader.ReadByte();
            int stacks = reader.ReadByte();
            if (Main.netMode != NetmodeID.MultiplayerClient || owner >= Main.maxPlayers)
                continue;
            Mark mark = GetOrCreate(npc, owner);
            mark.Souls = (byte)(stacks & 7);
            mark.Candle = (byte)(stacks >> 3);
        }
    }

    public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (Root(npc) != npc || byOwner?.GetValueOrDefault(Main.myPlayer) is not Mark mark)
            return;
        if (mark.Souls == 0 && mark.Candle == 0)
            return;

        Vector2 top = npc.Top - screenPos - new Vector2(0f, 13f);
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        var origin = new Vector2(.5f);
        Color soul = mark.Souls >= BrokenStacks ? new Color(246, 143, 232) : new Color(139, 117, 225);
        for (int i = 0; i < mark.Souls; i++)
        {
            Vector2 position = top + new Vector2((i - (mark.Souls - 1) * .5f) * 8f, 0);
            spriteBatch.Draw(pixel, position, new Rectangle(0, 0, 1, 1), new Color(21, 16, 38), MathHelper.PiOver4,
                origin, new Vector2(7f), SpriteEffects.None, 0f);
            spriteBatch.Draw(pixel, position, new Rectangle(0, 0, 1, 1), soul, MathHelper.PiOver4,
                origin, new Vector2(4f), SpriteEffects.None, 0f);
        }
        for (int i = 0; i < mark.Candle; i++)
        {
            Vector2 position = top + new Vector2((i - (mark.Candle - 1) * .5f) * 7f, -7f);
            spriteBatch.Draw(pixel, position, new Rectangle(0, 0, 1, 1), new Color(245, 185, 92), 0f,
                origin, new Vector2(3f, 3f), SpriteEffects.None, 0f);
        }
    }
}
