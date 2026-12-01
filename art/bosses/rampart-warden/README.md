# 断垣守·砾钺 / Shaleblade, Rampart Warden

PHOB-54 为 PHOB-45 准备的原创地牢外／荒垒界碑镇守。终稿以低重心、城垛冠盔、宽肩、缺边披布和楔垣宽刃为主。胸甲的三阶城垛记号在两个阶段都保留；二相把背甲和胸甲两侧的通气铸缝打开，并稍稍撑开侧肩甲。武器的平阔刀背、阶梯缺口和银钢刃口贯穿全部姿势。

[分层 OpenRaster 原稿](rampart-warden.ora) · [24 帧 1× 地牢和荒原对照](rampart-warden-1x.png) · [原尺寸前后对照](rampart-warden-before-after.png) · [逐格锚点](anchors.json)

## 原作参考与原创边界 / References and original design

- 网易《燕云十六声》官网 [wherewindsmeetgame.com](https://www.wherewindsmeetgame.com/) 的叶万山展示，以及本地研究副本 `D:/Project/YanyunTerraria/.local/yanyun-boss-art-20261201/reference/ye-wanshan-publisher-showcase.mp4`，用于观察厚重护甲的分层和宣传展示中的整体体量。官网截图汇总见同目录 `official-boss-reference-contact-sheet.png` 第二行。
- 动作节奏参考 Cairne493 于 2024-06-22 发布的[叶万山镇守实战录像](https://www.bilibili.com/video/BV1ArgYenE4g/)。原视频 24.65–25.35 秒用于近身发力和肩先压前的冲锋感，117.90–120.10 秒用于蓄力、砸地与落势重量；原始取帧在 `ye-wanshan-action-reference/`，对应区间列于 `action-frames.json`。动作只取厚甲下的重心、加速和落地节奏，不复刻原作人物外形、装备、配色或招式。
- 用户选择的皮影图1 `D:/Project/YanyunTerraria/.local/shadow-puppet-redraw-20261201/reference/shadow-puppet-selected.png` 仅作为原大像素细节密度与分层质感参考。
- 原创建模图由内置 ImageGen 生成后，整理为全身概念 `rampart-warden-concept.png` 和双手收至腰前的绘制源 `rampart-warden-body-concept-v2.png`。`build_sprite.py` 用该源统一缩图、配色、分件，并按现有锚点绘制楔垣刃及动作姿势。识别点是城垛冠盔、三阶胸甲记号、破角绛披布和缺口楔垣刃；不逐一借用原作人物特征。

## 图集与分镜 / Atlases and storyboard

| 格区（从上到下） | 从左到右的关键画面 | 用途 |
| --- | --- | --- |
| Poses 行 0 | 一相待机、普攻拔刃、平斩生效、回位 / Idle I, plain draw, cut, settle | 普攻靠拔刃和水平位移读方向，刃迹用钢色 |
| 行 1 | 第一段预警、平扫、第二段预警、高位劈出 / Red I wind, cut, Red II wind, cut | 每段重新亮刃端尖楔，在本段生效前锁定方向 |
| 行 2 | 第三段抬刃蓄力、重斩、红段取消、收势 / Red III wind, heavy cut, red cancel, settle | 最后一次抬刃可停留更久，亮楔断裂表现撤销分支 |
| 行 3 | 冲锋蓄势、直冲、制动、冲锋取消 / Charge cue, run, skid, cancel | 空心长箭给出直线方向，奔跑切回钢色尘迹 |
| 行 4 | 烈地示警、楔刃砸地、金段取消、压低刀身收势 / Gold cue, impact, cancel, recover | 城垛形闭框标出落地范围，裂地用灰赭和浅烟色 |
| 行 5 | 压肩、通气缝张开、二相待机、气竭姿 / Brace, vents, idle II, stagger | 相变采用中性色边屑，气竭姿用低头与垂刃 |

- 原稿宽 `384 px`，共 `9` 行。上 `6` 行导出角色，下 `3` 行导出提示，各行四格。游戏贴图分别为 `src/DrunkenTwinForms/Assets/Bosses/RampartWardenPoses.png`（`384×480`）和 `RampartWardenCues.png`（`384×240`）。两张均为原生 `96×80` 单格，透明 RGBA，保留 `0/255` Alpha。提示最后一格留空。
- 166 个可编辑像素层，按格分组。24 格角色分别保留披布／背甲、靴、甲与城垛、盔、楔垣刃、手甲六层；11 格提示的深描边与色面独立。身体源图采用 Lanczos 缩到原生网格并压到 36 色，收窄过细纹理后保留盔沿、甲片、布边和刃口的层次。编辑后按整行导出，保持每格原点与透明边距。
- 深地牢靠盔顶、刀锋和护肩亮边保留体块，浅荒原靠墨色外沿和披布负形保留轮廓。尖楔、空心长箭与闭合城垛框在灰度下仍有不同形状。钢色刃迹接到刀端，已生效的烈地转为贴地赭色裂痕。
- 本轮保持 96×80 单格、1× 绘制、`anchors.json` 中 `FootOrigin`、24 组面眼／握点／刀端坐标及提示原点不变，`RampartWardenCues.png` 也未改。`RampartWardenBoss.Drawing.cs` 的命中锚点与提示采样尺寸因此仍对应原判定。

## PHOB-45 接入边界 / Implementation handoff

- **红段 / Red.** 三段分别给出预警和生效姿势，上段生效即收灯，下段预警再亮。完美卸势或其他权威事件撤掉当前段时才播放断楔。单段取消后连招是否续接，交给实装的战斗状态。三段的判定区域以服务器给出的本段挥刃轨迹为准。
- **冲锋 / Charge.** 从服务端提交的起点沿锁定方向直行，到终点或遇阻进入制动。空心箭头按实际冲锋走廊放置。撤销用拆开的钢色箭片，正常制动用尘迹。分镜按普通攻击提示展示冲锋。
- **烈地 / Scorched Ground.** 世界落点在金段预警开始时锁定。闭合城垛框映射到落地有效区，两端都是边界；生效切灰赭裂痕，撤销用断框。走出有效区的玩家避开这次砸地，离场本身不撤销招式。后续是否有持续烈地、持续多久和伤害采样由实装确定。
- **二相 / Phase II.** 压肩、开缝、站定可做三个相变检查点，交接时按新阶段清理已经作废的攻击与场地提示。只有战斗端确认气竭后才选气竭姿。阶段阈值、持续帧、伤害、首胜和复刷交给 PHOB-45。
- **EN.** Read the three red beats independently. Queue the lane guide from the committed charge origin and direction. Pin the battlement cue to the server landing mark. Use the split cue on cancellation and the neutral slash or ochre ground effect on impact. The atlas supplies artwork and anchors. PHOB-45 sets the timings, collision, terrain handling and encounter rules.

[两场镇守共用的导出、镜像和客户端取样说明](../warden-storyboards.md)

## PHOB-45 实装补图 / In-game additions

- 地图头像取一相待机格的城垛盔独立图层，保留原像素并导出为 32×32 的 `src/DrunkenTwinForms/Content/NPCs/Bosses/RampartWardenBoss_Head_Boss.png`。可编辑角色源图为上方的 `rampart-warden.ora`。
- 垒铸玄铁采用两层透明像素原稿 [rampart-forged-iron.ora](rampart-forged-iron.ora)。合成图对应 22×20 的 `src/DrunkenTwinForms/Content/Items/RampartForgedIron.png`。
- 实装以 1× 绘制角色，脚位、面眼、握点及楔垣刃端按同格足点翻转。红段取消后保留后续段，冲锋走廊在预警时锁定，烈地只结算一次落击。开甲换相从 55% 气血触发。
- The map icon uses the helm layer from the original idle frame. Rampart-Forged Iron has a two-layer editable OpenRaster source. The fight uses the original frames at native size and mirrors each anchor around the same foot pivot.

## 生成

在项目根目录运行 `python -B art/bosses/rampart-warden/build_sprite.py`（需 Pillow）可从双手空握源图重建角色图集、32×32 头像、OpenRaster 和 1×对照。该生成器只写本 Boss 的美术目录及所属贴图；`anchors.json`、提示图、战斗判定和共享文件均不在输出范围内。
