# Wiki 内容与配方规范

新增或修改 Wiki 物品时，先核对发行版对应的游戏内名称、本地化、配方注册与解锁条件。模组配方以对应版本的 `AddRecipes`、配方组和条件为准，原版物品名称、图标及链接用对应的泰拉瑞亚官方 Wiki 条目核对。

## 改哪里

| 内容 | 维护位置 |
| --- | --- |
| 物品名称、分类、类型、模组图标、效果和指南链接 | [items.ts](../wiki/.vitepress/catalog/items.ts) |
| 武器和配饰配方 | [recipes-equipment.ts](../wiki/.vitepress/catalog/recipes-equipment.ts) |
| 其他物品配方 | [recipes-other.ts](../wiki/.vitepress/catalog/recipes-other.ts) |
| 掉落、首胜奖励、开匣奖励等非制作来源 | [obtaining.ts](../wiki/.vitepress/catalog/obtaining.ts) |
| 原版物品、制作站的图标映射及外部链接 | [VanillaLink.vue](../wiki/.vitepress/theme/components/VanillaLink.vue) |

## 页面怎么写

- 有配方的物品统一显示「结果／材料／制作站」表格。每件材料单独显示像素图标、可点击的正式名称和 `× 数量`。产量大于一时，结果也显示数量。解锁条件放在对应配方旁。
- 模组物品用实际 `ModItem` ID 引用，图标和名称从物品目录读取，链接指向本站对应语言的详情页。原版物品和制作站用 `VanillaLink` 打开对应语言的泰拉瑞亚 Wiki。图标暂时不可用时保留可点击的名称。
- 同一配方的必需材料分别列出。材料可替代时用 `oneOf`，界面以「或」分开各套方案。一套方案需要多件材料时，把它们放进同一组。产量、解锁条件或配方用途不同时单列配方。制作站有等价替代时填在同一个 `stations` 数组。
- 游戏的配方组允许跨材料凑足总量时，用 `mixable` 并给各选项填同一个所需总量。界面展示各材料图标，并标明「可混用」与总量。例如铁锭和铅锭可混用，总计需要 8 个时只显示一次 `× 8`。
- 掉落和首胜奖励写明来源及条件。既能合成又有其他来源时，配方表和其他来源分别展示。
- 中英文页面共用物品 ID 和配方数据。武器按伤害类型和器型组织，武学流派在同一入口平级列出。

## 调用配方表

物品详情页根据物品 ID 自动展示配方。专题需要合成路线时，用同一组件，可传入一个或多个结果物品，排列顺序由专题决定。

```md
<WikiRecipeTable :item-ids="['WindridingCharm', 'MoondragonCharm']" />
```

踏月游龙佩的「独角兽角一件或海龟壳一件」用两个单材料方案表示。类似「一件金属探测器，或五瓶药水加六块矿锭」的备选方案，在 `oneOf` 中分别传一组材料。

```ts
oneOf(
  [material('独角兽角', 'Unicorn_Horn', 1)],
  [material('海龟壳', 'Turtle_Shell', 1)]
)
```

合并前从项目根目录运行 `npm --prefix wiki run docs:build`。构建会校验物品 ID、来源是否齐全、数量和备选材料是否有效。在中英详情页核对制作站、数量、替代关系和链接，再用窄屏检查表格可横向滚动、页面内容不超出屏幕。
