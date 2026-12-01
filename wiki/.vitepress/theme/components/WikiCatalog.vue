<script setup lang="ts">
import { computed } from 'vue'
import { useData, withBase } from 'vitepress'
import { categories, itemsInCategory, type WikiCategory, type WikiItem } from '../../catalog/items'
import { catalogPageSize } from '../../catalog/pagination'

const props = defineProps<{
  category: WikiCategory
  page?: number | string
}>()

const { lang } = useData()
const isEnglish = computed(() => lang.value.startsWith('en'))
const currentPage = computed(() => Math.max(1, Number(props.page ?? 1)))
const damageTypes = ['Melee', 'Ranged', 'Magic', 'Summon']

function damageOrder(item: WikiItem) {
  const [damageType] = item.type.en.split(' · ')
  const index = damageTypes.indexOf(damageType)
  return index < 0 ? damageTypes.length : index
}

const entries = computed(() => {
  const categoryItems = itemsInCategory(props.category)
  if (props.category !== 'weapons') return categoryItems

  return categoryItems.sort((left, right) =>
    damageOrder(left) - damageOrder(right) || left.type.en.localeCompare(right.type.en, 'en')
  )
})
const pageCount = computed(() => Math.ceil(entries.value.length / catalogPageSize))
const pageItems = computed(() =>
  entries.value.slice((currentPage.value - 1) * catalogPageSize, currentPage.value * catalogPageSize)
)
const groupedItems = computed(() => {
  const groups = new Map<string, typeof pageItems.value>()
  for (const item of pageItems.value) {
    const itemType = isEnglish.value ? item.type.en : item.type.zh
    const label = props.category === 'weapons'
      ? itemType.split(' · ')[0]
      : (isEnglish.value ? item.group.en : item.group.zh)
    const group = groups.get(label) ?? []
    group.push(item)
    groups.set(label, group)
  }
  return [...groups.entries()].map(([label, items]) => ({ label, items }))
})
const categoryLabel = computed(() => {
  const category = categories.find((entry) => entry.id === props.category)
  return category ? (isEnglish.value ? category.label.en : category.label.zh) : ''
})
const prefix = computed(() => (isEnglish.value ? '/en' : ''))
const firstResult = computed(() => entries.value.length ? (currentPage.value - 1) * catalogPageSize + 1 : 0)
const lastResult = computed(() => Math.min(currentPage.value * catalogPageSize, entries.value.length))

function categoryUrl(page: number): string {
  const suffix = page === 1 ? '' : `${page}`
  return withBase(`${prefix.value}/items/category/${props.category}/${suffix}`)
}

function itemUrl(slug: string): string {
  return withBase(`${prefix.value}/items/${slug}`)
}

function pageLabel(page: number): string {
  return isEnglish.value ? `Page ${page}` : `第 ${page} 页`
}
</script>

<template>
  <section class="yy-catalog" :aria-label="categoryLabel">
    <nav class="yy-catalog-categories" :aria-label="isEnglish ? 'Item categories' : '物品分类'">
      <a
        v-for="category in categories"
        :key="category.id"
        :href="withBase(`${prefix}/items/category/${category.id}/`)"
        :aria-current="category.id === props.category ? 'page' : undefined"
      >{{ isEnglish ? category.label.en : category.label.zh }} <span>{{ itemsInCategory(category.id).length }}</span></a>
    </nav>

    <nav v-if="pageCount > 1" class="yy-catalog-pagination" :aria-label="isEnglish ? 'Category pagination' : '分类分页'">
      <span class="yy-catalog-range">{{ isEnglish ? `${firstResult}–${lastResult} of ${entries.length} items` : `第 ${firstResult}–${lastResult} 件，共 ${entries.length} 件` }}</span>
      <a v-if="currentPage > 1" :href="categoryUrl(currentPage - 1)">{{ isEnglish ? 'Previous' : '上一页' }}</a>
      <span v-else class="yy-catalog-muted">{{ isEnglish ? 'Previous' : '上一页' }}</span>
      <a
        v-for="page in pageCount"
        :key="page"
        :href="categoryUrl(page)"
        :aria-label="pageLabel(page)"
        :aria-current="page === currentPage ? 'page' : undefined"
      >{{ page }}</a>
      <a v-if="currentPage < pageCount" :href="categoryUrl(currentPage + 1)">{{ isEnglish ? 'Next' : '下一页' }}</a>
      <span v-else class="yy-catalog-muted">{{ isEnglish ? 'Next' : '下一页' }}</span>
    </nav>
    <p v-else class="yy-catalog-single-count">{{ isEnglish ? `${entries.length} items` : `共 ${entries.length} 件` }}</p>

    <section v-for="group in groupedItems" :key="group.label" class="yy-catalog-group">
      <h2>{{ group.label }}</h2>
      <ul>
        <li v-for="item in group.items" :key="item.id">
          <a class="yy-catalog-item" :href="itemUrl(item.slug)">
            <span v-if="!item.icon" class="yy-catalog-placeholder" aria-hidden="true">{{ isEnglish ? 'Item' : '物品' }}</span>
            <img v-else :src="withBase(`/sprites/${item.icon}.png`)" alt="" width="32" height="32" loading="lazy" />
            <span class="yy-catalog-name">{{ isEnglish ? item.name.en : item.name.zh }}</span>
            <span class="yy-catalog-type">{{ isEnglish ? item.type.en : item.type.zh }}</span>
          </a>
        </li>
      </ul>
    </section>

    <nav v-if="pageCount > 1" class="yy-catalog-pagination yy-catalog-pagination-bottom" :aria-label="isEnglish ? 'Category pagination' : '分类分页'">
      <span class="yy-catalog-range">{{ isEnglish ? `${firstResult}–${lastResult} of ${entries.length} items` : `第 ${firstResult}–${lastResult} 件，共 ${entries.length} 件` }}</span>
      <a v-if="currentPage > 1" :href="categoryUrl(currentPage - 1)">{{ isEnglish ? 'Previous' : '上一页' }}</a>
      <span v-else class="yy-catalog-muted">{{ isEnglish ? 'Previous' : '上一页' }}</span>
      <a
        v-for="page in pageCount"
        :key="page"
        :href="categoryUrl(page)"
        :aria-label="pageLabel(page)"
        :aria-current="page === currentPage ? 'page' : undefined"
      >{{ page }}</a>
      <a v-if="currentPage < pageCount" :href="categoryUrl(currentPage + 1)">{{ isEnglish ? 'Next' : '下一页' }}</a>
      <span v-else class="yy-catalog-muted">{{ isEnglish ? 'Next' : '下一页' }}</span>
    </nav>
  </section>
