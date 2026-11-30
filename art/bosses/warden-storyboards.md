# 原创镇守像素分镜 / Original warden storyboards

| 工单 / Encounter | 原稿与分镜 / Source and storyboard | 游戏资源 / Texture prefix |
| --- | --- | --- |
| PHOB-45 断垣守·砾钺 / Shaleblade, Rampart Warden | [楔垣刃、三段红光、冲锋、烈地](rampart-warden/README.md) | `Assets/Bosses/RampartWarden` |
| PHOB-46 霜衡使·岑白 / Cenbai, Rime Arbiter | [缺月钩、两相、寒蚀、金光](rime-arbiter/README.md) | `Assets/Bosses/RimeArbiter` |

角色名称、体型、服饰、兵刃、符号与所有图格均为本项目原创。采用扩展设计的进度和玩法节奏，图集、提示分层和左右锚点按本项目[皮影·幕落](shadow-puppet/README.md)实例调整。参考了《燕云十六声》官方对慢速重刃和重量感的描述。 [官方战斗介绍](https://www.wherewindsmeetgame.com/index.html)

## 取格与锚点 / Sampling and anchors

- 原稿和游戏贴图使用同一 `96×80` 像素网格，建议初接入按 1 纹素对应 1 世界像素取样，再用客户端校准。对照图中的每个纹素以原生 1× 展示，外圈扩展区容纳会超出角色格的特效。背景为离屏绘制的地牢、荒原和雪地试色。
- `anchors.json` 中 `cell` 先列后行，从零起算。所有锚点是单格内的整数像素索引，取样时按像素中心 `(x+0.5, y+0.5)` 解释。右朝向脚下基准 `(47,64)`，左朝向 `(48,64)`。整格翻转用 `xLeft = 95 - xRight`，在同一个世界脚点绘制。脸、握点、主刃端使用本帧对应方向数据。离地姿势允许靴底上抬，身位原点保持一致。
- 角色选格与附着点从同一画格取值。刃光的 `blade` 挂在主刀端，`body` 相对身位原点，`floor-dir` 沿已同步的预警走廊。按朝向翻图、翻本地原点后把它重贴到对应锚点。圆框、裂地与寒蚀的 `world` 使用独立世界落点。世界坐标、有效宽度以及落点受地形影响时的处理由实装决定。分镜里的贴图宽度和组合位置只供构图。
- `storyboardCue` 是离屏组合示例。实际绘制数据应来自同一段权威状态，包括首领阶段、招式与段序、阶段时间、预警／生效／取消／收势、锁定方向、命中或场地标记。切段或补同步时重取状态。同一攻击的警示转入生效后改画中性刃迹或地表，取消时改画碎片。场地效果以独立状态持续，结束时清理。
- **EN.** Sample the same cell for the pose and its face, grip and tip. Mirror each anchor with the whole rectangle and keep the foot pivot fixed in world space. Attach local art through the listed cue origins. Read area cues from their committed world marks and size them to the authoritative lane or zone. The storyboard provides key poses and cue shapes. The implementation tickets define animation cadence, contact, collision and network state.

## 复核与客户端取样 / Review and client captures

- 静态复核涵盖 ORA 有序图层重合成、PNG 导出逐像素一致、硬边透明、2 像素最小边距、每帧脸／握点／主刃端和左右镜像。1× 对照检查暗地牢、亮荒原和双亮度雪地，额外灰度端对端检查不同形状。图集中的状态与方向可供后续实现使用。
- PHOB-45 接好资源后取同缩放、同招式左右两个方向，在地牢和荒原录一轮正常普攻、三段红光完整出手和至少一个独立段取消、冲锋撞墙时预警终点、烈地框内外各一例、相变和收势。
- PHOB-46 接好资源后在明暗雪地录一轮双相连卸、完整相变、角色离开后固定在原地的寒蚀区及其结束、寒蚀叠到金框时的可见度、金段生效走出与中断各一例。两票还需确认游戏缩放和光照、同一个世界脚位的左右对齐、视觉范围与服务器命中重合，以及两客户端同时观察时段序与撤销一致。
- **EN.** The provided captures are offline, at source 1×. Once wired, record both facings and the same moves with real camera zoom, terrain and lighting. Test the forge lane against terrain, the three red beats and the gold boundary. Test both rime silhouettes, the persistent frost mark and the independent gold boundary. Verify observed reach, cancellation and transitions against server state on two clients.
