<script setup lang="ts">
import { computed } from 'vue'
import { useData, withBase } from 'vitepress'
import WikiAcknowledgments from './WikiAcknowledgments.vue'

const props = defineProps<{
  lang?: 'zh' | 'en'
}>()

const { lang: siteLang } = useData()
const isEnglish = computed(() =>
  props.lang === 'en' || siteLang.value.startsWith('en')
)

const home = computed(() =>
  isEnglish.value
    ? {
        title: 'Yanyun Journal Mod Wiki',
        subtitle: 'Terraria tModLoader mod reference',
        intro:
          'Browse weapons, accessories, crafting materials, and consumables, or look up move sets, recipes, controls, world progression, and Warden challenges.',
        version: 'Mod v0.14.2',
        itemHeading: 'Items',
        allItems: 'Item index →',
        categories: [
          { title: 'Weapons', note: '12 schools · 23 weapons', icon: 'HongSword', href: '/en/items/category/weapons/' },
          { title: 'Accessories', note: 'Movement pendants and equipment', icon: 'MoondragonCharm', href: '/en/items/category/accessories/' },
          { title: 'Consumables', note: 'Permanent tonics and refillable medicine boxes', icon: 'JuyuanDraught', href: '/en/items/category/consumables/' },
          { title: 'Crafting materials', note: 'Tuning stones and Warden drops', icon: 'GildedShale', href: '/en/items/category/materials/' },
          { title: 'Miscellaneous', note: 'Manuals, jade whistles, and Boundary Stones', icon: 'BoundaryStoneBlank', href: '/en/items/category/misc/' }
        ],
        guideHeading: 'Guides and systems',
        guides: [
          { title: 'Getting started', note: 'Installation, controls, and progression', icon: 'Skyspeak', href: '/en/guide/getting-started' },
          { title: 'Martial schools', note: 'Weapon moves and progression', icon: 'CrescentPair', href: '/en/weapons/schools' },
          { title: 'Inner Ways and Wind Sense', note: 'Manuals, breakthroughs, and exploration', icon: 'WindSenseWhistle', href: '/en/systems/inner-ways-and-wind-sense' },
          { title: 'Mystics and medicine', note: 'Combat arts, tonics, and medicine boxes', icon: 'CombatMysticScroll', href: '/en/systems/mystics-and-medicine' },
          { title: 'Movement accessories', note: 'The pendant upgrade path', icon: 'SwallowStepCharm', href: '/en/systems/accessories' },
          { title: 'Wardens and trials', note: 'Boundary Stones and five Warden fights', icon: 'BoundaryStoneBlank', href: '/en/bosses/wardens' }
        ],
        facts: [
          ['Game', 'Terraria 1.4.4.9'],
          ['Loader', 'tModLoader stable 2026.10.3.1'],
          ['Languages', 'English · 简体中文']
        ]
      }
    : {
        title: '燕云江湖模组 Wiki',
        subtitle: 'Terraria tModLoader 模组玩家百科',
        intro:
          '按类别查找物品，查看制作配方、武学招式、操作键位与镇守挑战。',
        version: '模组 v0.14.2',
        itemHeading: '物品分类',
        allItems: '物品总览 →',
        categories: [
          { title: '武器', note: '十二大流派 · 二十三件武器', icon: 'HongSword', href: '/items/category/weapons/' },
          { title: '配饰', note: '身法佩饰与装备', icon: 'MoondragonCharm', href: '/items/category/accessories/' },
          { title: '消耗品', note: '永久丹药与可补给药匣', icon: 'JuyuanDraught', href: '/items/category/consumables/' },
          { title: '制作材料', note: '调律石与镇守掉落物', icon: 'GildedShale', href: '/items/category/materials/' },
          { title: '杂项', note: '秘籍、玉哨与界碑', icon: 'BoundaryStoneBlank', href: '/items/category/misc/' }
        ],
        guideHeading: '指南与系统',
        guides: [
          { title: '入门指南', note: '安装、键位与世界进度', icon: 'Skyspeak', href: '/guide/getting-started' },
          { title: '武学流派', note: '查阅武器招式与升档效果', icon: 'CrescentPair', href: '/weapons/schools' },
          { title: '心法与听风辨位', note: '心法、突破与探索奇术', icon: 'WindSenseWhistle', href: '/systems/inner-ways-and-wind-sense' },
          { title: '奇术与药匣', note: '战斗奇术、丹药与补给', icon: 'CombatMysticScroll', href: '/systems/mystics-and-medicine' },
          { title: '身法饰品', note: '佩饰升级路线与效果', icon: 'SwallowStepCharm', href: '/systems/accessories' },
          { title: '界碑与镇守', note: '界碑系统与五大首领挑战', icon: 'BoundaryStoneBlank', href: '/bosses/wardens' }
        ],
        facts: [
          ['游戏版本', 'Terraria 1.4.4.9'],
          ['模组加载器', 'tModLoader stable 2026.10.3.1'],
          ['支持语言', '简体中文 · English']
        ]
      }
)

function sprite(icon: string) {
  return withBase(`/sprites/${icon}.png`)
}

function route(path: string) {
  return withBase(path)
}
</script>

<template>
  <div class="yy-home">
    <header class="yy-home-masthead">
      <img class="yy-home-banner" :src="withBase('/bamboo-valley.webp')" alt="" width="2172" height="724" />
      <div class="yy-home-brand">
        <img :src="withBase('/logo.png')" alt="" width="62" height="62" />
        <div>
          <h1 class="yy-home-title">{{ home.title }}</h1>
          <p class="yy-home-subtitle">{{ home.subtitle }}</p>
          <span class="yy-home-version">{{ home.version }}</span>
        </div>
      </div>
    </header>

    <p class="yy-home-intro">{{ home.intro }}</p>

    <section class="yy-home-section" aria-labelledby="yy-home-items">
      <div class="yy-home-section-heading">
        <h2 id="yy-home-items">{{ home.itemHeading }}</h2>
        <a :href="route(isEnglish ? '/en/items/' : '/items/')">{{ home.allItems }}</a>
      </div>
      <div class="yy-category-grid">
        <a
          v-for="category in home.categories"
          :key="category.href"
          class="yy-category-card"
          :href="route(category.href)"
        >
          <img :src="sprite(category.icon)" alt="" width="36" height="36" loading="lazy" />
          <span class="yy-category-card-copy">
            <span class="yy-category-card-title">{{ category.title }}</span>
            <span class="yy-category-card-meta">{{ category.note }}</span>
          </span>
        </a>
      </div>
    </section>

    <section class="yy-home-section" aria-labelledby="yy-home-guides">
      <h2 id="yy-home-guides">{{ home.guideHeading }}</h2>
      <ul class="yy-home-links">
        <li v-for="guide in home.guides" :key="guide.href">
          <a :href="route(guide.href)">
            <img :src="sprite(guide.icon)" alt="" width="25" height="25" loading="lazy" />
            <span class="yy-link-text">
              {{ guide.title }}
              <span class="yy-link-note">{{ guide.note }}</span>
            </span>
          </a>
        </li>
      </ul>
    </section>

    <footer class="yy-home-facts">
      <div>
        <strong>{{ isEnglish ? 'Author' : '作者' }}</strong> ·
        <WikiAuthor />
        <WikiAcknowledgments :is-english="isEnglish" />
      </div>
      <span v-for="fact in home.facts" :key="fact[0]">
        <strong>{{ fact[0] }}</strong> · {{ fact[1] }}
      </span>
    </footer>
  </div>
</template>
