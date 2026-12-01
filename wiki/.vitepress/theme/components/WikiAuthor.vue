<script setup lang="ts">
import { computed } from 'vue'
import { useData, withBase } from 'vitepress'

const { lang } = useData()
const isEnglish = computed(() => lang.value.startsWith('en'))
const author = computed(() => isEnglish.value ? 'LazyDog' : '慵懒的狗子')
const linkLabel = computed(() =>
  isEnglish.value ? 'LazyDog on Douyin' : '慵懒的狗子 · 抖音'
)
</script>

<template>
  <span class="yy-wiki-author">
    <span>{{ author }}</span>
    <a
      class="yy-wiki-author-link"
      href="https://v.douyin.com/7nc8LT7QeEI/"
      target="_blank"
      rel="noopener noreferrer"
      :aria-label="linkLabel"
      :title="linkLabel"
    >
      <img :src="withBase('/douyin.ico')" alt="" width="16" height="16" />
    </a>
  </span>
</template>

<style scoped>
.yy-wiki-author {
  display: inline-flex;
  align-items: center;
  gap: 0.15rem;
  white-space: nowrap;
  vertical-align: middle;
}

.yy-wiki-author-link {
  display: inline-grid;
  width: 24px;
  height: 24px;
  flex: 0 0 24px;
  place-items: center;
  border-radius: 5px;
  color: var(--vp-c-brand-1);
  transition: background-color 0.2s ease;
}

.yy-wiki-author-link:hover {
  background: var(--vp-c-brand-soft);
}

.yy-wiki-author-link:focus-visible {
  outline: 2px solid var(--vp-c-brand-1);
  outline-offset: 1px;
}

.yy-wiki-author-link img {
  display: block;
  width: 16px;
  height: 16px;
  object-fit: contain;
}
</style>
