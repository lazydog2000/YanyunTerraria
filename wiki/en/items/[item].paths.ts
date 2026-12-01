import { wikiItems } from '../../.vitepress/catalog/items'

export default {
  paths: () => wikiItems.map((item) => ({
    params: { item: item.slug },
    content: `# ${item.name.en} {#item}\n\n${item.effect.en}`,
  })),
}
