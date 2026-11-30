# 霜衡使·岑白 / Cenbai, Rime Arbiter

PHOB-54 为 PHOB-46 准备的原创雪原／暗夜界碑镇守。帷相是兜帽、小披肩和双尾垂披的窄剪影。霰相翻出冰冠和三片朝后挑起的冰翼，保留胸口双折角和缺月钩。钩刃的长杆、断月刃口和尾钩在两相都能辨认。

[分层 OpenRaster 原稿](rime-arbiter.ora) · [1× 深浅雪原对照](rime-arbiter-1x.png) · [逐格锚点](anchors.json)

PHOB-46 实装沿用双相图集。帷相首领头像从角色图集第一格的 `(37, 8)` 裁出 `30×30`，包内路径为 `Assets/Bosses/RimeArbiterHead.png`。霜绫残片的 [24×24 分层源图](rimewoven-remnant.ora) 有深色外缘、冷蓝织面、霜晶与金线四层，合成图为 `Content/Items/RimewovenRemnant.png`。

## 图集与分镜 / Atlases and storyboard

| 格区（从上到下） | 从左到右的关键画面 | 用途 |
| --- | --- | --- |
| Poses 行 0 | 帷相站姿、提钩、普通回钩、回位 / Veil idle, draw, hook, settle | 中性青灰刃迹，收尾放低长杆 |
| 行 1 | 帷相低段红光、生效、高段红光、生效 / Veil red I cue and hit, red II cue and hit | 低钩先到，高钩越顶，独立亮起尖钩 |
| 行 2 | 霰相低段红光、生效、高段红光、生效 / Rime red I cue and hit, red II cue and hit | 轮廓保留两段低高变化，三翼持续可见 |
| 行 3 | 寒蚀结霜、生效铺开、持续、散尽 / Frost seed, spread, hold, clear | 地面开放青灰霜边画在独立世界落点 |
| 行 4 | 披肩内收、缩茧、抬身展翼、霰相站姿 / Fold, cocoon, open, rime idle | 窄到宽、低到高，移相用中性色，脚点变化只作表现 |
| 行 5 | 金光收钩、扫地生效、断框、回位 / Gold wind, impact, cancel, recover | 闭合梭眼标范围，生效为中性冰刺 |
| 行 6 | 帷相红断、霰相红断、红段收势、气竭姿 / Veil red cancel, rime red cancel, recover, stagger | 两相各有撤销形体，气竭时钩刃下垂 |

- 原稿宽 `384 px`，共 `10` 行。上 `7` 行导出角色，下 `3` 行导出提示，各行四格。游戏贴图分别为 `src/DrunkenTwinForms/Assets/Bosses/RimeArbiterPoses.png`（`384×560`）和 `RimeArbiterCues.png`（`384×240`）。两张均为原生 `96×80` 单格，透明 RGBA，保留 `0/255` Alpha。提示最后一格留空。
- 190 个可编辑像素层，按格分组。角色保留披帛、靴、衣甲与双折角、兜帽／冰冠、缺月钩、袖与手六层。提示的深描边与色面独立。修改姿势后保持按整行导出并更新该格面眼、握点、主钩刃端。尾钩用于辨识兵器，如下游要让尾钩命中，需要为对应正式帧补端点和轨迹。
- 深雪底先看到冰冠、袖口和亮钩。浅雪底保留冰翼间的深色空隙、肩线和断月内孔。去色后仍可用尖钩识别红段、闭合梭眼识别金段、锯齿开口识别寒蚀边界。三者可在不同空间位置共存，脚边寒蚀仍需留出金光框的深描边。

## PHOB-46 接入边界 / Implementation handoff

- **红段 / Red.** 帷、霰两相各有低钩和高钩，按本段锁定方向绘制刃尖提示。生效切钢青刃迹，权威取消切该相断钩。分镜只记录每相两段的低高节奏，卸势窗、续段、伤害与朝向锁定时刻交实装。
- **移相 / Aspect change.** 收披、缩茧、展翼、落脚为外形关键格。移相表现本身没有伤害区，是否暂停战斗和如何处理未结束场地效果由权威状态同步。开展下一段前要清掉已退出阶段的攻击预警。
- **寒蚀 / Local frost.** 先在服务器确定的地面位置结霜，随后以同一固定世界落点显示活动霜边。首领离开该处后边界仍留在原地，持留长度和位置跟随实际生效区。进入、离开及驱散以实装状态为准，取消／到期切散霜。深色描边与冷色开口边沿不使用红、金专用形状。
- **金段 / Gold.** 独立闭合梭眼圈定这次扫地的受击区，玩家可向外移动。生效切中性冰刺，取消切开口断框。金段和局部寒蚀可有各自的世界落点，单独清理，持续及叠加依据战斗状态。
- **EN.** Use one blade cue per committed red beat. The veil folds into a narrow cocoon before the rime crown and three vanes open. Seed, active frost edge and fade stay at the committed world mark. The gold eye marks a separate directional-evade encounter beat and breaks only on cancellation. PHOB-46 owns timings, collision, the rules for remaining in the frost patch and phase sync.

[两场镇守共用的导出、镜像和客户端取样说明](../warden-storyboards.md)
