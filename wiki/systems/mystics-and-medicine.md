# 战斗奇术、探索奇术、精元与江湖药匣

## 战斗奇术

<WikiInfobox
  title="战斗奇术卷轴"
  subtitle="Combat Mystics"
  icon="CombatMysticScroll"
  :rows="[
    { label: '快捷键', value: '<code>U</code> 施展 · <code>I</code> 切槽 · <code>Shift+I</code> 换术' },
    { label: '槽位数量', value: '初始 1 槽 · 血肉墙后 2 槽' },
    { label: '精炼规则', value: '首读领悟一重 · 达进度再读同名卷轴升二重' }
  ]"
/>

把奇术卷轴放入快捷栏选中并左键使用即可领悟一重；达到二重对应世界进度后，再读一本同名卷轴升至二重。初始开放 **1 槽**，击败 <VanillaLink page="血肉墙" /> 后开放 **第 2 槽**。

<div class="yy-clearfix"></div>

### 六大战斗奇术与配方

| 结果 | 一重／二重进度与效果 |
| --- | --- |
| <ModItem name="金蟾腾跃卷轴" icon="CombatMysticScroll" bold /><br>`25 精元` | 邪恶首领／<VanillaLink page="骷髅王" /><br>跃起下砸破势；二重扩大范围，真气伤害 **26 → 34** |
| <ModItem name="凌虚一指卷轴" icon="CombatMysticScroll" bold /><br>`25 精元` | <VanillaLink page="骷髅王" />／<VanillaLink page="血肉墙" /><br>闪至背后穿甲破势；二重穿甲 **28 → 42**、真气 **20 → 27** |
| <ModItem name="神龙吐火卷轴" icon="CombatMysticScroll" bold /><br>`30 精元` | <VanillaLink page="骷髅王" />／<VanillaLink page="血肉墙" /><br>喷火灼烧并挂 4 秒酒火；二重延伸距离，酒火延至 **5 秒** |
| <ModItem name="太白醉月卷轴" icon="CombatMysticScroll" bold /><br>`25 精元` | 机械一王／机械三王<br>三段连击（微醺增伤）并引爆酒火；二重加 **第四段** 并强化爆燃 |
| <ModItem name="狮吼正声卷轴" icon="CombatMysticScroll" bold /><br>`35 精元` | <VanillaLink page="世纪之花" />／<VanillaLink page="石巨人" /><br>落钟击退并减伤 40%（2 秒）；二重减伤 **50%**（2.5 秒） |
| <ModItem name="无相金身卷轴" icon="CombatMysticScroll" bold /><br>`40 精元` | <VanillaLink page="世纪之花" />／<VanillaLink page="石巨人" /><br>吸收 80 点伤害并防击退（2.5 秒）；二重 **120 点**（3 秒） |

<WikiRecipeTable :item-ids="['ToadLeapScroll', 'VoidFingerScroll', 'WineFlameScroll', 'DrunkenMoonScroll', 'LionRoarScroll', 'GoldenBodyScroll']" />

---

## 探索奇术

按住 **L** 打开轮盘（上方 **听风辨位**、右下 **摄星拿月**、左下 **太极**）选中后，将鼠标移至目标并点按 **K** 施展。

| 结果 | 可用条件 | 消耗与用法 |
| --- | --- | --- |
| <ModItem name="听风辨位" icon="WindSenseWhistle" href="/systems/inner-ways-and-wind-sense#听风辨位" /> | 新旧角色自带 | 无精元消耗，与按 **G** 共用冷却 |
| <ModItem name="摄星拿月秘笈" icon="StarGraspManual" bold /> | 击败 <VanillaLink page="骷髅王" /> 后 | 10 精元／2 秒：24 格内摄取物品、拨动 <VanillaLink page="开关" />／<VanillaLink page="控制杆" /> 或破除 <VanillaLink page="花岗岩巨人" /> 防御 |
| <ModItem name="太极秘笈" icon="TaijiManual" bold /> | 击败邪恶首领后 | 12 精元／3 秒：6 格内推开轻敌／弹回骨头标枪；脱战 12 格内震树或惊动 <VanillaLink page="金鱼" />、<VanillaLink page="鳉鱼" /> |

<WikiRecipeTable :item-ids="['StarGraspManual', 'TaijiManual']" />

---

## 精元与永久丹药

新角色初始 **100 精元**。武学有效普攻 **+4**（铭刻[回元调律](/weapons/#兵器调律)再 +2），完美卸势 **+20**（服凝神灵露后 **+25**），处决皮影 **+35**，药匣实际补血 **+8**。

| 丹药 | 效果（每角色限服一次） |
| --- | --- |
| <ModItem name="聚元青露" icon="JuyuanDraught" bold /> | 邪恶首领后可用：精元上限提升至 **120** |
| <ModItem name="凝神灵露" icon="NingshenDraught" bold /> | <VanillaLink page="困难模式" noIcon />且已服聚元青露：上限升至 **140**，完美卸势回复 +25% |

<WikiRecipeTable :item-ids="['JuyuanDraught', 'NingshenDraught']" />

---

## 江湖药匣

同一角色共用 **30 秒** 药匣冷却（与原版 <VanillaLink page="耐药性" /> 独立计时）。脱战后手持药匣在点亮[界碑](/bosses/wardens#界碑系统)调息即可补满次数。

| 药匣 | 满匣次数与单次效果 |
| --- | --- |
| <ModItem name="粗陶药匣" icon="ClayMedicineBox" bold /> | 3 次 · 每次回 **45** 生命 |
| <ModItem name="灵露药匣" icon="DewMedicineBox" bold /> | 4 次 · 每次回 **75** 生命 |
| <ModItem name="丹霞药匣" icon="DanxiaMedicineBox" bold /> | 5 次 · 每次回 **110** 生命，清除 <VanillaLink page="流血" /> 与 <VanillaLink page="着火了！" /> |
| <ModItem name="碧落药匣" icon="BiluoMedicineBox" bold /> | 6 次 · 每次回 **150** 生命，3 秒内减伤 **15%** |
| <ModItem name="乾坤金匣" icon="GoldenMedicineBox" bold /> | 7 次 · 每次回 **200** 生命，额外回 **25 精元** |

<WikiRecipeTable :item-ids="['ClayMedicineBox', 'DewMedicineBox', 'DanxiaMedicineBox', 'BiluoMedicineBox', 'GoldenMedicineBox']" />

<WikiNavbox />
