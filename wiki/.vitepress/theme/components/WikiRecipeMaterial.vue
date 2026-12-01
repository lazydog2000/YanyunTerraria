<script setup lang="ts">
import { computed } from 'vue'
import { wikiItems } from '../../catalog/items'
import type { RecipeIngredient } from '../../catalog/recipe-types'

const props = defineProps<{
  ingredient: RecipeIngredient
  locale: 'zh' | 'en'
  hideCount?: boolean
}>()

const item = computed(() => {
  const ingredient = props.ingredient
  return ingredient.kind === 'mod'
    ? wikiItems.find((entry) => entry.id === ingredient.id)
    : undefined
})
</script>

<template>
  <ModItem
    v-if="ingredient.kind === 'mod'"
    :name="item?.name[locale] || ingredient.id"
    :icon="item?.icon"
    :count="hideCount ? undefined : ingredient.count"
  />
  <VanillaLink
    v-else
    :page="ingredient.page[locale]"
    :icon-page="ingredient.page.en"
    :label="ingredient.label?.[locale]"
    :count="hideCount ? undefined : ingredient.count"
    :en="locale === 'en'"
  />
</template>
