using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DrunkenTwinForms.Common.Combat;
using DrunkenTwinForms.Common.Growth;
using DrunkenTwinForms.Content.Items;
using DrunkenTwinForms.Content.NPCs.Bosses;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace InnerWayVerification;

public sealed class InnerWayVerificationSystem : ModSystem
{
    private static readonly FieldInfo GameTick = typeof(Main).GetField("_gameUpdateCount",
        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly Type Protocol = typeof(InnerWayPlayer).Assembly
        .GetType("DrunkenTwinForms.Common.Growth.InnerWayProtocol", throwOnError: true);

    public override void PostWorldLoad()
    {
        if (Environment.GetEnvironmentVariable("PHOB40_INNER_WAYS") != "1")
            return;
        int netMode = Main.netMode;
        uint tick = Main.GameUpdateCount;
        Player oldPlayer = Main.player[0];
        int oldLocal = Main.myPlayer;
        var progress = (Main.hardMode, NPC.downedBoss2, NPC.downedBoss3, NPC.downedMechBoss1,
            NPC.downedMechBoss2, NPC.downedMechBoss3, NPC.downedPlantBoss, NPC.downedGolemBoss, NPC.downedMoonlord);
        var player = new Player { whoAmI = 0, active = true, statLife = 100, statLifeMax2 = 200 };
        Main.player[0] = player;
        Main.myPlayer = 0;
        try
        {
            Require(netMode == NetmodeID.Server, "engine enters a dedicated server");
            SetTick(1000);
            CheckRecipes();
            CheckProgression(player);
            CheckProtocol(player);
            CheckBenefits(player);
            Mod.Logger.Info("INNER_WAY_CHECK ALL PASSED");
        }
        catch (Exception error)
        {
            Mod.Logger.Error("INNER_WAY_CHECK FAIL", error);
            throw;
        }
        finally
        {
            SetTick(tick);
            Main.netMode = netMode;
            Main.player[0] = oldPlayer;
            Main.myPlayer = oldLocal;
            (Main.hardMode, NPC.downedBoss2, NPC.downedBoss3, NPC.downedMechBoss1,
                NPC.downedMechBoss2, NPC.downedMechBoss3, NPC.downedPlantBoss, NPC.downedGolemBoss, NPC.downedMoonlord) = progress;
        }
    }

    private void CheckRecipes()
    {
        var recipes = Main.recipe.Take(Recipe.numRecipes).ToArray();
        for (int id = 1; id <= InnerWayCatalog.BookCount; id++)
        {
            int type = InnerWayCatalog.BookItemType((InnerWay)id);
            var book = ContentSamples.ItemsByType[type];
            Require(book.ModItem is InnerWayBook manual && (int)manual.Way == id, $"stable book mapping {id}");
            Require(Language.Exists($"Mods.DrunkenTwinForms.Items.{book.ModItem.Name}.Tooltip"), $"localization {id}");
            Require(recipes.Any(r => r.HasResult(type) && r.HasIngredient(ItemID.Book) && r.HasTile(TileID.Bookcases)),
                $"study fallback {id}");
        }
        int longevity = ModContent.ItemType<ChangshengWuxiang>();
        Require(ModContent.GetModItem(longevity).FullName == "DrunkenTwinForms/ChangshengWuxiang", "legacy boss book content ID");
        Stage(0);
        var evil = recipes.Where(r => r.HasResult(longevity)).ToArray();
        Require(evil.Length == 2 && evil.Any(r => r.HasIngredient(ItemID.DemoniteBar))
            && evil.Any(r => r.HasIngredient(ItemID.CrimtaneBar))
            && evil.All(r => r.Conditions.Any(c => !c.IsMet())), "evil world alternatives and stage gate");
        Stage(1);
        Require(evil.All(r => r.Conditions.All(c => c.IsMet())), "recipe unlock on stage change");
        Require(recipes.Count(r => r.HasResult<InnerWayNotes>()) == 17, "notes recipes for all material routes");
        Mod.Logger.Info("INNER_WAY_CHECK thirteen study recipes, localized tooltips, boss content ID and seventeen notes routes");
    }

    private void CheckProgression(Player player)
    {
        Main.netMode = NetmodeID.SinglePlayer;
        var way = InnerWay.YizuiQianqiu;
        var profile = player.GetModPlayer<InnerWayPlayer>();
        profile.LoadData(new TagCompound { ["equipped"] = new[] { 1, 2 }, ["ranks"] = new[] { 6, 6 } });
        Require(profile.LearnedRank(way) == -1 && profile.SlottedWay(0) == InnerWay.None, "old saves start with empty inner ways");
        int[] limits = { 1, 2, 3, 4, 4, 5, 5, 6, 6 };
        for (int stage = 0; stage <= 8; stage++)
        {
            Stage(stage);
            Require(profile.RankLimit == limits[stage] && profile.SlotCount == (stage < 2 ? 2 : stage < 5 ? 3 : 4),
                $"world stage {stage}");
        }
        Stage(0);
        for (int id = 1; id <= InnerWayCatalog.BookCount; id++)
        {
            var book = (InnerWay)id;
            Put(player, 0, InnerWayCatalog.BookItemType(book));
            Require(profile.TryLearn(1, book) == InnerWayResult.InvalidSelection, "item must be held");
            Require(profile.TryLearn(0, book) == InnerWayResult.Success && player.inventory[0].IsAir
                && profile.LearnedRank(book) == 0, $"learn rank zero and consume {book}");
            Put(player, 0, InnerWayCatalog.BookItemType(book));
            Require(!player.inventory[0].ModItem.CanUseItem(player) && profile.TryLearn(0, book) == InnerWayResult.AlreadyKnown
                && player.inventory[0].stack == 1, $"preserve duplicate {book}");
        }
        Require(profile.SlottedWay(0) == way && profile.SlottedWay(1) == InnerWay.WumingXinfa
            && profile.TrySetSlot(1, way) == InnerWayResult.AlreadyEquipped
            && profile.TrySetSlot(2, InnerWay.QianyingYihu) == InnerWayResult.StageLimit, "two automatic slots and duplicate protection");
        Stage(7);
        Require(profile.TrySetSlot(2, InnerWay.QianyingYihu) == InnerWayResult.Success, "third slot unlocked");
        Require(profile.TrySetSlot(3, way) == InnerWayResult.AlreadyEquipped
            && profile.TrySetSlot(0, InnerWay.None) == InnerWayResult.Success
            && profile.TrySetSlot(3, way) == InnerWayResult.Success, "move learned way into fourth slot");
        int[] materials = { ItemID.CrimtaneBar, ItemID.BeeWax, ItemID.PalladiumBar,
            ItemID.SoulofSight, ItemID.Ectoplasm, ItemID.FragmentNebula };
        int[] counts = { 3, 5, 4, 4, 4, 3 };
        for (int rank = 0; rank < 6; rank++)
        {
            Put(player, 1, ModContent.ItemType<InnerWayNotes>());
            Put(player, 2, ModContent.ItemType<ShadowPuppetTrainingNotes>());
            Put(player, 3, materials[rank], counts[rank] - 1);
            Require(profile.TryBreakthrough(way, rank) == InnerWayResult.NeedMaterials
                && player.inventory[1].stack == 1 && player.inventory[2].stack == 1, $"atomic material check {rank + 1}");
            Put(player, 4, materials[rank]);
            Require(profile.TryBreakthrough(way, rank) == InnerWayResult.Success && profile.LearnedRank(way) == rank + 1
                && Enumerable.Range(1, 4).All(slot => player.inventory[slot].IsAir), $"pay both note types and split stacks {rank + 1}");
            Require(profile.TryBreakthrough(way, rank) == InnerWayResult.RankChanged, "replay can't spend again");
        }
        Require(profile.TryBreakthrough(way, 6) == InnerWayResult.StageLimit, "rank ceiling");
        var tag = new TagCompound();
        using var bytes = new MemoryStream();
        profile.SaveData(tag);
        TagIO.ToStream(tag, bytes, compress: false);
        bytes.Position = 0;
        var reload = new Player().GetModPlayer<InnerWayPlayer>();
        reload.LoadData(TagIO.FromStream(bytes, compressed: false));
        Stage(0);
        Require(reload.LearnedRank(way) == 6 && reload.SlottedWay(3) == way && reload.ActiveRank(way) == -1,
            "earlier world suppresses fourth slot and preserves saved rank");
        Stage(5);
        Require(reload.ActiveRank(way) == 5, "rank clamped in an eligible slot");
        Stage(7);
        Require(reload.ActiveRank(way) == 6, "sixth rank restored on return");
        Main.netMode = NetmodeID.Server;
        Mod.Logger.Info("INNER_WAY_CHECK nine world stages, all book transactions, six breakthroughs, tag round-trip and cross-world recovery");
    }

    private void CheckProtocol(Player player)
    {
        var state = player.GetModPlayer<InnerWayPlayer>();
        state.OnEnterWorld();
        var packet = new byte[InnerWayCatalog.BookCount + InnerWayCatalog.MaxSlots];
        packet[0] = 4;
        packet[1] = 1;
        packet[InnerWayCatalog.BookCount] = 1;
        packet[InnerWayCatalog.BookCount + 1] = 2;
        var join = Read<Action<Player>>("ReadProfile", packet);
        Require(join != null && !state.IsReady, "server requires an initial profile");
        join(player);
        Require(state.IsReady && state.LearnedRank(InnerWay.YizuiQianqiu) == 3, "initial server profile");
        packet[0] = 7;
        Read<Action<Player>>("ReadProfile", packet)(player);
        Require(state.LearnedRank(InnerWay.YizuiQianqiu) == 3, "later profile cannot overwrite server");
        packet[InnerWayCatalog.BookCount + 1] = 1;
        Require(Read<Action<Player>>("ReadProfile", packet) == null, "duplicate slots rejected");
        packet[InnerWayCatalog.BookCount + 1] = 3;
        Require(Read<Action<Player>>("ReadProfile", packet) == null
            && Read<Action<Player>>("ReadProfile", packet[..^1]) == null, "unlearned slot and short frame rejected");
        var result = InnerWayResult.Success;
        Action<Player, InnerWayResult> reply = (_, value) => result = value;
        var remove = new byte[] { 1, 0, 1 };
        Read<Action<Player>>("ReadAction", remove, (Func<Player, bool>)(_ => false), reply)(player);
        Require(result == InnerWayResult.Unavailable && state.SlottedWay(1) == InnerWay.WumingXinfa, "stone authorization");
        Read<Action<Player>>("ReadAction", remove, (Func<Player, bool>)(_ => true), reply)(player);
        Require(result == InnerWayResult.Success && state.SlottedWay(1) == InnerWay.None, "authorized slot request");
        Put(player, 0, InnerWayCatalog.BookItemType(InnerWay.QianyingYihu));
        Read<Action<Player>>("ReadAction", new byte[] { 0, 3, 0 }, (Func<Player, bool>)(_ => false), reply)(player);
        Require(result == InnerWayResult.Success && player.inventory[0].IsAir && state.SlottedWay(1) == InnerWay.QianyingYihu,
            "server commits held-book request without a stone");
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        Invoke(state, "WriteProfile", writer);
        Action receive = Read<Action>("ReadSnapshot", stream.ToArray());
        var owner = new Player { whoAmI = 0, active = true };
        Main.player[0] = owner;
        Main.netMode = NetmodeID.MultiplayerClient;
        receive();
        var replica = owner.GetModPlayer<InnerWayPlayer>();
        Require(replica.IsReady && replica.SlottedWay(1) == InnerWay.QianyingYihu
            && replica.TrySetSlot(1, InnerWay.None) == InnerWayResult.Unavailable, "owner snapshot and client cannot mutate");
        Main.player[0] = player;
        Main.netMode = NetmodeID.Server;
        state.PlayerDisconnect();
        Require(!state.IsReady && state.LearnedRank(InnerWay.YizuiQianqiu) < 0, "disconnect clears the server slot");
        join(player);
        Require(state.IsReady && state.LearnedRank(InnerWay.YizuiQianqiu) == 3, "initial profile accepted after reconnect");
        Mod.Logger.Info("INNER_WAY_CHECK server/client-role payloads, authorization, malformed profile, inventory commit and reconnect");
    }

    private void CheckBenefits(Player player)
    {
        // Load all rank-zero profiles as a test fixture, then exercise one slotted way at a time.
        var state = player.GetModPlayer<InnerWayPlayer>();
        state.LoadData(new TagCompound { ["version"] = 1, ["ranks"] = Enumerable.Repeat((byte)1, 13).ToArray(),
            ["slots"] = new byte[4] });
        var target = new NPC { active = true, type = NPCID.Zombie, life = 25, lifeMax = 100, realLife = -1 };
        foreach (var (book, weapon) in new[]
        {
            (InnerWay.YizuiQianqiu, ModContent.ItemType<KilnKnuckles>()),
            (InnerWay.WumingXinfa, ModContent.ItemType<HongSword>()),
            (InnerWay.HuashangYueling, ModContent.ItemType<YuFan>())
        })
        {
            Put(player, 0, weapon);
            player.HeldItem.damage = 100;
            state.TrySetSlot(0, InnerWay.None);
            int before = player.GetWeaponDamage(player.HeldItem);
            state.TrySetSlot(0, book);
            Require(player.GetWeaponDamage(player.HeldItem) > before, $"{book} increases school weapon damage");
            Require(player.GetWeaponDamage(new Item(ItemID.CopperShortsword)) == 5, $"{book} excludes vanilla weapons");
        }
        state.TrySetSlot(0, InnerWay.QianyingYihu);
        Put(player, 0, ModContent.ItemType<CloudRopeDart>());
        Require(player.GetWeaponKnockback(player.HeldItem, 10f) > 10f, "Dust knockback");
        state.TrySetSlot(0, InnerWay.JunchenYao);
        Put(player, 0, ModContent.ItemType<LinFan>());
        player.lifeRegen = 0;
        state.UpdateLifeRegen();
        Require(player.lifeRegen == 2, "Lin regeneration");
        state.TrySetSlot(0, InnerWay.XiangheGe);
        Put(player, 0, ModContent.ItemType<YiDrum>());
        float crit = 0;
        state.ModifyWeaponCrit(player.HeldItem, ref crit);
        Require(crit == 3f, "Yi critical chance");

        Put(player, 0, ItemID.CopperShortsword);
        state.TrySetSlot(0, InnerWay.MinghuiTongchen);
        Require(Multiplier(state, target) > 1f, "low-life enemy bonus with vanilla weapon");
        target.life = 26;
        Require(Multiplier(state, target) == 1f, "quarter-health threshold");

        state.TrySetSlot(0, InnerWay.ChangshengWuxiang);
        var posture = new BossPosture(Main.GameUpdateCount);
        var attack = posture.BeginAttack(1, PostureCue.Red, Main.GameUpdateCount + 11, 25);
        Require(posture.TryPerfectParry(attack, 0) && Multiplier(state, target) > 1f, "perfect parry arms next hit");
        target.whoAmI = 99;
        target.life = target.lifeMax = 100;
        player.ApplyDamageToNPC(target, 20, 0, 1, false, DamageClass.Melee, damageVariation: false);
        Require(target.life < 80 && Multiplier(state, target) == 1f, "engine direct hit consumes parry bonus once");

        state.TrySetSlot(0, InnerWay.YishuiGe);
        for (int i = 0; i < 5; i++)
        {
            SetTick(1020 + (uint)i * 20);
            Invoke(state, "RecordHit", target, 1);
        }
        int heal = 100;
        state.GetHealLife(new Item(ItemID.HealingPotion), false, ref heal);
        Require(heal == 112 && Multiplier(state, target) > 1.07f, "four Yishui healing and damage stacks");

        state.TrySetSlot(0, InnerWay.SishiWuchang);
        state.PostUpdate();
        Put(player, 0, ItemID.WoodenBow);
        state.PostUpdate();
        float speed = player.moveSpeed;
        state.PostUpdateEquips();
        Require(player.moveSpeed > speed, "spring switch grants movement");
        SetTick(1300);
        Put(player, 0, ItemID.CopperShortsword);
        state.PostUpdate();
        Require(Multiplier(state, target) > 1f, "summer switch grants damage");
        SetTick(1480);
        Put(player, 0, ItemID.WoodenBow);
        state.PostUpdate();
        crit = 0;
        state.ModifyWeaponCrit(player.HeldItem, ref crit);
        Require(crit == 5f, "autumn switch grants crit");
        SetTick(1660);
        Put(player, 0, ItemID.CopperShortsword);
        state.PostUpdate();
        float resistance = player.endurance;
        state.PostUpdateEquips();
        Require(player.endurance > resistance, "winter switch grants endurance");

        state.TrySetSlot(0, InnerWay.GuiyanJing);
        player.statLife = 100;
        state.RewardExhaustedHit();
        state.RewardExhaustedHit();
        state.RewardExecution();
        Require(player.statLife == 117, "exhausted hits are cooldown limited and execution heals separately");
        state.TrySetSlot(0, InnerWay.ZhengrenGui);
        Invoke(state, "RecordHit", target, 1);
        SetTick(1840);
        Require(Multiplier(state, target) > 1.14f, "three unhurt combat stacks");
        state.OnHurt(new Player.HurtInfo { Damage = 1 });
        Require(Multiplier(state, target) == 1f, "taking a hit clears damage stacks");

        state.TrySetSlot(0, InnerWay.NuzhanMa);
        var jingyuan = player.GetModPlayer<JingyuanPlayer>();
        typeof(JingyuanPlayer).GetMethod("AcceptProfile", PrivateInstance).Invoke(jingyuan, new object[] { 0, 100 });
        Require(jingyuan.TrySpend(40) && state.RefundMysticCast(40) == 4 && jingyuan.Current == 64, "Jingyuan cast refund");
        SetTick(1960);
        state.PostUpdate();
        Require(jingyuan.Current == 66, "Jingyuan combat recovery");
        Mod.Logger.Info("INNER_WAY_CHECK all six school benefits and seven universal benefits");
    }

    private static T Read<T>(string method, byte[] packet, params object[] args) where T : class
    {
        using var reader = new BinaryReader(new MemoryStream(packet));
        return (T)Protocol.GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { reader }.Concat(args).ToArray());
    }

    private static object Invoke(InnerWayPlayer player, string method, params object[] args) =>
        typeof(InnerWayPlayer).GetMethod(method, PrivateInstance).Invoke(player, args);

    private static float Multiplier(InnerWayPlayer player, NPC npc) => (float)Invoke(player, "DamageMultiplier", npc);
    private static void SetTick(uint tick) => GameTick.SetValue(null, tick);

    private static void Put(Player player, int slot, int item, int stack = 1)
    {
        player.inventory[slot] = new Item(item) { stack = stack };
    }

    private static void Stage(int stage)
    {
        NPC.downedBoss2 = stage >= 1;
        NPC.downedBoss3 = stage >= 2;
        Main.hardMode = stage >= 3;
        NPC.downedMechBoss1 = stage >= 4;
        NPC.downedMechBoss2 = NPC.downedMechBoss3 = stage >= 5;
        NPC.downedPlantBoss = stage >= 6;
        NPC.downedGolemBoss = stage >= 7;
        NPC.downedMoonlord = stage >= 8;
    }

    private static void Require(bool condition, string label)
    {
        if (!condition)
            throw new InvalidOperationException(label);
    }
}
