import { defineConfig, type DefaultTheme } from 'vitepress'
import { checkAcquisition } from './catalog/check-acquisition'
import { itemBySlug } from './catalog/items'

checkAcquisition()

const base = '/YanyunTerraria/'
const workshop = 'https://steamcommunity.com/sharedfiles/filedetails/?id=3847858159'
const repository = 'https://github.com/lazydog2000/YanyunTerraria'

const navigation = [
  {
    title: ['导航', 'Navigation'],
    links: [
      ['/', '首页', 'Home'],
      ['/guide/getting-started', '快速上手', 'Getting started'],
      ['/bosses/wardens', '界碑与镇守', 'Boundary stones & wardens']
    ]
  },
  {
    title: ['物品', 'Items'],
    links: [
      ['/items/', '物品总览', 'Item index'],
      ['/items/category/weapons/', '武器', 'Weapons'],
      ['/items/category/accessories/', '配饰', 'Accessories'],
      ['/items/category/consumables/', '消耗品', 'Consumables'],
      ['/items/category/materials/', '制作材料', 'Crafting materials'],
      ['/items/category/misc/', '杂项', 'Miscellaneous']
    ]
  },
  {
    title: ['玩法与进阶', 'Gameplay & progression'],
    links: [
      ['/weapons/', '锻造与调律', 'Forging & tuning'],
      ['/weapons/schools', '武学流派', 'Martial schools'],
      ['/systems/inner-ways-and-wind-sense', '心法与听风辨位', 'Inner Ways & Wind Sense'],
      ['/systems/mystics-and-medicine', '奇术、精元与药匣', 'Mystics, Jingyuan & medicine'],
      ['/systems/accessories', '身法配饰', 'Movement accessories']
    ]
  }
] as const

function localeNavigation(english: boolean): DefaultTheme.Config {
  const prefix = english ? '/en' : ''
  const label = (zh: string, en: string) => english ? en : zh
  const sidebar = navigation.map(({ title, links }) => ({
    text: label(...title),
    items: links.map(([path, zh, en]) => ({ text: label(zh, en), link: prefix + path }))
  }))

  return {
    siteTitle: label('燕云江湖模组 Wiki', 'Yanyun Mod Wiki'),
    nav: [
      { text: label('入门', 'Guide'), link: prefix + '/guide/getting-started' },
      { text: label('物品', 'Items'), link: prefix + '/items/', activeMatch: `^${prefix}/items(?:/|$)` },
      { text: label('首领', 'Wardens'), link: prefix + '/bosses/wardens' },
      { text: label('创意工坊', 'Workshop'), link: workshop }
    ],
    sidebar,
    outline: { level: [2, 3], label: label('本页目录', 'Contents') },
    lastUpdated: { text: label('最后更新', 'Last updated') },
    darkModeSwitchLabel: label('主题外观', 'Appearance'),
    lightModeSwitchTitle: label('切换到浅色主题', 'Switch to light theme'),
    darkModeSwitchTitle: label('切换到深色主题', 'Switch to dark theme'),
    sidebarMenuLabel: label('导航', 'Navigation'),
    returnToTopLabel: label('回到顶部', 'Return to top'),
    langMenuLabel: label('切换语言', 'Change language'),
    skipToContentLabel: label('跳到正文', 'Skip to content')
  }
}

export default defineConfig({
  base,
  title: '燕云江湖模组 Wiki',
  description: '《泰拉瑞亚》tModLoader 模组「燕云江湖模组 / Yanyun Journal Mod」玩家百科',
  cleanUrls: true,
  lastUpdated: true,

  head: [['link', { rel: 'icon', type: 'image/png', href: `${base}logo.png` }]],

  markdown: {
    config(md) {
      md.renderer.rules.table_open = (tokens, index, options, env, renderer) => {
        const label = env.relativePath?.startsWith('en/') ? 'Scrollable table' : '可横向滚动的表格'
        return `<div class="yy-table-wrap" tabindex="0" role="region" aria-label="${label}">${renderer.renderToken(tokens, index, options)}`
      }
      md.renderer.rules.table_close = (tokens, index, options, _env, renderer) =>
        `${renderer.renderToken(tokens, index, options)}</div>`
    }
  },

  themeConfig: {
    logo: '/logo.png',
    docFooter: { prev: false, next: false },
    search: {
      provider: 'local',
      options: {
        miniSearch: {
          _splitIntoSections(file) {
            const match = /\/(en\/)?items\/([^/]+)\.md$/.exec(file.replace(/\\/g, '/'))
            const item = match && itemBySlug[match[2]]
            // VitePress 1.6 skips rendering virtual pages and falls back to
            // its usual splitter when the custom splitter returns undefined.
            if (!match || !item) return undefined as never

            const locale = match[1] ? 'en' : 'zh'
            return [{ anchor: 'item', titles: [item.name[locale]], text: item.effect[locale] }]
          }
        },
        locales: {
          root: {
            translations: {
              button: { buttonText: '搜索 Wiki', buttonAriaLabel: '搜索 Wiki' },
              modal: {
                noResultsText: '未找到相关内容',
                resetButtonTitle: '清除搜索条件',
                footer: { selectText: '选择', navigateText: '切换', closeText: '关闭' }
              }
            }
          }
        }
      }
    },
    socialLinks: [{ icon: 'github', link: repository }]
  },

  locales: {
    root: {
      label: '简体中文',
      lang: 'zh-CN',
      title: '燕云江湖模组 Wiki',
      description: '燕云江湖模组的物品图鉴、武学招式、界碑镇守与江湖奇术百科',
      themeConfig: localeNavigation(false)
    },
    en: {
      label: 'English',
      lang: 'en-US',
      link: '/en/',
      title: 'Yanyun Journal Mod Wiki',
      description: 'Items, martial arts, wardens and mystics in the Yanyun Journal Mod for Terraria',
      themeConfig: localeNavigation(true)
    }
  }
})
