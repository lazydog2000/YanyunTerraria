# 心法与听风辨位

<WikiInfobox
  title="心法与听风辨位"
  subtitle="Inner Ways & Wind Sense"
  icon="YishuiGe"
  :rows="[
    { label: '心法数量', value: '13 本（最高 4 槽 · 6 重突破）' },
    { label: '突破消耗', value: '武学心得 × 2 + 阶段矿锭／魂魄' },
    { label: '听风快捷键', value: '<code>G</code>（默认）' },
    { label: '听风境界', value: '四重（初始一重 + 3 枚玉哨）' }
  ]"
/>

## 心法系统

模组共包含 **十三本心法**，拥有独立的心法装配栏与六重材料突破机制。在 <VanillaLink page="书架" /> 使用 <VanillaLink page="书" /> 与对应材料制作秘笈（部分由镇守首胜掉落），手持使用领悟零重后即可在[江湖手札](/weapons/#江湖手札制作)「整备」页装配与突破。

<div class="yy-clearfix"></div>

### 槽位与重数上限

| 本世界进度 | 可用槽位 | 可用重数上限 |
| --- | ---: | ---: |
| 初始 | 2 | 1 |
| <VanillaLink page="世界吞噬怪" /> 或 <VanillaLink page="克苏鲁之脑" /> | 2 | 2 |
| <VanillaLink page="骷髅王" /> | 3 | 3 |
| <VanillaLink page="困难模式" noIcon />至首台 <VanillaLink page="机械Boss">机械首领</VanillaLink> | 3 | 4 |
| 三台 <VanillaLink page="机械Boss">机械首领</VanillaLink>至 <VanillaLink page="世纪之花" /> | 4 | 5 |
| <VanillaLink page="石巨人" /> 及之后 | 4 | 6 |

### 心法突破材料

每次突破需消耗 <ModItem name="武学心得" icon="InnerWayNotes" :count="2" />（可用幕落心得抵扣）及下表对应重数的额外材料（同组替代材料可混用）：

| 突破目标 | 额外材料 |
| --- | --- |
| **一重** | <div class="yy-ing-row"><VanillaLink page="魔矿锭" :count="3" /> / <VanillaLink page="猩红矿锭" :count="3" /></div> |
| **二重** | <div class="yy-ing-row"><VanillaLink page="骨头" :count="5" /> / <VanillaLink page="蜂蜡" :count="5" /></div> |
| **三重** | <div class="yy-ing-row"><VanillaLink page="钴锭" :count="4" /> / <VanillaLink page="钯金锭" :count="4" /></div> |
| **四重** | <div class="yy-ing-row"><VanillaLink page="神圣锭" :count="4" /> / <VanillaLink page="力量之魂" :count="4" /> / <VanillaLink page="视域之魂" :count="4" /> / <VanillaLink page="恐惧之魂" :count="4" /></div> |
| **五重** | <div class="yy-ing-row"><VanillaLink page="叶绿锭" :count="4" /> / <VanillaLink page="灵气" :count="4" /></div> |
| **六重** | <div class="yy-ing-row"><VanillaLink page="甲虫外壳" :count="3" /> / <VanillaLink page="月亮碎片" label="任一天界柱碎片" :count="3" /></div> |

### 十三本心法效果一览

| 心法 | 获取来源 | 装配效果 |
| --- | --- | --- |
| <ModItem name="一醉千秋" icon="YizuiQianqiu" bold /> | <VanillaLink page="书架" /> | 提高 **[樽系](/weapons/classic-schools#樽系-近战连击与饮酒强化)** 武器伤害；饮酒强化期间额外提高 |
| <ModItem name="无名心法" icon="WumingXinfa" bold /> | <VanillaLink page="书架" /> | 提高 **[虹系](/weapons/classic-schools#虹系-蓄力剑气与流云枪势)** 武器伤害；无名真气盾存续时额外提高 |
| <ModItem name="花上月令" icon="HuashangYueling" bold /> | <VanillaLink page="书架" /> | 提高 **[玉系](/weapons/classic-schools#玉系-滞骨浮空与繁花弹幕)** 武器伤害；[九重春色](/weapons/classic-schools#九重春色)挂伞期间额外提高 |
| <ModItem name="千营一呼" icon="QianyingYihu" bold /> | <VanillaLink page="书架" /> | 提高 **[尘系](/weapons/classic-schools#尘系-伞镖共鸣与聚怪)** 武器（醉梦游春、粟子行云）的击退 |
| <ModItem name="君臣药" icon="JunchenYao" bold /> | <VanillaLink page="书架" /> | 持 **[霖系](/weapons/classic-schools#霖系-团队治疗与护体)** 武器（明川药典、千香引魂蛊）时提高生命恢复速度 |
| <ModItem name="相和歌" icon="XiangheGe" bold /> | <VanillaLink page="书架" /> | 提高 **[翊系](/weapons/classic-schools#翊系-团队增益与御风飞鼓)** 武器（杏游草野、文动霓裳）的暴击率 |
| <ModItem name="长生无相" icon="ChangshengWuxiang" bold /> | [皮影·幕落](/bosses/wardens#_1-皮影·幕落-森林)首胜 | 完美卸势后 4 秒内的下一次有效命中增伤 |
| <ModItem name="明晦同尘" icon="MinghuiTongchen" bold /> | [断垣守·砾钺](/bosses/wardens#_2-断垣守·砾钺-地牢外-沙质荒原)首胜 | 对剩余生命不超过四分之一的敌人造成额外伤害 |
| <ModItem name="易水歌" icon="YishuiGe" bold /> | [霜衡使·岑白](/bosses/wardens#_3-霜衡使·岑白-雪原-夜间森林)首胜 | 有效命中或治疗叠层（最多 4 层），短时间提高伤害与药水／直接治疗恢复量 |
| <ModItem name="四时无常" icon="SishiWuchang" bold /> | [霜衡使·岑白](/bosses/wardens#_3-霜衡使·岑白-雪原-夜间森林)首胜 | 切换不同武器，轮流获得移速、伤害、暴击与减伤增益 |
| <ModItem name="归燕经" icon="GuiyanJing" bold /> | [碎砾巡使](/bosses/wardens#_4-碎砾巡使-沙漠-神庙外)首胜 | 击中气竭的镇守可短间隔回血，完成处决额外回血 |
| <ModItem name="征人归" icon="ZhengrenGui" bold /> | <VanillaLink page="书架" /> | 交战中每秒未受击叠一层增伤（最多 3 层），受击清空 |
| <ModItem name="怒斩马" icon="NuzhanMa" bold /> | <VanillaLink page="书架" /> | 交战时周期回复[精元](/systems/mystics-and-medicine#精元与永久丹药)，成功施放已接入的[战斗奇术](/systems/mystics-and-medicine#战斗奇术)返还部分消耗 |

---

## 听风辨位

默认点按 **G** 发出听风脉冲。

### 四重境界与效果

| 境界 | 时长／冷却 | 效果说明 |
| --- | --- | --- |
| **一重 · 寻风问路** | 4 秒／18 秒 | 初始自带。淡金风丝指向最近未点亮的[界碑](/bosses/wardens#界碑系统)；约 14 格暗处敌怪闪过淡红波纹；参战时显示燕云首领真气条。 |
| **二重 · 察微知险** | 5 秒／15 秒 | 短暂获得原版 <VanillaLink page="危险感" /> 与 <VanillaLink page="狩猎" /> 标记。28 格声波命中后 8 秒内卸势／奇术破势额外扣除 **10% 真气**。 |
| **三重 · 寻脉辨珍** | 6 秒／12 秒 | 35 格声波；金青风丝指向最多两处 <VanillaLink page="宝箱" />、<VanillaLink page="生命水晶" /> 或稀矿；朱红眼形标出 **皮影真身**、隐身敌人并可破除[碎砾巡使](/bosses/wardens#_4-碎砾巡使-沙漠-神庙外)沙幕。 |
| **四重 · 天听洞明** | 8 秒／10 秒 | 启用原版 <VanillaLink page="洞穴探险" />、危险感与狩猎标记；首领与精英出现 **6 秒朱红缺口纹**（队友可见），破势加成取最高 20%，皮影处决伤害提高 15%。 |

### 玉哨晋阶配方

<WikiRecipeTable :item-ids="['WindSenseWhistle', 'WindSenseVeinWhistle', 'WindSenseClarityWhistle']" />

<WikiNavbox />
