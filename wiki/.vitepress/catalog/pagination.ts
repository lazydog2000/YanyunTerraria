import { categories, itemsInCategory, type WikiCategory } from './items'

export const catalogPageSize = 12

export function categoryPaginationPaths(category: WikiCategory, locale: 'zh' | 'en') {
  const pageCount = Math.ceil(itemsInCategory(category).length / catalogPageSize)
  const heading = categories.find((entry) => entry.id === category)?.label[locale] ?? category
  return Array.from({ length: Math.max(0, pageCount - 1) }, (_, index) => {
    const page = index + 2
    const title = locale === 'en' ? `${heading} (Page ${page})` : `${heading}（第 ${page} 页）`
    return {
      params: { page: String(page) },
      content: `---\ntitle: "${title}"\n---\n\n# ${title}`,
    }
  })
}
