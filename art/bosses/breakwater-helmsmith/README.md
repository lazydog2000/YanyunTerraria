# 断潮舵匠 / Breakwater Helmsmith

PHOB-55 · PHOB-50 美术交接。雪松木舷、双青铜桨轮、前置伸缩叉凿与短舵组成一辆舷车。合炉时舵匠坐低贴舷，开炉时罩壳掀起、炉心透亮，舵匠站起抵舵。整套角色与机械为原创设计，没有照搬原作角色或机关造型。简中和英文名称为工作名。

PHOB-55 art handoff to PHOB-50. The cedar-hull carriage uses twin bronze paddle cages, a retractable forked chisel ram and a short tiller. The helmsmith sits low in the sealed phase; the hood opens and exposes a lit furnace as the helmsmith rises to brace. The character and machine are original designs, not traced from the source game. Both names are working names.

## 原作取样与转译 / Source sampling and translation

- 官方文章：[煞云录丨29岁，在机关单位做工程师](https://www.yysls.cn/news/official/20240619/37780_1161869.html)，燕云十六声官网，2024-06-19。文章将容鸢设定为墨门遗孤、机关术匠人和战船建造者，并把五牙大舰作为战斗环境。本设计只取“木质舰身与精巧铜机件”“驾驶者随机关动作变姿”“机关开启后露出内部炉火”作为结构线索，另做雪松舷车、双桨轮和舵匠。
- 实机片段：[BV1gKrNY6Ecv](https://www.bilibili.com/video/BV1gKrNY6Ecv/)，作者小竹QAQ，标题《【燕云十六声】鬼神愁难度容鸢！无伤击破！》，发布于2025-01-05，时长162秒。取样8.65–9.45秒的入场/准备镜头与93.10–96.00秒的火势和动作变化；视频元数据没有标明游戏版本，因此不推定具体补丁。此片段只用于理解动作和火势节奏，不临摹角色或招式画面。
- Source gameplay clip: [BV1gKrNY6Ecv](https://www.bilibili.com/video/BV1gKrNY6Ecv/), by 小竹QAQ, titled “【燕云十六声】鬼神愁难度容鸢！无伤击破！”, published 2025-01-05, 162 seconds. Sampled 8.65–9.45s for the entrance/setup beat and 93.10–96.00s for changes in flame and motion. The metadata does not identify a game version, so no patch is inferred. The clip informs movement and flame rhythm only; no character or attack frame is traced.

`BreakwaterOriginalConcept.png` 是本项目新生成的 2172×724 透明两态母图。先在原大检查合炉/开炉剪影，再缩放到 144×112 格、限制为硬边透明并量化色簇。以同一对母型派生全部动画状态，逐格重绘伸缩叉凿，使回拉、前冲和回收状态有可见的长度差。

## 文件 / Files

| 可编辑原图 / Editable source | 游戏贴图 / Game texture | 原生格 / Cell | 排列 / Grid |
| --- | --- | --- | --- |
| `BreakwaterOriginalConcept.png`，合炉与开炉透明母图 / Sealed and open transparent concept | — | 2172×724 | 两态并排 / Two side views |
| `poses.ora`，按状态逐格分层 / Editable pose layers | `src/DrunkenTwinForms/Assets/Bosses/breakwater-helmsmith/BreakwaterPoses.png` | 144×112 | 4×3，576×336 |
| `cues.ora`，按动作分组、逐格可编辑 / Editable cue frames grouped by beat | `src/DrunkenTwinForms/Assets/Bosses/breakwater-helmsmith/BreakwaterCues.png` | 128×80 | 4×3，512×240 |
| `head.ora`，舵匠头像 / Helmsmith portrait | `src/DrunkenTwinForms/Assets/Bosses/breakwater-helmsmith/BreakwaterHead.png` | 28×26 | 单格 / Single cell |

`render_assets.py` 可从透明母图重建游戏图集和 `.ora` 分层原图。每个画格独立可见，分镜将两态母图和 1× 成品放在一起，并以暗、亮、灰底检查轮廓、接地和锚点。[BreakwaterStoryboard.png](BreakwaterStoryboard.png)

## 画格与端点 / Cells and anchors

表内 `P[r,c]` 与 `C[r,c]` 从零起算，先行后列。车体对齐双桨轮轴线中点的地面像素 **(65,89)**。朝左以 `x′ = 格宽 − 1 − x` 同时翻转本体、原点、凿锤和手。使用 SpriteBatch 时对索引加 `0.5` 取像素中心。地面火线和安全括号保持世界地板轴向。叉凿口坐标落在两齿间；舵端坐标落在驾驶者握点。

Indices are zero-based `[row,column]`. Align the midpoint of the twin paddle-wheel axles at **(65,89)**. Mirror sprite, origin, ram and hand together with `x′ = width − 1 − x`. For SpriteBatch, convert indices to pixel centers with `+0.5`. Floor cues stay aligned to world geometry. The ram anchor sits between the tines. The tiller anchor is centered on the helmsmith’s grip.

| 行 / Row | 左至右姿势 / Poses from left to right | 叉凿口 / Fork mouth | 握舵点 / Tiller hand |
| --- | --- | --- | --- |
| P0 · 合炉 / Sealed | 巡行、回拉、前冲、回收 / Patrol, cock, thrust, retract | `(138,63) (130,63) (141,63) (134,63)` | `(64,47)` 全行 / whole row |
| P1 · 开炉 / Open | 掀罩、抵舵、热态前冲、泄压 / Open, brace, hot thrust, vent | `(132,63) (137,63) (141,58) (132,63)` | `(66,44)` 全行 / whole row |
| P2 · 支线 / Branches | 刹车、打断、冷却、开炉待命 / Brake, interrupted, cooldown, hot ready | `(130,63) (130,63) (132,63) (134,63)` | `(64,47) (64,47) (66,44) (66,44)` |

开炉伸锤格 `P[1,2]` 将叉凿与坐标抬至 `y=58`；`HighRam` 预警也锁到该高度，使端点落在高低两种既有攻击框的纵向交叠处。NPC 碰撞框和伤害判定保持不变。

Open-ram pose `P[1,2]` raises the tines and anchor to `y=58`. `HighRam` warnings also use this endpoint, which lies in the vertical overlap of the existing high and low attack bounds. NPC collision and damage rules are unchanged.

| 行 / Row | 左至右提示 / Cues from left to right | 绘制基准 / Placement |
| --- | --- | --- |
| C0 · 凿锤 / Ram | 尖针、亮针、断针、中性推迹 / Needle, bright needle, broken needle, neutral wake | `(42,37)` 对到凿口前 7 px。生效格同一坐标对到凿口 / Needle root 7 px ahead of mouth. Wake attaches at the mouth |
| C1 · 火区 / Fire sector | 条纹、初燃、火墙、余烬 / Stripes, ignition, full flame, embers | 对齐 `(16,61)` 至左端地表。有效绘制列 `16…111`（96 px） / Align `(16,61)` at the left end of the surface, coverage columns `16…111` |
| C2 · 地面与收势 / Deck and recovery | 安全括号、冷铆钉、蒸汽、取消断纹 / Safe brackets, cold rivets, steam, cancelled stripes | 地面同 `C1`。蒸汽下端 `(62,55)` 对到开炉排气点 `(76,55)`，代码按朝向镜像 / Same floor anchor as `C1`. Align steam foot `(62,55)` to the open-boiler vent `(76,55)`; code mirrors it with facing |

## 换相和提示时序 / Transition and cue timing

- **合炉 / Sealed**。先从 `P[0,0]` 进入 `P[0,1]`，锁车头和凿锤方向，预警前后半换 `C[0,0]` 和 `C[0,1]`。`P[0,2]` 配中性推迹，`P[0,3]` 收锤。打断走 `P[2,1]` 和断针。 Lock facing before the first tell. Advance from the two needle cells to the neutral wake on contact, then retract. Use the interrupted pose and broken needle on cancellation.
- **开炉 / Open**。用 `P[2,0] → P[1,0]` 刹车、掀罩。`P[1,1→2→3]` 落在抵舵、伸锤、泄压三拍，接 `P[2,2→3]` 冷却、待命。带卸势的凿锤段可复用合炉针序；火区以地面条纹单独标记。一次转身在下一次凿锤锁向之前完成。 Brake and open the hood, brace and thrust, then vent, cool down and hold the open idle. A deflectable ram segment can reuse the needle sequence. Ground stripes mark the fire hazard separately. Complete any turn before locking the next ram segment.
- **地面 / Deck**。从权威地面区间绘制条纹，进入有效状态才显示初燃和火墙，伤害结束转余烬，取消预警时用断纹。安全括号和冷铆钉只标记已确认的未点火可立足段。每段分开贴附实际地表。宽段可留两端括号，在中间重复条纹、火或铆钉，窄段裁切在区间内，保持至少一个清楚的边界。安全和火段互不重叠，间隔、断崖和斜坡按有效地面状态独立取样。 Draw warning stripes over the authoritative floor interval. Use ignition and full flame during the active state, embers after it, or broken stripes for cancelled warnings. Bracket safe footing only where the encounter confirms it. Preserve the end markers when tiling long spans, clip narrow spans, and sample gaps and slopes separately.

分镜每步为一个原生关键格。正式动画可在预警和收势状态停格或补帧，命中和着火的切换由权威事件驱动。开始新段前移除上一段过期提示，着火期间重进或丢帧时按当前状态直接选格。PHOB-50 负责地板与伤害范围、正式节奏、简中和英文游戏字符串及客户端实测。

Each board step is one authored keyframe. Hold or extend the warning and recovery art as needed and switch to impact or active fire on encounter events. Reconstruct the current frame from the current state on rejoin or missed frames. PHOB-50 owns damage coverage, localization and in-game sampling.

## 实装补图 / Implementation assets

| 可编辑原图 / Editable source | 游戏贴图 / Game texture | 用途 / Use |
| --- | --- | --- |
| `head.ora` | `src/DrunkenTwinForms/Assets/Bosses/breakwater-helmsmith/BreakwaterHead.png` | 28×26 小地图头像，使用本版原创舵匠面部 / Minimap portrait from the new original helmsmith |
| `tidefire-core.ora` | `src/DrunkenTwinForms/Content/Items/TidefireCore.png` | 20×20 原生掉落，炉心叠青铜外壳 / Native loot icon with a layered boiler core |
| `tidefire-cache.ora` | `src/DrunkenTwinForms/Content/Items/TidefireTuningCache.png` | 24×20 调律匣，有独立图层的炉闩 / Tuning cache with a separate boiler latch layer |

实装沿用 PHOB-55 两张原大小图集。在每个地面分区按 8 px 取样，火线沿坡度、半砖和台阶分别裁切，跳过缺失或积液的地表。有效火区高 48 px，冲车道高 52 px，两类边界共用战斗判定的地面取样。车辆在开炉前锁住朝向，并将脚下分区留作冷区。

The encounter uses the original two atlases at 1×. Eight-pixel ground samples keep the fire aligned to slopes, half-blocks and steps and skip gaps or liquid. Fire and charge markers share the damage geometry at heights of 48 and 52 pixels. The carriage commits its facing and leaves its own sector cold when it opens the boiler.
