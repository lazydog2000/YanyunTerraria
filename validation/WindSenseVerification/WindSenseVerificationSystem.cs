using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Common.Systems;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.NPCs.Bosses;
using DrunkenTwinForms.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace WindSenseVerification;

public sealed class WindSenseVerificationSystem : ModSystem
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
    private static readonly FieldInfo Clock = typeof(Main).GetField("_gameUpdateCount", Static);

    public override void PostWorldLoad()
    {
        if (Environment.GetEnvironmentVariable("PHOB33_WIND_PROBE") != "1")
            return;
        int formerLocal = Main.myPlayer;
        Player formerPlayer = Main.player[0];
        Item formerCursor = Main.mouseItem;
        NPC formerTarget = Main.npc[0];
        bool wasBoss2Down = NPC.downedBoss2;
        bool wasHardmode = Main.hardMode;
        bool wasPlantDown = NPC.downedPlantBoss;
        uint tick = Main.GameUpdateCount;
        var player = new Player { whoAmI = 0, active = true, direction = 1 };
        var other = new Player { whoAmI = 1, active = true, direction = 1 };
        Main.myPlayer = 0;
        Main.player[0] = player;
        try
        {
            Require(Language.Exists("Mods.DrunkenTwinForms.WindSense.UnlockCondition")
                && Language.Exists("Mods.DrunkenTwinForms.Items.WindSenseWhistle.Tooltip"), "localization");
            NPC.downedBoss2 = false;
            var wind = player.GetModPlayer<WindSensePlayer>();
            wind.LoadData(new TagCompound());
            Require(Pulse(wind) && Rank(wind) == 1 && Remaining(wind, "pulseEnd") == 240
                && Remaining(wind, "cooldownEnd") == 1080 && !Pulse(wind), "old player and first-rank timers");
            VerifyDetectionFlags(wind, rank: 1);
            VerifyStones(player);
            VerifyRecipe(player, ItemID.ShadowScale);
            VerifyRecipe(player, ItemID.TissueSample);
            VerifyUpgradeAndExposure(player, other, wind);
            VerifyHigherRanks(player, wind);
            VerifyTreasure(player, wind);
            VerifyBossPressure(player, other, wind);
            Mod.Logger.Info("WIND_SENSE_CHECK ALL PASSED");
        }
        catch (Exception exception)
        {
            Mod.Logger.Error("WIND_SENSE_CHECK FAIL", exception);
            throw;
        }
        finally
        {
            NPC.downedBoss2 = wasBoss2Down;
            Main.hardMode = wasHardmode;
            NPC.downedPlantBoss = wasPlantDown;
            Clock.SetValue(null, tick);
            Main.npc[0] = formerTarget;
            Main.mouseItem = formerCursor;
            Main.player[0] = formerPlayer;
            Main.myPlayer = formerLocal;
        }
    }

    private void VerifyStones(Player player)
    {
        Point16 near = new(Main.spawnTileX + 24, Main.spawnTileY - 24);
        Point16 far = new(near.X + 9, near.Y);
        Require(Nearest(Vector2.Zero) == null, "old world with zero stones");
        Place(near);
        Place(far);
        player.Center = near.ToWorldCoordinates(24, 40);
        Require(Nearest(player.Center) == near, "nearest intact unlit stone");
        Require(BoundaryStoneSystem.TryActivate(player, near.X + 1, near.Y + 2) != BoundaryStoneActivation.Rejected
            && Nearest(player.Center) == far, "lit stone skipped");
        WorldGen.KillTile(far.X + 1, far.Y + 2);
        Require(Nearest(player.Center) == null, "removed stone skipped");
        Mod.Logger.Info("WIND_SENSE_CHECK old-world no-target, nearest, lit and removed stones");
    }

    private void VerifyRecipe(Player player, int material)
    {
        Recipe recipe = Main.recipe.Take(Recipe.numRecipes).Single(r => r.HasResult<WindSenseWhistle>()
            && r.requiredItem.Any(i => i.type == material));
        var ingredients = new[] { (ItemID.TrapsightPotion, 2), (ItemID.HunterPotion, 2), (material, 6), (ItemID.Silk, 5) };
        for (int slot = 0; slot < ingredients.Length; slot++)
        {
            player.inventory[slot].SetDefaults(ingredients[slot].Item1);
            player.inventory[slot].stack = ingredients[slot].Item2;
        }
        player.adjTile[TileID.Anvils] = true;
        NPC.downedBoss2 = false;
        Require(!RecipeAvailable(recipe), "recipe progression gate");
        NPC.downedBoss2 = true;
        player.adjTile[TileID.Anvils] = false;
        Require(!RecipeAvailable(recipe), "anvil needed");
        player.adjTile[TileID.Anvils] = true;
        Require(RecipeAvailable(recipe), "complete recipe with anvil and progression");
        Main.mouseItem = recipe.createItem.Clone();
        recipe.Create();
        Require(Main.mouseItem.ModItem is WindSenseWhistle && player.inventory.Take(4).All(item => item.IsAir),
            "crafting consumed exact ingredients");
        Mod.Logger.Info($"WIND_SENSE_CHECK recipe path {material} consumed both potions, evil material and silk");
    }

    private void VerifyUpgradeAndExposure(Player player, Player other, WindSensePlayer wind)
    {
        var whistle = player.inventory[0];
        whistle.SetDefaults(ModContent.ItemType<WindSenseWhistle>());
        whistle.stack = 2;
        Require(!whistle.ModItem.ConsumeItem(player), "no default right-click decrement");
        NPC.downedBoss2 = false;
        ClickWhistle(player, wind);
        Require(whistle.stack == 2, "ineligible whistle preserved");
        NPC.downedBoss2 = true;
        ClickWhistle(player, wind);
        ClickWhistle(player, wind);
        Require(whistle.stack == 1 && Rank(wind) == 1, "one upgrade; existing pulse keeps its start rank");

        var tag = new TagCompound();
        wind.SaveData(tag);
        var loaded = new Player { whoAmI = 2, active = true }.GetModPlayer<WindSensePlayer>();
        loaded.LoadData(tag);
        NPC.downedBoss2 = false;
        Require(Pulse(loaded) && Rank(loaded) == 1, "saved rank limited by current world");
        NPC.downedBoss2 = true;
        wind.OnEnterWorld();
        wind.LoadData(tag);
        Require(Pulse(wind) && Rank(wind) == 2 && Remaining(wind, "pulseEnd") == 300
            && Remaining(wind, "cooldownEnd") == 900 && !Pulse(wind), "second-rank timers after reload");
        VerifyDetectionFlags(wind, rank: 2);

        var npc = new NPC { whoAmI = 0 };
        npc.SetDefaults(NPCID.Zombie);
        npc.active = true;
        npc.Center = player.Center + new Vector2(200, 0);
        Main.npc[0] = npc;
        wind.PostUpdate();
        Require(Scale(npc, player, 40) == 40, "no boost before wave reaches enemy");
        typeof(WindSensePlayer).GetField("pulseStart", Instance).SetValue(wind, unchecked((ulong)Main.GameUpdateCount - 11UL));
        wind.PostUpdate();
        Require(Scale(npc, player, 40) == 44 && Scale(npc, other, 40) == 40, "ten percent for the caster only");
        var exposure = npc.GetGlobalNPC<WindSenseExposure>();
        var marks = (IDictionary)typeof(WindSenseExposure).GetField("marks", Instance).GetValue(exposure);
        object mark = marks[player.whoAmI];
        Type markType = mark.GetType();
        var expires = markType.GetProperty("ExpiresAt");
        Require((ulong)expires.GetValue(mark) == Main.GameUpdateCount + 480UL, "mark lasts eight seconds from contact");
        marks[player.whoAmI] = Activator.CreateInstance(markType, markType.GetProperty("Owner").GetValue(mark),
            markType.GetProperty("PulseTick").GetValue(mark), (ulong)Main.GameUpdateCount, 0UL);
        Require(Scale(npc, player, 40) == 40, "exact expiry boundary");

        player.dead = true;
        wind.UpdateDead();
        Require(Rank(wind) == 0 && Remaining(wind, "cooldownEnd") == 900, "death clears pulse and keeps cooldown");
        Mod.Logger.Info("WIND_SENSE_CHECK save, world clamp, 4/18 and 5/15 timing, one upgrade, death and private 8s Qi exposure");
    }

    private void VerifyDetectionFlags(WindSensePlayer wind, byte rank)
    {
        bool dedicated = Main.dedServ;
        int local = Main.myPlayer;
        int mode = Main.netMode;
        var player = wind.Player;
        try
        {
            player.dangerSense = player.detectCreature = player.findTreasure = false;
            wind.PostUpdateEquips();
            Require(!player.dangerSense && !player.detectCreature, "dedicated server leaves detection flags alone");

            Main.dedServ = false;
            Main.netMode = NetmodeID.MultiplayerClient;
            Main.myPlayer = 1;
            wind.PostUpdateEquips();
            Require(!player.dangerSense && !player.detectCreature, "remote player's flags untouched");

            Main.myPlayer = player.whoAmI;
            wind.PostUpdateEquips();
            Require(player.dangerSense == (rank >= 2) && player.detectCreature == (rank >= 2) && player.findTreasure == (rank == 4),
                "native detection flags match rank and owner");

            player.dangerSense = player.detectCreature = player.findTreasure = true;
            wind.PostUpdateEquips();
            Require(player.dangerSense && player.detectCreature && player.findTreasure, "existing native detection preserved");
            Mod.Logger.Info($"WIND_SENSE_CHECK rank {rank} detection hook ownership and native flag composition");
        }
        finally
        {
            player.dangerSense = player.detectCreature = player.findTreasure = false;
            Main.myPlayer = local;
            Main.netMode = mode;
            Main.dedServ = dedicated;
        }
    }

    private void VerifyHigherRanks(Player player, WindSensePlayer wind)
    {
        player.dead = false;
        Main.hardMode = NPC.downedPlantBoss = false;
        VerifyHighRecipe<WindSenseVeinWhistle>(player, () => Main.hardMode = true,
            (ItemID.SoulofLight, 5), (ItemID.CrystalShard, 8), (ItemID.MetalDetector, 1));
        Main.hardMode = false;
        VerifyHighRecipe<WindSenseVeinWhistle>(player, () => Main.hardMode = true,
            (ItemID.SoulofLight, 5), (ItemID.CrystalShard, 8), (ItemID.SpelunkerPotion, 5), (ItemID.MythrilBar, 6));
        Main.hardMode = false;
        VerifyHighRecipe<WindSenseVeinWhistle>(player, () => Main.hardMode = true,
            (ItemID.SoulofLight, 5), (ItemID.CrystalShard, 8), (ItemID.SpelunkerPotion, 5), (ItemID.OrichalcumBar, 6));
        VerifyHighRecipe<WindSenseClarityWhistle>(player, () => NPC.downedPlantBoss = true,
            (ItemID.SpelunkerPotion, 8), (ItemID.ChlorophyteBar, 6), (ItemID.Ectoplasm, 8));

        wind.OnEnterWorld();
        wind.LoadData(new TagCompound { ["learnedSecondRank"] = true });
        SetWhistle<WindSenseClarityWhistle>(player);
        ClickWhistle(player, wind);
        Require(player.inventory[0].stack == 2, "rank IV cannot skip rank III");
        SetWhistle<WindSenseVeinWhistle>(player);
        Main.hardMode = NPC.downedPlantBoss = false;
        ClickWhistle(player, wind);
        Require(player.inventory[0].stack == 2, "pre-Hardmode cannot consume rank III whistle");
        Main.hardMode = true;
        ClickWhistle(player, wind);
        ClickWhistle(player, wind);
        Require(player.inventory[0].stack == 1 && Pulse(wind) && Rank(wind) == 3
            && Remaining(wind, "pulseEnd") == 360 && Remaining(wind, "cooldownEnd") == 720 && !Pulse(wind),
            "rank III learns once and uses 6/12 timing");
        VerifyDetectionFlags(wind, rank: 3);

        SetWhistle<WindSenseClarityWhistle>(player);
        ClickWhistle(player, wind);
        Require(player.inventory[0].stack == 2, "pre-Plantera cannot consume rank IV whistle");
        NPC.downedPlantBoss = true;
        ClickWhistle(player, wind);
        ClickWhistle(player, wind);
        Require(player.inventory[0].stack == 1 && Rank(wind) == 3, "rank IV learns once and retains active pulse rank");
        var saved = new TagCompound();
        wind.SaveData(saved);
        Require(saved.GetBool("learnedSecondRank") && saved.GetInt("windSenseRank") == 4, "rank IV saved alongside legacy flag");

        wind.OnEnterWorld();
        wind.LoadData(saved);
        Require(Pulse(wind) && Rank(wind) == 4 && Remaining(wind, "pulseEnd") == 480
            && Remaining(wind, "cooldownEnd") == 600 && !Pulse(wind), "rank IV reload and 8/10 timing");
        VerifyDetectionFlags(wind, rank: 4);
        NPC.downedPlantBoss = false;
        wind.OnEnterWorld();
        Require(Pulse(wind) && Rank(wind) == 3, "rank IV player in early Hardmode falls back to III");
        Main.hardMode = false;
        wind.OnEnterWorld();
        Require(Pulse(wind) && Rank(wind) == 2, "rank IV player before Hardmode falls back to II");
        Main.hardMode = NPC.downedPlantBoss = true;
        Mod.Logger.Info("WIND_SENSE_CHECK four vanilla recipes, sequential consumption, legacy migration and higher-rank timers");
    }

    private static void VerifyHighRecipe<T>(Player player, Action unlock, params (int Type, int Stack)[] ingredients) where T : ModItem
    {
        Recipe recipe = Main.recipe.Take(Recipe.numRecipes).Single(r => r.HasResult<T>()
            && r.requiredItem.Where(i => !i.IsAir).Select(i => (i.type, i.stack)).SequenceEqual(ingredients));
        for (int i = 0; i < ingredients.Length; i++)
        {
            player.inventory[i].SetDefaults(ingredients[i].Type);
            player.inventory[i].stack = ingredients[i].Stack;
        }
        player.adjTile[TileID.MythrilAnvil] = true;
        Require(!RecipeAvailable(recipe), "higher-rank recipe gates on world progression");
        unlock();
        player.adjTile[TileID.MythrilAnvil] = false;
        Require(!RecipeAvailable(recipe), "Hardmode anvil required");
        player.adjTile[TileID.MythrilAnvil] = true;
        Require(RecipeAvailable(recipe), "exact higher-rank recipe available");
        Main.mouseItem = recipe.createItem.Clone();
        recipe.Create();
        Require(Main.mouseItem.ModItem is T && player.inventory.Take(ingredients.Length).All(i => i.IsAir),
            "higher-rank recipe consumes exact vanilla materials");
    }

    private void VerifyTreasure(Player player, WindSensePlayer wind)
    {
        int x = Math.Clamp(Main.spawnTileX, 45, Main.maxTilesX - 46);
        int y = Math.Clamp(Main.spawnTileY + 80, 45, Main.maxTilesY - 46);
        for (int i = x - 40; i <= x + 40; i++)
        for (int j = y - 40; j <= y + 40; j++)
            Main.tile[i, j].ClearEverything();
        player.Center = new Vector2(x * 16 + 8, y * 16 + 8);
        Cast(wind, 3);
        Require(Target(wind, "FirstTreasure") == (0, 0, "None"), "empty radius has no treasure");
        PutTile(x + 4, y, TileID.Adamantite);
        PutTile(x + 5, y, TileID.Adamantite);
        PutTile(x - 11, y, TileID.Titanium);
        Cast(wind, 3);
        Require(Target(wind, "FirstTreasure") == (x + 4, y, "Ore") && Target(wind, "SecondTreasure") == (x - 11, y, "Ore"),
            "nearby tiles in the same vein use a single marker");
        PutTile(x - 14, y, TileID.Heart);
        PutTile(x - 13, y, TileID.Heart, frameX: 18);
        PutTile(x + 34, y, TileID.Containers);
        PutTile(x + 35, y, TileID.Containers, frameX: 18);
        PutTile(x + 36, y, TileID.Containers);
        Cast(wind, 3);
        Require(Target(wind, "FirstTreasure") == (x + 34, y, "Chest") && Target(wind, "SecondTreasure") == (x - 14, y, "Crystal"),
            "treasure priorities ignore adjacent furniture tiles and respect the circular range");

        VerifyTreasurePacket(player, wind, x, y);
        for (int i = x - 35; i <= x + 35; i++)
        for (int j = y - 35; j <= y + 35; j++)
            PutTile(i, j, TileID.Adamantite);
        Cast(wind, 3);
        var samples = new double[80];
        for (int i = 0; i < samples.Length; i++)
        {
            long start = Stopwatch.GetTimestamp();
            Cast(wind, 3);
            samples[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        Array.Sort(samples);
        Require(Target(wind, "FirstTreasure").Kind == "Ore" && Target(wind, "SecondTreasure").Kind == "None",
            "a single dense connected vein still supplies one hint");
        Vector2 center = player.Center;
        player.Center = new Vector2(16, 16);
        Cast(wind, 3);
        player.Center = center;
        for (int i = x - 35; i <= x + 35; i++)
        for (int j = y - 35; j <= y + 35; j++)
            Main.tile[i, j].ClearEverything();
        Mod.Logger.Info(FormattableString.Invariant($"WIND_SENSE_CHECK {samples.Length} dense 35-tile pulse scans, median {samples[39]:F3} ms, p95 {samples[75]:F3} ms"));
        Mod.Logger.Info("WIND_SENSE_CHECK empty scan, 35-tile circle, treasure priority, vein deduplication and owner snapshot validation");
    }

    private static void VerifyTreasurePacket(Player player, WindSensePlayer wind, int x, int y)
    {
        using var bytes = new MemoryStream();
        using var writer = new BinaryWriter(bytes);
        writer.Write((byte)4);
        writer.Write((byte)3);
        writer.Write((ushort)300);
        writer.Write((ushort)660);
        writer.Write((sbyte)-1);
        writer.Write((short)(x + 34));
        writer.Write((short)y);
        writer.Write((byte)3);
        writer.Write((short)(x - 14));
        writer.Write((short)y);
        writer.Write((byte)2);
        var read = typeof(WindSensePlayer).Assembly.GetType("DrunkenTwinForms.Common.Growth.WindSenseProtocol")
            .GetMethod("ReadSnapshot", Static);
        bytes.Position = 0;
        using var reader = new BinaryReader(bytes);
        var apply = (Action)read.Invoke(null, new object[] { reader });
        Require(apply != null, "valid 17-byte owner snapshot decoded");
        int mode = Main.netMode;
        try
        {
            var replica = new Player { whoAmI = 1, active = true }.GetModPlayer<WindSensePlayer>();
            var applySnapshot = typeof(WindSensePlayer).GetMethod("ApplyServerSnapshot", Instance);
            Main.netMode = NetmodeID.MultiplayerClient;
            wind.OnEnterWorld();
            apply();
            Require(Main.myPlayer == player.whoAmI && Rank(wind) == 3 && Target(wind, "SecondTreasure") == (x - 14, y, "Crystal"),
                "only recipient applies hints");
            object snapshot = Activator.CreateInstance(applySnapshot.GetParameters()[0].ParameterType,
                (byte)4, (byte)3, (ushort)300, (ushort)660, (sbyte)-1,
                typeof(WindSensePlayer).GetProperty("FirstTreasure", Instance).GetValue(wind),
                typeof(WindSensePlayer).GetProperty("SecondTreasure", Instance).GetValue(wind));
            applySnapshot.Invoke(replica, new[] { snapshot });
            Require(Rank(replica) == 0 && Target(replica, "FirstTreasure") == (0, 0, "None"), "remote player cannot apply owner snapshot");
        }
        finally { Main.netMode = mode; }
        bytes.Position = bytes.Length - 1;
        writer.Write((byte)255);
        bytes.Position = 0;
        Require(read.Invoke(null, new object[] { reader }) == null, "malformed treasure kind rejected");
    }

    private void VerifyBossPressure(Player actor, Player other, WindSensePlayer wind)
    {
        other.Center = actor.Center;
        int slot = NPC.NewNPC(new EntitySource_Misc("Wind Sense Verification"), (int)actor.Center.X, (int)actor.Center.Y,
            ModContent.NPCType<ShadowPuppetBoss>());
        NPC target = Main.npc[slot];
        actor.Center = other.Center = target.Center;
        var boss = (ShadowPuppetBoss)target.ModNPC;
        var posture = (BossPosture)typeof(ShadowPuppetBoss).GetField("posture", Instance).GetValue(boss);

        Require(Pressure(actor, target, 10) && posture.Qi == 90, "unmarked mystic applies base pressure");
        Cast(wind, 2);
        wind.PostUpdate();
        Require(Pressure(other, target, 10) && posture.Qi == 80, "another caster's mark supplies no bonus");
        Require(Pressure(actor, target, 10) && posture.Qi == 69, "rank II applies 10% to actual pressure once");

        Clock.SetValue(null, Main.GameUpdateCount + 1);
        Cast(wind, 4, reset: false);
        wind.PostUpdate();
        uint breachStart = Main.GameUpdateCount;
        var exposure = target.GetGlobalNPC<WindSenseExposure>();
        Require((int)typeof(WindSenseExposure).GetProperty("BreachVisualTicks", Instance).GetValue(exposure) == 360,
            "rank IV breach starts a 6s shared cue");
        Require(Pressure(actor, target, 10) && posture.Qi == 57, "overlap resolves to 20% once");
        Clock.SetValue(null, breachStart + 360);
        Require(Pressure(actor, target, 10) && posture.Qi == 46, "6s expiry falls back to the valid 8s mark");
        Clock.SetValue(null, breachStart + 480);
        Require(Pressure(actor, target, 10) && posture.Qi == 36, "8s expiry restores unmodified pressure");

        SetEnum(boss, "beat", "Warning");
        SetEnum(boss, "shape", "Echoes");
        Cast(wind, 3);
        wind.PostUpdate();
        wind.PostUpdate();
        Require(posture.Qi == 19 && (int)typeof(WindSenseExposure).GetProperty("RevealVisualTicks", Instance)
            .GetValue(exposure) == 180, "registered puppet reveal identifies the true NPC and spends Qi once");

        SetEnum(boss, "beat", "Waiting");
        Clock.SetValue(null, Main.GameUpdateCount + 1);
        Cast(wind, 4);
        wind.PostUpdate();
        Require(Pressure(actor, target, 100) && posture.ExecutionWindow.HasValue, "marked boss reaches a real execution window");
        var execute = typeof(ShadowPuppetBoss).GetMethod("TryExecute", Instance);
        int baseDamage = target.lifeMax * 15 / 100;
        int expected = (baseDamage * 115 + 50) / 100;
        Require((bool)execute.Invoke(boss, new object[] { actor }) && target.life == target.lifeMax - expected,
            "execution applies exactly 15% to base execution damage");
        Require(!(bool)execute.Invoke(boss, new object[] { actor }) && target.life == target.lifeMax - expected,
            "execution cannot repeat within the consumed window");
        var reconnect = new Player { whoAmI = actor.whoAmI, active = true };
        Require(Scale(target, reconnect, 40) == 40, "reused player slot does not inherit owner's mark");
        target.active = false;
        Mod.Logger.Info("WIND_SENSE_CHECK actual pressure 10/11/12, independent expiry, one reveal, slot reuse and single boosted execution");
    }

    private static void Cast(WindSensePlayer wind, byte rank, bool reset = true)
    {
        if (reset)
            wind.OnEnterWorld();
        else
            typeof(WindSensePlayer).GetField("cooldownEnd", Instance).SetValue(wind, 0UL);
        wind.LoadData(new TagCompound { ["windSenseRank"] = (int)rank, ["learnedSecondRank"] = true });
        Require(Pulse(wind) && Rank(wind) == rank, $"cast rank {rank}");
    }

    private static void SetWhistle<T>(Player player) where T : ModItem
    {
        player.inventory[0].SetDefaults(ModContent.ItemType<T>());
        player.inventory[0].stack = 2;
    }

    private static void PutTile(int x, int y, ushort type, short frameX = 0)
    {
        Tile tile = Main.tile[x, y];
        tile.HasTile = true;
        tile.TileType = type;
        tile.TileFrameX = frameX;
    }

    private static (int X, int Y, string Kind) Target(WindSensePlayer wind, string name)
    {
        object target = typeof(WindSensePlayer).GetProperty(name, Instance).GetValue(wind);
        Type type = target.GetType();
        return ((short)type.GetProperty("X").GetValue(target), (short)type.GetProperty("Y").GetValue(target),
            type.GetProperty("Kind").GetValue(target).ToString());
    }

    private static void SetEnum(ShadowPuppetBoss boss, string field, string value)
    {
        var info = typeof(ShadowPuppetBoss).GetField(field, Instance);
        info.SetValue(boss, Enum.Parse(info.FieldType, value));
    }

    private static bool Pressure(Player player, NPC target, int amount) => (bool)typeof(BossPostureSystem)
        .GetMethod("TryApplyMysticPressure", Static).Invoke(null, new object[] { player, target, amount });

    private static void ClickWhistle(Player player, WindSensePlayer wind)
    {
        player.inventory[0].ModItem.RightClick(player);
        wind.PostUpdate();
    }

    private static bool RecipeAvailable(Recipe recipe)
    {
        Recipe.ClearAvailableRecipes();
        Recipe.FindRecipes();
        return Main.availableRecipe.Take(Main.numAvailableRecipes).Contains(recipe.RecipeIndex);
    }

    private static void Place(Point16 stone)
    {
        for (int x = stone.X; x < stone.X + BoundaryStoneTile.Width; x++)
        for (int y = stone.Y; y <= stone.Y + BoundaryStoneTile.Height; y++)
        {
            Tile tile = Main.tile[x, y];
            tile.ClearEverything();
            if (y == stone.Y + BoundaryStoneTile.Height)
            {
                tile.HasTile = true;
                tile.TileType = TileID.Stone;
            }
        }
        int type = ModContent.TileType<BoundaryStoneTile>();
        var origin = TileObjectData.GetTileData(type, 0).Origin;
        Require(WorldGen.PlaceObject(stone.X + origin.X, stone.Y + origin.Y, type, mute: true), "stone placement");
        Require(ModContent.GetInstance<BoundaryStoneEntity>().Place(stone.X, stone.Y) >= 0, "stone entity");
    }

    private static Point16? Nearest(Vector2 origin) => (Point16?)typeof(WindSensePlayer)
        .GetMethod("FindNearestUnlit", Static).Invoke(null, new object[] { origin });
    private static bool Pulse(WindSensePlayer wind) => (bool)typeof(WindSensePlayer)
        .GetMethod("TryPulse", Instance).Invoke(wind, null);
    private static byte Rank(WindSensePlayer wind) => (byte)typeof(WindSensePlayer)
        .GetProperty("ActiveRank", Instance).GetValue(wind);
    private static ulong Remaining(WindSensePlayer wind, string field) => (ulong)typeof(WindSensePlayer)
        .GetField(field, Instance).GetValue(wind) - Main.GameUpdateCount;
    private static int Scale(NPC npc, Player player, int damage) => (int)typeof(WindSenseExposure)
        .GetMethod("ScalePostureDamage", Static).Invoke(null, new object[] { npc, player, damage });

    private static void Require(bool ok, string check)
    {
        if (!ok)
            throw new InvalidOperationException(check);
    }
}
