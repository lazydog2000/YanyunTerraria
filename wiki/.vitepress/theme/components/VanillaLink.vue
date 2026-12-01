<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'

const props = defineProps<{
  page: string
  en?: boolean
  label?: string
  iconPage?: string
  count?: number | string
  noIcon?: boolean
}>()

const failedIcon = ref('')
const iconElement = ref<HTMLImageElement | null>(null)

/**
 * 常用泰拉瑞亚原版页面名 -> terraria.wiki.gg 官方图标文件名映射
 * 直接引用官方 Wiki 的图片目录，并在图片不可用时保留文本链接。
 */
const ICON_MAP: Record<string, string> = {
  // 工作站
  工作台: 'Work_Bench.png',
  Work_Bench: 'Work_Bench.png',
  Work_Benches: 'Work_Bench.png',
  铁砧: 'Iron_Anvil.png',
  Iron_Anvil: 'Iron_Anvil.png',
  Anvils: 'Iron_Anvil.png',
  铅砧: 'Lead_Anvil.png',
  Lead_Anvil: 'Lead_Anvil.png',
  秘银砧: 'Mythril_Anvil.png',
  Mythril_Anvil: 'Mythril_Anvil.png',
  山铜砧: 'Orichalcum_Anvil.png',
  Orichalcum_Anvil: 'Orichalcum_Anvil.png',
  书架: 'Bookcase.png',
  Bookcase: 'Bookcase.png',
  织布机: 'Loom.png',
  Loom: 'Loom.png',
  玻璃瓶: 'Bottle.png',
  Bottle: 'Bottle.png',
  Placed_Bottle: 'Bottle.png',
  炼药桌: 'Alchemy_Table.png',
  Alchemy_Table: 'Alchemy_Table.png',
  工匠作坊: 'Tinkerer%27s_Workshop.png',
  "Tinkerer's_Workshop": 'Tinkerer%27s_Workshop.png',
  'Tinkerer%27s_Workshop': 'Tinkerer%27s_Workshop.png',
  远古操纵机: 'Ancient_Manipulator.png',
  Ancient_Manipulator: 'Ancient_Manipulator.png',

  // 矿锭与基础材料
  木材: 'Wood.png',
  Wood: 'Wood.png',
  铁锭: 'Iron_Bar.png',
  Iron_Bar: 'Iron_Bar.png',
  铅锭: 'Lead_Bar.png',
  Lead_Bar: 'Lead_Bar.png',
  金锭: 'Gold_Bar.png',
  Gold_Bar: 'Gold_Bar.png',
  铂金锭: 'Platinum_Bar.png',
  Platinum_Bar: 'Platinum_Bar.png',
  魔矿锭: 'Demonite_Bar.png',
  Demonite_Bar: 'Demonite_Bar.png',
  猩红矿锭: 'Crimtane_Bar.png',
  Crimtane_Bar: 'Crimtane_Bar.png',
  狱石锭: 'Hellstone_Bar.png',
  Hellstone_Bar: 'Hellstone_Bar.png',
  钴锭: 'Cobalt_Bar.png',
  Cobalt_Bar: 'Cobalt_Bar.png',
  钯金锭: 'Palladium_Bar.png',
  Palladium_Bar: 'Palladium_Bar.png',
  秘银锭: 'Mythril_Bar.png',
  Mythril_Bar: 'Mythril_Bar.png',
  山铜锭: 'Orichalcum_Bar.png',
  Orichalcum_Bar: 'Orichalcum_Bar.png',
  神圣锭: 'Hallowed_Bar.png',
  Hallowed_Bar: 'Hallowed_Bar.png',
  叶绿锭: 'Chlorophyte_Bar.png',
  Chlorophyte_Bar: 'Chlorophyte_Bar.png',
  夜明锭: 'Luminite_Bar.png',
  Luminite_Bar: 'Luminite_Bar.png',

  // 宝石与常规材料
  紫晶: 'Amethyst.png',
  Amethyst: 'Amethyst.png',
  蓝玉: 'Sapphire.png',
  Sapphire: 'Sapphire.png',
  黄玉: 'Topaz.png',
  Topaz: 'Topaz.png',
  钻石: 'Diamond.png',
  Diamond: 'Diamond.png',
  红玉: 'Ruby.png',
  Ruby: 'Ruby.png',
  翡翠: 'Emerald.png',
  Emerald: 'Emerald.png',
  丝绸: 'Silk.png',
  Silk: 'Silk.png',
  蛛网: 'Cobweb.png',
  Cobweb: 'Cobweb.png',
  粘土块: 'Clay_Block.png',
  黏土块: 'Clay_Block.png',
  Clay_Block: 'Clay_Block.png',
  石块: 'Stone_Block.png',
  Stone_Block: 'Stone_Block.png',
  黑曜石: 'Obsidian.png',
  Obsidian: 'Obsidian.png',
  链条: 'Chain.png',
  Chain: 'Chain.png',
  绳: 'Rope.png',
  Rope: 'Rope.png',
  羽毛: 'Feather.png',
  Feather: 'Feather.png',
  凝胶: 'Gel.png',
  Gel: 'Gel.png',
  书: 'Book.png',
  Book: 'Book.png',
  骨头: 'Bone.png',
  Bone: 'Bone.png',
  蜂蜡: 'Bee_Wax.png',
  Bee_Wax: 'Bee_Wax.png',
  暗影鳞片: 'Shadow_Scale.png',
  Shadow_Scale: 'Shadow_Scale.png',
  组织样本: 'Tissue_Sample.png',
  Tissue_Sample: 'Tissue_Sample.png',
  太阳花: 'Daybloom.png',
  Daybloom: 'Daybloom.png',
  火焰花: 'Fireblossom.png',
  Fireblossom: 'Fireblossom.png',
  麦芽酒: 'Ale.png',
  Ale: 'Ale.png',
  蘑菇: 'Mushroom.png',
  Mushroom: 'Mushroom.png',
  发光蘑菇: 'Glowing_Mushroom.png',
  Glowing_Mushroom: 'Glowing_Mushroom.png',
  堕落之星: 'Fallen_Star.png',
  Fallen_Star: 'Fallen_Star.png',
  水晶碎块: 'Crystal_Shard.png',
  Crystal_Shard: 'Crystal_Shard.png',
  光明之魂: 'Soul_of_Light.png',
  Soul_of_Light: 'Soul_of_Light.png',
  暗影之魂: 'Soul_of_Night.png',
  Soul_of_Night: 'Soul_of_Night.png',
  飞翔之魂: 'Soul_of_Flight.png',
  Soul_of_Flight: 'Soul_of_Flight.png',
  力量之魂: 'Soul_of_Might.png',
  Soul_of_Might: 'Soul_of_Might.png',
  视域之魂: 'Soul_of_Sight.png',
  Soul_of_Sight: 'Soul_of_Sight.png',
  恐惧之魂: 'Soul_of_Fright.png',
  Soul_of_Fright: 'Soul_of_Fright.png',
  灵气: 'Ectoplasm.png',
  Ectoplasm: 'Ectoplasm.png',
  诅咒焰: 'Cursed_Flame.png',
  Cursed_Flame: 'Cursed_Flame.png',
  灵液: 'Ichor.png',
  Ichor: 'Ichor.png',
  海龟壳: 'Turtle_Shell.png',
  Turtle_Shell: 'Turtle_Shell.png',
  甲虫外壳: 'Beetle_Husk.png',
  Beetle_Husk: 'Beetle_Husk.png',
  丛林孢子: 'Jungle_Spores.png',
  Jungle_Spores: 'Jungle_Spores.png',
  独角兽角: 'Unicorn_Horn.png',
  Unicorn_Horn: 'Unicorn_Horn.png',
  生命水晶: 'Life_Crystal.png',
  Life_Crystal: 'Life_Crystal.png',
  生命果: 'Life_Fruit.png',
  Life_Fruit: 'Life_Fruit.png',
  月亮碎片: 'Solar_Fragment.png',
  Lunar_Fragments: 'Solar_Fragment.png',
  日耀碎片: 'Solar_Fragment.png',
  Solar_Fragment: 'Solar_Fragment.png',
  星云碎片: 'Nebula_Fragment.png',
  Nebula_Fragment: 'Nebula_Fragment.png',
  星旋碎片: 'Vortex_Fragment.png',
  Vortex_Fragment: 'Vortex_Fragment.png',
  星尘碎片: 'Stardust_Fragment.png',
  Stardust_Fragment: 'Stardust_Fragment.png',

  // 药水与饰品工具
  弱效治疗药水: 'Lesser_Healing_Potion.png',
  Lesser_Healing_Potion: 'Lesser_Healing_Potion.png',
  治疗药水: 'Healing_Potion.png',
  Healing_Potion: 'Healing_Potion.png',
  强效治疗药水: 'Greater_Healing_Potion.png',
  Greater_Healing_Potion: 'Greater_Healing_Potion.png',
  危险感药水: 'Dangersense_Potion.png',
  Dangersense_Potion: 'Dangersense_Potion.png',
  狩猎药水: 'Hunter_Potion.png',
  Hunter_Potion: 'Hunter_Potion.png',
  洞穴探险药水: 'Spelunker_Potion.png',
  Spelunker_Potion: 'Spelunker_Potion.png',
  金属探测器: 'Metal_Detector.png',
  Metal_Detector: 'Metal_Detector.png',
  幸运马掌: 'Lucky_Horseshoe.png',
  Lucky_Horseshoe: 'Lucky_Horseshoe.png',
  钩爪: 'Grappling_Hook.png',
  Hooks: 'Grappling_Hook.png',
  钩: 'Hook.png',
  Hook: 'Hook.png',
  云朵瓶: 'Cloud_in_a_Bottle.png',
  Cloud_in_a_Bottle: 'Cloud_in_a_Bottle.png',
  暴雪瓶: 'Blizzard_in_a_Bottle.png',
  Blizzard_in_a_Bottle: 'Blizzard_in_a_Bottle.png',
  沙暴瓶: 'Sandstorm_in_a_Bottle.png',
  Sandstorm_in_a_Bottle: 'Sandstorm_in_a_Bottle.png',
  海啸瓶: 'Tsunami_in_a_Bottle.png',
  Tsunami_in_a_Bottle: 'Tsunami_in_a_Bottle.png',
  罐中屁: 'Fart_in_a_Jar.png',
  Fart_in_a_Jar: 'Fart_in_a_Jar.png',
  翅膀: 'Angel_Wings.png',
  宝箱: 'Chest.png',
  Chests: 'Chest.png',
  开关: 'Switch.png',
  控制杆: 'Lever.png',
  弓: 'Wooden_Bow.png',
  Bows: 'Wooden_Bow.png',
  枪: 'Handgun.png',
  Guns: 'Handgun.png',
  罐子: 'Pot.png',
  金鱼: 'Goldfish.png',
  Goldfish: 'Goldfish.png',
  鳉鱼: 'Pupfish.png',
  Pupfish: 'Pupfish.png',

  // Boss 地图头像
  世界吞噬怪: 'Map_Icon_Eater_of_Worlds.png',
  Eater_of_Worlds: 'Map_Icon_Eater_of_Worlds.png',
  克苏鲁之脑: 'Map_Icon_Brain_of_Cthulhu.png',
  Brain_of_Cthulhu: 'Map_Icon_Brain_of_Cthulhu.png',
  骷髅王: 'Map_Icon_Skeletron.png',
  Skeletron: 'Map_Icon_Skeletron.png',
  血肉墙: 'Map_Icon_Wall_of_Flesh.png',
  Wall_of_Flesh: 'Map_Icon_Wall_of_Flesh.png',
  机械Boss: 'Map_Icon_Skeletron_Prime.png',
  Mechanical_bosses: 'Map_Icon_Skeletron_Prime.png',
  世纪之花: 'Map_Icon_Plantera_%28first_form%29.png',
  Plantera: 'Map_Icon_Plantera_%28first_form%29.png',
  石巨人: 'Map_Icon_Golem.png',
  Golem: 'Map_Icon_Golem.png',
  月亮领主: 'Map_Icon_Moon_Lord.png',
  Moon_Lord: 'Map_Icon_Moon_Lord.png',
  花岗岩巨人: 'Granite_Golem.png',
  Granite_Golem: 'Granite_Golem.png',

  // 增益 / 减益图标
  危险感: 'Dangersense.png',
  Dangersense: 'Dangersense.png',
  狩猎: 'Hunter.png',
  Hunter: 'Hunter.png',
  洞穴探险: 'Spelunker.png',
  Spelunker: 'Spelunker.png',
  耐药性: 'Potion_Sickness.png',
  Potion_Sickness: 'Potion_Sickness.png',
  流血: 'Bleeding.png',
  Bleeding: 'Bleeding.png',
  '着火了！': 'On_Fire!.png',
  'On_Fire!': 'On_Fire!.png',
  冰冷: 'Chilled.png',
  Chilled: 'Chilled.png',
  中毒: 'Poisoned.png',
  Poisoned: 'Poisoned.png',
  沉默: 'Silenced.png',
  Silenced: 'Silenced.png'
}

