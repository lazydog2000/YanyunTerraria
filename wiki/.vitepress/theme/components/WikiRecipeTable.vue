<script setup lang="ts">
import { computed } from 'vue'
import { useData } from 'vitepress'
import { wikiItems } from '../../catalog/items'
import { itemRecipes } from '../../catalog/recipes'
import type { ItemRecipe, RecipeRequirement } from '../../catalog/recipe-types'
import WikiRecipeMaterial from './WikiRecipeMaterial.vue'

type RecipeRow = {
  itemId: string
  itemName: string
  itemIcon?: string
  recipe: ItemRecipe
  recipeIndex: number
}

const props = defineProps<{
  itemIds: string[]
}>()

const { lang } = useData()
const locale = computed<'zh' | 'en'>(() => lang.value.startsWith('en') ? 'en' : 'zh')
const rows = computed<RecipeRow[]>(() => props.itemIds.flatMap((itemId) => {
  const item = wikiItems.find((entry) => entry.id === itemId)
  if (!item) return []
  return (itemRecipes[itemId] ?? []).map((recipe, recipeIndex) => ({
    itemId,
    itemName: item.name[locale.value],
    itemIcon: item.icon,
    recipe,
    recipeIndex
  }))
}))
const regionLabel = computed(() => locale.value === 'en' ? 'Crafting recipes' : '制作配方')

function isChoice(requirement: RecipeRequirement): requirement is Extract<RecipeRequirement, { oneOf: unknown }> {
  return 'oneOf' in requirement
}
</script>

<template>
  <div v-if="rows.length" class="yy-recipe-region" role="region" tabindex="0" :aria-label="regionLabel">
    <table class="yy-recipe-table">
      <caption>{{ regionLabel }}</caption>
      <thead>
        <tr>
          <th scope="col">{{ locale === 'en' ? 'Result' : '结果' }}</th>
          <th scope="col">{{ locale === 'en' ? 'Ingredients' : '材料' }}</th>
          <th scope="col">{{ locale === 'en' ? 'Crafting station' : '制作站' }}</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="row in rows" :key="`${row.itemId}-${row.recipeIndex}`">
          <th scope="row">
            <ModItem :name="row.itemName" :icon="row.itemIcon" :count="row.recipe.resultCount" bold />
          </th>
          <td>
            <ul class="yy-recipe-groups" role="list">
              <li v-for="(requirement, requirementIndex) in row.recipe.ingredients" :key="requirementIndex">
                <template v-if="isChoice(requirement)">
                  <span class="yy-recipe-choice">
                    <span v-for="(alternative, alternativeIndex) in requirement.oneOf" :key="alternativeIndex" class="yy-recipe-alternative">
                      <span v-if="alternativeIndex > 0" class="yy-recipe-or">{{ locale === 'en' ? 'or' : '或' }}</span>
                      <span class="yy-recipe-set">
                        <template v-for="(ingredient, ingredientIndex) in alternative" :key="ingredientIndex">
                          <span v-if="ingredientIndex > 0" class="yy-recipe-plus" aria-hidden="true">+</span>
                          <WikiRecipeMaterial :ingredient="ingredient" :locale="locale" />
                        </template>
                      </span>
                    </span>
                  </span>
                </template>
                <span v-else-if="'mixes' in requirement" class="yy-recipe-choice yy-recipe-mixed">
                  <template v-for="(ingredient, ingredientIndex) in requirement.mixes" :key="ingredientIndex">
                    <span v-if="ingredientIndex > 0" class="yy-recipe-or" aria-hidden="true">/</span>
                    <WikiRecipeMaterial :ingredient="ingredient" :locale="locale" hide-count />
                  </template>
                  <span class="yy-recipe-or">
                    {{ locale === 'en' ? `Can mix · × ${requirement.mixes[0].count} total` : `可混用 · 共 × ${requirement.mixes[0].count}` }}
                  </span>
                </span>
                <WikiRecipeMaterial v-else :ingredient="requirement" :locale="locale" />
              </li>
            </ul>
            <p v-if="row.recipe.unlock" class="yy-recipe-unlock">
              {{ locale === 'en' ? 'Unlocked:' : '解锁条件：' }} {{ row.recipe.unlock[locale] }}
            </p>
          </td>
          <td>
            <div class="yy-recipe-stations">
              <template v-for="(station, stationIndex) in row.recipe.stations" :key="stationIndex">
                <span v-if="stationIndex > 0" class="yy-recipe-or">{{ locale === 'en' ? 'or' : '或' }}</span>
                <VanillaLink
                  :page="station.page[locale]"
                  :icon-page="station.page.en"
                  :en="locale === 'en'"
                />
              </template>
            </div>
          </td>
        </tr>
      </tbody>
    </table>
  </div>
</template>

<style scoped>
.yy-recipe-region { max-width: 100%; margin: .8rem 0 1.1rem; overflow-x: auto; overscroll-behavior-inline: contain; border: 1px solid var(--yy-border, var(--vp-c-divider)); background: var(--yy-panel, var(--vp-c-bg)); }
.yy-recipe-region:focus-visible { outline: 2px solid var(--vp-c-brand-1); outline-offset: 2px; }
.yy-recipe-region .yy-recipe-table { display: table; width: 100%; min-width: 21rem; margin: 0; border: 0; border-collapse: collapse; font-size: .92rem; }
.yy-recipe-table caption { padding: .45rem .65rem; color: var(--yy-ink, var(--vp-c-text-1)); text-align: left; font-weight: 700; }
.yy-recipe-table th, .yy-recipe-table td { padding: .55rem .65rem; border: 1px solid var(--yy-border, var(--vp-c-divider)); text-align: left; vertical-align: middle; }
.yy-recipe-table th { background: var(--yy-panel-head, var(--vp-c-bg-soft)); font-weight: 700; }
.yy-recipe-table td, .yy-recipe-table th[scope='row'] { background: var(--yy-panel, var(--vp-c-bg)); }
.yy-recipe-table th[scope='row'] { min-width: 7.75rem; }
.yy-recipe-table :deep(.yy-item) { max-width: 100%; white-space: normal; }
.yy-recipe-table :deep(.yy-item-count) { white-space: nowrap; }
.yy-recipe-table .yy-recipe-groups { display: grid; gap: .25rem; margin: 0; padding: 0; list-style: none; }
.yy-recipe-table .yy-recipe-groups > li { margin: 0; }
.yy-recipe-stations { display: flex; flex-direction: column; align-items: flex-start; gap: .22rem; }
.yy-recipe-choice, .yy-recipe-alternative, .yy-recipe-set { display: inline-flex; flex-wrap: wrap; align-items: center; gap: .25rem .35rem; }
.yy-recipe-choice { padding-inline-start: .45rem; border-inline-start: 2px solid var(--yy-border); gap: .3rem .45rem; }
.yy-recipe-plus { color: var(--yy-muted, var(--vp-c-text-2)); font-weight: 700; }
.yy-recipe-or { flex: 0 0 auto; color: var(--yy-muted, var(--vp-c-text-2)); font-size: .85em; }
.yy-recipe-unlock { margin: .55rem 0 0; color: var(--yy-muted, var(--vp-c-text-2)); font-size: .85rem; }
@media (max-width: 480px) {
  .yy-recipe-region .yy-recipe-table { font-size: .88rem; }
  .yy-recipe-table th, .yy-recipe-table td { padding: .45rem .5rem; }
}
</style>
