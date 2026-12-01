<script setup lang="ts">
import { computed } from 'vue'
import { useData, withBase } from 'vitepress'
import { categories, itemBySlug, wikiItems } from '../../catalog/items'
import { itemObtaining } from '../../catalog/obtaining'
import { itemRecipes } from '../../catalog/recipes'
import WikiRecipeTable from './WikiRecipeTable.vue'

const props = defineProps<{ slug: string }>()
const { lang } = useData()
const isEnglish = computed(() => lang.value.startsWith('en'))
const prefix = computed(() => (isEnglish.value ? '/en' : ''))
const item = computed(() => itemBySlug[props.slug])
const name = computed(() => item.value ? (isEnglish.value ? item.value.name.en : item.value.name.zh) : '')
const category = computed(() => categories.find((entry) => entry.id === item.value?.category))
const obtaining = computed(() => item.value ? itemObtaining[item.value.id] : undefined)
const hasRecipes = computed(() => Boolean(item.value && itemRecipes[item.value.id]?.length))
const guideHref = computed(() => {
  if (!item.value) return ''
  const anchor = isEnglish.value ? item.value.anchor.en : item.value.anchor.zh
  return withBase(`${prefix.value}${item.value.guide}#${encodeURIComponent(anchor)}`)
})
const relatedItems = computed(() =>
  item.value ? wikiItems.filter((entry) => entry.id !== item.value?.id && entry.group.zh === item.value?.group.zh).slice(0, 5) : []
)

function categoryHref(): string {
  if (!item.value) return withBase(`${prefix.value}/items/`)
  return withBase(`${prefix.value}/items/category/${item.value.category}/`)
}
</script>

<template>
  <article v-if="item" class="yy-item-article">
    <nav class="yy-item-breadcrumbs" :aria-label="isEnglish ? 'Breadcrumb' : '面包屑导航'">
      <a :href="withBase(`${prefix}/items/`)">{{ isEnglish ? 'Items' : '物品' }}</a>
      <span aria-hidden="true">›</span>
      <a :href="categoryHref()">{{ isEnglish ? category?.label.en : category?.label.zh }}</a>
      <span aria-hidden="true">›</span>
      <span aria-current="page">{{ name }}</span>
    </nav>

    <aside class="yy-item-infobox" :aria-label="isEnglish ? `${name} details` : `${name}属性`">
      <div class="yy-item-infobox-title">{{ name }}</div>
      <div v-if="item.icon" class="yy-item-image">
        <img :src="withBase(`/sprites/${item.icon}.png`)" :alt="isEnglish ? `${name} sprite` : `${name}物品图标`" width="72" height="72" />
      </div>
      <dl>
        <div><dt>{{ isEnglish ? 'Type' : '类型' }}</dt><dd>{{ isEnglish ? item.type.en : item.type.zh }}</dd></div>
        <div><dt>{{ isEnglish ? 'Category' : '分类' }}</dt><dd>{{ isEnglish ? category?.label.en : category?.label.zh }}</dd></div>
        <div><dt>{{ isEnglish ? 'Group' : '所属' }}</dt><dd>{{ isEnglish ? item.group.en : item.group.zh }}</dd></div>
      </dl>
    </aside>

    <div class="yy-item-copy">
      <h2 id="obtaining">{{ isEnglish ? 'Obtaining and crafting' : '获取与合成' }}</h2>
      <WikiRecipeTable v-if="hasRecipes" :item-ids="[item.id]" />
      <p v-if="obtaining">
        <strong v-if="hasRecipes">{{ isEnglish ? 'Other sources:' : '其他来源：' }}</strong>
        {{ isEnglish ? obtaining.en : obtaining.zh }}
      </p>
      <p><a :href="guideHref">{{ isEnglish ? 'Related guide' : '相关指南' }}</a></p>

      <h2 v-if="relatedItems.length" id="related-items">{{ isEnglish ? 'Related items' : '相关物品' }}</h2>
      <ul v-if="relatedItems.length" class="yy-item-related">
        <li v-for="related in relatedItems" :key="related.id">
          <a :href="withBase(`${prefix}/items/${related.slug}`)">{{ isEnglish ? related.name.en : related.name.zh }}</a>
        </li>
      </ul>
    </div>
  </article>
  <p v-else>{{ isEnglish ? 'This item page is unavailable.' : '未找到该物品条目。' }}</p>
</template>

<style scoped>
.yy-item-article { display: grid; grid-template-columns: minmax(0, 1fr) minmax(14rem, 18rem); column-gap: 1.25rem; row-gap: .35rem; align-content: start; align-items: start; min-height: 24rem; }
.yy-item-breadcrumbs { grid-column: 1 / -1; grid-row: 1; display: flex; flex-wrap: wrap; align-items: center; gap: .45rem; margin: 0 0 .25rem; color: var(--yy-muted); font-size: .9rem; }
.yy-item-breadcrumbs a { color: var(--yy-link); text-decoration: none; }
.yy-item-breadcrumbs a:hover { text-decoration: underline; }
.yy-item-breadcrumbs [aria-current='page'] { color: var(--vp-c-text-1); }
.yy-item-infobox { grid-column: 2; grid-row: 2; align-self: start; width: 100%; margin: 0; overflow: hidden; border: 1px solid var(--yy-border); background: var(--yy-panel); font-size: .9rem; }
.yy-item-infobox-title { padding: .55rem .7rem; border-bottom: 1px solid var(--yy-border); background: var(--yy-panel-head); color: var(--yy-ink); text-align: center; font-size: 1rem; font-weight: 700; }
.yy-item-image { display: grid; min-height: 7rem; place-items: center; padding: .8rem; border-bottom: 1px solid var(--yy-border); background: var(--yy-panel-alt); }
.yy-item-image img { object-fit: contain; image-rendering: pixelated; }
.yy-item-infobox dl { margin: 0; }
.yy-item-infobox dl > div { display: grid; grid-template-columns: 38% 1fr; border-bottom: 1px solid var(--yy-border); }
.yy-item-infobox dl > div:last-child { border-bottom: 0; }
.yy-item-infobox dt, .yy-item-infobox dd { margin: 0; padding: .45rem .55rem; }
.yy-item-infobox dt { background: var(--yy-panel-alt); font-weight: 600; }
.yy-item-copy { grid-column: 1; grid-row: 2; min-width: 0; display: flow-root; }
.yy-item-copy h2:first-child { margin-top: 0; }
.yy-item-copy .yy-item-related { display: flex; flex-wrap: wrap; gap: .3rem .85rem; padding-inline-start: 0; list-style: none; }
.yy-item-related li { margin: 0; }
@media (max-width: 700px) {
  .yy-item-article { grid-template-columns: minmax(0, 1fr); }
  .yy-item-infobox { grid-column: 1; grid-row: 2; margin: 0 0 .45rem; }
  .yy-item-copy { grid-column: 1; grid-row: 3; }
}
</style>
