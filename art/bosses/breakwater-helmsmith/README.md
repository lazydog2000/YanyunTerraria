# 断潮舵匠 / Breakwater Helmsmith

PHOB-55 · PHOB-50 美术交接。雪松木舷包青铜桨轮，舵匠用短舵指挥前置的开叉凿锤。合炉时驾驶姿势坐低贴舷，开炉时检修罩上翻，驾驶者离座抵舵，炉心透亮。火线沿玩家实装可立足的地表分区。车体、人物和场景色样均为原创绘制，简中和英文名称为工作名。

PHOB-55 art handoff to PHOB-50. The cedar carriage sits on bronze paddle cages. Its seated helmsmith drives a front-mounted forked ram with a short tiller. In the second phase the boiler hood opens, the helmsmith rises to brace, and a lit boiler is visible. Fire runs along gameplay-defined surface segments. Both names are working names.

## 文件 / Files

| 可编辑原图 / Editable source | 游戏贴图 / Game texture | 原生格 / Cell | 排列 / Grid |
| --- | --- | --- | --- |
| `poses.ora`，车体、舵匠、桨轮、凿锤与舵 / Hull, pilot, cages, ram and tiller | `src/DrunkenTwinForms/Assets/Bosses/breakwater-helmsmith/BreakwaterPoses.png` | 144×112 | 4×3，576×336 |
| `cues.ora`，按动作分组、逐格可编辑 / Editable cue frames grouped by beat | `src/DrunkenTwinForms/Assets/Bosses/breakwater-helmsmith/BreakwaterCues.png` | 128×80 | 4×3，512×240 |

两份 OpenRaster 原图以原生 1× 硬边 RGBA 导出。分镜对照两阶段和撤销支线，暗沙、亮海、灰度逐格展示。 [BreakwaterStoryboard.png](BreakwaterStoryboard.png)

## 画格与端点 / Cells and anchors

表内 `P[r,c]` 与 `C[r,c]` 从零起算，先行后列。车体对齐桨轮接地位置 **(65,89)**。朝左以 `x′ = 格宽 − 1 − x` 同时翻转本体、原点、凿锤和手。使用 SpriteBatch 时对索引加 `0.5` 取像素中心。地面火线和安全括号保持世界地板轴向。凿口坐标在两齿间，舵端坐标在握手中心。

Indices are zero-based `[row,column]`. Align the wheel baseline at **(65,89)**. Mirror sprite, origin, ram and hand together with `x′ = width − 1 − x`. For SpriteBatch, convert indices to pixel centers with `+0.5`. Floor cues stay aligned to world geometry. The ram anchor sits between the tines. The tiller anchor is centered on the hand.

| 行 / Row | 左至右姿势 / Poses from left to right | 凿口坐标 / Ram mouth | 握舵坐标 / Tiller hand |
| --- | --- | --- | --- |
| P0 · 合炉 / Sealed | 巡行、回拉、伸锤、回收 / Patrol, cock, thrust, retract | `(111,61) (106,53) (135,56) (117,67)` | `(73,50) (73,47) (82,50) (76,58)` |
| P1 · 开炉 / Open | 掀罩、抵舵、热态伸锤、落座 / Open, brace, hot thrust, seat | `(104,66) (114,56) (137,58) (120,72)` | `(74,51) (82,44) (89,47) (79,58)` |
| P2 · 支线 / Branches | 刹车、打断、冷却、开炉待命 / Brake, interrupted, cooldown, hot ready | `(111,64) (104,72) (115,65) (109,64)` | `(70,58) (70,54) (74,57) (73,50)` |

| 行 / Row | 左至右提示 / Cues from left to right | 绘制基准 / Placement |
| --- | --- | --- |
| C0 · 凿锤 / Ram | 尖针、亮针、断针、中性推迹 / Needle, bright needle, broken needle, neutral wake | `(42,37)` 对到凿口前 7 px。生效格同一坐标对到凿口 / Needle root 7 px ahead of mouth. Wake attaches at the mouth |
| C1 · 火区 / Fire sector | 条纹、初燃、火墙、余烬 / Stripes, ignition, full flame, embers | 对齐 `(16,61)` 至左端地表。有效绘制列 `16…111`（96 px） / Align `(16,61)` at the left end of the surface, coverage columns `16…111` |
| C2 · 地面与收势 / Deck and recovery | 安全括号、冷铆钉、蒸汽、取消断纹 / Safe brackets, cold rivets, steam, cancelled stripes | 地面同 `C1`。蒸汽下端 `(62,55)` 对到炉口凉侧 `(28,25)`，随车翻转 / Same floor anchor as `C1`. Align steam foot `(62,55)` to the vent `(28,25)`, mirrored with the carriage |

