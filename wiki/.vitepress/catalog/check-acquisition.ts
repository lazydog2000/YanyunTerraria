import { wikiItems } from './items'
import { itemObtaining } from './obtaining'
import { itemRecipes } from './recipes'

export function checkAcquisition() {
  const itemIds = new Set(wikiItems.map((item) => item.id))
  for (const id of [...Object.keys(itemRecipes), ...Object.keys(itemObtaining)]) {
    if (!itemIds.has(id)) throw new Error(`Unknown item ID in Wiki acquisition data: ${id}`)
  }

  for (const { id } of wikiItems) {
    const recipes = itemRecipes[id] || []
    if (!recipes.length && !itemObtaining[id]) {
      throw new Error(`Missing Wiki recipe or source for ${id}`)
    }

    for (const { ingredients, resultCount = 1 } of recipes) {
      if (!ingredients.length || !Number.isInteger(resultCount) || resultCount < 1) {
        throw new Error(`Invalid Wiki recipe results for ${id}`)
      }

      for (const requirement of ingredients) {
        const alternatives = 'oneOf' in requirement ? requirement.oneOf
          : 'mixes' in requirement ? [requirement.mixes] : [[requirement]]
        if (!alternatives.length || alternatives.some((option) => !option.length)) {
          throw new Error(`Empty Wiki ingredient option for ${id}`)
        }
        if ('mixes' in requirement && (requirement.mixes.length < 2 ||
          requirement.mixes.some((ingredient) => ingredient.count !== requirement.mixes[0].count))) {
          throw new Error(`Invalid Wiki mixed ingredient group for ${id}`)
        }

        for (const material of alternatives.flat()) {
          if (!Number.isInteger(material.count) || material.count < 1) {
            throw new Error(`Invalid Wiki ingredient count for ${id}`)
          }
          if (material.kind === 'mod' && !itemIds.has(material.id)) {
            throw new Error(`Unknown Wiki ingredient ${material.id} in ${id}`)
          }
        }
      }
    }
  }
}