const pageKey = computed(() => props.page.replace(/%27/gi, "'"))
const href = computed(() => {
  const encoded = encodeURIComponent(pageKey.value)
  return props.en
    ? `https://terraria.wiki.gg/wiki/${encoded}`
    : `https://terraria.wiki.gg/zh/wiki/${encoded}`
})

const iconSrc = computed(() => {
  if (props.noIcon) return ''
  const file = ICON_MAP[(props.iconPage || pageKey.value).replace(/%27/gi, "'")] || ICON_MAP[pageKey.value]
  return file ? `https://terraria.wiki.gg/images/${file}` : ''
})

function hideFailedIcon() {
  failedIcon.value = iconElement.value?.getAttribute('src') || ''
}

onMounted(() => {
  const icon = iconElement.value
  if (icon?.complete && icon.naturalWidth === 0) hideFailedIcon()
})
</script>

<template>
  <span class="yy-item">
    <a
      class="yy-item yy-item-link"
      :href="href"
      target="_blank"
      rel="noopener noreferrer"
      :title="en ? `Terraria Wiki: ${page}` : `泰拉瑞亚官方 Wiki：${page}`"
    >
      <img
        v-if="iconSrc && failedIcon !== iconSrc"
        class="yy-item-icon"
        :key="iconSrc"
        ref="iconElement"
        :src="iconSrc"
        alt=""
        loading="lazy"
        referrerpolicy="no-referrer"
        @error="hideFailedIcon"
      />
      <span><slot>{{ label || pageKey.replace(/_/g, ' ') }}</slot></span>
    </a>
    <span v-if="count !== undefined && count !== ''" class="yy-item-count">× {{ count }}</span>
  </span>
</template>
