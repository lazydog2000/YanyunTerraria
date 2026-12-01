import { wikiItems } from '../.vitepress/catalog/items'

export default {
  paths: () => wikiItems.map((item) => ({
    params: { item: item.slug },
    content: `# ${item.name.zh} {#item}\n\n${item.effect.zh}`,
  })),
}
