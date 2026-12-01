<script setup lang="ts">
import { computed } from 'vue'
import { useData, withBase } from 'vitepress'
import { categories, itemsInCategory } from '../../catalog/items'

const { lang } = useData()
const isEnglish = computed(() => lang.value.startsWith('en'))
const prefix = computed(() => (isEnglish.value ? '/en' : ''))
</script>

<template>
  <nav class="yy-catalog-index" :aria-label="isEnglish ? 'Item categories' : '物品分类目录'">
    <a
      v-for="category in categories"
      :key="category.id"
      :href="withBase(`${prefix}/items/category/${category.id}/`)"
      class="yy-catalog-index-card"
    >
      <span class="yy-catalog-index-heading">
        {{ isEnglish ? category.label.en : category.label.zh }}
        <small>{{ itemsInCategory(category.id).length }}</small>
      </span>
      <span class="yy-catalog-index-items">
        <span v-for="item in itemsInCategory(category.id).slice(0, 4)" :key="item.id">
          <img v-if="item.icon" :src="withBase(`/sprites/${item.icon}.png`)" alt="" width="26" height="26" loading="lazy" />
          {{ isEnglish ? item.name.en : item.name.zh }}
        </span>
      </span>
    </a>
  </nav>
</template>

<style scoped>
.yy-catalog-index { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: .75rem; margin: 1rem 0; }
.yy-catalog-index-card { min-width: 0; padding: .8rem .9rem; border: 1px solid var(--yy-border); background: var(--yy-panel); color: var(--yy-ink); text-decoration: none; }
.yy-catalog-index-card:hover { border-color: var(--yy-link); }
.yy-catalog-index-heading { display: flex; justify-content: space-between; padding-bottom: .45rem; border-bottom: 1px solid var(--yy-border); color: var(--yy-ink); font-weight: 700; }
.yy-catalog-index-heading small { color: var(--yy-muted); font-weight: 400; }
.yy-catalog-index-items { display: flex; flex-wrap: wrap; gap: .35rem .75rem; margin-top: .55rem; }
.yy-catalog-index-items > span { display: inline-flex; min-width: 0; align-items: center; gap: .3rem; color: var(--yy-link); font-size: .86rem; }
.yy-catalog-index-items img { object-fit: contain; image-rendering: pixelated; }
@media (max-width: 680px) { .yy-catalog-index { grid-template-columns: 1fr; } }
</style>