## 换相和提示时序 / Transition and cue timing

- **合炉 / Sealed**。先从 `P[0,0]` 进入 `P[0,1]`，锁车头和凿锤方向，预警前后半换 `C[0,0]` 和 `C[0,1]`。`P[0,2]` 配中性推迹，`P[0,3]` 收锤。打断走 `P[2,1]` 和断针。 Lock facing before the first tell. Advance from the two needle cells to the neutral wake on contact, then retract. Use the interrupted pose and broken needle on cancellation.
- **开炉 / Open**。用 `P[2,0] → P[1,0]` 刹车、掀罩。`P[1,1→2→3]` 落在抵舵、伸锤、泄压三拍，接 `P[2,2→3]` 冷却、待命。带卸势的凿锤段可复用合炉针序；火区以地面条纹单独标记。一次转身在下一次凿锤锁向之前完成。 Brake and open the hood, brace and thrust, then vent, cool down and hold the open idle. A deflectable ram segment can reuse the needle sequence. Ground stripes mark the fire hazard separately. Complete any turn before locking the next ram segment.
- **地面 / Deck**。从权威地面区间绘制条纹，进入有效状态才显示初燃和火墙，伤害结束转余烬，取消预警时用断纹。安全括号和冷铆钉只标记已确认的未点火可立足段。每段分开贴附实际地表。宽段可留两端括号，在中间重复条纹、火或铆钉，窄段裁切在区间内，保持至少一个清楚的边界。安全和火段互不重叠，间隔、断崖和斜坡按有效地面状态独立取样。 Draw warning stripes over the authoritative floor interval. Use ignition and full flame during the active state, embers after it, or broken stripes for cancelled warnings. Bracket safe footing only where the encounter confirms it. Preserve the end markers when tiling long spans, clip narrow spans, and sample gaps and slopes separately.

分镜每步为一个原生关键格。正式动画可在预警和收势状态停格或补帧，命中和着火的切换由权威事件驱动。开始新段前移除上一段过期提示，着火期间重进或丢帧时按当前状态直接选格。PHOB-50 负责地板与伤害范围、正式节奏、简中和英文游戏字符串及客户端实测。

Each board step is one authored keyframe. Hold or extend the warning and recovery art as needed and switch to impact or active fire on encounter events. Reconstruct the current frame from the current state on rejoin or missed frames. PHOB-50 owns damage coverage, localization and in-game sampling.

## 实装补图 / Implementation assets

| 可编辑原图 / Editable source | 游戏贴图 / Game texture | 用途 / Use |
| --- | --- | --- |
| `head.ora` | `src/DrunkenTwinForms/Assets/Bosses/breakwater-helmsmith/BreakwaterHead.png` | 28×26 小地图头像，沿用 PHOB-55 驾驶者像素和轮廓 / Minimap head derived from the PHOB-55 pilot |
| `tidefire-core.ora` | `src/DrunkenTwinForms/Content/Items/TidefireCore.png` | 20×20 原生掉落，炉心叠青铜外壳 / Native loot icon with a layered boiler core |
| `tidefire-cache.ora` | `src/DrunkenTwinForms/Content/Items/TidefireTuningCache.png` | 24×20 调律匣，有独立图层的炉闩 / Tuning cache with a separate boiler latch layer |

实装沿用 PHOB-55 两张原大小图集。在每个地面分区按 8 px 取样，火线沿坡度、半砖和台阶分别裁切，跳过缺失或积液的地表。有效火区高 48 px，冲车道高 52 px，两类边界共用战斗判定的地面取样。车辆在开炉前锁住朝向，并将脚下分区留作冷区。

The encounter uses the original two atlases at 1×. Eight-pixel ground samples keep the fire aligned to slopes, half-blocks and steps and skip gaps or liquid. Fire and charge markers share the damage geometry at heights of 48 and 52 pixels. The carriage commits its facing and leaves its own sector cold when it opens the boiler.
