import DefaultTheme from 'vitepress/theme'
import WikiInfobox from './components/WikiInfobox.vue'
import WikiNavbox from './components/WikiNavbox.vue'
import VanillaLink from './components/VanillaLink.vue'
import ModItem from './components/ModItem.vue'
import WikiHome from './components/WikiHome.vue'
import WikiAuthor from './components/WikiAuthor.vue'
import WikiCatalog from './components/WikiCatalog.vue'
import WikiCatalogIndex from './components/WikiCatalogIndex.vue'
import WikiItemArticle from './components/WikiItemArticle.vue'
import WikiRecipeTable from './components/WikiRecipeTable.vue'
import './custom.css'

export default {
  extends: DefaultTheme,
  enhanceApp({ app }) {
    app.component('WikiInfobox', WikiInfobox)
    app.component('WikiNavbox', WikiNavbox)
    app.component('VanillaLink', VanillaLink)
    app.component('ModItem', ModItem)
    app.component('WikiHome', WikiHome)
    app.component('WikiAuthor', WikiAuthor)
    app.component('WikiCatalog', WikiCatalog)
    app.component('WikiCatalogIndex', WikiCatalogIndex)
    app.component('WikiItemArticle', WikiItemArticle)
    app.component('WikiRecipeTable', WikiRecipeTable)
  }
}
