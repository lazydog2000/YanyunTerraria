# 安装、键位与基础规则

<WikiInfobox
  title="燕云江湖模组"
  subtitle="Yanyun Journal Mod · v0.14.2"
  :rows="[
    { label: '内部标识', value: '<code>DrunkenTwinForms</code>' },
    { label: '游戏基线', value: 'Terraria 1.4.4.9 / tModLoader 2026.10.3.1' },
    { label: '作者', slot: 'author' },
    { label: '内容规模', value: '12 大流派 · 23 件武器 · 5 大镇守' },
    { label: '支持语言', value: '简体中文 / English' }
  ]"
>
  <template #author><WikiAuthor /></template>
</WikiInfobox>

欢迎来到 **燕云江湖模组 / Yanyun Journal Mod（v0.14.2）**。本页涵盖模组安装、默认操作键位、世界进度档位与通用战斗规则。

<div class="yy-clearfix"></div>

## 安装与启用

### 方式一：Steam 创意工坊（推荐）
前往 [Steam 创意工坊页面](https://steamcommunity.com/sharedfiles/filedetails/?id=3847858159) 点击 **订阅**，在 tModLoader 主菜单进入「创意工坊 → 管理模组」，启用 **燕云江湖模组 / Yanyun Journal Mod** 并重新加载即可。

### 方式二：手动安装 `.tmod`
1. 打开 tModLoader，进入「创意工坊 → 管理模组 → 打开模组文件夹」。
2. 将发布的 `DrunkenTwinForms.tmod` 放入该文件夹。
3. 返回管理模组界面，启用 **燕云江湖模组 / Yanyun Journal Mod** 并重新加载。

::: tip 联机提示
多人游玩时，服主与所有加入的玩家必须使用同一模组版本。
:::

## 默认操作键位

所有模组按键均可在 **「设置 → 控制 → 模组控制」** 中自由重绑。

| 默认按键 | 功能说明 |
| --- | --- |
| **鼠标左键** | 当前武器普通攻击（[无名剑法](/weapons/classic-schools#无名剑法)／[无名枪法](/weapons/classic-schools#无名枪法)按住左键蓄力） |
| **X** | 当前武器 **武学技** |
| **C** | 当前武器 **特殊技**（[樽系](/weapons/classic-schools#樽系-近战连击与饮酒强化)自动喝酒，[无名剑法](/weapons/classic-schools#无名剑法)自动短蓄发剑气） |
| **V** | **卸势**：短暂格挡，减轻下一次来自环境或敌怪的受击；面对[镇守](/bosses/wardens)红针／红钩提示可完美卸势 |
| **鼠标右键** | 武器派生／切架：[青山执笔](/weapons/classic-schools#青山执笔)追击浮空或滞骨目标；[杏游草野](/weapons/classic-schools#杏游草野)、[文动霓裳](/weapons/classic-schools#文动霓裳)使用派生技；[悬锋取月枪](/weapons/paired-schools#鸣金·霆)切换轻重架 |
| **G** | 施展 **[听风辨位](/systems/inner-ways-and-wind-sense#听风辨位)** 脉冲 |
| **U** | 施展当前槽位的 **[战斗奇术](/systems/mystics-and-medicine#战斗奇术)** |
| **I** | 切换 **[战斗奇术](/systems/mystics-and-medicine#战斗奇术)** 槽位（靠近点亮[界碑](/bosses/wardens#界碑系统)时 **Shift + I** 更换当前槽奇术） |
| **按住 L** | 打开 **[探索奇术](/systems/mystics-and-medicine#探索奇术)轮盘**（上方听风辨位、右下摄星拿月、左下太极） |
| **K** | 施展当前选中的 **[探索奇术](/systems/mystics-and-medicine#探索奇术)** |
| **Z** | 施展 **燕朝梁** 空中闪避（需装备[燕行坠](/systems/accessories#_2-燕行坠)或更高阶佩饰） |
| **F6** | 仅限单人世界：在脚边生成全套 23 件武器、1 本[江湖手札](/weapons/#江湖手札制作)与 1 个[千斤坠挂坠](/systems/accessories#_1-千斤坠挂坠)（共 25 件）用于快速体验 |

::: info 左侧 HUD 与预输入
- 屏幕左侧会显示当前武器的 **X、C、V** 招式提示与剩余冷却时间，以及当前 **[精元](/systems/mystics-and-medicine#精元与永久丹药)** 数值。
- **普攻预输入**：可在技能收招的最后 12 帧点按一次左键，收招结束后立即按点按方向接出普攻（换武器会取消预输入；无名剑／枪仍需按住左键蓄力）。
- 武器普攻可打破原版可斩断的 <VanillaLink page="罐子">陶罐</VanillaLink>、<VanillaLink page="藤蔓">藤条</VanillaLink> 和地表植物。
:::

## 世界进度档位

模组内的武器锻造、[心法突破](/systems/inner-ways-and-wind-sense#心法系统)、[九重境界](/weapons/#九重境界)与[兵器调律](/weapons/#兵器调律)均与泰拉瑞亚的世界 Boss 进度挂钩，共分为 **0–8 档**：

| 档位 | 名称 | 解锁条件 | 主要解锁内容 |
| --- | --- | --- | --- |
| 0 档 | 入门 | 初始状态 | 合成[江湖手札](/weapons/#江湖手札制作)与基础武器、一重[听风](/systems/inner-ways-and-wind-sense#听风辨位)、2 个[心法](/systems/inner-ways-and-wind-sense#心法系统)槽（上限 1 重） |
| 1 档 | 邪恶首领 | 击败 <VanillaLink page="世界吞噬怪" /> 或 <VanillaLink page="克苏鲁之脑" /> | 二重听风（察微）、2 重心法上限、[聚元青露](/systems/mystics-and-medicine#精元与永久丹药)、[太极](/systems/mystics-and-medicine#探索奇术)、[金蟾腾跃](/systems/mystics-and-medicine#六大战斗奇术与配方) |
| 2 档 | **地牢档** | 击败 <VanillaLink page="骷髅王" /> | 武器地牢档强化、3 个心法槽（上限 3 重）、挑战 **[断垣守·砾钺](/bosses/wardens#_2-断垣守·砾钺-地牢外-沙质荒原)**、[摄星拿月](/systems/mystics-and-medicine#探索奇术) |
| 3 档 | **肉后档** | 击败 <VanillaLink page="血肉墙" />（进入 <VanillaLink page="困难模式" />） | 第 1 条[兵器调律](/weapons/#兵器调律)槽、第 2 个[战斗奇术](/systems/mystics-and-medicine#战斗奇术)槽、[凝神灵露](/systems/mystics-and-medicine#精元与永久丹药)、三重听风（寻脉） |
| 4 档 | 机械一王 | 击败任意 <VanillaLink page="机械Boss">机械首领</VanillaLink> | <VanillaLink page="秘银砧" />／<VanillaLink page="山铜砧" /> 锻造、挑战 **[霜衡使·岑白](/bosses/wardens#_3-霜衡使·岑白-雪原-夜间森林)**、[太白醉月](/systems/mystics-and-medicine#六大战斗奇术与配方) |
| 5 档 | 机械三王 | 击败全部三台 <VanillaLink page="机械Boss">机械首领</VanillaLink> | 4 个心法槽（上限 5 重） |
| 6 档 | **世花档** | 击败 <VanillaLink page="世纪之花" /> | 武器世花档终极强化、第 2 条[兵器调律](/weapons/#兵器调律)槽、四重听风（洞明）、挑战 **[碎砾巡使](/bosses/wardens#_4-碎砾巡使-沙漠-神庙外)** |
| 7 档 | 石巨人 | 击败 <VanillaLink page="石巨人" /> | 心法突破上限升至 6 重、[狮吼正声](/systems/mystics-and-medicine#六大战斗奇术与配方)／[无相金身](/systems/mystics-and-medicine#六大战斗奇术与配方)二重 |
| 8 档 | 月亮领主 | 击败 <VanillaLink page="月亮领主" /> | 挑战 **[断潮舵匠](/bosses/wardens#_5-断潮舵匠-海滩)**、[潮炉调律匣](/weapons/#兵器调律)、[乾坤金匣](/systems/mystics-and-medicine#江湖药匣) |

::: warning 跨世界兼容规则
角色带着高阶武器、心法、听风或奇术进入进度较低的世界时，超出当前世界允许上限的档位、槽位和重数会**暂时停用或降档生效**；回到高进度世界后自动完整恢复，个人养成记录不会丢失。
:::

## 共用作战规则

- **组队判定**：治疗、护盾与增益效果仅作用于自己和**加入同一颜色队伍**的存活队友。
- **樽系接酒窗口**：[悬身拳法](/weapons/classic-schools#悬身拳法)肩撞或[断水双诀](/weapons/classic-schools#断水双诀)上挑／落斩命中后，约 **3.8 秒** 内按 C 可发动强化技；窗口期间可切换另一件樽系武器接 C。蛇印由每位玩家独立持有。
- **真伞部署位**：[醉梦游春](/weapons/classic-schools#醉梦游春)、[千香引魂蛊](/weapons/classic-schools#千香引魂蛊)和[九重春色](/weapons/classic-schools#九重春色)共用每位玩家的 **1 个真伞部署位**。部署新伞会替换旧伞；已部署的伞在切手其他武器后仍可继续运作。
- **易伤联动**：普通「滞骨」与「浮空」使弹道伤害提高 **15%**，「连中」使弹道伤害提高 **20%**（原版 <VanillaLink page="弓" />、<VanillaLink page="枪" /> 与魔法飞弹同样受益）；世花档「滞骨」使各类伤害提高 **15%**。同一击只取最高适用易伤，不重复叠乘。

<WikiNavbox />