</template>

<style scoped>
.yy-catalog { color: var(--vp-c-text-1); }
.yy-catalog-categories { display: flex; flex-wrap: wrap; gap: .35rem .9rem; padding: .65rem .8rem; border: 1px solid var(--yy-border); background: var(--yy-panel-alt); }
.yy-catalog-categories a { color: var(--yy-link); text-decoration: none; }
.yy-catalog-categories a:hover, .yy-catalog-categories a[aria-current='page'] { text-decoration: underline; text-underline-offset: .18em; }
.yy-catalog-categories span { color: var(--yy-muted); font-size: .84em; }
.yy-catalog-pagination { display: flex; flex-wrap: wrap; align-items: center; gap: .45rem; margin: 1rem 0 .45rem; padding: .5rem .65rem; border: 1px solid var(--yy-border); background: var(--yy-panel); font-size: .9rem; }
.yy-catalog-pagination a { display: inline-flex; min-width: 2rem; min-height: 2rem; justify-content: center; align-items: center; padding: .15rem .45rem; border: 1px solid var(--yy-border); color: var(--yy-link); text-decoration: none; }
.yy-catalog-pagination a:hover, .yy-catalog-pagination a[aria-current='page'] { background: var(--yy-panel-head); color: var(--yy-ink); }
.yy-catalog-range { margin-right: auto; }
.yy-catalog-single-count { margin: 1rem 0; color: var(--yy-muted); font-size: .9rem; }
.yy-catalog-muted { color: var(--yy-muted); padding: .15rem .35rem; }
.yy-catalog-group { margin: 1.25rem 0; }
.yy-catalog-group h2 { margin: 0 0 .4rem; padding: .35rem .65rem; border: 1px solid var(--yy-border); background: var(--yy-panel-head); color: var(--yy-ink); font-size: 1rem; }
.yy-catalog-group ul { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 0 .8rem; margin: 0; padding: 0; list-style: none; }
.yy-catalog-group li { min-width: 0; border-bottom: 1px solid var(--yy-border-soft); }
.yy-catalog-item { display: flex; min-height: 3.2rem; align-items: center; gap: .55rem; padding: .25rem .35rem; color: var(--yy-link); text-decoration: none; }
.yy-catalog-item:hover .yy-catalog-name { text-decoration: underline; }
.yy-catalog-item img { flex: 0 0 32px; width: 32px; height: 32px; object-fit: contain; image-rendering: pixelated; }
.yy-catalog-placeholder { display: grid; flex: 0 0 32px; width: 32px; height: 32px; place-items: center; border: 1px solid var(--yy-border); color: var(--yy-muted); font-size: .57rem; }
.yy-catalog-name { min-width: 0; }
.yy-catalog-type { margin-left: auto; color: var(--yy-muted); font-size: .76rem; text-align: right; }
.yy-catalog-pagination-bottom { margin-top: 1.2rem; }
@media (max-width: 680px) {
  .yy-catalog-group ul { grid-template-columns: 1fr; }
  .yy-catalog-pagination { gap: .3rem; }
  .yy-catalog-range { flex-basis: 100%; }
  .yy-catalog-type { max-width: 8.5rem; }
}
</style>
