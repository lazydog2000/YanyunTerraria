# 碎砾巡使 / Shaleveil Warden

PHOB-55 · PHOB-49 美术交接。断口陶面、紫布长襟和层岩短刃标出巡使本体。二相把完整人形压成局部沙屑与陶面闪点。末相将低身施术者与宽阔、双臂对称的镀金投影分开，投影跟着落点。图样、人物和场景色样均为原创绘制。名称为简中和英文工作名。

PHOB-55 art handoff to PHOB-49. A chipped ceramic mask, split cloth tails and a laminated stone blade mark the Warden. Phase II breaks the silhouette into sand and small mask glints. Phase III keeps the crouched caster and broad two-armed gilded effigy separate. The effigy appears at the selected landing point. Both names are working names.

## 文件 / Files

| 可编辑原图 / Editable source | 游戏贴图 / Game texture | 原生格 / Cell | 排列 / Grid |
| --- | --- | --- | --- |
| `poses.ora`，佩布、本体、手臂与刃 / Cloth, body, arm and blade | `src/DrunkenTwinForms/Assets/Bosses/shaleveil-warden/ShaleveilPoses.png` | 96×96 | 4×3，384×288 |
| `cues.ora`，按动作分组、逐格可编辑 / Editable cue frames grouped by beat | `src/DrunkenTwinForms/Assets/Bosses/shaleveil-warden/ShaleveilCues.png` | 112×96 | 4×4，448×384 |

两份 OpenRaster 原图可按格分层编辑，合成图直接导出为 1× 硬边 RGBA。分镜在暗沙、亮海、灰度中同尺寸取样，附朝左的预警和生效画面。 [ShaleveilStoryboard.png](ShaleveilStoryboard.png)

## 画格与端点 / Cells and anchors

表内 `P[r,c]` 与 `C[r,c]` 从零起算，先行后列。取样框为 `(c × 格宽, r × 格高, 格宽, 格高)`。原点 **(47,77)** 是脚下的世界对位基准。原图朝右，朝左时用 `x′ = 格宽 − 1 − x` 同时镜像原点和端点。使用 SpriteBatch 时，以 `(x + 0.5, y + 0.5)` 取像素中心。向左的世界偏移为 `−(端点.x − 原点.x)`。纵向偏移保持相同。

Indices are zero-based `[row,column]`. Crop a cell at `(column × width, row × height)`. The foot reference is **(47,77)**. Mirror sprite, pivot and blade together with `x′ = width − 1 − x`. For SpriteBatch, convert indices to pixel centers with `+0.5`. World offsets are measured from the foot reference.

| 行 / Row | 左至右姿势 / Poses from left to right | 刃尖坐标 / Tip pixel from left to right |
| --- | --- | --- |
| P0 · 石锋 / Stone blade | 守势、提腕、斩出、收步 / Guard, draw, strike, recover | `(80,62) (73,27) (90,50) (80,72)` |
| P1 · 沙幕 / Sandveil | 压身、潜隐、局部破隐、破沙 / Sink, hidden, local reveal, ambush | `(76,65) — — (91,57)` |
| P2 · 投影 / Effigy | 落脚、施术、压地、暴露 / Plant, cast, drop, exposed | `(53,24) (81,41) (76,75) (82,74)` |

| 行 / Row | 左至右提示 / Cues from left to right | 绘制基准 / Placement |
| --- | --- | --- |
| C0 · 卸势 / Deflect | 尖针、亮针、断针、中性刃迹 / Needle, bright needle, broken needle, neutral wake | 针 `(40,46)` 对到刃尖向前 7 px，刃迹亮端 `(75,42)` 对到刃尖 / Needle root 7 px ahead of tip, wake leading edge on tip |
| C1 · 藏与显 / Conceal and reveal | 散沙、眼缝与脚痕、显形角标、破沙刃迹 / Loose sand, eye and heel, reveal corners, ambush wake | 沙与显形以 `(55,75)` 为基准。破沙亮端 `(72,54)` 对到刃尖 / Sand or reveal reference `(55,75)`, ambush wake leading edge on tip |
| C2 · 走位 / Evade | 闭环、亮环、碎环、中性落砂 / Ring, bright ring, broken ring, neutral impact | `(55,76)` 对准本段权威地面落点 / Ground marker at the authoritative landing point |
| C3 · 镀金 / Effigy | 聚砾、举臂、坠臂、解体 / Gather, raised arms, falling arms, scatter | `(55,78)` 对准同一落点，居中对称，置于本体后层 / Centered on the same ground point, behind the caster |

