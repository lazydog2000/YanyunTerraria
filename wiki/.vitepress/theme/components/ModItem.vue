<script setup lang="ts">
import { computed } from 'vue'
import { useData, withBase } from 'vitepress'
import { wikiItems } from '../../catalog/items'

const props = defineProps<{
  name: string
  icon?: string
  href?: string
  count?: number | string
  bold?: boolean
}>()

const { lang } = useData()
const locale = computed(() => lang.value.startsWith('en') ? 'en' : 'zh')

function normalizeName(name: string) {
  return name.trim().toLowerCase().replace(/\s*·\s*/g, '·')
}

const item = computed(() => {
  const name = normalizeName(props.name)
  return wikiItems.find((entry) => normalizeName(entry.name[locale.value]) === name)
})

const iconSrc = computed(() => {
  const icon = props.icon || item.value?.icon
  return icon ? withBase(`/sprites/${icon}.png`) : ''
})

const resolvedHref = computed(() => {
  if (item.value) {
    const prefix = locale.value === 'en' ? '/en' : ''
    return withBase(`${prefix}/items/${item.value.slug}`)
  }
  return props.href ? withBase(props.href) : ''
})
</script>

<template>
  <span class="yy-item">
    <a v-if="resolvedHref" class="yy-item yy-item-link" :href="resolvedHref">
      <img v-if="iconSrc" class="yy-item-icon" :src="iconSrc" alt="" loading="lazy" />
      <span :class="{ 'yy-item-bold': bold }">{{ name }}</span>
    </a>
    <template v-else>
      <img v-if="iconSrc" class="yy-item-icon" :src="iconSrc" alt="" loading="lazy" />
      <span :class="{ 'yy-item-bold': bold }">{{ name }}</span>
    </template>

    <span v-if="count !== undefined && count !== ''" class="yy-item-count">× {{ count }}</span>
  </span>
</template>
