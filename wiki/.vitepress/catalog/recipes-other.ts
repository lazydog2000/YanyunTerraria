import { material, mixable, modMaterial, oneOf, station, type ItemRecipe } from './recipe-types'

const book = material('书', 'Book', 1)
const ironOrLeadAnvil = [station('铁砧', 'Iron_Anvil'), station('铅砧', 'Lead_Anvil')]
const mythrilOrOrichalcumAnvil = [
  station('秘银砧', 'Mythril_Anvil'),
  station('山铜砧', 'Orichalcum_Anvil'),
]
const alchemyStations = [station('玻璃瓶', 'Bottle'), station('炼药桌', 'Alchemy_Table')]
const inWorldUnlock = { zh: '角色须在世界内存活', en: 'The character must be alive in the world' }
const evilBossUnlock = {
  zh: '击败世界吞噬怪或克苏鲁之脑',
  en: 'Defeat the Eater of Worlds or Brain of Cthulhu',
}

export const otherRecipes: Record<string, ItemRecipe[]> = {
  // Combat mystic scrolls. Recipe gates follow DustProgression stages.
  ToadLeapScroll: [{
    ingredients: [
      book,
      material('丝绸', 'Silk', 4),
      oneOf(
        [modMaterial('ShadowPuppetThread', 2)],
        [material('凝胶', 'Gel', 20)],
      ),
    ],
    stations: [station('工作台', 'Work_Benches')],
    unlock: evilBossUnlock,
  }],
  VoidFingerScroll: [{
    ingredients: [
      book,
      material('骨头', 'Bone', 10),
      oneOf(
        [material('暗影鳞片', 'Shadow_Scale', 4)],
        [material('组织样本', 'Tissue_Sample', 4)],
      ),
      material('紫晶', 'Amethyst', 3),
    ],
    stations: [station('书架', 'Bookcase')],
    unlock: { zh: '击败骷髅王', en: 'Defeat Skeletron' },
  }],
  WineFlameScroll: [{
    ingredients: [
      book,
      mixable(
        material('狱石锭', 'Hellstone_Bar', 4),
        modMaterial('RampartForgedIron', 4),
      ),
      material('火焰花', 'Fireblossom', 3),
      material('麦芽酒', 'Ale', 2),
    ],
    stations: [station('书架', 'Bookcase')],
    unlock: { zh: '击败骷髅王', en: 'Defeat Skeletron' },
  }],
  DrunkenMoonScroll: [{
    ingredients: [
      book,
      material('麦芽酒', 'Ale', 2),
      oneOf(
        [material('诅咒焰', 'Cursed_Flame', 5)],
        [material('灵液', 'Ichor', 5)],
        [modMaterial('RimewovenRemnant', 5)],
      ),
      material('暗影之魂', 'Soul_of_Night', 5),
    ],
    stations: [station('书架', 'Bookcase')],
    unlock: { zh: '击败任意机械首领', en: 'Defeat any mechanical boss' },
  }],
  LionRoarScroll: [{
    ingredients: [
      book,
      material('神圣锭', 'Hallowed_Bar', 6),
      oneOf(
        [material('金锭', 'Gold_Bar', 4)],
        [material('铂金锭', 'Platinum_Bar', 4)],
      ),
      mixable(
        material('灵气', 'Ectoplasm', 4),
        modMaterial('GildedShale', 4),
      ),
    ],
    stations: [station('书架', 'Bookcase')],
    unlock: { zh: '击败世纪之花', en: 'Defeat Plantera' },
  }],
  GoldenBodyScroll: [{
    ingredients: [
      book,
      material('叶绿锭', 'Chlorophyte_Bar', 6),
      oneOf(
        [material('海龟壳', 'Turtle_Shell', 1)],
        [modMaterial('GildedShale', 1)],
        [material('甲虫外壳', 'Beetle_Husk', 1)],
      ),
    ],
    stations: [station('书架', 'Bookcase')],
    unlock: { zh: '击败世纪之花', en: 'Defeat Plantera' },
  }],

  // Permanent draughts.
  JuyuanDraught: [{
    ingredients: [
      material('发光蘑菇', 'Glowing_Mushroom', 10),
      material('堕落之星', 'Fallen_Star', 5),
      material('狱石锭', 'Hellstone_Bar', 4),
      oneOf(
        [material('魔矿锭', 'Demonite_Bar', 4)],
        [material('猩红矿锭', 'Crimtane_Bar', 4)],
      ),
    ],
    stations: alchemyStations,
    unlock: evilBossUnlock,
  }],
  NingshenDraught: [{
    ingredients: [
      material('水晶碎块', 'Crystal_Shard', 10),
      material('光明之魂', 'Soul_of_Light', 6),
      material('暗影之魂', 'Soul_of_Night', 6),
      material('飞翔之魂', 'Soul_of_Flight', 6),
    ],
    stations: alchemyStations,
    unlock: { zh: '困难模式', en: 'Hardmode' },
  }],

  // Medicine boxes; all recipes require the character to be alive in a world.
  ClayMedicineBox: [{
    ingredients: [
      material('黏土块', 'Clay_Block', 15),
      material('木材', 'Wood', 8, { zh: '任意木材', en: 'Any Wood' }),
      material('弱效治疗药水', 'Lesser_Healing_Potion', 3),
    ],
    stations: [station('工作台', 'Work_Benches')],
    unlock: inWorldUnlock,
  }],
  DewMedicineBox: [{
    ingredients: [
      modMaterial('ClayMedicineBox', 1),
      material('生命水晶', 'Life_Crystal', 1),
      oneOf(
        [material('蜂蜡', 'Bee_Wax', 10)],
        [material('骨头', 'Bone', 10)],
      ),
      material('治疗药水', 'Healing_Potion', 3),
    ],
    stations: ironOrLeadAnvil,
    unlock: inWorldUnlock,
  }],
  DanxiaMedicineBox: [{
    ingredients: [
      modMaterial('DewMedicineBox', 1),
      material('光明之魂', 'Soul_of_Light', 5),
      material('暗影之魂', 'Soul_of_Night', 5),
      material('强效治疗药水', 'Greater_Healing_Potion', 3),
    ],
    stations: mythrilOrOrichalcumAnvil,
    unlock: inWorldUnlock,
  }],
  BiluoMedicineBox: [{
    ingredients: [
      modMaterial('DanxiaMedicineBox', 1),
      material('生命果', 'Life_Fruit', 1),
      material('灵气', 'Ectoplasm', 8),
      material('丛林孢子', 'Jungle_Spores', 6),
    ],
    stations: mythrilOrOrichalcumAnvil,
    unlock: inWorldUnlock,
  }],
  GoldenMedicineBox: [{
    ingredients: [
      modMaterial('BiluoMedicineBox', 1),
      material('夜明锭', 'Luminite_Bar', 6),
      oneOf(
        [material('日耀碎片', 'Solar_Fragment', 8)],
        [material('星云碎片', 'Nebula_Fragment', 8)],
        [material('星旋碎片', 'Vortex_Fragment', 8)],
        [material('星尘碎片', 'Stardust_Fragment', 8)],
      ),
    ],
    stations: [station('远古操纵机', 'Ancient_Manipulator')],
    unlock: inWorldUnlock,
  }],

  // Tuning stones. Guardian materials are alternative recipes added by each guardian drop.
  EdgeTuningStone: [{
    ingredients: [
      oneOf(
        [material('钴锭', 'Cobalt_Bar', 3)],
        [material('钯金锭', 'Palladium_Bar', 3)],
      ),
      oneOf(
        [modMaterial('ShadowPuppetThread', 1)],
        [modMaterial('RimewovenRemnant', 1)],
        [modMaterial('GildedShale', 1)],
      ),
      material('暗影之魂', 'Soul_of_Night', 2),
    ],
    stations: ironOrLeadAnvil,
    unlock: { zh: '困难模式', en: 'Hardmode' },
  }],
  FocusTuningStone: [{
    ingredients: [
      oneOf(
        [material('钴锭', 'Cobalt_Bar', 3)],
        [material('钯金锭', 'Palladium_Bar', 3)],
      ),
      oneOf(
        [modMaterial('ShadowPuppetThread', 1)],
        [modMaterial('RimewovenRemnant', 1)],
        [modMaterial('GildedShale', 1)],
      ),
      material('光明之魂', 'Soul_of_Light', 2),
    ],
    stations: ironOrLeadAnvil,
    unlock: { zh: '困难模式', en: 'Hardmode' },
  }],
  PressureTuningStone: [{
    ingredients: [
      oneOf(
        [material('钴锭', 'Cobalt_Bar', 3)],
        [material('钯金锭', 'Palladium_Bar', 3)],
      ),
      oneOf(
        [modMaterial('ShadowPuppetThread', 1)],
        [modMaterial('RimewovenRemnant', 1)],
        [modMaterial('GildedShale', 1)],
      ),
      material('暗影之魂', 'Soul_of_Night', 2),
    ],
    stations: ironOrLeadAnvil,
    unlock: { zh: '困难模式', en: 'Hardmode' },
  }],
  RecoveryTuningStone: [{
    ingredients: [
      oneOf(
        [material('钴锭', 'Cobalt_Bar', 3)],
        [material('钯金锭', 'Palladium_Bar', 3)],
      ),
      oneOf(
        [modMaterial('ShadowPuppetThread', 1)],
        [modMaterial('RimewovenRemnant', 1)],
        [modMaterial('GildedShale', 1)],
      ),
      material('光明之魂', 'Soul_of_Light', 2),
    ],
    stations: ironOrLeadAnvil,
    unlock: { zh: '困难模式', en: 'Hardmode' },
  }],
  TidefireTuningCache: [{
    ingredients: [
      modMaterial('TidefireCore', 1),
      material('夜明锭', 'Luminite_Bar', 1),
      material('日耀碎片', 'Solar_Fragment', 1),
      material('星云碎片', 'Nebula_Fragment', 1),
      material('星旋碎片', 'Vortex_Fragment', 1),
      material('星尘碎片', 'Stardust_Fragment', 1),
    ],
    stations: [station('远古操纵机', 'Ancient_Manipulator')],
    unlock: { zh: '击败月亮领主', en: 'Defeat the Moon Lord' },
  }],

  // One crafting recipe yields two notes and always consumes two of one eligible material.
  InnerWayNotes: [{
    ingredients: [
      book,
      oneOf(
        [material('魔矿锭', 'Demonite_Bar', 2)],
        [material('猩红矿锭', 'Crimtane_Bar', 2)],
        [material('骨头', 'Bone', 2)],
        [material('蜂蜡', 'Bee_Wax', 2)],
        [material('钴锭', 'Cobalt_Bar', 2)],
        [material('钯金锭', 'Palladium_Bar', 2)],
        [material('神圣锭', 'Hallowed_Bar', 2)],
        [material('力量之魂', 'Soul_of_Might', 2)],
        [material('视域之魂', 'Soul_of_Sight', 2)],
        [material('恐惧之魂', 'Soul_of_Fright', 2)],
        [material('叶绿锭', 'Chlorophyte_Bar', 2)],
        [material('灵气', 'Ectoplasm', 2)],
        [material('甲虫外壳', 'Beetle_Husk', 2)],
        [material('日耀碎片', 'Solar_Fragment', 2)],
        [material('星旋碎片', 'Vortex_Fragment', 2)],
        [material('星云碎片', 'Nebula_Fragment', 2)],
        [material('星尘碎片', 'Stardust_Fragment', 2)],
      ),
    ],
    stations: [station('书架', 'Bookcase')],
    resultCount: 2,
  }],

  // Inner-way books. Advanced manuals are crafted after their source stage unlocks,
  // rather than awarded as first-victory drops.
  YizuiQianqiu: [{
    ingredients: [book, material('丝绸', 'Silk', 3)],
    stations: [station('书架', 'Bookcase')],
  }],
  WumingXinfa: [{
    ingredients: [
      book,
      mixable(
        material('铁锭', 'Iron_Bar', 4),
        material('铅锭', 'Lead_Bar', 4),
      ),
    ],
    stations: [station('书架', 'Bookcase')],
  }],
  QianyingYihu: [{
    ingredients: [book, material('蛛网', 'Cobweb', 8)],
    stations: [station('书架', 'Bookcase')],
  }],
  HuashangYueling: [{
    ingredients: [book, material('太阳花', 'Daybloom', 3)],
    stations: [station('书架', 'Bookcase')],
  }],
  JunchenYao: [{
    ingredients: [book, material('蘑菇', 'Mushroom', 3)],
    stations: [station('书架', 'Bookcase')],
  }],
  XiangheGe: [{
    ingredients: [book, material('堕落之星', 'Fallen_Star', 3)],
    stations: [station('书架', 'Bookcase')],
  }],
  ChangshengWuxiang: [{
    ingredients: [
      book,
      oneOf(
        [material('魔矿锭', 'Demonite_Bar', 4)],
        [material('猩红矿锭', 'Crimtane_Bar', 4)],
      ),
    ],
    stations: [station('书架', 'Bookcase')],
    unlock: evilBossUnlock,
  }],
  MinghuiTongchen: [{
    ingredients: [
      book,
      oneOf(
        [material('骨头', 'Bone', 6)],
        [material('蜂蜡', 'Bee_Wax', 6)],
      ),
    ],
    stations: [station('书架', 'Bookcase')],
    unlock: { zh: '击败骷髅王', en: 'Defeat Skeletron' },
  }],
  YishuiGe: [{
    ingredients: [book, material('神圣锭', 'Hallowed_Bar', 5)],
    stations: [station('书架', 'Bookcase')],
    unlock: { zh: '击败三台机械首领', en: 'Defeat all three mechanical bosses' },
  }],
  SishiWuchang: [{
    ingredients: [
      book,
      oneOf(
        [material('力量之魂', 'Soul_of_Might', 5)],
        [material('视域之魂', 'Soul_of_Sight', 5)],
        [material('恐惧之魂', 'Soul_of_Fright', 5)],
      ),
    ],
    stations: [station('书架', 'Bookcase')],
    unlock: { zh: '击败三台机械首领', en: 'Defeat all three mechanical bosses' },
  }],
  GuiyanJing: [{
    ingredients: [
      book,
      oneOf(
        [material('叶绿锭', 'Chlorophyte_Bar', 5)],
        [material('灵气', 'Ectoplasm', 5)],
      ),
    ],
    stations: [station('书架', 'Bookcase')],
    unlock: { zh: '击败世纪之花', en: 'Defeat Plantera' },
  }],
  ZhengrenGui: [{
    ingredients: [book, material('堕落之星', 'Fallen_Star', 3)],
    stations: [station('书架', 'Bookcase')],
  }],
  NuzhanMa: [{
    ingredients: [
      book,
      oneOf(
        [material('钴锭', 'Cobalt_Bar', 5)],
        [material('钯金锭', 'Palladium_Bar', 5)],
      ),
    ],
    stations: [station('书架', 'Bookcase')],
    unlock: { zh: '进入困难模式', en: 'Enter Hardmode' },
  }],

  // Exploration manuals and Wind Sense whistles.
  StarGraspManual: [{
    ingredients: [
      material('骨头', 'Bone', 20),
      material('丝绸', 'Silk', 5),
      oneOf(
        [material('钩爪', 'Hooks', 1)],
        [material('堕落之星', 'Fallen_Star', 3)],
      ),
    ],
    stations: [station('书架', 'Bookcase')],
    unlock: { zh: '击败骷髅王', en: 'Defeat Skeletron' },
  }],
  TaijiManual: [{
    ingredients: [
      material('黑曜石', 'Obsidian', 12),
      material('丝绸', 'Silk', 5),
      material('堕落之星', 'Fallen_Star', 3),
    ],
    stations: [station('织布机', 'Loom')],
    unlock: evilBossUnlock,
  }],
  WindSenseWhistle: [{
    ingredients: [
      material('危险感药水', 'Dangersense_Potion', 2),
      material('狩猎药水', 'Hunter_Potion', 2),
      oneOf(
        [material('暗影鳞片', 'Shadow_Scale', 6)],
        [material('组织样本', 'Tissue_Sample', 6)],
      ),
      material('丝绸', 'Silk', 5),
    ],
    stations: ironOrLeadAnvil,
    unlock: evilBossUnlock,
  }],
  WindSenseVeinWhistle: [{
    ingredients: [
      material('光明之魂', 'Soul_of_Light', 5),
      material('水晶碎块', 'Crystal_Shard', 8),
      oneOf(
        [material('金属探测器', 'Metal_Detector', 1)],
        [
          material('洞穴探险药水', 'Spelunker_Potion', 5),
          material('秘银锭', 'Mythril_Bar', 6),
        ],
        [
          material('洞穴探险药水', 'Spelunker_Potion', 5),
          material('山铜锭', 'Orichalcum_Bar', 6),
        ],
      ),
    ],
    stations: mythrilOrOrichalcumAnvil,
    unlock: { zh: '困难模式', en: 'Hardmode' },
  }],
  WindSenseClarityWhistle: [{
    ingredients: [
      material('洞穴探险药水', 'Spelunker_Potion', 8),
      material('叶绿锭', 'Chlorophyte_Bar', 6),
      material('灵气', 'Ectoplasm', 8),
    ],
    stations: mythrilOrOrichalcumAnvil,
    unlock: { zh: '击败世纪之花', en: 'Defeat Plantera' },
  }],

  // Journal, boundary stone, and encounter utility.
  DustCodex: [{
    ingredients: [
      material('木材', 'Wood', 8, { zh: '任意木材', en: 'Any Wood' }),
      material('蛛网', 'Cobweb', 2),
    ],
    stations: [station('工作台', 'Work_Benches')],
  }],
  BoundaryStoneBlank: [{
    ingredients: [
      material('石块', 'Stone_Block', 20),
      oneOf(
        [material('铁锭', 'Iron_Bar', 4)],
        [material('铅锭', 'Lead_Bar', 4)],
      ),
      material('堕落之星', 'Fallen_Star', 2),
    ],
    stations: [station('工作台', 'Work_Benches')],
  }],
  ShadowPuppetThreadSeal: [{
    ingredients: [
      material('木材', 'Wood', 8),
      material('丝绸', 'Silk', 3),
      material('堕落之星', 'Fallen_Star', 1),
    ],
    stations: [station('工作台', 'Work_Benches')],
  }],
}
