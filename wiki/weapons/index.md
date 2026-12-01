# 武器图鉴总览、锻造与调律

<WikiInfobox
  title="江湖手札"
  subtitle="Jianghu Journal · 锻造与调律"
  icon="Skyspeak"
  :rows="[
    { label: '武器总数', value: '12 大流派 · 23 件武器' },
    { label: '升档节点', value: '入门 → 地牢 → 肉后 → 世花' },
    { label: '调律槽位', value: '困难模式 1 槽 · 世花后 2 槽' }
  ]"
/>

燕云江湖模组目前共包含 **十二个武学流派、二十三件武器**。在[武学流派目录](/weapons/schools)可按流派查找招式；全部武器均可通过 **江湖手札** 随[世界进度](/guide/getting-started#世界进度档位)逐步升档强化，并在 <VanillaLink page="困难模式" noIcon /> 后通过 **兵器调律** 铭刻定向词条。

<div class="yy-clearfix"></div>

## 江湖手札制作

<WikiRecipeTable :item-ids="['DustCodex']" />

- **图鉴与锻造**：手持江湖手札左键打开，选中背包中的武器副本即可消耗材料升档至当前世界允许的最高档位。首次学习当前档位需支付完整材料，**同档补造同系武器时材料减少**。
- **锻造工作站**：<VanillaLink page="机械Boss">机械首领</VanillaLink>前使用 <VanillaLink page="铁砧" />／<VanillaLink page="铅砧" />，机械首领起使用 <VanillaLink page="秘银砧" />／<VanillaLink page="山铜砧" />。

## 武器速查

| 流派 | 武器 | 类型或内置武学 | 制作站或主要材料 |
| --- | --- | --- | --- |
| **樽系** | <ModItem name="悬身拳法" icon="KilnKnuckles" href="/weapons/classic-schools#悬身拳法" /> | 拳套 | <VanillaLink page="铁砧" />／<VanillaLink page="铅砧" /> |
| **樽系** | <ModItem name="断水双诀" icon="CrescentPair" href="/weapons/classic-schools#断水双诀" /> | 双刀 | <VanillaLink page="铁砧" />／<VanillaLink page="铅砧" /> |
| **尘系** | <ModItem name="醉梦游春" icon="SpringUmbrella" href="/weapons/classic-schools#醉梦游春" /> | 伞 | <VanillaLink page="铁砧" />／<VanillaLink page="铅砧" /> |
| **尘系** | <ModItem name="粟子行云" icon="CloudRopeDart" href="/weapons/classic-schools#粟子行云" /> | 绳镖 | <VanillaLink page="铁砧" />／<VanillaLink page="铅砧" /> |
| **霖系** | <ModItem name="明川药典" icon="LinFan" href="/weapons/classic-schools#明川药典" /> | 扇 | <VanillaLink page="工作台" /> |
| **霖系** | <ModItem name="千香引魂蛊" icon="LinUmbrella" href="/weapons/classic-schools#千香引魂蛊" /> | 伞 | <VanillaLink page="铁砧" />／<VanillaLink page="铅砧" /> |
| **玉系** | <ModItem name="青山执笔" icon="YuFan" href="/weapons/classic-schools#青山执笔" /> | 扇 | <VanillaLink page="工作台" /> |
| **玉系** | <ModItem name="九重春色" icon="YuUmbrella" href="/weapons/classic-schools#九重春色" /> | 伞 | <VanillaLink page="铁砧" />／<VanillaLink page="铅砧" /> |
| **翊系** | <ModItem name="杏游草野" icon="YiFan" href="/weapons/classic-schools#杏游草野" /> | 扇 | <VanillaLink page="工作台" /> |
| **翊系** | <ModItem name="文动霓裳" icon="YiDrum" href="/weapons/classic-schools#文动霓裳" /> | 鼓／飘带 | <VanillaLink page="工作台" /> |
| **虹系** | <ModItem name="无名剑法" icon="HongSword" href="/weapons/classic-schools#无名剑法" /> | 剑 | <VanillaLink page="铁砧" />／<VanillaLink page="铅砧" /> |
| **虹系** | <ModItem name="无名枪法" icon="HongSpear" href="/weapons/classic-schools#无名枪法" /> | 长枪 | <VanillaLink page="铁砧" />／<VanillaLink page="铅砧" /> |
| **鸣金·影** | <ModItem name="积矩九剑" icon="YingSword" href="/weapons/paired-schools#鸣金·影" /> | 积矩九剑 | <div class="yy-ing-list"><div class="yy-ing-row"><VanillaLink page="铁锭" :count="7" /> / <VanillaLink page="铅锭" :count="7" /></div><VanillaLink page="丝绸" :count="2" /><VanillaLink page="紫晶" :count="2" /></div> |
| **鸣金·影** | <ModItem name="九曲惊神枪" icon="YingSpear" href="/weapons/paired-schools#鸣金·影" /> | 九曲惊神枪 | <div class="yy-ing-list"><div class="yy-ing-row"><VanillaLink page="铁锭" :count="8" /> / <VanillaLink page="铅锭" :count="8" /></div><VanillaLink page="丝绸" :count="2" /><VanillaLink page="紫晶" :count="2" /></div> |
| **鸣金·霆** | <ModItem name="悬锋取月枪" icon="TingSpear" href="/weapons/paired-schools#鸣金·霆" /> | 决狱悬锋枪（轻）／拨山取月枪（重） | <div class="yy-ing-list"><div class="yy-ing-row"><VanillaLink page="铁锭" :count="9" /> / <VanillaLink page="铅锭" :count="9" /></div><VanillaLink page="丝绸" :count="2" /><VanillaLink page="蓝玉" :count="2" /></div> |
| **裂石·威** | <ModItem name="嗟夫陌刀" icon="WeiGreatblade" href="/weapons/paired-schools#裂石·威" /> | 嗟夫刀法 | <div class="yy-ing-list"><div class="yy-ing-row"><VanillaLink page="铁锭" :count="10" /> / <VanillaLink page="铅锭" :count="10" /></div><VanillaLink page="丝绸" :count="2" /><VanillaLink page="黄玉" :count="2" /></div> |
| **裂石·威** | <ModItem name="八方风雷枪" icon="WeiSpear" href="/weapons/paired-schools#裂石·威" /> | 八方风雷枪 | <div class="yy-ing-list"><div class="yy-ing-row"><VanillaLink page="铁锭" :count="8" /> / <VanillaLink page="铅锭" :count="8" /></div><VanillaLink page="丝绸" :count="2" /><VanillaLink page="黄玉" :count="2" /></div> |
| **裂石·钧** | <ModItem name="斩雪横刀" icon="JunSabre" href="/weapons/paired-schools#裂石·钧" /> | 斩雪刀法 | <div class="yy-ing-list"><div class="yy-ing-row"><VanillaLink page="铁锭" :count="7" /> / <VanillaLink page="铅锭" :count="7" /></div><VanillaLink page="丝绸" :count="2" /><VanillaLink page="钻石" :count="1" /></div> |
| **裂石·钧** | <ModItem name="十方陌刀" icon="JunGreatblade" href="/weapons/paired-schools#裂石·钧" /> | 十方破阵 | <div class="yy-ing-list"><div class="yy-ing-row"><VanillaLink page="铁锭" :count="10" /> / <VanillaLink page="铅锭" :count="10" /></div><VanillaLink page="丝绸" :count="2" /><VanillaLink page="钻石" :count="1" /></div> |
| **破竹·风** | <ModItem name="泥犁双刀" icon="FengBlades" href="/weapons/paired-schools#破竹·风" /> | 泥犁三垢 | <div class="yy-ing-list"><div class="yy-ing-row"><VanillaLink page="铁锭" :count="7" /> / <VanillaLink page="铅锭" :count="7" /></div><VanillaLink page="丝绸" :count="2" /><VanillaLink page="红玉" :count="2" /></div> |
| **破竹·风** | <ModItem name="粟子游尘镖" icon="FengDart" href="/weapons/paired-schools#破竹·风" /> | 粟子游尘 | <div class="yy-ing-list"><div class="yy-ing-row"><VanillaLink page="铁锭" :count="5" /> / <VanillaLink page="铅锭" :count="5" /></div><VanillaLink page="丝绸" :count="2" /><VanillaLink page="红玉" :count="2" /></div> |
| **破竹·鸢** | <ModItem name="天志手甲" icon="YuanGauntlets" href="/weapons/paired-schools#破竹·鸢" /> | 天志垂象 | <div class="yy-ing-list"><div class="yy-ing-row"><VanillaLink page="铁锭" :count="8" /> / <VanillaLink page="铅锭" :count="8" /></div><VanillaLink page="丝绸" :count="2" /><VanillaLink page="翡翠" :count="2" /></div> |
| **破竹·鸢** | <ModItem name="千机索天镖" icon="YuanDart" href="/weapons/paired-schools#破竹·鸢" /> | 千机索天 | <div class="yy-ing-list"><div class="yy-ing-row"><VanillaLink page="铁锭" :count="5" /> / <VanillaLink page="铅锭" :count="5" /></div><VanillaLink page="丝绸" :count="2" /><VanillaLink page="翡翠" :count="2" /></div> |

## 兵器调律

在江湖手札 **「兵器」** 页选中武器即可向下滚动至 **「兵器调律」** 铭刻词条。<VanillaLink page="困难模式" noIcon /> 开放第 1 槽，击败 <VanillaLink page="世纪之花" /> 后开放第 2 槽，两槽不可铭刻相同词条。

### 调律石与调律匣配方

<WikiRecipeTable :item-ids="['PressureTuningStone', 'RecoveryTuningStone', 'EdgeTuningStone', 'FocusTuningStone', 'TidefireTuningCache']" />

| 调律石／调律匣 | 铭刻效果 |
| --- | --- |
| <ModItem name="破势调律石" icon="PressureTuningStone" bold /> | 完美卸势额外造成 **10% 真气伤害**（至少 +1） |
| <ModItem name="回元调律石" icon="RecoveryTuningStone" bold /> | 武学有效普攻额外回复 **2 精元**（每招一次） |
| <ModItem name="蓄锋调律石" icon="EdgeTuningStone" bold /> | [无名剑法](/weapons/classic-schools#无名剑法)／[无名枪法](/weapons/classic-schools#无名枪法)左键蓄力帧数缩短 **10%** |
| <ModItem name="聚气调律石" icon="FocusTuningStone" bold /> | 武器伤害增加 **5%** |
| <ModItem name="潮炉调律匣" icon="TidefireTuningCache" bold /> | 右键开匣获得上述四种调律石各一枚 |

## 九重境界

在手札「整备」页可查看角色的 **九重境界** 记录与当前世界生效重数：
- 角色从一重起步，每次突破仪式推进一重，二至九重依次对应[世界进度](/guide/getting-started#世界进度档位) **1–8 档**。
- 突破需支付对应档位的完整叠音材料；已习得的叠音图谱不折抵仪式材料。

<WikiNavbox />
