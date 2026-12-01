import type { LocalizedText } from './items'

export type RecipeIngredient =
  | { kind: 'mod'; id: string; count: number }
  | { kind: 'vanilla'; page: LocalizedText; label?: LocalizedText; count: number }

export type RecipeRequirement = RecipeIngredient | { oneOf: RecipeIngredient[][] } | { mixes: RecipeIngredient[] }

export type RecipeStation = { page: LocalizedText }

export type ItemRecipe = {
  ingredients: RecipeRequirement[]
  stations: RecipeStation[]
  resultCount?: number
  unlock?: LocalizedText
}

export function material(zh: string, en: string, count: number, label?: LocalizedText): RecipeIngredient {
  return { kind: 'vanilla', page: { zh, en }, label, count }
}

export function modMaterial(id: string, count: number): RecipeIngredient {
  return { kind: 'mod', id, count }
}

export function station(zh: string, en: string): RecipeStation {
  return { page: { zh, en } }
}

export function oneOf(...alternatives: RecipeIngredient[][]): RecipeRequirement {
  return { oneOf: alternatives }
}

export function mixable(...ingredients: RecipeIngredient[]): RecipeRequirement {
  return { mixes: ingredients }
}