## 换相和提示时序 / Transition and cue timing

- **石锋 / Stone blade**。`P[0,0→1→2→3]`。提腕前锁定朝向，预警前半用 `C[0,0]`，后半用 `C[0,1]`。生效时换中性刃迹，卸势取消时用 `C[0,2]` 配收步。连段重复该组时，先清前一针，再锁下一段朝向。 Lock facing before the first warning. Split the tell between the two needle cells, replace the needle with the wake on contact, or show the broken needle on cancellation. Relock separately for each follow-up.
- **沙幕 / Sandveil**。先播 `P[1,0]` 再进 `P[1,1]`。无听风确认时，`C[1,0]` 可留在入沙点作散沙余迹。三重听风确认真身后，`P[1,2]` 使用真正身位的 `C[1,1] → C[1,2]`，提示到期即清理。`P[1,3]` 和低位刃迹配合破沙，接一相收步。伏身和局部显形两格的本体均为空；显形由可独立放置的特效提供。 Play the crouch before hiding. Unrevealed dust may linger where the dive started. Only a valid rank-three Wind Sense reveal places the eye/heel glint and corners at the true body. Clear the reveal when it expires. Emerge into the low wake and recover on the Phase I pose.
- **投影 / Effigy**。`P[2,0→1→2→3]` 与 `C[3,0→1→2→3]` 配对。读条前锁定落点，依次闭环、亮环，压地时熄环并换中性落砂。取消时换碎环与解体。红针、闭环每段只选其一，明亮的投影材质与地面闭环分别绘制。 Pair the caster with the matching effigy cells. On impact replace the ring with neutral debris. On cancellation use the broken ring and scatter. Each segment chooses one warning shape. The material lighting of the effigy remains a separate layer.

每个箭头对应一个原生关键格。预警格可各停留半段显示时间，生效格由实装状态切入，收势格保持到收招结束。设计中落点环的名义跨度约 101 px，PHOB-49 应按正式伤害范围校正它的尺寸与形状，并从权威段、朝向、真身可见性和地面落点采样。给本体加光或缩放时同步换算锚点。PHOB-49 负责首领行为、战斗时序、简中和英文游戏字符串及实际客户端验证。

Each arrow advances one authored keyframe. The two warning cells can split the warning duration roughly in half. Sample impact and recovery from the encounter state. PHOB-49 maps the roughly 101 px reference ring to the actual damage region and owns encounter code, localization and in-game validation.

## PHOB-49 实装 / In-game implementation

近战以 1× 脚底、朝向和刃尖锁定预警。石刃、本体和握持手使用同一姿势格，红针根部在对应帧刃尖前方 7 px，命中刃迹的亮端贴在出刃格尖端。二相无识破时只在入沙点绘制散沙，识破后的眼缝与角标以真身脚底为准。三相投影和闭合金环共享服务端地面落点，环宽 104 px，伤害从地面向上 64 px。四角标示对应判定边界。

Melee uses the locked foot, facing and blade-tip anchors at native size. The hand and blade stay in the same pose cell. The red needle starts seven pixels beyond the visible tip, and the neutral wake starts at the strike tip. Dive dust stays behind during concealment. A Wind Sense confirmation places the glint or corners at the real body. The effigy and ground ring share the server’s fixed marker. The gold bounds are 104 pixels wide and 64 pixels high.

- `GildedShale.png` 是 22×22 鎏金页岩原图，游戏贴图在 `src/DrunkenTwinForms/Content/Items/GildedShale.png`。
- `ShaleveilHead.png` 是守势格陶面的 33×30 原大裁图，源图来自 `poses.ora`，游戏贴图在 `src/DrunkenTwinForms/Assets/Bosses/shaleveil-warden/`。
