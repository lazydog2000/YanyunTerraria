import { material, mixable, modMaterial, oneOf, station, type ItemRecipe } from './recipe-types'

const ironOrLeadBar = (count: number) =>
  mixable(material('铁锭', 'Iron_Bar', count), material('铅锭', 'Lead_Bar', count))

const anyWood = (count: number) => material('木材', 'Wood', count, { zh: '任意木材', en: 'Any Wood' })

const ironOrLeadAnvils = [station('铁砧', 'Iron_Anvil'), station('铅砧', 'Lead_Anvil')]
const mythrilOrOrichalcumAnvils = [
  station('秘银砧', 'Mythril_Anvil'),
  station('山铜砧', 'Orichalcum_Anvil'),
]
const tinkersWorkshop = [station('工匠作坊', "Tinkerer's_Workshop")]
const workbench = [station('工作台', 'Work_Benches')]

export const equipmentRecipes: Record<string, ItemRecipe[]> = {
  KilnKnuckles: [{ ingredients: [ironOrLeadBar(8), material('粘土块', 'Clay_Block', 12), anyWood(6)], stations: ironOrLeadAnvils }],
  CrescentPair: [{ ingredients: [ironOrLeadBar(10), anyWood(6)], stations: ironOrLeadAnvils }],
  SpringUmbrella: [{ ingredients: [ironOrLeadBar(6), anyWood(12), material('丝绸', 'Silk', 4)], stations: ironOrLeadAnvils }],
  CloudRopeDart: [{ ingredients: [ironOrLeadBar(8), material('链条', 'Chain', 8), material('绳', 'Rope', 12)], stations: ironOrLeadAnvils }],
  LinFan: [{ ingredients: [anyWood(8), material('丝绸', 'Silk', 5), material('太阳花', 'Daybloom', 2)], stations: workbench }],
  LinUmbrella: [{ ingredients: [ironOrLeadBar(5), anyWood(10), material('丝绸', 'Silk', 5), material('太阳花', 'Daybloom', 2)], stations: ironOrLeadAnvils }],
  YuFan: [{ ingredients: [anyWood(6), material('丝绸', 'Silk', 5), material('紫晶', 'Amethyst', 2)], stations: workbench }],
  YuUmbrella: [{ ingredients: [ironOrLeadBar(6), anyWood(10), material('丝绸', 'Silk', 5), material('紫晶', 'Amethyst', 2)], stations: ironOrLeadAnvils }],
  YiFan: [{ ingredients: [anyWood(8), material('丝绸', 'Silk', 4), material('羽毛', 'Feather', 2)], stations: workbench }],
  YiDrum: [{ ingredients: [anyWood(14), ironOrLeadBar(3), material('蛛网', 'Cobweb', 15)], stations: workbench }],
  HongSword: [{ ingredients: [ironOrLeadBar(10), anyWood(4), material('红玉', 'Ruby', 2)], stations: ironOrLeadAnvils }],
  HongSpear: [{ ingredients: [ironOrLeadBar(7), anyWood(12), material('红玉', 'Ruby', 2)], stations: ironOrLeadAnvils }],
  YingSword: [{ ingredients: [ironOrLeadBar(7), material('丝绸', 'Silk', 2), material('紫晶', 'Amethyst', 2)], stations: ironOrLeadAnvils }],
  YingSpear: [{ ingredients: [ironOrLeadBar(8), material('丝绸', 'Silk', 2), material('紫晶', 'Amethyst', 2)], stations: ironOrLeadAnvils }],
  TingSpear: [{ ingredients: [ironOrLeadBar(9), material('丝绸', 'Silk', 2), material('蓝玉', 'Sapphire', 2)], stations: ironOrLeadAnvils }],
  WeiGreatblade: [{ ingredients: [ironOrLeadBar(10), material('丝绸', 'Silk', 2), material('黄玉', 'Topaz', 2)], stations: ironOrLeadAnvils }],
  WeiSpear: [{ ingredients: [ironOrLeadBar(8), material('丝绸', 'Silk', 2), material('黄玉', 'Topaz', 2)], stations: ironOrLeadAnvils }],
  JunSabre: [{ ingredients: [ironOrLeadBar(7), material('丝绸', 'Silk', 2), material('钻石', 'Diamond', 1)], stations: ironOrLeadAnvils }],
  JunGreatblade: [{ ingredients: [ironOrLeadBar(10), material('丝绸', 'Silk', 2), material('钻石', 'Diamond', 1)], stations: ironOrLeadAnvils }],
  FengBlades: [{ ingredients: [ironOrLeadBar(7), material('丝绸', 'Silk', 2), material('红玉', 'Ruby', 2)], stations: ironOrLeadAnvils }],
  FengDart: [{ ingredients: [ironOrLeadBar(5), material('丝绸', 'Silk', 2), material('红玉', 'Ruby', 2)], stations: ironOrLeadAnvils }],
  YuanGauntlets: [{ ingredients: [ironOrLeadBar(8), material('丝绸', 'Silk', 2), material('翡翠', 'Emerald', 2)], stations: ironOrLeadAnvils }],
  YuanDart: [{ ingredients: [ironOrLeadBar(5), material('丝绸', 'Silk', 2), material('翡翠', 'Emerald', 2)], stations: ironOrLeadAnvils }],

  ThousandJinCharm: [{ ingredients: [material('链条', 'Chain', 3), material('绳', 'Rope', 10), material('石块', 'Stone_Block', 12)], stations: ironOrLeadAnvils }],
  SwallowStepCharm: [{
    ingredients: [
      modMaterial('ThousandJinCharm', 1),
      material('羽毛', 'Feather', 6),
      material('丝绸', 'Silk', 6),
      oneOf([material('暗影鳞片', 'Shadow_Scale', 6)], [material('组织样本', 'Tissue_Sample', 6)]),
    ],
    stations: tinkersWorkshop,
  }],
  CloudstepCharm: [{
    ingredients: [
      modMaterial('SwallowStepCharm', 1),
      material('骨头', 'Bone', 15),
      material('狱石锭', 'Hellstone_Bar', 8),
      oneOf(
        [material('云朵瓶', 'Cloud_in_a_Bottle', 1)],
        [material('暴雪瓶', 'Blizzard_in_a_Bottle', 1)],
        [material('沙暴瓶', 'Sandstorm_in_a_Bottle', 1)],
        [material('海啸瓶', 'Tsunami_in_a_Bottle', 1)],
        [material('罐中屁', 'Fart_in_a_Jar', 1)],
        [material('幸运马掌', 'Lucky_Horseshoe', 1)],
      ),
    ],
    stations: tinkersWorkshop,
  }],
  WindridingCharm: [{
    ingredients: [
      modMaterial('CloudstepCharm', 1),
      material('飞翔之魂', 'Soul_of_Flight', 12),
      material('光明之魂', 'Soul_of_Light', 6),
      material('暗影之魂', 'Soul_of_Night', 6),
    ],
    stations: mythrilOrOrichalcumAnvils,
  }],
  MoondragonCharm: [{
    ingredients: [
      modMaterial('WindridingCharm', 1),
      material('叶绿锭', 'Chlorophyte_Bar', 8),
      material('灵气', 'Ectoplasm', 8),
      oneOf([material('独角兽角', 'Unicorn_Horn', 1)], [material('海龟壳', 'Turtle_Shell', 1)]),
    ],
    stations: mythrilOrOrichalcumAnvils,
  }],
}
