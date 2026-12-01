import { equipmentRecipes } from './recipes-equipment'
import { otherRecipes } from './recipes-other'
import type { ItemRecipe } from './recipe-types'

export const itemRecipes: Partial<Record<string, ItemRecipe[]>> = {
  ...equipmentRecipes,
  ...otherRecipes
}
