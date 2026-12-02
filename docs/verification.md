# 验证记录

## 明川药典与两件手甲开发稿

2026 年 12 月 2 日接入明川药典、天志手甲和悬身拳法。用 tModLoader stable `2026.10.3.1` 编译主模组，结果为 0 错误、0 警告。本轮按玩家要求做了静态核对。明川药典参考《燕云十六声》的通用折扇，两件手甲分别参考同类装备金错手甲和风烟手甲。[官方折扇原图](https://www.wherewindsmeetgame.com/pc/gw/20251024112521/img/wq5_58ac46bd.png) · [金错手甲图鉴](https://yysls.dvg.cn/detail.php?type=equipment&id=1101120) · [风烟手甲图鉴](https://yysls.dvg.cn/detail.php?type=equipment&id=1100420)

| 武器 | 背包图 | 持握图与定位 |
| --- | --- | --- |
| [明川药典](../src/DrunkenTwinForms/Content/Items/LinFan.png) | 50×50，8 色 | 直接使用背包图。手心对准木柄中段 `(25, 37)`，扇面朝向随挥动方向和角色翻转。 |
| [天志手甲](../src/DrunkenTwinForms/Content/Items/YuanGauntlets.png) | 40×52，6 色 | 64×40 的持握图将铜金腕箍贴到手腕，握点为 `(20, 19)`。[持握贴图](../src/DrunkenTwinForms/Assets/Paired/YuanGauntletsHeld.png) |
| [悬身拳法](../src/DrunkenTwinForms/Content/Items/KilnKnuckles.png) | 40×50，5 色 | 左键出拳、肩撞和举葫芦时的后手均使用 32×32 的专用拳套图。[持握贴图](../src/DrunkenTwinForms/Assets/KilnKnucklesHeld.png) |

从开发包中解出游戏纹理，三张背包图与确认稿的尺寸和 RGBA 像素一致。与上一轮三把刀的开发包相比，本轮更新或新增五张纹理，其余 156 张逐字节一致。单人 F6 继续通过同一物品类型发放三件武器。开发包 SHA-256 为 `6085e7bb98040e4152231607398a742a662a02ad325e55eac9441a42a566df6f`。

## 唐横刀与陌刀开发稿

斩雪横刀的环首和窄直刃取自网易官方唐横刀出鞘图。嗟夫陌刀、十方陌刀参考官网普通陌刀整器模型，刀柄约占全长四成。两把陌刀的刃面亮度和握柄配色用于区分模组内流派。三件正式持握贴图的可见尺寸分别为 68×12、94×12、98×14 像素，背包使用同稿的斜放版本。[唐横刀官方原图](https://nie.res.netease.com/r/pic/20250813/3bb9c03c-4eca-4326-9f97-ac607cbb7d9f.png) · [陌刀官方原图](https://www.wherewindsmeetgame.com/pc/gw/20251024112521/img/wq4_ee594198.png) · [十方破阵官方演示](https://www.yysls.cn/news/official/20250731/37780_1251103.html)

本次按玩家要求只编译主模组。tModLoader 2026.10.3.1 编译结果为 0 错误、0 警告，开发包 SHA-256 为 `b61c070cf7c6b9e3ab878ccb7335a25358523177fdec69857ecaf54b2de82fa7`。

## 开发版武器比例与像素特效

尺寸参照《泰拉瑞亚》1.4.4.9 原版武器。测量时以不透明像素的主轴投影求刀身或枪身的可见全长，包含握柄，再乘以游戏的默认绘制倍率。枪、三叉戟和链刀使用战斗中绘制的弹射物贴图。下列数值以世界像素计，未加词缀或镜头缩放。

| 原版参照 | 可见全长 | 模组中对照的部位 |
| --- | ---: | --- |
| 铁阔剑 | 50.5 | 单手直剑的轮廓 |
| 短弯刀 / 武士刀 | 66.9 / 71.8 | 横刀与双刀的主手刃 |
| 火山 / 毁灭刃 | 98.6 / 119.9 | 重刃与普通剑的尺寸差 |
| 长矛 / 三叉戟 | 91.1 / 108.4 | 整根长兵，包括握点后方的枪杆 |
| 链刀 | 26.0 | 飞出的刀头，链条另计 |

模组内以无名剑法、无名枪法、醉梦游春和粟子行云的既有画面校对握点、刀尖与亮弧的位置。玩家在单人世界按 F6 领取 23 件流派武器、江湖手札及千斤坠挂坠。

按同一长轴口径，积矩九剑从约 80 调到约 72，斩雪横刀从 78.7 调到 66.9，三把配对长枪从 112–122 调到约 91–109，风、鸢两枚镖头从 42–46 调到约 26。威、钧两把重刃分别保持在约 93 和 97。实机并排检查后，积矩九剑和悬锋取月枪的实体在长度校准的基础上又收窄了 25%，另两杆配对长枪收窄了 18%。近战时先绘制刀光再绘制兵器，直刺的范围提示保留原有长度。断水双诀保留前手弯刀，缩短后手刃。霖、玉悬伞用单层伞身，治疗的范围提示跟随脉冲展开。

构建和专服回归使用 tModLoader stable 2026.10.3.1。F6 回归确认发放 25 个原生掉落物。已核对开发包目录、模组程序集和双语物品文本，十一件八音武器均已移除。开发包 SHA-256 为 `f7ae714b92dc4d0259aa04840c1cb36ad8e868b8501de7e7aae74f20aa12d626`。

在同一测试世界分别运行改前的 v0.14.2 安装包和本轮开发包。两次均录下 11 件原版武器和 23 件模组武器的左键动作，每轮 34 件均成功触发，各留存 1691 帧。角色朝右，客户端分辨率为 960×720，镜头缩放为 100%。原始帧从游戏画面中裁出人物周围 384×256 的区域。对比图中五件模组武器的改前、改后画面取自同一动作时刻。

额外检查了两招技能的画面。千香引魂蛊按 C 后，伞面悬在头顶，治疗脉冲从伞心展开。明川药典按 X 自救时，扇光集中在身前。两招通过游戏的技能键入口触发，各自独立录制 60 帧，另有先放伞再换扇时两招同屏的记录。

## v0.14.2 PHOB-17 补改发行包

以本地 main 的 `da29c76003ac3f0627dcf20403526a0580ee79ce`（v0.14.1）为基线，保留该分支相对 GitHub main `8e9853fa5f2657169b93dd36198ba0671c6e6aca` 已有的 80 个提交。只从 PHOB-17 验证快照 `15735278af54cfcb53065368292f9b676149a3c0` 移植指定的两张源图与十二个模组源码路径。`MartialTechniqueArt.cs` 通过三方合并保留 v0.14.1 中尘绳镖 X 扫光的多重尾迹，同时接入 C 聚怪、枪尖、饮酒和伞招像素特效。尘系源图与游戏图集的前两行逐像素与旧版相同。

发行构建使用 Terraria `1.4.4.9`、Steam tModLoader stable `2026.10.3.1`。为使包内 `Info.modSource` 与 PDB 文档路径不包含工作站绝对路径，在独立构建副本内用临时 `Build-Mod-Neutral.ps1` 将主模组 `-build` 参数设为相对路径 `src/DrunkenTwinForms`，其余 `Build-Mod.ps1 -Verify` 验证逻辑不变；正式 `tools/Build-Mod.ps1` 未修改。随后由候选检出中的 `package_mod.py` 根据同一验证沙箱打包。

- 主模组和验证模组均以 0 错误、0 警告编译；专服验证的 ZUN、DUST、六派、测试物品、千斤坠、配对流派、整备和配方八组检查全部通过。
- 编译源码清单包含 465 个文件，SHA-256 为 `b0887126dc3be1bec87841472d7c111fbfdcfc642bdf3ab5869fb6d832a82594`。PHOB-17 旧源码清单中的 11 个未冲突路径逐字节吻合，`MartialTechniqueArt.cs` 保留了基线 X 扫光后与补改合并。
- 安装包内名称为 `DrunkenTwinForms`，版本 `0.14.2`，作者 `LazyDog`，tModLoader `2026.10.3.1`，共 292 个条目。`Info.modSource` 为 `src/DrunkenTwinForms`；PDB 文档路径均为相对 `src/DrunkenTwinForms/...`，未发现 EmbeddedSource。
- Dust 与 Hong 游戏图集均为 512×640 像素，包内纹理尺寸及 RGBA 数据长度与源图一致。安装包 SHA-256 为 `9b6be493b7632cb01b6cdac07554fe5b129f7ba89969537704d7ec969a2fc654`。
- v0.14.1 原包归档于 [DrunkenTwinForms-v0.14.1.zip](../archive/packages/DrunkenTwinForms-v0.14.1.zip)，归档内原包 SHA-256 为 `bcc9d3ec795e9aee43551ba6cc2276b97d380624fb2b992868559aa563012f9e`。构建及回归日志和源码清单位于候选工作区 `../neutral-path-build/.local/phob17-v0142-verify/reports/`。
- 本轮完成专服和离屏像素/包内容核对，没有启动图形客户端；当前包的实际游戏画面与节奏仍待客户端试玩确认。

## v0.14.1 安装包

发行构建使用 Terraria 1.4.4.9 和 Steam tModLoader 稳定版 2026.10.3.0。PowerShell 7 执行 `Build-Mod.ps1 -Verify`，通用专服回归通过。安装包内部名称为 `DrunkenTwinForms`，显示名为「燕云江湖模组 / Yanyun Journal Mod」。

从同一安装包核对了十二件武器的简中全称、80×80 像素字图标和 PDB 的相对源码路径，并检查了嵌入源码标记。工坊预览使用同一图标的 480×480 像素放大版。

- 安装包 SHA-256 为 `bcc9d3ec795e9aee43551ba6cc2276b97d380624fb2b992868559aa563012f9e`。
- 源码清单 SHA-256 为 `23a4aa589cf32a997244388d27ee2436718275bd5ffa4d97ca3933c76bc78bb2`。
- 本机构建与回归证据位于 `.local/yanyun-mod-rename-20261201/release-build/reports/`。

## v0.14.0 安装包

源码快照为 `820f395c3153d47995b1876425a5e4d64f6d8672`。在 PowerShell 7 中以 Terraria 1.4.4.9 和 Steam tModLoader 稳定版 2026.10.3.0 执行 `Build-Mod.ps1 -Verify`，构建时从相对路径读取固定快照。通用专服回归、五位镇守的战斗与读档、浴血试剑的战斗与读档均对同一份安装包通过。

- 安装包 SHA-256 为 `917bef89cd0d2aada7a8fd8393b4bdfcab9169868fc867a66416eed5e5d581f4`。
- 源码清单 SHA-256 为 `d2b91ad96e1cf66fcf6c572c06a0ed0af6a44cead7f425ad5a7db6eb94aa6b45`。
- 五位首领的简中与英文显示名已从包内核对。PDB 文档仅记录相对源码路径，包内没有嵌入源码。
- 本机回归日志位于任务目录的 `option-full-build/reports/` 和 `option-full-probes/`。

## 镇守首领造型与原作原型名

断垣守、霜衡使、碎砾巡使和断潮舵匠的燕云取样、游戏显示名、逐格实机比较和五位首领同包回归见[镇守首领造型与验证](verification/warden-blueprint-art-20261201.md)。

## 参考实机后的绳镖与皮影画面调整

参考动作帧、像素改动范围与同场景前后客户端证据见[绳镖与皮影画面调整记录](verification/live-reference-pixel-20261201.md)。

## PHOB-52 燕云扩展总验收

开发候选的精确包、四阶段覆盖矩阵、原尺寸贴图复核和维护者试玩路线见[燕云扩展总验收](verification/phob-52-expansion-acceptance.md)。

## PHOB-51 浴血试剑

五场首胜、试剑结算、角色荣誉、深浅背景图集与五首领权威血量同步的复验步骤见[浴血试剑验证记录](verification/phob-51-warden-trials.md)。

## Wave F 组合验证：断垣守、霜衡使与兵器调律

本组合从固定基线 `2b4a0f089a1ece1f1753c5217ab964fd438c0802` 合入 PHOB-47 `0d45c0a9167e14f0a865ed641f9fd668ccced354`、PHOB-45 `3762d5a26718156e046460c51578d62e5283af5f` 和 PHOB-46 `d8bc738c1408115fe8e0cfbe8aa3a55e890f0a7d`。动作值 0–2 保持原有路径，3/4 属于断垣守，5/6 属于霜衡使；无效值和过长载荷均拒绝。

- 使用 Terraria `1.4.4.9`、tModLoader `2026.09.3.1 stable` 和独立引擎副本。固定世界为 `validation/fixtures/TestArena.wld` 的沙箱副本，SHA-256 为 `7977e4674a7a166e7ab50b4ac9edc44bfb5a47f9a3a540917115616efbb10a6b`。
- 组合开发包 SHA-256 为 `31114c8f0426bc63068ed8721c6b5576a4b367fc5e8c76ae9ba30829aca3f25e`，构建源码清单 SHA-256 为 `0dee16861cbad175c8be3fd0bf3d5452223598a7f711d7531b46d265a4725d1f`，共 427 个有效源码输入；逐文件复算均与构建清单相符。
- 从 `D:\Project\YanyunTerraria\.local\integration-v0.13-wave1\candidate` 执行 `./tools/Build-Mod.ps1 -Verify -TmlDirectory ../tml-engine -SandboxDirectory ../verify-final`。默认组合回归、`POSTURE_CHECK`、`SHARED_ENTRY_CHECK`、`TUNING_CHECK`、整备和 `RIME_RECIPE_CHECK` 均通过。配方探针确认四种调律石各保留影丝路线并新增钴／钯 ×2 的霜绫路线；太白醉月保留诅咒焰、灵液各 ×5，并新增霜绫残片 ×5 路线。
- 同一包的断垣守、霜衡使与皮影专项均通过 `fight` 和 `reload`。日志分别位于 `.local/integration-v0.13-wave1/probes/rampart-warden/20261201-031850-151/`、`.local/integration-v0.13-wave1/probes/rime-arbiter/20261201-031923-908/` 和 `.local/integration-v0.13-wave1/probes/shadow-puppet/20261201-031958-482/`。
- 无错误、致命错误、未处理异常或功能失败标记。无界面组合测试仍会记录现有模拟 `Player.ItemCheck_PlayInstruments` 的已知空引用，以及退出时控制台句柄警告；对应回归标记通过，未发现本次新增产品异常。真实图形客户端和玩家观感仍需单独验收。

## PHOB-47 兵器调律与九重境界

起始提交为 PHOB-31 核准的 `2b4a0f089a1ece1f1753c5217ab964fd438c0802`。本地 `origin/main` 为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`，与宿主回执一致，且为起始提交的祖先。沙箱 Git 直连受配置注入和凭据子进程限制，本轮采用该回执和本地祖先校验。

```powershell
./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-47/verify
```

- 实际引擎为 Terraria `1.4.4.9`、tModLoader `2026.09.3.1` stable，模组版本为 `0.10.6`。同一开发包 SHA-256 为 `65ac21d5c9841e9b395c0de5680306766086966b7a38022aebd076c889a8006a`，源码清单 SHA-256 为 `7ce9eddaf1c4f8409b930ef5cad56b37760d50b9bf9b08041ddc38ebd5002534`。隔离世界副本 SHA-256 为 `7977e4674a7a166e7ab50b4ac9edc44bfb5a47f9a3a540917115616efbb10a6b`。
- 主模组与验证模组均为 0 错误、0 警告。原有锻造的 23 个副本、前缀与旧 `ItemIO` 格式通过回归。`TUNING_CHECK ALL PASSED` 覆盖强化旧武器读回、单槽与双槽阶段、材料不足、首领战、同序号及过期请求、两个槽的序列化、换世界恢复和九重境界读回。破势在完美卸势路径测量，回元走有效普攻记账，聚气测武器伤害，蓄锋测剑枪共用帧数计算。共享入口、整备及其余组合专服检查通过。
- 多人覆盖为专服中的请求解码、序号校验、物品数据往返和所属客户端快照分支。四张 18×18 图标在深浅背景上做了 1× 离屏复核。当前运行环境无法访问 Steam 验证服务的客户端入口，同包图形界面、真实双客户端换栏与重连待实测。

Wave F 组合将 `TuningStone.RegisterGuardianMaterial(int materialType)` 用于霜绫残片，为四种调律石补充替代配方并保留提线影丝路线。
## PHOB-46 霜衡使·岑白

起始检出为 PHOB-31 核准的 `2b4a0f089a1ece1f1753c5217ab964fd438c0802`。本机 `origin/main` 与实时远端 main 均为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`，PHOB-54 原稿提交 `be09482ea25ac1d9157f3f0656a0ccccd408f929` 在该检出的祖先链上。PHOB-44 组合验收使用同一基线。

```powershell
./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-46/review
$candidate = '.local/multica/PHOB-46/review/Mods/DrunkenTwinForms.tmod'
./validation/RimeArbiterVerification/Run-RimeArbiterVerification.ps1 -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-46/review-probe -VerifiedPackage $candidate
```

- 同包为 DrunkenTwinForms `0.10.6`，SHA-256 `41f32edb4e2156cd61a7da3fa3d875febd4edd47fdc3190592334bec1028ccfb`，源码清单 SHA-256 `6c417bba8c4063f9eeb3234b001993160384d79e3aaa255f42d00a8e8e38695f`。实际独立引擎为 Terraria `1.4.4.9`、tModLoader `2026.09.3.1 stable`。
- 共用专服回归及专项 `entry`、`veil-and-gold`、`phase-and-frost`、`retry-and-loot`、`fight`、`reload` 通过。覆盖四档准入、雪原／夜间森林、既有界碑动作编号、双玩家轮次、左右判定、霰相三段卸势、金光走位、原地寒蚀及冰冷、退场清理、同碑重试、首胜两本心法各一、复刷只掉材料、完整世界重载。调律交接使用 `DrunkenTwinForms/RimewovenRemnant`。
- 同包另跑 `Run-ShadowPuppetVerification.ps1`，皮影战斗与重载通过，覆盖既有 V 卸势、处决、世界掉落、角色修为和界碑交互。
- 两张双相图集、首领头像与掉落图标的包内纹素均与 PNG 一致，两种语言的新增及整备文本逐字节通过。原生 1× 离屏对照比较深浅雪地和左右方向。专服回读 ExtraAI 状态验证了独立落点。Steam 登记查询在本机缺少服务客户端目录，真实图形、双客户端时序和玩家体感待宿主覆盖。
## PHOB-37 江湖药匣五阶合成

本轮从 PHOB-31 核准的 `3f387a20cf1095c08f458a4613f7a37381e8b7b5` 开发。远端 main 和 `origin/main` 均为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`。已核对前置药匣提交 `69c18666e5100bc91cc19dfa94f1b73f2f0c3dcd` 与精元提交 `c2d15c2a88bb2f8b8b420ed6ffd982b00a55e4f6` 均为起始提交的祖先。

```powershell
./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-37/review
./validation/MedicineBoxVerification/Run-MedicineBoxVerification.ps1 -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-37/review-probe -VerifiedPackage .local/multica/PHOB-37/review/Mods/DrunkenTwinForms.tmod
```

- 实际引擎为 Terraria `1.4.4.9`、tModLoader `2026.09.3.1`。开发验证包 `DrunkenTwinForms` `0.10.6` 的 SHA-256 为 `4d0d08812dc3eb817504715c330747bc0d3bec69e075406e4b4faa2ca4a0a367`，源码清单 SHA-256 为 `e981f2bc4d431e9eb5148ba1a463c263dcda8b6cf7bf8089ca4f540c18260696`。测试世界为 `validation/fixtures/TestArena.wld` 的副本，SHA-256 为 `7977e4674a7a166e7ab50b4ac9edc44bfb5a47f9a3a540917115616efbb10a6b`。
- 主模组、共用验证模组与药匣探针均为 0 错误、0 警告。五组基础专服回归、`POSTURE_CHECK`、`SHARED_ENTRY_CHECK`、`JINGYUAN_CHECK` 和 `SWALLOW_STEP_CHECK` 通过。专项 `MEDICINE_BOX_CHECK ALL PASSED` 覆盖五阶原生配方和替代砧、满血与非手持、Boss 战用药与调息禁用、重复输入、共享药匣冷却、碧落 180 tick 与减伤乘算、乾坤精元上限及回执去重、角色文件读回和界碑只补给指定实例。
- 专服内探针使用原版物品输入模拟所属客户端，检查丹霞驱散、碧落减伤和远端角色隔离。重连覆盖为角色文件读回、服务端精元初始化与断开清理。素材在深浅背景下按 1× 比例离屏检查。验收包内核对了三张 28×24 纹理和八份简中、英文资源。三份 OpenRaster 源图的合成图与游戏 PNG 一致。
- Steam 登记中没有同哈希且适用于药匣的测试项。真实图形客户端与双端重连仍待验收。

### 乾坤金匣多人接线

正式共享路由当前尚未启用 PHOB-36 的精元档案和快照。PHOB-53 先按既有连接、世界会话与序号规则接线，在服务端核实选中栏、药匣实例、实际消耗、冷却以及真实生命增量后，调用现有的 `JingyuanPlayer.RewardHealing` 结算一次基础治疗回复。确认物品为乾坤金匣时用同一笔治疗的独立记账标志调用 `GoldenMedicineBox.RewardConfirmedDose(player, lifeBefore, ref bonusCredited)`，再由现有精元快照同步。此入口在本轮专服内单独验证。当前开发包的乾坤额外精元提示限定单人。

## PHOB-40 独立心法

起始集成为 `3f387a20cf1095c08f458a4613f7a37381e8b7b5`。实时远端 main 和本地 `origin/main` 均为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`。起始提交同时包含 PHOB-29 `c61ad88d66b413b86f6611ab6f87b7c9effee247` 和 PHOB-36 `c2d15c2a88bb2f8b8b420ed6ffd982b00a55e4f6`。母单引用的设计书 IV.6 在维护目录只读查阅，文件 SHA-256 为 `6bfc76778f2165f2b455db2884555f578cbbe82f13121ea2d4109e382589d5a8`。

验证使用独立的 Terraria `1.4.4.9`、tModLoader `2026.09.3.1` 和复制的 `validation/fixtures/TestArena.wld`。开发包版本 `0.10.6`，SHA-256 为 `978d052a14836c29b8b55c7c1ebbc622228c15490e805136331ee4638fb8699a`，源码清单 SHA-256 为 `81d2404246b35113aa5e58658f69ed63ca23b24adb3667707fc4eb119aaaa489`。

```powershell
./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-40/review-final
$candidate = '.local/multica/PHOB-40/review-final/Mods/DrunkenTwinForms.tmod'
./validation/InnerWayVerification/Run-InnerWayVerification.ps1 -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-40/inner-ways -VerifiedPackage $candidate
./validation/ShadowPuppetVerification/Run-ShadowPuppetVerification.ps1 -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-40/curtainfall -VerifiedPackage $candidate
```

- 主模组和专项验证模组编译均为 0 错误、0 警告。尘、樽、六流派、千斤坠及 F6 五组专服检查通过。同次日志还记录 `POSTURE_CHECK`、`SHARED_ENTRY_CHECK`、`JINGYUAN_CHECK`、`SWALLOW_STEP_CHECK` 通过。
- `INNER_WAY_CHECK ALL PASSED` 覆盖十三本合成和一次性领悟、十七种心得配方、九档上限、六重扣料、失败及重复操作、角色数据读写、跨档还原、六本流派收益与七本通用收益。专项在专服进程内复现客户端收到快照、客户端拒绝直接写入、重连及服务端授权的角色分支。
- `SHADOW_PUPPET_CHECK PASS fight` 与 `PASS reload` 覆盖实战、原来的《长生无相》首胜掉落和幕落心得、处决单次约束、存世界及重载。十四张 20×24 背包贴图用深浅底 1× 预览核对，OpenRaster 源图合成、游戏 PNG 和包内 RGBA 逐像素一致。包内简中与英文资源同源码一致。

模块交接给 PHOB-43 时，界碑附近的手札以 `InnerWayPlayer.SlotCount`、`SlottedWay`、`LearnedRank` 和 `ActiveRank` 展示记录，以 `TrySetSlot` 和 `TryBreakthrough` 处理已通过界碑校验的动作。加入首次点亮奖励时发放 `InnerWayNotes`。多人共用路由可采用 `InnerWayProtocol` 拟用的 130–132 消息，注册角色档、动作和所属端快照，复用既有发送者、会话、序列、边界及主线程校验。动作回执采用本模块的 `InnerWayResult` 本地化键。启用 `RoutingEnabled` 需要先完成这些接线。

常规收益通过现有原版与燕云战斗钩子结算。技能集成可在权威扣除精元并成功释放后调用一次 `RefundMysticCast`。未来镇守可使用 `BookItemType` 发放首胜心法，并在验证过的气竭伤害或处决中接入 `RewardExhaustedHit` 和 `RewardExecution`。当前客户端证据限于专服内的角色分支和离屏贴图，图形实机、真实双客户端对战及联机混用两类武器时的临时战斗收益归组合验收。

## PHOB-42 探索奇术

起始提交 `3f387a20cf1095c08f458a4613f7a37381e8b7b5` 包含已交接的 PHOB-33 和 PHOB-36。GitHub main 和任务副本的 `origin/main` 均为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`。

```powershell
$env:PHOB42_EXPLORATION_PROBE = '1'
./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-42/verify
```

在隔离的 Terraria 1.4.4.9、tModLoader 2026.09.3.1 和固定测试世界中，主模组和验证模组均为 0 编译错误、0 编译警告。DrunkenTwinForms v0.10.6 测试包的完整 SHA-256 为 `f381505b10ec2aeb65fe2c1f3ffd811faefc92d8ef6654c5512eeace58b2e0f6`，源码清单 SHA-256 为 `b6985f4bee4c5ba209fb8a1324eeb11ee5738d7b683eceee56370aa0ab45776a`。五组既有回归、对招、共享入口、燕朝梁、精元和 `EXPLORATION_CHECK` 全部通过。既有武器探针及专服控制台在重定向输入时仍记录已捕获的运行警告。

专项覆盖三条原版合成配方、角色领悟和读档、进度钳制、服务端同帧重复学习、物品归属和冷却、无效坐标及遮挡、原版开关线路、花岗岩巨人护盾、保留树木的震树操作、水中金鱼和轻敌位移，以及原版骷髅骨头与敌方标枪弹反。轮盘扇区、所属客户端快照筛选和听风共用冷却由进程内探针检查。两种语言实际加载，三份原生像素 PNG 与 `art/exploration/` 的 OpenRaster 图层合成逐像素一致。轮盘贴图与命中波纹在浅色和深色底图上做了 1× 离屏复核。视觉语义参考《燕云十六声》的[官方奇术介绍](https://www.yysls.cn/news/official/20241228/37780_1203099.html)，三份像素图均为本项目原创。

共用联机入口由阶段整合接线。将 `ExplorationPlayer.RequestToServer` 交给现有世界、会话和递增序号校验，绑定实际发送者后在主线程调用该玩家的 `ReceiveRequest`。请求字段为 `Kind`、`Skill`、`Slot`、`Aim`。`Profile` 的 `Slot` 为一次性角色位图（摄星拿月位为 2、太极位为 4），`Learn` 为背包槽，`Cast` 为 0 并携带世界瞄点。服务端的 `SnapshotToOwner` 仅回传所属客户端，由其 `ApplyServerSnapshot` 应用领悟状态、结果与作用位置。施放前依赖精元角色资料就绪。轮盘听风复用 G 的 `WindSensePlayer.RequestPulse` 和 PHOB-53 的听风路由。PHOB-43 可接入 `CanSelect` 和 `Selected` 整备选择。

Steam 的现有登记入口没有本包散列和探索轮盘场景，图形实机和双客户端仍待覆盖。复验场景为同包下 J 松键选术、K 施展、G 与轮盘共用冷却、两名玩家分别拾取及触发开关、双方观察弹反后的投掷物。

### 集成默认键位修正（wave1）

PHOB-42 原独立验证包的默认按键记录保持不变。本集成候选将战斗奇术默认键改为 U 施展、I 切槽（靠近已点亮界碑并脱离首领战时 Shift+I 更换槽）；探索轮盘改为长按 L 选术，K 施展；G 继续用于听风。只更改四个默认绑定值，`CombatMysticCast`、`CombatMysticSwitch`、`ExplorationWheel`、`ExplorationCast` 的键位名称保持不变，不改用户已保存的自定义设置。检查了当前模组键位注册，无重复默认键；U/I/K/L 在本地五种预置键盘与 UI 中可用。此键位修正尚未运行组合构建，待后续同包验收。

## PHOB-53 听风、燕朝梁与精元权威接线

从 PHOB-31 固定的开发提交 `09133a2d89969606fb74999e1635a11c6b417619` 检出。PHOB-30、33、34、36 的核准提交均为起始 HEAD 的祖先。沙箱内 GitHub 直连失败，本地 `origin/main` 与宿主回执同为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`。

### 共享入口

`DrunkenTwinForms.cs` 将 110–125 交给 `SharedEntryProtocol`。110–117 沿用原帧边界。每个新帧也携带版本 1 和世界会话 GUID。请求多一个四字节递增序号，由连接绑定玩家，随后在主线程检查当前世界、连接和玩家状态。回执仅发给操作角色，客户端入队后再检查世界、连接和本地角色。角色重进后重新同步已保存的领悟、精元和药匣冷却。

| Opcode | 方向 | 载荷字节 |
| --- | --- | --- |
| 118／119 | 客户端请求 | 2，精元档案／选中栏与丹药阶数 |
| 120 | 服务端回执 | 2，丹药阶数与精元当前值 |
| 121 | 客户端请求 | 2，听风动作与参数 |
| 122 | 服务端回执 | 7，听风领悟、脉冲阶数、持续、冷却及方向 |
| 123 | 客户端请求 | 2，角色已存药匣冷却，或 17，选中栏及药匣实例 |
| 124 | 服务端回执 | 2，冷却，或 21，冷却、已用药匣实例、剩余剂量及实际回复 |
| 125 | 服务端回执 | 5，确认玉哨或丹药扣除的物品栏和内容 ID |

破势倍率在 `BossPostureSystem` 对当前交锋首领和成功卸势角色计算，再由 `BossPosture` 扣减真气。精元普攻记账随这次权威武学动作传至其命中和派生弹体。药匣保留原角色冷却标签和物品实例标签，服务端校验当前选中栏、有效生命缺口和剂量后才结算。HUD 与手札读取同一份角色精元快照。燕朝梁继续走既有 Z 键、服务端确认和 6 帧免伤路径。

### 本次回归

开发包为 DrunkenTwinForms `0.10.6`，实际运行 Terraria `1.4.4.9` 和 tModLoader `2026.09.3.1`。测试包 SHA-256 为 `11f9437e598b4bf4870b1d5a87084eb974f8535ff0bd1e1784306b0074e49680`，源码清单 SHA-256 为 `8e147b02ec73fdcd516213168beab808ec598b6ab8860e6b0a6725af33f3d687`，旧世界夹具 SHA-256 为 `7977e4674a7a166e7ab50b4ac9edc44bfb5a47f9a3a540917115616efbb10a6b`。本轮源码提交和日志见 PHOB-53。

- `Build-Mod.ps1 -Verify` 双模组均为 0 错误、0 警告，六组基础专服检查、对招、共享入口、燕朝梁与精元探针均通过。共享入口验证实际 40 → 44 真气扣减、凝神后卸势回复 25、武学多段普攻一次回复 4、药匣一次回复 8，并检查冷却重试、重进和角色范围。
- 同包通过听风、药匣、皮影与界碑专项。界碑覆盖旧世界、两次重载和两组新世界生成。听风核对玉哨两条配方、最近有效未点亮界碑、原版危险感和狩猎标记、8 秒标记与过期。皮影验证成功处决回复 35，复用原有首胜、存档重载和一次处决边界。
- 原版联机伤害消息只有受击目标和伤害结果，服务端缺少物品或弹体身份与单次攻击身份。原版武器及原版主动治疗回精元的可验证覆盖为单人。客户端覆盖为专服进程内探针，真实客户端 HUD、药水自然到期、双端收包和同账号重进仍待实机验证。
## PHOB-54 荒垒与雪原镇守 1× 分镜

由 PHOB-31 固定的 `09133a2d89969606fb74999e1635a11c6b417619` 开始。远端 main 和本地 `origin/main` 同为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`，均在起始提交的历史内。 [源图、锚点与交接](../art/bosses/warden-storyboards.md)

- 用 PowerShell 7 执行 `./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-54/verify`。本次模组版本为 `0.10.6`，实际运行 Terraria `1.4.4.9` 和 tModLoader `2026.09.3.1 stable`。验证包 SHA-256 为 `b0e219b36fc0b3371ec196b068910a11f75b18a178497b464e3b065bbfa66ec3`，构建源码清单 SHA-256 为 `09ccc090228a6a4999a51ce3fef74a5100cb15520b2b4d78baae825cffc07872`。交付提交和本次报告的对应关系见 PHOB-54 验收附件。
- 主模组和 YanyunVerification 都是 0 错误、0 警告。ModValidation 隔离专服的 `DUST`、`HEAVY_LANDING`、`PAIRED_SCHOOLS`、`SIX_SCHOOLS`、`TEST_ITEMS`、`ZUN`、`JINGYUAN`、`POSTURE`、`SHARED_ENTRY`、`SWALLOW_STEP` 十项标记均为 `ALL PASSED`。原有回归覆盖编译、资源入包和既有玩法，当前验收的两场镇守是静态分镜。
- 两份 ORA 的 166／190 层重合成后与四张透明 PNG 逐像素一致，包内对应的四个 `rawimg` 与 PNG 的 RGBA 像素逐字节一致。52 张角色关键格和 22 张特效格通过尺寸、2 像素最小边距、硬边 Alpha 与实体锚点镜像检查。查看了各招式在地牢、荒原和雪地的 1× 对照与灰度对照。
- PHOB-45／46 接入后取样客户端的两侧朝向、帧间节奏、阶段切换、光照与地形遮挡、实判定覆盖、双端时序，以及红、金、寒蚀取消或结束后的画面清理。

## PHOB-39 听风辨位三四重

起点为 PHOB-31 固定的 `e1857b827f57f6bceccac774111973bb4a2c2e1c`。实时远端 main 与 `origin/main` 同为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`，起始提交包含 PHOB-29、PHOB-33 和 PHOB-53 的批准提交。

- 三重的 35 格圆形寻珍在发动时扫描本地物块窗口。宝箱优先，其次生命水晶、稀矿，同级先取最近。矿脉按相邻同类矿块合并，至多两次选择扫描和一次有界连通遍历。方向和坐标由所属客户端接收，3 秒后隐藏提示。四重直接沿用原版洞穴探险标记，原版药水仍按自己的时限结算。
- 121 请求仍为动作和参数两字节。角色资料接受一至四重。122 回执为 17 字节，含已学与生效阶位、剩余时限、方向和最多两处寻珍坐标。玉哨消耗沿用 125 回执。视觉时限随 NPC 的 `ExtraAI` 同步，真气、归属、过期和处决结算均在权威端处理。旧档 `learnedSecondRank` 可直接加载，高阶追加 `windSenseRank`。
- 三重及以上可识破皮影分身招式中的真身和隐身的原版变态人。登记姿态的目标在识破时额外走一次既有破势入口，基础值为 15 真气。四重 6 秒破绽作用于首领、登记姿态的敌怪和指定原版精英。破势取当时有效的最高倍率。皮影处决沿用已成功消费的窗口，以原有处决伤害为基数乘 1.15，取整后随单次伤害结算。
- 回归命令为 `./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-39/build`。听风探针使用同一受测包、固定 TestArena 世界副本及 `PHOB33_WIND_PROBE=1`，验证合成、跨世界阶位、所有者回执、矿脉去重、时限、真气扣减和单次处决。皮影专服脚本用同包跑 `fight` 和 `reload`。源码、受测包完整散列和本轮日志随工单交付。
- 玉哨图标沿用项目现有暗描边与玉质配色。金青风丝、宝箱方纹、晶体菱形、朱红识破眼形与破绽缺口纹按原生像素绘制。分层 OpenRaster 源图位于 `art/wind-sense/`。工单附明暗底 1× 离屏对照。真实游戏中的缩放、药水自然到期和双客户端同步，以后续同包客户端实测为准。

## PHOB-33 听风辨位

从 PHOB-31 已审核的集成提交 `e3a2b28fafe0f4022f5a4808e563f14937439953` 开始。远端 main 与 `origin/main` 均为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`，起始提交包含本轮所需的界碑、真气原型和共享入口。

- Terraria `1.4.4.9`、tModLoader `2026.09.3.1`、DrunkenTwinForms 开发验证包 `0.10.6`。受测包 SHA-256 为 `99f53002508c83428d722e5a67fb0ab2aa7afa9b339c81ce1a40b06f2a9ad0bb`。源码清单 SHA-256 为 `80e0b84a24deba756704ad24ff762881465e9282b1c9ba1af2242c813e2321d0`。
- 本工单副本中运行 `./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-33/final-verify`。主模组和验证模组均为 0 错误、0 警告，五组专服回归、`POSTURE_CHECK`、`SHARED_ENTRY_CHECK` 通过。
- 用同一受测包和旧世界副本运行独立的 `validation/WindSenseVerification`。将该验证模组单独编译并与同哈希主包启用，设置 `PHOB33_WIND_PROBE=1` 后启动固定的 `validation/fixtures/TestArena.wld` 副本。结果为 `WIND_SENSE_CHECK ALL PASSED`，覆盖无碑、最近未点亮碑、点亮和拆除后的筛选、两条原生合成配方、旧档默认、晋升只扣一次、角色数据读写、跨世界进度钳制、脉冲时长和冷却、死亡清理、逐目标且归属施术者的 8 秒破势标记。
- 专服探针模拟所属客户端和远端角色的检测钩子，验证一重不添加透视，二重仅给所属端启用 `dangerSense` 和 `detectCreature`，并保留已存在的药水标记。默认 G 在模块内单独注册，原 X、C、V 注册沿用基线，专服仍通过 X/C 招式和实际 V 触发用例。
- 离屏核对 1× 和 3× 玉哨、金色风丝与暗处红色波纹。两份 OpenRaster 源图的合成像素与游戏 PNG 逐像素一致。Steam 登记没有同哈希包和听风场景，实际客户端画面、双端同步及原版药水自然到期的实机组合覆盖待完成。

共享入口的最小接入范围如下。

- 在 `SharedEntryProtocol` 为 `WindSensePlayer.RequestToServer` 和 `SnapshotToOwner` 接入两个方向的消息。请求交给绑定发送者的 `ReceiveRequest`，玩家首次载入时上传角色已学阶位，后续请求仅提交脉冲操作或背包格号。响应交给拥有者的 `ApplyServerSnapshot`，携带已学阶位、脉冲阶位、剩余持续与冷却帧数、16 档方向。沿用共享入口的连接、世界会话、消息边界、序列和主线程检查。界碑指向只需服务器已有的完整实体表。
- 在权威端实际扣减 NPC 真气处，对已归属攻击者的破势量调用一次 `WindSenseExposure.ScalePostureDamage(npc, player, baseQiDamage)`，将其返回值交给现有真气扣减。当前基线的卸势扣减只有 `BossPosture.TryPerfectParry` 内部的直接扣值，缺少带目标与攻击者的通用入口。专项探针验证了标记和倍率，正式首领扣减待集成。

设计以第 IV.4 节为准。玉哨选铁／铅砧，二重的声波范围取 28 格，24 帧完成扫掠。听风使用独立角色存档布尔值，持续和冷却为当前世界的临时状态。像素造型与分层为项目原创，待实机确认波纹在不同亮度背景和缩放下的可见度。

## 开发回归与发布构建

开发工单在 PowerShell 7 中使用独立沙箱运行无界面专服。

```powershell
./tools/Build-Mod.ps1 -Verify -SandboxDirectory .local/mod-verification
```

`reports/verify.engine.log` 记录尘、樽、六流派、千斤坠和 F6 的实测结果，五组检查通过后写出 `reports/verified-package.sha256`。交付时记录实际验证的源码快照、日志路径和包哈希。`-SkipBuild -Verify` 可在已有包上重跑专服回归。

正式发布引用对应的开发验证记录。从固定源码工作区使用独立发布沙箱，先编译主模组，再打包同一份产物。

```powershell
./tools/Build-Mod.ps1 -SandboxDirectory .local/release
python -B tools/package_mod.py --sandbox-directory .local/release
```

两条命令使用同一个沙箱。必要时用 `-TmlDirectory` 指定 tModLoader 路径。编译成功且源码清单保持一致后，会写出 `reports/source-manifest.json` 和 `reports/compiled-package.json`。编译证明同时记录清单和生成包的 SHA-256。打包脚本还核对工作区源码与清单、包内名称和版本、包完整性、资源及旧包归档。发布时记录源码快照、包内模组版本、tModLoader 版本与完整 SHA-256。


## PHOB-35 v0.11 皮影、界碑和药匣像素复核

在 PHOB-31 确认的开发基线 `cf61b3cfa6d351eb025029ee82c3f626554316ce` 上重绘并重新构建。本轮被测包为 DrunkenTwinForms 0.10.6，Terraria 1.4.4.9，实际引擎 tModLoader 2026.09.3.1 stable。包 SHA-256 为 `c084b460c4742a78ebb1e80daecfd92bd383ee9bcf56f78654d6342954c9b34d`，源码清单 SHA-256 为 `4c75cb1d89e4b185eb98a94d0d5ca996ed6d70dd9738fb3f61bf0ce8ef4d5994`。对应本地交付提交与专服日志见 PHOB-35 验收评论。

| 验证 | 本轮结果 |
| --- | --- |
| 包构建与通用专服 | `Build-Mod.ps1 -Verify` 编译 0 错误、0 警告。尘、樽、六流派、F6 和千斤坠五组全部通过 |
| 皮影与存档 | `SHADOW_PUPPET_CHECK PASS fight / reload`。覆盖红针卸势窗口、双向折返、金段走位与受击、影偶齐射、先金后红、气竭、处决与首胜重载 |
| 界碑与药匣 | `BOUNDARY_STONE_CHECK` 的旧世界、两次重载和两个新世界通过。 `MEDICINE_BOX_CHECK ALL PASSED`，覆盖两档配方、治疗、存档、专服休息门控与补给 |
| 离屏画面与原稿 | 明暗背景的 1× 前后对照及左右动作关键帧见 PHOB-35 附图。灰度对照覆盖针尖、闭环、落地与背身。六个 OpenRaster 原稿可重合成，八张游戏图与包内 RGBA 逐像素匹配。核对刃尖锚点、金环四轴、界碑的 18 像素分块与 2 像素留边 |
| Steam 客户端 | 当前沙箱运行 `Request-SteamValidation.ps1 -List` 时无法读取宿主客户端目录。未取得本包在皮影实战、界碑和药匣场景的 Steam 或双客户端画面 |

红针的亮部起于以本体朝向镜像的梭刃像素，细导线使用权威锁向与当前招式末端。直刺导线 222 像素，折返导线 186 像素，碰撞仍使用原参数和视线检查。金环四轴落在标记点横向 ±126、纵向 ±54 像素，落地银青尘片以同一标记的足点高度为基准。灰色边缘及尘片随生效帧消散。


## PHOB-36 精元模块

从 PHOB-31 核准的 `e3a2b28fafe0f4022f5a4808e563f14937439953` 开发，已核对它包含回执中的 `origin/main`。GitHub 直连受沙箱限制，远端 main 使用 PHOB-31 宿主回执核对。验收源码的模组 Git 树为 `dc726e516ed29f7dd703cd00ac7dced2fd87dc4b`，构建源码清单 SHA-256 为 `fbdb9849c4ac7b197ed724cea57c08506ce443130ddbccfc1ef118ab42dddf40`。

```powershell
./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-36/review
```

使用 Terraria 1.4.4.9、tModLoader 2026.09.3.1 和 `validation/fixtures/TestArena.wld`。测试世界 SHA-256 为 `7977e4674a7a166e7ab50b4ac9edc44bfb5a47f9a3a540917115616efbb10a6b`。主模组和验证模组各为 0 错误、0 警告，日志在沙箱的 `reports/verify.engine.log`。测试包 `DrunkenTwinForms` v0.10.6 的 SHA-256 为 `887902d70310e5355dd8912682ca2b5aa53a22412d59ceb5140d455e0f8fc88c`，与构建证明及专服验收哈希一致。包内已核对两张物品贴图及简中、英文的四份本地化。

`JINGYUAN_CHECK ALL PASSED` 覆盖三份原版配方、两阶上限与扣除、同角色重复服用、独立角色状态、旧档与角色标签读回、三类回精元及重复触发、服务端模块端点的重连状态和只读客户端快照。专服内单人模式探针走了原版物品输入和 `Player.Heal`。尘、樽、六流派、千斤坠、F6、`POSTURE_CHECK` 和 `SHARED_ENTRY_CHECK` 全通过。两张 18×22 透明游戏贴图与各自分层源图的合成图字节一致。

### 阶段整合接口

- 药匣、轻功和奇术在权威结算点使用 `JingyuanPlayer.TrySpend`、`Restore`。手札与 HUD 读取 `Current`、`Capacity` 和 `IsReady`。
- 武器普攻在权威命中点调用 `RewardPrimaryHit`，同一动作共享一个记账标志。完美卸势由 `BossPostureSystem.ResolvePress` 成功标记红光后调用 `RewardPerfectParry`。有效治疗由实际修改生命值的权威点调用 `RewardHealing`，传入治疗前生命值，同一个治疗动作共享标志。联机原版命中和治疗也需要服务端可验证的来源。
- `JingyuanProtocol` 的 118 档案和 119 服用为客户端请求，载荷分别为丹药阶数与当前值、物品栏与丹药阶数。120 为仅发给角色持有者的服务端快照，载荷为丹药阶数与当前值。三种载荷各两字节。共享路由复用版本、世界会话、发送者、连接、主线程和序号校验。档案请求允许角色死亡时初始化，服用请求还校验生存、阶段、选中栏和当前物品。
- 共享路由接入并为这三个 opcode 分向后，再启用 `RoutingEnabled`，卸载时关闭。连接建立时初始档案沿用 Terraria 本地角色存档的信任边界，本次连接的资源变更、丹药扣除与快照由服务端处理。

正式共享封包、燕云战斗回调、HUD 和手札留待阶段整合。真实图形客户端、网络传输和双客户端重连尚未验收。

## PHOB-41 战斗奇术

起始检出为 PHOB-31 固定的 `3f387a20cf1095c08f458a4613f7a37381e8b7b5`。实时远端 main 与本地 `origin/main` 均为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`。已核对两项祖先提交，皮影为 `c61ad88d66b413b86f6611ab6f87b7c9effee247`，精元为 `c2d15c2a88bb2f8b8b420ed6ffd982b00a55e4f6`。本次受测模组源码树为 `816c48927c7128d00fa3c7da9d787a00ae09ee1c`，验证模组源码树为 `f1d4c299477527a81efac783d2aa6888575cea7e`。

```powershell
./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-41/verification
```

以 Terraria 1.4.4.9、tModLoader 2026.09.3.1 和 `validation/fixtures/TestArena.wld` 运行。主模组和验证模组各以 0 错误、0 警告编译。开发验证包 `DrunkenTwinForms` v0.10.6 的 SHA-256 为 `d869c1c65bc98a125baaef194557cdf8d85a20b22d98107aab67e33b052f70a7`。源码清单 SHA-256 为 `e12f71ba66ab287ec1180eae627958e23bf5875802acce00b2e5e91d8912e069`。测试世界 SHA-256 为 `7977e4674a7a166e7ab50b4ac9edc44bfb5a47f9a3a540917115616efbb10a6b`。

`COMBAT_MYSTIC_CHECK ALL PASSED` 覆盖配方、旧档、原版左键读卷、精炼门槛、槽位解锁、精元不足和连点、普通 V/X/C、落地破势、背袭与墙体回退、火焰视线阻挡、双角色酒火归属、四击只爆一次、狮吼击退与减伤、金身吸收和溢出、保护时限及 PvP 边界、畸形载荷、角色槽复用和客户端快照。尘、樽、六流派、千斤坠、F6、精元、燕朝梁、对招及共享入口回归均通过。多人端点证据来自专服进程内的服务器和客户端模式探针。

两张游戏贴图在受测包内，简中和英文共 20 份本地化与源码逐字节匹配。像素预览在 1× 深浅底上检查六术前摇／命中／收势、左右翻转和爆燃。两份分层 ORA 重组结果与对应 PNG 像素一致。官方公测介绍用于确认落钟与酒火联动的题材，侧视造型和帧序依据本模组玩法重新绘制。 [燕云十六声公测奇术介绍](https://www.yysls.cn/news/official/20241228/37780_1203099.html)

### 阶段整合接口

- 手札读取 `CombatMysticPlayer.SlotCount`、`SelectedSlot`、`Equipped`、`LearnedRank` 和 `EffectiveRank`。设置槽位统一调用 `RequestEquip`，其权威端已校验界碑距离、首领战、有效重数和单术禁止重复装配。
- 共享路由拟将 130、131 分配给 `CombatMysticProtocol.ReadRequest`，132 分配给 `ReadSnapshot`。130 是 5 字节角色档案，131 按动作带 1–9 字节，132 是 7 字节持有者快照。须复用现有版本、世界会话、连接、精确帧边界、序号和主线程校验，并在精元路由接通后启用 `RoutingEnabled`。卷轴扣除使用现有服务端物品槽同步口。
- 双客户端验收需覆盖卷轴持有者的物品栏回执、腾跃及闪移的所属端移动同步，以及原版怪物／环境受击的所属端减伤、吸收和抗击退同步。当前奇术防护由权威端 `ModifyHurt` 结算。后续首领掉落可复用相应卷轴类型，当前阶段提供指南列出的可达配方。

Steam 登记查询在验证客户端目录因本任务权限受阻。实际画面和双客户端联机待在上述开发包 SHA 对应的场景复验，覆盖 H/J、左右动作、爆燃归属、卷轴同步和两种护身能力。

## v0.4.1 构建与验证

2026 年 11 月 23 日在 `D:\Project\YanyunTerraria` 使用 Terraria 1.4.4.9、tModLoader v2025.12.3.0 构建。模组编译结果为 0 错误、0 警告。同一份安装包在 v2025.12.3.0 与本机 Steam 版 v2026.09.3.1 上通过了尘、樽和测试快捷键的引擎验证。游戏包随附樽系虎头和粒子贴图。

### 测试快捷键

通过实际的 `ProcessTriggers` 模拟按下绑定键，角色身边生成 11 个掉落，恰为本模组每种实体物品各 1 个。背包原有物品保持原样。验证还覆盖长按、死亡和服务端触发的条件。

### 破竹·尘

| 项目 | 引擎中验证的行为 |
| --- | --- |
| 合成与入口 | 原版配方库中有手札、伞和绳镖。原版 `Player.ItemCheck` 可触发左键投伞和右键按下蓄力。无界面测试直接提交松开输入，验证实际投掷角度。 |
| 基础伞 | 有偏轴敌人移动时，飞伞沿出手方向直行，命中位于路径上的目标。空投也完成去程后返手。 |
| 蓄力与武学技 | 右键按下时指向右方，移到上方再松开，蓄力伞仍向右投出。武学技三次沿原方向串行，快速插入普通投掷时仍每人最多一把在飞。 |
| 地形与接伞 | 飞伞穿过石墙，墙后的史莱姆实际掉血。回程穿过同一堵墙，点按接伞获得强化，随后可重新投掷。 |
| 半途消失 | 在玩家频繁远移并切换武器时，飞伞经过 210 次原版回程更新仍存在。玩家停下后，伞在手边结束并释放名额。地图边缘改为折返，玩家死亡清理飞伞。 |
| 幻影与换位 | 在有效命中点留下可用幻影，第一次换位时玩家与幻影的位置互换。两者之间加实体墙后再按技能，玩家留在原位并转为旋伞。 |
| 绳镖与多人归属 | 两个玩家实体给同一敌人分别施加失魂。一方叠至四层后响指造成实际伤害，清除自己的层数，另一方的层数保留。 |
| 手札与成长 | 验证领悟和突破的消耗、材料不足时的原子性、心法槽解锁、保底修为、首胜奖励只发一次、低阶段世界限幅、双武器锻造及前缀保留。角色和武器状态均经过存储回读。 |
| 探索与历练 | 在丛林停留六秒取得调查奖励，继续停留不会重复领取。世界升档时即使仍在同一地形，也能重新调查。有效战斗奖励的 90 秒间隔通过验证。 |
| 联机请求与显示位置 | 服务端接受与快捷栏相符的出招请求并限制每人一个飞伞名额。模拟客户端在一段时间内沿轨迹穿墙，仍能跨过原飞行物寿命。 |

### 破竹·樽回归

原有验证同时通过，包括八个合成配方、醉意和酒痕阈值、拳法六段、易武、双刀派生、卸势、刀气、多段命中与隔墙判定。验证实际调用原版命中流程，并检查史莱姆生命值、连招和资源的变化。

多人归属与出招测试使用同一专服里的两个玩家实体。双图形客户端的手感和高延迟表现仍待实机体验。

### 当时的构建与打包命令

```powershell
./tools/Build-Mod.ps1 -Verify
python -B tools/package_mod.py
```

本次发行的日志保存在 `.local/verification/v0.4.1`。常规验证使用独立测试世界的副本，日志包含 `DUST_CHECK ALL PASSED`、`ZUN_CHECK ALL PASSED` 和 `TEST_ITEMS_CHECK ALL PASSED`。

安装包的 SHA-256 为 `3bb0e60f47bda14b341c2c349f4399073b339497cf8602c8235e1b2d81c52e02`。 [v0.4.1 归档包](../archive/packages/DrunkenTwinForms-v0.4.1.zip)

## v0.4.2 构建与验证

2026 年 11 月 23 日根据固定源码快照在 `D:\Project\YanyunTerraria` 构建，基线为 Terraria 1.4.4.9、tModLoader v2025.12.3.0。模组编译结果为 0 错误、0 警告。

同一份 `DrunkenTwinForms.tmod` 分别在 tModLoader v2025.12.3.0 和由本次任务复制到 D 盘隔离快照的 Steam 版 v2026.09.3.1 运行 `./tools/Build-Mod.ps1 -Verify` 验收，第二次使用 `-SkipBuild`。两次尘、樽和测试快捷键验证的 25 条逐项摘要一致，均报告 `DUST_CHECK ALL PASSED`、`ZUN_CHECK ALL PASSED` 和 `TEST_ITEMS_CHECK ALL PASSED`。两份引擎日志均未出现 `ERROR` 或 `FATAL`。

双引擎验证包的 SHA-256 为 `7d7290ee8ad072dc8a42579dc7b681245f668b7da91eec0edf75552ba6cf87a1`。本次验收报告保存在 `.local/verification/v0.4.2`，旧发行包及其归档分别核对过 SHA-256，归档内部保留原始 `DrunkenTwinForms.tmod` 文件名。[v0.4.2 归档包](../archive/packages/DrunkenTwinForms-v0.4.2.zip)

## v0.5.0 六流派源码验证

2026 年 11 月 23 日，用 tModLoader v2025.12.3.0 编译模组与引擎验证模组，均为 0 错误、0 警告。同一份隔离构建在 v2025.12.3.0 和 Steam 版 v2026.09.3.1 的专服测试世界中通过四组检查。

| 检查 | 引擎验证结果 |
| --- | --- |
| 樽 | 实际左键出招，X 命中后可换拳或双刀接强化 C，点按后的落斩、八斩和升级追击自动完成 |
| 尘 | 回旋伞穿墙，去回两程分别命中，自动返手。验证了回程加宽、折返点伞影、绳镖聚怪和世花追加扫击 |
| 霖、玉、翊、虹 | 验证了队友治疗、撑伞减伤、追踪与穿透、风道加速、鼓击减轻击退、锁定方向的虹剑剑气和虹枪后撤 |
| 通用动作 | V 点按卸势，每次窗口抵消一部分受击。三把伞共享一个部署位，切武器时保持，换伞时收回 |
| 江湖手札 | 验证十二武器及手札的制作配方、逐件锻造、缺料时保留材料、拒绝旧请求及换件请求，四件旧武器的类型、前缀、锻造档可保存、回读 |
| F6 | 在单人输入模拟中，通过原版掉落实例验证了十二件武器和一本手札，共 13 个物品 |

两份引擎报告位于 `.local/six-schools-resume-20261123/final-build/reports` 与 `.local/six-schools-resume-20261123/steam-build/reports`。两份报告中的验收构建 SHA-256 一致，为 `5cf09880dc6bcf2e89a8231e9502eaf22a6b69fc0423a3bc4d2cb39f822fce1a`。同时核对了十二件武器的游戏贴图资源和简中、英文的本地化键。

Steam 版客户端在 960 × 720 的简中测试世界实际加载了十二件武器的贴图，显示出招提示并打开手札。截图确认武器列表、切换箭头、关闭和升级按钮的文字居中。点击两件同名霖扇的切换按钮后，手札选中了背包中的第二件。截图和客户端日志位于 `.local/six-schools-resume-20261123/client-smoke`。

多人相关场景使用引擎中的多个玩家实例与服务端封包。双客户端实机联机和延迟表现待验证。当时的正式安装包为 v0.4.3。

## v0.6.0 樽双刀尺寸复验

2026 年 11 月 24 日以开发源码 v0.6.0、tModLoader v2025.12.3.0 执行 `./tools/Build-Mod.ps1 -Verify -SandboxDirectory .local/zun-scimitar-size-20261124`，模组、验证模组构建成功，专用服务器回归通过。匹配日志 `.local/zun-scimitar-size-20261124/reports/verify.engine.log` 记录了 `ZUN_CHECK ALL PASSED`，覆盖双刀前后手独立命中、强化出招、排队期间移动仍保持世界落点、落点冲击及墙体阻挡。

同一验收构建通过 `Start-ValidationClient.ps1` 在静音客户端加载测试世界。左右两种朝向均确认大刀、小刀和各自的刀尖火星按 85% 比例绘制。客户端日志 `client-check.log` 和实机截图 `scimitar-size-preview.png` 位于 `.local/zun-scimitar-size-20261124/reports`。

隔离验收包为 v0.6.0，SHA-256 为 `2b60546adad588c75210603c274b7c948bdab84dcbc88b319ff8dee71bf52fef`。正式安装包元数据仍为 v0.6.0、tModLoader v2025.12.3.0，SHA-256 为 `fe8c9d727037943aeda373c5bfb89ed040215fe3836475d0bc25d1932220c25a`。本次未替换正式包。

## 2026-11-24 F6 千斤坠快速获取验证

使用 tModLoader v2025.12.3.0，对 v0.6.0 开发源码固定快照执行 `./tools/Build-Mod.ps1 -Verify -SandboxDirectory .local/f6-jin-charm-20261124 -ModSource .local/f6-jin-charm-20261124/source/DrunkenTwinForms`。模组和验证模组均编译通过。专服日志 `.local/f6-jin-charm-20261124/reports/verify.engine.log` 记录 `TEST_ITEMS_CHECK ALL PASSED (14 native item drops)`，确认单人点按 F6 会掉落十二件武器、一本江湖手札和一件千斤坠挂坠。尘、六流派和千斤坠检查也通过。

樽系检查未满足「下坠路径在抵达落点前消耗印记」的断言，因此五组专服检查未全部通过。

## 2026-11-24 樽双刀蛇印与双蛇追击回归

以 v0.6.0 开发源码和 tModLoader v2025.12.3.0 执行 `./tools/Build-Mod.ps1 -Verify -SandboxDirectory .local/zun-snake-20261124`。模组与验证模组构建成功，尘、樽、六流派、千斤坠和 F6 五组检查均通过。专服日志位于 `.local/zun-snake-20261124/reports/verify.engine.log`。

X 在实际命中的存活敌人中选择最靠近准星的一名挂印。专服验证了标记归属、多节敌人的共享标记、目标槽位复用和墙体阻挡。强化 C 在仅路径命中、仅落点命中以及两处都命中的场景中，每枚蛇印均只触发一组双蛇追击。

用 `Start-ValidationClient.ps1` 启动静音客户端，确认左右挥砍的长短蛇影、跟随目标的盘蛇印、两条蛇的不同进场方向和命中的 PixelFX。路径场景的主招和两次蛇击出现在第 149、154、160 帧，落点场景出现在第 297、303、309 帧。每组的两次蛇击均相隔六帧。客户端日志和实机截图位于 `.local/zun-snake-20261124/reports` 下的 `client-check.log` 和 `snake-preview.png`。

两次专服验收和静音客户端使用同一份隔离构建，SHA-256 为 `54982c87c0d331a2b54ee6ad613599083698e85ac4e11b0f430e064a5feac507`。当时 v0.6.0 正式安装包的 SHA-256 为 `fe8c9d727037943aeda373c5bfb89ed040215fe3836475d0bc25d1932220c25a`。

## v0.7.0 正式发布与验证

2026 年 11 月 24 日，将 v0.7.0 固定源码快照 `.local/release-v0.7.0/source/DrunkenTwinForms` 以 Terraria 1.4.4.9、tModLoader v2025.12.3.0 编译并运行专用服务器验证。构建和五组检查均通过，日志位于 `.local/build/reports/verify.engine.log`。验证覆盖樽双刀普攻、蛇印归属、路径与落点追击、樽拳虎头招式、虹剑剑气、六流派、尘系、千斤坠和单人 F6 的 14 个原版掉落物。

静音客户端按项目启动器实际加载同一验收包，哈希与专服构建一致。双刀路径场景的主招和两次蛇击出现在第 149、154、160 帧，落点场景出现在第 297、303、309 帧，已检查 99 张客户端帧。日志位于 `.local/release-v0.7.0-client/client-check.log`。

已发布包的 SHA-256 为 `b7ff29d5903d37b6be93e32cb44796ec8f60845a1cc766d018f96c2e0f143356`，包含 54 项资源，适用 tModLoader v2025.12.3.0。旧 v0.6.0 包以原始 `DrunkenTwinForms.tmod` 文件名保存在 [v0.6.0 归档包](../archive/packages/DrunkenTwinForms-v0.6.0.zip)，归档内文件 SHA-256 为 `fe8c9d727037943aeda373c5bfb89ed040215fe3836475d0bc25d1932220c25a`。当前可安装包为[DrunkenTwinForms.tmod](../releases/DrunkenTwinForms.tmod)。

## 2026-11-24 开发版双刀普攻节奏验证

开发源码中的双刀普攻周期为 25 帧。前手第 6–10 帧挥斩，后手第 14–18 帧反斩。专服确认两次命中在第 6、14 帧，满 25 帧可以再次起手。樽、尘、六流派、千斤坠及 F6 的检查均通过，日志位于 `.local/zun-blade-tempo-20261124/reports/verify.engine.log`。

用静音客户端对照实测，v0.7.0 发布包的近身两刀在第 5、9 帧命中，长按每 17 帧起手。调整后两刀在第 6、14 帧命中，长按每 25 帧起手。对照日志和动图位于 `.local/zun-blade-tempo-20261124/reports` 下的 `client-check-17.log`、`client-check-25.log` 和 `blade-tempo.gif`。

本轮开发源码验收构建的 SHA-256 为 `da5d0a58a7690728bc19bd285e27f2304561cf4982c6c95f0b4e709318c07689`。普攻节奏调整列入待发布改动。

## 2026-11-24 开发版双刀普攻画面调整验证

以开发源码 v0.7.0 和 tModLoader v2025.12.3.0 执行 `./tools/Build-Mod.ps1 -Verify -SandboxDirectory .local/zun-blade-visual-20261124`。模组和验证模组构建成功，尘、樽、六流派、千斤坠及 F6 五组专服检查均通过。日志位于 `.local/zun-blade-visual-20261124/reports/verify.engine.log`。

专服确认双刀两次普攻分别在第 6、14 帧命中，25 帧后可以再次起手。X 挂印与未命中、带印目标路径和落点追击、强化空中冲击及墙体阻挡均通过。同一构建在静音客户端向左右各完成前后手两斩。画面确认贴刀长短蛇影已移除，刀尖分别在两次挥砍中出现 PixelFX 火星。实测命中为第 6、14 帧，长按每 25 帧起手。日志和截图位于 `.local/zun-blade-visual-20261124/reports` 下的 `client-check.log` 和 `blade-preview.png`。

候选包位于 `.local/zun-blade-visual-20261124/Mods/DrunkenTwinForms.tmod`，SHA-256 为 `5b289e31546fbca4d32de68009d976f76c67ad1be4ac594e8fc9cda6046beba9`。已发布 v0.7.0 安装包 SHA-256 仍为 `b7ff29d5903d37b6be93e32cb44796ec8f60845a1cc766d018f96c2e0f143356`。

## 2026-11-24 开发版玉系武器与翊扇联动验证

用 Terraria 1.4.4.9、tModLoader v2025.12.3.0 在任务沙箱构建 v0.7.0 开发源码，并以同一候选包运行五组专服回归。尘、樽、六流派、千斤坠和 F6 均通过。候选包 SHA-256 为 `aa862c0e868f9b75e11374ca181fd4ba8f124719f1ec90d3c51cac75f297c98f`。

玉扇用例覆盖短蓄扣魔、站在石地上发出的龙卷贯穿、风墙拦箭矢与月亮领主眼球、风刃升档、冲刺遇墙、沉默，以及同队翊扇击飞后的追击。用例检查原版箭和魔法飞弹的易伤结算、世花滞骨全类型增伤，以及世花派生一次命中十名带标敌人。

玉伞用例覆盖蓄力跃起、实际命中攒繁花、炮弹组回花与连中、低档换扇或铜短剑、肉后自由换手、繁花归零回到原伞、共享部署位，以及世花伞弹命中回魔和吸血。

同一候选包在 tModLoader v2026.09.3.1 静音隔离客户端通过 `YU_KIT_CLIENT ALL PASSED`。通过原版物品输入验证玉扇左键龙卷和右键派生、玉伞左键粉弹，并在画面中确认风墙、炮弹连中、繁花显示、挂伞换扇和自然收回。

两台隔离客户端实连本机专服加入同色队伍。第一名玩家发出翊扇 X，专服给目标施加浮空。第二名玩家收到浮空并请求玉扇派生，实测该次追击对目标造成 24 点伤害。随后第二名玩家挂起玉伞，繁花由 120 减至 85，专服和两台客户端都观察到了切扇。

## v0.8.0 正式发布与验证

2026 年 11 月 24 日，以固定的 v0.8.0 源码快照在 Terraria 1.4.4.9、tModLoader v2025.12.3.0 构建。尘、樽、六流派、千斤坠和 F6 五组专服回归均通过，包含玉系联动和单人 F6 的 14 个原版掉落物。

同一安装包在 tModLoader v2026.09.3.1 静音客户端完成樽双刀普攻验收。原生输入的两次命中分别发生在第 6 帧和第 14 帧，长按每 25 帧起手，共捕获 64 张验证画面。玉扇、玉伞和翊扇的单人与双客户端联动见上一节。

v0.8.0 包含 54 个打包条目，SHA-256 为 `d44cd0b260066865190e7b1891aae74d53c18136d98d9a99598e69c140b58926`。[v0.8.0 归档包](../archive/packages/DrunkenTwinForms-v0.8.0.zip)

归档中的 v0.7.0 包与原安装包 SHA-256 `b7ff29d5903d37b6be93e32cb44796ec8f60845a1cc766d018f96c2e0f143356` 一致。[v0.7.0 归档包](../archive/packages/DrunkenTwinForms-v0.7.0.zip)

## 2026-11-24 开发版玉系开荒耗魔验证

Terraria 1.4.4.9 的引擎数据中，火花魔棒、紫晶法杖、Thunder Zapper、魔刺分别耗 2、5、7、10 魔力。以初始 20 魔力为预算，玉伞基础档可完成普攻、粉炮和挂伞，玉扇基础档可完成龙卷与派生。

开发候选包在 tModLoader v2025.12.3.0 通过尘、樽、六流派、千斤坠和 F6 五组专服回归。玉伞普攻和粉炮实击后可用最后 6 魔力挂伞，起手保留已攒繁花。29 繁花时施放失败且保留魔力，30 繁花时第一发自动粉弹可以命中，耗尽后收回原伞。玉扇实击龙卷和派生后余 6 魔力，地牢派生耗 5 魔力。

同一候选包在 tModLoader v2026.09.3.1 的静音简体中文客户端通过 `YU_STARTER_HUD PASS`。实际画面核对了繁花不足时挂伞灰显、魔力不足时粉炮灰显、粉炮命中攒到 120 繁花后两招亮起。

## 2026-11-24 开发版樽双刀强化 C 跃起高度验证

以 v0.8.0 开发源码在 tModLoader v2025.12.3.0 执行 `./tools/Build-Mod.ps1 -Verify -SandboxDirectory .local/zun-blade-lift-20261124`。模组、验证模组构建成功，尘、樽、六流派、千斤坠及 F6 五组专服回归均通过。日志位于 `.local/zun-blade-lift-20261124/reports/verify.engine.log`。

强化 C 在起跳阶段从角色中心升高 74 像素。低顶用例中，角色升到实心顶棚下沿时停止上升，随后冲到鼠标世界落点。排队中的强化 C 在角色横移 46 像素后仍保留原落点。提高起跳后，验证靶上移以继续覆盖仅路径命中、仅落点命中和两处均命中三种蛇印追击。

在 tModLoader v2026.09.3.1 的同一静音客户端场景中，对照 v0.8.0 发行包与开发候选包。开阔地面跃升从 52.8 像素提高到 73.8 像素，两种命中场景的鼠标落点误差均为 0.0 像素。开发版的路径和落点命中均触发了两次蛇击。对照日志位于 `.local/zun-blade-lift-client-20261124/client-baseline.log` 和 `.local/zun-blade-lift-client-20261124/client-check.log`。

本次验证候选位于 `.local/zun-blade-lift-20261124/Mods/DrunkenTwinForms.tmod`，SHA-256 为 `ce366745e363789afa8e1b4448bee6c49d5f76fd63650b6766364615568e477c`。正式 v0.8.0 安装包 SHA-256 仍为 `d44cd0b260066865190e7b1891aae74d53c18136d98d9a99598e69c140b58926`。

## 2026-11-24 开发版无名武学验证

以 v0.8.0 开发源码和 Terraria 1.4.4.9、tModLoader v2025.12.3.0 执行 `./tools/Build-Mod.ps1 -Verify -SandboxDirectory .local/multica/PHOB-3/verification`。模组、验证模组构建成功，尘、樽、六流派、千斤坠和 F6 五组专服回归均通过。引擎日志位于 `.local/multica/PHOB-3/verification/reports/verify.engine.log`，验收包 SHA-256 为 `f8c39f4ef8412f83484008cdfe1535cabc75a036f4e2b58473781e1a0c35ae59`。

六流派回归逐项检查无名剑 90/60/30 帧蓄力、流云或减伤触发三道齐射、地牢蓄力脉冲与护甲暴击加成、世花每 30 帧重发；X 的失衡、基础三斩护盾、肉后居合突刺与 10% 伤害回血、世花 X/C 释放无敌；特殊护盾减伤及世花每 30 帧回血。无名枪检查 120 帧起转、流云缩短起手、移动与耗魔、地牢弹道格挡、普通敌人定身与首领减速、肉后周围定身和灼烧火圈、世花定点火圈，以及 C 冲刺和伤害护盾。

本轮未做客户端画面逐帧检查；上述结果来自 tModLoader 专服中的引擎回归。未新增像素素材，沿用现有动作与贴图。工单附件下载被运行环境对 `static.multica.ai` 的网络限制拦截，验收依据为工单正文列出的完整规格；正式 v0.8.0 安装包未改动。

## v0.9.0 正式发布与验证

2026 年 11 月 25 日，使用 Terraria 1.4.4.9 和 tModLoader v2025.12.3.0 构建固定源码快照 `.local/multica/PHOB-3/release-v0.9.0/source/DrunkenTwinForms`。模组和验证模组构建成功，尘、樽、六流派、千斤坠与单人 F6 五组专服回归均通过。六流派回归覆盖无名武学和玉系开荒耗魔，樽系回归包含双刀强化 C 起跳与低顶棚碰撞。日志位于 `.local/multica/PHOB-3/release-v0.9.0/reports/verify.engine.log`。本次发布验证使用无界面专服。

正式包包含 54 个打包条目，SHA-256 为 `897a31cb7f2106ae94801b97a8c998923458e7804fc2598cdb35015fbf145233`，与专服验证包一致。[v0.9.0 安装包归档 ZIP](../archive/packages/DrunkenTwinForms-v0.9.0.zip)

## 2026-11-25 玉扇贴身普攻修复验证

用与 v0.9.0 正式包相同的模组源码复现。原生左键向左、向右攻击时，玉扇龙卷都漏掉与角色重叠和贴身的目标，仍能命中前方 185 像素处的目标。同样的贴身用例中，霖扇和翊扇均通过。复现日志位于 `.local/multica/PHOB-3/fan-contact-baseline/reports/verify.engine.log`。

修复后以 Terraria 1.4.4.9、tModLoader v2025.12.3.0 运行 `./tools/Build-Mod.ps1 -Verify -SandboxDirectory .local/multica/PHOB-3/fan-contact-verification`。模组及验证模组构建成功，五组专服回归全部通过。验证覆盖三把扇子的左右贴身命中、原有普通攻击距离和每次攻击对同一敌人仅命中一次。玉扇贴身命中施加滞骨且每次释放耗魔 6 点，一格厚的墙挡住龙卷及其伤害。验证使用无界面专服。

工单验收测试包的模组版本为 v0.9.0，SHA-256 为 `1453a5216d576c13a13300323c6f91c39baeb0996577d6673530c05d72cefa25`。日志位于 `.local/multica/PHOB-3/fan-contact-verification/reports/verify.engine.log`。

## 2026-11-25 武器判定、收招与可破坏物件验证

用上一轮 v0.9.0 验收包复现霖扇 C 收招时点按一次左键后普攻丢失。复现日志位于 `.local/multica/PHOB-3/combat-contact-baseline/reports/verify.engine.log`。修复后，霖扇 C 和玉扇 X 收招时的一次原生左键会在技能结束后出招，保留点按方向。专服还验证了换武器取消预输入，以及无名剑蓄力需要继续按住左键。

命中和近战有效帧的刃光共用攻击路径。向左右两侧分别验证霖扇、尘绳镖、翊鼓普攻与无名枪 X，范围内的靶受伤，范围外的靶未受伤。十二件武器的普攻逐件通过原版植株裁切用例。玉扇另通过完整陶罐、藤条与蘑菇植株的破坏用例，实心支撑和一格墙后植株维持原状。

在 Terraria 1.4.4.9、tModLoader v2025.12.3.0 上构建并运行五组专服回归，全部通过。测试包模组版本 v0.9.0，SHA-256 为 `26ae4bee2cf13a30ab15094af3d13edd51991dd343f426c6b7bc67f5c4babd08`。专服日志位于 `.local/multica/PHOB-3/combat-contact-verification/reports/verify.engine.log`。图形客户端的 Steam 登录检查未通过，实机画面尚未验收，客户端日志位于 `.local/multica/PHOB-3/combat-contact-client/client-check.log`。

## 2026-11-25 尘伞定点与飞行贴图

在 Terraria 1.4.4.9、tModLoader v2025.12.3.0 下执行 `./tools/Build-Mod.ps1 -Verify -SandboxDirectory .local/multica/PHOB-7/verification`。模组与验证模组构建成功，五组专服回归全部通过。尘伞用例按下 C 后移动准星，验证手边、近处、中距、540 像素边界及超距折返。近距用例还在出手前移动人物。近处与中距用例以实际落点为中心放置圈内、圈外各一只史莱姆，后续用普通投掷触发共鸣，仅圈内目标受伤。原有穿墙、往返命中、接伞及世花扫击也通过。引擎日志位于 `.local/multica/PHOB-7/verification/reports/verify.engine.log`。

验收测试包为 `DrunkenTwinForms` v0.9.0，SHA-256 为 `83aba4cf089e9b1f6f8400b4d5cf28624220a300f8655496c2a477e9795669ce`。已检查 24×24 像素源图和 48×48 透明游戏贴图，包内包含飞行纹理。运行 `./tools/Start-ValidationClient.ps1 -SandboxDirectory .local/multica/PHOB-7/client` 时，客户端因 Steam 登录检查退出，左右方向的游戏内画面和真实联机仍待验收。客户端日志位于 `.local/multica/PHOB-7/client/client-check.log`。

图形客户端复验步骤

1. 在单人开放场地按 F6 取得尘伞。定住角色，分别把准星放在约 5 格、18 格、33¾ 格（540 像素）和 45 格处，点按 C 后立即移开准星。每次等真伞返手再试。前三次检查伞影与按键时准星重合，最后一次检查伞影停在原方向约 33¾ 格处。
2. 在近、中距的落点旁各重复一轮，把假人放在离飞行直线约 6 格的位置，另在约 10 格处放一只。待 C 的真伞返手后用左键沿原路径掷伞，观察落点附近的假人出现伤害数字，以及远处的假人未受共鸣伤害。
3. 向左、向右分别用左键和 C 掷伞，观察去程和回程的伞面始终朝上、伞柄在下方。

### PHOB-7 粉紫油纸伞

使用 Terraria 1.4.4.9、tModLoader v2025.12.3.0 执行 `./tools/Build-Mod.ps1 -Verify -SandboxDirectory .local/multica/PHOB-7/oil-paper/verification`。主模组和验证模组构建成功，尘、樽、六流派、千斤坠与 F6 五组专服回归通过。隔离构建为 v0.9.0，SHA-256 为 `c25a7e492ceb88ddc0d3b4b5204bf2822305bc4f49a078dfe0f144f78a5fe430`，与 `reports/verified-package.sha256` 相符。

物品原图为 26×26，飞行和伞面原图均为 24×24。已核对三张贴图的透明边缘、2 倍像素放大及包内每个像素的 RGBA 值。霖伞与玉伞共用的部署纹理逐字节比对一致。

静音客户端在 Steam 登录检查处停住，日志位于 `.local/multica/PHOB-7/oil-paper/client/client.engine.log`。图形复验时按 F6 取得尘伞，先检查背包图标，再按上方第 3 步观察左右往返时的粉紫伞面、直柄与垂穗。点按 X 和 C，分别观察旋伞和共鸣伞影上的梅枝。

### PHOB-7 飞行旋转

使用 Terraria 1.4.4.9、tModLoader v2025.12.3.0 执行 `./tools/Build-Mod.ps1 -Verify -SandboxDirectory .local/multica/PHOB-7/spinning-umbrella/verification`。模组编译为 0 错误、0 警告，五组专服回归通过。隔离构建为 v0.9.0，SHA-256 为 `61f084e642306fb8ce37eed1898043ef8c9d9de265afa487c68f6cae8597263b`，与 `reports/verified-package.sha256` 相符。

飞行源图从上到下排列八张 24×24 帧，导入和打包后的帧为 48×48。已逐帧比对源图、图集、包内 RGBA 和循环动图，检查透明边缘与竹柄位置。每帧显示 3 个游戏刻，每圈 24 刻。

静音客户端在 Steam 登录检查处停住，日志位于 `.local/multica/PHOB-7/spinning-umbrella/client/client.engine.log`。实机复验时，按 F6 取得尘伞，左右各用左键和 C 投掷一次，观察伞面朝上、竹柄竖直，以及折返时伞骨、梅枝和垂穗继续循环。

## PHOB-9 牵丝翊重做

在 Terraria 1.4.4.9、tModLoader v2025.12.3.0 上运行 `./tools/Build-Mod.ps1 -Verify -SandboxDirectory .local/multica/PHOB-9/acceptance`，模组及验证模组构建成功，尘、樽、六流派、千斤坠与 F6 五组专服回归通过。六流派用例覆盖翊扇的蓄力、两段往返、浮空、三段扇风、阵内满流风、最多五个目标的追击、免耗魔储风及世花吸血和风蚀。翊鼓用例覆盖点按和蓄力、定身沉默与解缚、雅韵上限、队友护盾、鼓阵吸血、三次主动敲击、世花五次额度、悬停、主动终止和超时补敲。

验收测试包为 `DrunkenTwinForms` v0.9.0，SHA-256 为 `6d3ae714ab3fc17018c432076b863fd15bbee810e057ddfdf3e48ab27e28a3b7`，与 `reports/verified-package.sha256` 一致。包和日志分别在 `.local/multica/PHOB-9/acceptance/Mods/DrunkenTwinForms.tmod` 和 `.local/multica/PHOB-9/acceptance/reports/verify.engine.log`。

腰鼓为 18×12 透明像素源图，包内 36×24 贴图按原图逐像素放大，均已核对。静音客户端启动于 `.local/multica/PHOB-9/client`，启动日志记录 Steam 登录检查失败，尚未进入世界验收画面和真实联机。客户端日志位于 `.local/multica/PHOB-9/client/client.engine.log`。

图形客户端复验时，可在单人世界按 F6 取得翊鼓，左右各点按及长按一次左键，观察腰鼓朝向、飘带甩动和带尾碰地。对怪群用普攻接右键和 X 二段攒满雅韵后，按 C 起飞，观察悬停、上下移动时飘带摆动，以及主动敲击和超时补敲的黄色光圈。

## PHOB-3 无名剑外观

在 Terraria 1.4.4.9、tModLoader v2025.12.3.0 上构建固定源码快照 `.local/multica/PHOB-3/sword-art/source-final/DrunkenTwinForms`。无名剑蓄力时长、连发、C 剑气、碰撞与射程均通过现有专服用例。尘、樽、六流派、千斤坠和 F6 五组回归通过，日志位于 `.local/multica/PHOB-3/sword-art/final-verification/reports/verify.engine.log`。

四张透明像素源图在 `art/hong`。逐像素核对了游戏贴图的 2 倍放大，并确认四张贴图均进入隔离构建。离屏预览核对了左右朝向、反重力时的贴图翻转，以及剑气沿左右、上下和斜向飞行时的白色刃心、淡蓝弧光与拖尾变化。

tModLoader v2025.12.3.0 和 v2026.09.3.1 的图形客户端均未通过 Steam 登录检查，画面与联机待实机验收。日志位于 `.local/multica/PHOB-3/sword-art/client/client-check.log` 和 `.local/multica/PHOB-3/sword-art/client-steam/client-check.log`。复验时按 F6 取得无名剑，选中后观察左右转身时的佩剑，边移动边按住左键观察前手握剑，放开并换栏确认佩剑随选中状态切换。分别朝左右、上下和斜向发剑气，观察淡蓝弧光沿本次发射方向拖曳。点按 C 和在世花档持续按住左键可复验起手和重复发射的特效。

## v0.10.0 正式发布与验证

本版纳入 PHOB-3、PHOB-7 与 PHOB-9。使用 Terraria 1.4.4.9 和 tModLoader v2025.12.3.0，从 `.local/multica/PHOB-10/source` 的固定快照构建主模组和验证模组。五组专服回归全部通过，日志位于 `.local/multica/PHOB-10/verification/reports/verify.engine.log`。

- 尘系覆盖尘伞 C 在近处、中距、540 像素边界及超距的定点、以实际落点为中心的共鸣，以及尘伞往返和绳镖回程。
- 六流派覆盖玉扇贴身命中、左右攻击范围、技能收招预输入、原版陶罐与植物裁切、无名剑蓄力与剑气，以及翊扇的流风追击、储风和翊鼓的束缚、引爆、护盾与飞行敲鼓。
- 樽系验证普攻时序、双蛇追击和强化 C。千斤坠与 F6 用例通过，F6 生成十二件武器、江湖手札和千斤坠挂坠，共 14 件。
- 发布脚本核对固定源码清单、中英本地化和打包贴图尺寸。正式包包含 59 个条目，SHA-256 为 `1f1d2e2007032230e60b891ef4839951162d9db21a200d6e4760cb67aca51865`，与专服受测包相同。 [v0.10.0 安装包归档 ZIP](../archive/packages/DrunkenTwinForms-v0.10.0.zip)

图形客户端在进入测试世界前停在 Steam 登录检查，日志位于 `.local/multica/PHOB-10/client/client.engine.log`。无名剑佩剑和剑气、尘伞旋转、翊系武器动作和特效的实机渲染，以及真实多人联机仍待验收。

## PHOB-3 无名剑点按与蓄力调整

以 Terraria 1.4.4.9 和 tModLoader v2025.12.3.0 构建 `.local/multica/PHOB-3/sword-tap/source-final/DrunkenTwinForms` 的固定源码快照。尘、樽、六流派、千斤坠及 F6 五组专服回归通过。六流派用例验证了原版左键点按的单次近身伤害、技能收招预输入、未充满时松手取消、左键与 C 在出波前改变准星和角色位置、强化三道剑气相隔 5 帧及松手后的完整连发。基础、肉后和世花档的蓄满时间及世花持续发射均通过。日志位于 `.local/multica/PHOB-3/sword-tap/final-verification/reports/verify.engine.log`。

剑气图集 `src/DrunkenTwinForms/Assets/HongSwordWave.png` 为 128×64，中心白色刃心由 8 个源像素收窄至 5 个。离屏核对了弧光透明度、多方向剑气及平举时的护手光圈。图形客户端停在 Steam 登录检查，实机动画和真实联机仍待验收。日志位于 `.local/multica/PHOB-3/sword-tap/client/client-check.log`。

## v0.10.1 正式发布与验证

PHOB-11 将 PHOB-3 的无名剑点按与蓄力调整纳入正式包。以 Terraria 1.4.4.9 和 tModLoader v2025.12.3.0 构建独立发布工作区的固定源码快照。主模组和验证模组均成功编译，尘、樽、六流派、千斤坠和 F6 五组专服回归通过。日志位于 `.local/multica/PHOB-11/verification/reports/verify.engine.log`。

六流派回归验证了点按只命中一次近敌、技能收招预输入、部分蓄力可取消、左键与 C 发射前移动并改变准星、强化三道剑气同向且间隔 5 帧，以及发出第一道后松手仍能完成连发。基础、肉后和世花的蓄力阈值及世花持续发射也通过。

发布脚本核对了固定源码清单、中英本地化和打包贴图尺寸。正式包包含 59 个条目，SHA-256 为 `76c9cdaef48d8b7abd7584da3c68209882f5776a9a9ad71cd569f33c0af61e45`，与专服受测包一致。 [v0.10.1 安装包归档 ZIP](../archive/packages/DrunkenTwinForms-v0.10.1.zip)

图形客户端在进入测试世界前停在 Steam 登录检查。无名剑动作、护手光圈与剑气画面的实机效果，以及真实联机仍待验收。日志位于 `.local/multica/PHOB-11/client/client.engine.log`。

## v0.10.2 正式发布与验证

PHOB-13 在 v0.10.1 基线上纳入 PHOB-3 的无名剑动作与特效调整。挥剑和出波移除折线及剑身前的直线，左键和 C 蓄力时蓝白颗粒向护手汇聚，X 先收剑屈臂蓄势，再向斜上方突进挑斩。

以 Terraria 1.4.4.9 和 tModLoader v2025.12.3.0，从 `.local/multica/PHOB-13/source/DrunkenTwinForms` 的固定快照构建。主模组和验证模组均成功编译，尘、樽、六流派、千斤坠和 F6 五组专服回归通过。日志位于 `.local/multica/PHOB-13/verification/reports/verify.engine.log`。

无名剑 X 用例分别覆盖左、右朝向和正、反重力。前 6 帧蓄势期间无位移和命中，第 7 帧前上方突进并先命中低处目标，随后命中高处目标并叠加一层失衡，身后的目标未受击。左键点按、蓄满以最新准星出波、强化剑气三连发和 C 短蓄用例也通过。

发布脚本核对了固定源码清单、中英本地化和打包贴图尺寸。正式包包含 59 个条目，SHA-256 为 `9460611e12b57c373a848e55be559bb46c331b8ae622e6c83f622cce87ca23ca`，与专服受测包一致。 [v0.10.2 安装包归档 ZIP](../archive/packages/DrunkenTwinForms-v0.10.2.zip)

使用同一份包启动静音图形客户端，日志报 `Please ensure Steam is logged in and running.`，启动在进入测试世界前终止。PHOB-3 开发时已离屏预览粒子汇聚及左右上挑弧光。本次正式包的游戏内动作、特效及真实联机仍待验收。客户端日志位于 `.local/multica/PHOB-13/client.engine.log`。

## PHOB-14 直接编译与打包验证

以 v0.10.2 发布提交 `6408c3ccb0aa3db2064b055d4449c8baf59ea2a9` 为基线。以下第一条命令在独立工作区 `.local/multica/PHOB-14/checkout` 运行，第二条命令在包含相同模组源码、预置 v0.10.1 安装包的 `.local/multica/PHOB-14/acceptance/package-fixture` 运行。

```powershell
./tools/Build-Mod.ps1 -TmlDirectory ../../../tModLoader -SandboxDirectory ../acceptance/release-acceptance
python -B tools/package_mod.py --sandbox-directory ../release-acceptance
```

两条命令均以退出码 0 完成。编译为 0 错误、0 警告，发布沙箱只生成主模组和编译报告，运行时的 `server.log` 哈希和修改时间未变化。产物为 `DrunkenTwinForms` v0.10.2，tModLoader v2025.12.3.0，含 59 个条目。编译证明记录的包 SHA-256 为 `cbd273f50100b4afd0a9aea53164a8a7c1b0e721c8de682f868716e88d82ef67`，与沙箱编译产物和打包输出的哈希一致，两份文件逐字节相同。隔离目录中生成的 v0.10.1 归档与原 v0.10.1 包逐字节一致。正式安装包保持原样，验证包仅留在本机。

移除编译证明、替换为另一个同版本包、改动源码清单、改动工作区源码、预置错误旧包归档，以及尝试用不同产物替换同版本包，打包命令均以退出码 1 拒绝。已有证明的沙箱在重新编译失败后撤掉旧证明和旧产物，打包同样被拒绝。结果见 `.local/multica/PHOB-14/acceptance.log`。

在另一个沙箱 `.local/multica/PHOB-14/acceptance/development-verify` 实际运行了 `-Verify` 和 `-SkipBuild -Verify`，两次均通过尘、樽、六流派、千斤坠和 F6 五组检查。两次验证的包 SHA-256 均为 `e452220283fdec966fc052d09af226ba0f9e3684604149eadb4b693e57417a6f`，与该沙箱的编译证明一致。控制台记录分别保存在 `.local/multica/PHOB-14/development-verify.log` 和 `.local/multica/PHOB-14/development-verify-skip-build.log`。

## PHOB-3 无名剑两段 X 与蓄力瞄准

在 Terraria 1.4.4.9 和 tModLoader v2025.12.3.0 上，对 `.local/multica/PHOB-3/sword-two-stage/source-final/DrunkenTwinForms` 的 v0.10.0 开发源码快照构建。开发受测包 SHA-256 为 `9c7c1f88ec28112762b6c5a3e309796bc71662ad45dc96d7d91e0eed2a8a1f11`。尘、樽、六流派、千斤坠和 F6 五组专服回归通过，日志位于 `.local/multica/PHOB-3/sword-two-stage/final-verification/reports/verify.engine.log`。

- 第一次按 X 举剑沿准星冲刺，冲刺位移持续 10 帧，空旷地名义距离约 118 像素。回归检查斜向速度和命中、冲刺中提前按键、第一段结束后重新按键、1.5 秒窗口过期和换栏取消。
- 第二段在第 6、21、36 帧依次发动下斩、上挑、下斩。每次挥剑持续 8 帧。回归检查左右与正反重力下的命中先后和升降位移，也验证了贴地起手的小跳、三斩的等额伤害护盾、肉后回血和世花无敌。
- 左键和 C 蓄力时在出波前移动角色并改变准星，确认剑先转向，随后确认剑气沿蓄满时的方向发出。

离屏核对了四个准星方向的持剑姿势及左右两侧的三斩弧光。图形客户端停在 Steam 登录检查，实机画面和联机待验收。日志位于 `.local/multica/PHOB-3/sword-two-stage/client/client-check.log`。

## v0.10.3 正式发布

PHOB-15 从 GitHub `main` 的 v0.10.2 提交 `6408c3ccb0aa3db2064b055d4449c8baf59ea2a9` 整合 PHOB-3 的两段 X、蓄力瞄准及相关回归用例，以及 PHOB-14 的发布工具。模组源码 Git 树为 `f28bebf6f99eb05d20ff14758582ee9af8e0bde1`。

在独立发布工作区按 PHOB-14 流程直接编译主模组并从同一沙箱打包。编译结果为 0 错误、0 警告。正式包沿用内部名称 `DrunkenTwinForms`，包内版本为 v0.10.3，使用 Terraria 1.4.4.9、tModLoader v2025.12.3.0，含 59 个打包条目。正式包、编译产物和编译证明中的 SHA-256 一致，均为 `9594d9f867a6135f0719ab41c9b5da09cd7ae62e6eadc1cd6ff5811e67d9978d`。源码清单 SHA-256 为 `fd108a5dd101a3fd1ea649e4425fc5f8f5e89776b4b543c6995e55d395bdfb65`。v0.10.2 归档内的安装包与上一版发布提交逐字节一致。 [v0.10.3 安装包归档](../archive/packages/DrunkenTwinForms-v0.10.3.zip)

编译日志、源码清单和编译证明位于 `.local/multica/PHOB-15/release-build-final/reports/`，打包记录位于 `.local/multica/PHOB-15/package.log`。发布阶段只编译并打包，专服结果引用上节 PHOB-3 的开发受测包。实机画面和联机仍待验收。

## v0.10.4 正式发布

PHOB-16 从 GitHub `main` 的 v0.10.3 提交 `ee886c7e7abce3d76584b7bedd61a4f85a3882f1` 整合 PHOB-3 的无名剑剑尖弧光、无名枪红白钢枪与特效，以及 PHOB-7 的三把伞贴图和挂伞绘制。无名剑第一段冲刺、第二段三斩、1.5 秒触发窗口和蓄力瞄准沿用 v0.10.3。此次继续使用基线内的专服验证用例。

三个 v0.10.0 开发受测包均通过尘、樽、六流派、千斤坠和 F6 五组专服回归。已核对纳入文件的源码清单和受测包 SHA-256。以下报告目录均相对于 `.local/multica/`。

| 开发交付 | 专服回归与画面核对范围 | 受测包 SHA-256 | `verify.engine.log` 所在目录 |
| --- | --- | --- | --- |
| PHOB-3 无名剑弧光 | 专服覆盖双按 X、三斩、反重力和触发窗口。离屏核对七个朝向的剑尖与弧光亮端 | `ce81cfdd50ef5ed2c3fb9bc2e47a3fbbd1aa0b2bfd55d55533e470581a3aed78` | `PHOB-3/sword-arc-length/verification/reports/` |
| PHOB-3 无名枪 | 专服覆盖起转、流云、耗魔、地牢弹道格挡、肉后跟随火圈和世花定点火圈。离屏动图展示举枪到蓄力、带火转枪、火圈和枪风 | `17a66b0cd5a80341c12b3d85507b294a9b225e0132521a1b82bbfb43e73d3ff1` | `PHOB-3/spear-art/final-verification/reports/` |
| PHOB-7 尘伞、霖伞、玉伞 | 专服覆盖尘伞定点共鸣、霖伞随行治疗和玉伞挂伞射击。离屏核对五份贴图的透明边缘、帧格和竹柄对齐 | `afdb957f197ffccf22e34cc1f4cd0a0e4d7e2d079c8d242768fdfdf26c482ac9` | `PHOB-7/wide-canopies/verification/reports/` |

尘伞飞行图集的八帧压低伞冠并展宽伞沿。霖伞和玉伞各新增一张 54×54 背包图标和一套挂伞图集。三套图集均由八个 56×48 透明帧从上到下排列，每三帧游戏更新切换一格。无名枪的持枪图为 112×22，枪尖火焰图集由六个 24×16 帧横排，枪风为 112×24。

按 PHOB-14 流程在独立工作区从模组源码 Git 树 `6c70313a7b5328c06c2ce9346a355ed68cc0bffd` 直接编译主模组并从同一沙箱打包。编译为 0 错误、0 警告。正式包名为 `DrunkenTwinForms`，包内版本为 v0.10.4，使用 Terraria 1.4.4.9、tModLoader v2025.12.3.0，含 64 个打包条目。正式包、编译产物与编译证明的 SHA-256 均为 `700fa7b9b823752905bdf9725d511ca3af30358ed8c03b69fc34dfadfdae5b36`。源码清单 SHA-256 为 `8e04377e594c7b472f3b0ab69f03cd4394d4aaf716a5ffaab58d61f84026152a`。v0.10.3 归档包内的 `.tmod` 与基线提交逐字节一致。 [v0.10.4 安装包归档](../archive/packages/DrunkenTwinForms-v0.10.4.zip)

编译日志、源码清单和 `compiled-package.json` 在 `.local/multica/PHOB-16/release-build/reports/`，打包记录在 `.local/multica/PHOB-16/package.log`。发布阶段使用上表的开发回归结果。各开发客户端均停在 Steam 登录检查，正式包的客户端画面和实际联机待验收。

## v0.10.5 正式发布

PHOB-18 以 v0.10.4 提交 `e5cdd08c1fbe3395e2d9d986791f2a070e93108e` 为基线。先合入 PHOB-3 的无名枪 X 银白枪锋和 C 红白枪芒，再合入 PHOB-17 的九件武器贴图和分帧特效。PHOB-17 的开工清单与 PHOB-3 的无名枪 X、C 交付清单一致，共用绘制文件按这一顺序合入。三把伞的动作、键位、判定及联动沿用正式基线。

| 开发交付 | 五组专服回归及实机证据 | 开发受测包 SHA-256 |
| --- | --- | --- |
| PHOB-17 九件武器像素更新 | 五组通过。20 张新贴图及关键帧在离屏图中复核。开发日志在 `.local/multica/PHOB-17/final-verification/reports/` | `d19a33717d6b31ab41e87228b7cf67b8600b24e6ede35cb7774eacfa74f84f73` |
| PHOB-3 无名枪 X、C | 五组通过，包含 X 命中与火圈、C 冲刺命中。相同哈希的开发包经 `nameless-spear` 静音场景进入测试世界，X、C 均命中练习靶并各捕获一张 960×720 截图。开发日志在 `.local/multica/PHOB-3/spear-skills/verification/reports/`，实机回执在同一任务的 `steam-client-acceptance/7b1175973bf64df399262ca4aa92fdac/` | `b8628af5b4143b89e812562ae00d3b40e329166a935892f899e6aa8a6704e4dd` |

在独立发布工作区从模组源码 Git 树 `678f40fbb22347b6af1f9556a1295a8145042646` 执行 `./tools/Build-Mod.ps1 -Verify -TmlDirectory ../../../tModLoader -SandboxDirectory ../release-build-final`。主模组和验证模组均为 0 错误、0 警告。尘、樽、六流派、千斤坠和 F6 五组通过，覆盖三把伞的动作、无名枪命中与火圈、翊系联动，以及 F6 原生掉落的 14 件物品。

用 `python -B tools/package_mod.py --sandbox-directory ../release-build-final` 打包同一份产物。包内名称为 `DrunkenTwinForms`，版本为 v0.10.5，使用 Terraria 1.4.4.9、tModLoader v2025.12.3.0，包含 72 个条目。编译证明、专服受测包和正式包的 SHA-256 均为 `e5f5907204ddb8e0da9f0cddfdb6d3dd67e52f156e1971db30c49ce0754ef9b3`。源码清单 SHA-256 为 `7d17fdbd2e3ffd7816d3adc4242583637ac4552fe00e6a7dbdf53443f4a22478`。归档 ZIP 内的 v0.10.4 安装包与基线发布文件逐字节一致。 [v0.10.5 安装包](../releases/DrunkenTwinForms.tmod) · [v0.10.4 安装包归档](../archive/packages/DrunkenTwinForms-v0.10.4.zip)

`build-mod.stdout.log`、`build-YanyunVerification.stdout.log`、`verify.engine.log`、`source-manifest.json`、`compiled-package.json` 和 `verified-package.sha256` 位于 `.local/multica/PHOB-18/release-build-final/reports/`。本轮 Steam 入口在列出登记构建时返回 `Path does not exist`。正式 v0.10.5 的图形客户端和实际联机待验收。

## v0.10.6 工坊发行

以私有 GitHub `main` 的 v0.10.5 发布提交 `b622e55b5678a3b50e3d8feb84365993fef72ae5` 为源码基线。此次发行候选仅推进版本元数据并补上 tModLoader 发布器必需的 `author = LazyDog`，没有更改武器逻辑、贴图或配方。源码清单 SHA-256 为 `6906282cbe1f92371655c482d763560aee4c9182b11f39194f7e77c90a8f8da8`。

使用 Steam 安装的 tModLoader stable `1.4.4.9+2026.09.3.1` 构建。主模组和验证模组均为 0 错误、0 警告。尘、樽、六流派、千斤坠和 F6 五组专服回归全部通过。固定世界为 `validation/fixtures/TestArena.wld`，SHA-256 为 `7977e4674a7a166e7ab50b4ac9edc44bfb5a47f9a3a540917115616efbb10a6b`。验证日志和源码清单位于 `.local/publication-20261129/verification/reports/`。

发行包为 `DrunkenTwinForms` v0.10.6，tModLoader 包版本字段为 `2026.9.3.1`，包含 72 个条目。SHA-256 为 `c7ebde6a67a19114e64e65f8b3f60cec36e2b5fc62326ddf1a651877f67d3d13`。包内 `Info` 确认作者为 `LazyDog`。为避免公开具体开发目录，编译时使用 `R:\src\DrunkenTwinForms` 通用路径。Portable PDB 的 78 个文档项都指向该通用盘符，项目名、任务目录和用户目录均未命中，`EmbeddedSource` GUID `0E8A571B-6926-466E-B4AD-8AB04611F5FE` 记录数为 0。安装包不含 `.cs` 源文件，包含 PixelFX 的 `LICENSE` 与 `NOTICE.txt`，并带 80×80 `icon.png`。

v0.10.5 安装包归档为 `archive/packages/DrunkenTwinForms-v0.10.5.zip`，玩家指南归档于 `archive/docs/v0.10.5/weapon-player-guide.md`。

2026 年 11 月 29 日由本机 Steam 账号「小坏蛋」提交 v0.10.6。Steam 创建与提交均返回 `k_EResultOK`，条目为 [3847858159](https://steamcommunity.com/sharedfiles/filedetails/?id=3847858159)。匿名详情接口返回公开、标题 `Yanyun Martial Arts`。工坊客户端重新下载的 `2026.9/DrunkenTwinForms.tmod` 与上述测试包 SHA-256 完全一致，`workshop.json` 指向同一条目。内部名、作者 `LazyDog`、版本摘要 `2026.9.3.1:0.10.6` 及 tModLoader 开发者元数据均已读回核对。

北京时间 16:23 的独立访客检查中，SteamCMD 匿名下载此条目返回 `Access Denied`，同一客户端随后成功下载同一游戏的公开对照条目。发布者随后在本人作品页确认平台状态为「此次提交正在等待版务人员批准」，页面提示批准最新版本后才会对其他用户可见。保留此条目，获批后复核访客订阅与下载。

同一发行包在独立世界实机验证了无名枪 X 火圈接 C 突进、无名剑 X 接二段追击，以及尘伞 C 往返分别命中并接回。三段采集均记录逐帧游戏 tick，Windows 音频监测的最大峰值均为零。


## PHOB-34 燕行坠与燕朝梁

从 PHOB-31 已验收的集成基线 `e3a2b28fafe0f4022f5a4808e563f14937439953` 开发。当前模组源码树为 `04d752438ce720cc9f942104e7a2f4bbe1cbcdbe`，验证模组源码树为 `8e3eea1fe1c190d8902caf179e82fb42a60bf736`。开发候选包版本为 DrunkenTwinForms v0.10.6，使用 Terraria 1.4.4.9 和 tModLoader 2026.09.3.1 构建。受测包 SHA-256 为 `47a782fd8e6996cc0417913beab91985d85fc2fa1e58ad4080a83c85709c0796`。

```powershell
./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-34/verification
```

主模组和验证模组均为 0 错误、0 警告。尘、樽、六流派、千斤坠、F6 五组回归，以及 `POSTURE_CHECK`、`SHARED_ENTRY_CHECK` 和 `SWALLOW_STEP_CHECK` 全部通过。燕朝梁用例覆盖双世界配方、原版普通移动、靴翼资源、平台重置、墙体碰撞和双下下坠。金光用例采用已审核对招原型，调用原版伤害入口验证冲刺第 6 帧免伤、第 7 帧受击。专服用例验证装备、一次离地一次冲刺和按请求玩家确认，模拟多人客户端验证匹配确认前后的移动和免伤。日志、源码清单和包验证凭据位于本任务沙箱的 `verification/reports/`。

原创燕行坠图标为 28 × 32。燕朝梁青玉残影有四张 48 × 32 的透明帧，按聚拢、展开、回收和消散排列，离屏 1× 检查包含两种朝向和两种背景。图层源图位于 `art/swallow-step/`。图形客户端与双客户端联机待验，Steam 登记查询时验证脚本无法访问本机 `D:\Tools\YanyunSteamValidation\client`。实机复验场景为空中接靴翼、左右残影与金光窗口、两名玩家各自触发燕朝梁及旁观端画面。

## PHOB-19 六派武学开发验证

开发工作树的起点为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`（v0.10.6）。`b622e55b5678a3b50e3d8feb84365993fef72ae5`（v0.10.5）为其祖先。两点之间的改动保留 PHOB-17 和 PHOB-3 的玩法与贴图，主要涉及工坊版本元数据、安装包和说明。开发快照以本轮 `source-manifest.json` 的文件哈希为准。其 SHA-256 为 `f295cd40bd43776c2f3410c231fb8f8da4e34fda1647e3ff0c832adb485768c1`，已逐文件与当前源码核对。

在专用任务沙箱执行如下命令，使用项目登记的 Steam tModLoader 运行时副本与固定世界 `validation/fixtures/TestArena.wld`。

```powershell
./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/multica/PHOB-19/steam-2026.09.3.1 -SandboxDirectory .local/multica/PHOB-19/final-verification
```

Terraria 1.4.4.9、tModLoader v2026.09.3.1。主模组和验证模组均以 0 错误、0 警告编译。尘、樽、原六派、千斤坠、F6 与新增六派六组专服检查全部通过。引擎加载了 23 件武器的原版配方、手札逐件锻造和 25 件 F6 掉落。新增 99 次输入命中覆盖 11 件武器的左键、X、C 和入门、地牢、世花三档，地牢档以反向命中校验。成对用例还检验了以下联动。

| 流派 | 专服检查 |
| --- | --- |
| 影 | 分节敌人按根部位计层，同一玩家的流血逐跳扣血，换长枪延续、换剑结算 |
| 霆 | 右键在同一件武器上切架，地牢锋锐费用、重架单次格挡、反刺与实体墙限制 |
| 威 | 战意跨兵器，世花盾只挡 PvE 一击，枪吼增加原生仇恨但保留首领目标，陌刀重斩扣战意 |
| 钧 | V 侧滑卸下敌击、换陌刀蓄砸消耗刀势、移动打断保留资源 |
| 风 | 绳镖优先点名最近的命中目标，鼠影命中攒嗔焰值，切双刀释放三击 |
| 鸢 | 绳镖拉小怪，命中首领时玩家靠近，鹰助跨武器累积天志，满值砸拳 |

测试包内名 `DrunkenTwinForms`，模组版本 `0.10.6`，包内 tModLoader `2026.9.3.1`，SHA-256 为 `321994e43bb3cdf857ed02a3d16bbb25e20bec99a01953288488b87df6f67791`。记录位于 `.local/multica/PHOB-19/final-verification/reports/`，含 `source-manifest.json`、`compiled-package.json`、`verified-package.sha256`、`verify.engine.log` 和两份编译日志。

按 PHOB-17 的方式制作了背包图标、左右持握与起手、作用、收尾关键帧。28 张游戏 PNG 分属 11 张物品图标、11 张武器持握和 6 张 512×768 特效图集。已核对 `art/paired/` 可编辑源图与游戏贴图间逐像素的 2× 最近邻关系，以及包内 28 个纹理的尺寸、透明通道和不透明像素颜色。离屏总览和六张关键帧位于 `.local/multica/PHOB-19/preview/`。

用同一份已校验测试包运行 `./tools/Start-ValidationClient.ps1 -SandboxDirectory .local/multica/PHOB-19/final-client -TmlDirectory .local/multica/PHOB-19/steam-2026.09.3.1`。音效、音乐、环境音均为零，沙箱备有测试世界。客户端在 Steam 登录检查处终止，日志为 `.local/multica/PHOB-19/final-client/client.log`。实机待核对背包和手札布局、每件武器左右遮挡、挥扫及镖头对位、点名图标和鹰鼠协击、地牢与世花完整连段，以及双客户端同步。

### PHOB-19 第二轮像素复修

原稿已保存为本单提交 `35a5ea9889c4890f15bcd2e8c695d8626ae86689`，开工时远端 main、本地 `origin/main` 与原稿基线均为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`。第二轮绘制改动限于独立武学的渲染与源图，保留六派的招式判定、伤害、状态持续时间、多人协议和内容标识。

- 风系绳镖 X 保留实体编绳，压低底绳亮度，在绳上逐段推进像素绳迹。收放以镖尾接绳，亮心跟随镖尖。第 10 帧的判定、命中反馈和目标点名照常由原逻辑产生。
- 霆枪 X 轻架白金细锋从实物枪尖向前延伸，重架保留架枪姿势，在原击点出现厚而短的青钢碎光。两架的作用帧分别为 10、19。世花档无遮挡的伸程分别为 212、110 像素。
- 风与鸢两枚镖的刃口、绳环各有独立剪影，天志手甲补清护腕和指节。双刀后手贴合引擎后手坐标，挥扫发力帧的刃尖短闪按各武器持握纹理取点，并受地形遮挡。复修了 3 张背包图、3 张持握图、2 张特效图集。风、霆图集新增的帧排使画布由 512×768 扩为 512×1024，原有六排逐像素相同。

项目技能的做法用于同背景、同姿势和原大像素前后对照，并另用透明棋盘、深浅底查看风镖接触及霆枪轻重架的四帧源图。离屏证据含 11 件武器的背包与左右持握、六派左键／X／C 关键帧、同世花档霆枪 X 和两段连续对照 GIF。帧注列方向、进度档、作用游戏帧与无遮挡命中几何参数。帧上的人物为离屏示意，范围数值由现有招式表计算。

动作参考核对了网易 2024-12-22 的绳镖公测展示和 2026-10-30 的鸣金·霆预研展示。本模组借鉴出绳及收绳的节奏、轻架快攻和重架反击的读法，并沿用已有侧视动作和原创像素。当前工具无法抽取官网 GIF 的时间戳。 [粟子游尘公测展示](https://www.yysls.cn/news/official/20241222/37780_1201655.html) · [轻重枪武学展示](https://www.yysls.cn/news/official/20261101/37780_1318329.html)

```powershell
./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-19/revision/final-verification
```

独立复制的 tModLoader 运行时文件版本为 `1.4.4.9+2026.09.3.1`。双模组编译均为 0 错误、0 警告。尘、樽、原六派、千斤坠、F6 与新增六派六组专服回归通过，新增武器的 99 次输入命中和各组成对用例再次通过。核对了 28 张游戏 PNG 与编辑源图的 2× 最近邻关系，以及包内纹理的尺寸、透明通道和不透明像素。测试包内名 `DrunkenTwinForms`，模组版本 `0.10.6`，包内 tModLoader `2026.9.3.1`。完整包 SHA-256 为 `e172bfc4b0f03ed4ac7ed8ec368adabbb823b2455c29d111461bb133cd209925`，源码清单 SHA-256 为 `2b7e7ee378e6efb802dcb7fa2d4336f4d08d32aa3ed9e87fc347b6ca6c4ed673`。对应日志与核对清单位于 `.local/multica/PHOB-19/revision/final-verification/reports/`。

Steam 正式请求工具的 `-List` 在访问宿主 `YanyunSteamValidation/client` 时返回路径不可用。当前 SHA 的登记和场景均待宿主复核。实机所需场景为六派背包与左右持握，覆盖入门、地牢、世花，重点录制风绳镖 X、霆枪轻重架 X、鸢镖与手甲、双刀端点和点名持续显示。离屏证据见本单验收附件。

## v0.12 wave1 PHOB-53 组合回归

PHOB-37、PHOB-40、PHOB-41、PHOB-42、键位修正与 PHOB-53 进入同一开发候选。PHOB-53 原始提交 `fe9a713947cf93593e4b25b05e460344e2a5ec33` 保留为候选祖先。药匣代码修复提交 `257d25153478c7ede3ad06afe5643d2ef6e89572` 将高阶药效放在同一权威治疗成功路径：丹霞驱散、碧落护体和乾坤金匣额外回元均由服务端确认；联机客户端先发送请求，再等确认更新生命、剂量和冷却，不做预扣或预回血。服务端同步生命与增益状态，普通有效治疗回 8 精元，乾坤金匣额外回 25 精元并各自去重。探索奇术默认键为 L 选术、K 施展；战斗奇术为 U 施展、I 切槽，G 听风保留。

- 受测源码提交 `257d25153478c7ede3ad06afe5643d2ef6e89572`。源码清单 SHA-256 为 `c0a674a87a402e15370a77377c4a50690cd5cc4dfa45f3529570afc24f258474`；清单逐项与该提交工作树的 `src/DrunkenTwinForms` 文件一致，编译证明中的清单哈希相同。tModLoader 为 `2026.09.3.1`，测试包 SHA-256 为 `79705da5267d1e8b6d9d16d498e74feb05729060cb6621bc29ced428070b8398`。完整记录在 `.local/integration-v0.12-wave1/verify-final/reports/`。
- `Build-Mod.ps1 -Verify` 通过，`COMBAT_MYSTIC_CHECK`、`POSTURE_CHECK`、`SHARED_ENTRY_CHECK`、`JINGYUAN_CHECK`、`SWALLOW_STEP_CHECK` 和 `EXPLORATION_CHECK` 全部通过；99 次旧武器输入及五组既有回归通过。探索检查启用了 `PHOB42_EXPLORATION_PROBE=1`。日志：`.local/integration-v0.12-wave1/verify-final/reports/verify.engine.log`。
- 同包药匣专服探针通过五阶配方、剂量与冷却、服务端丹霞驱散、碧落护体、治疗 8 + 金匣 25 精元和重复请求拒绝；所属客户端仅在模拟服务端回执后更新治疗结果。日志：`.local/integration-v0.12-wave1/probe-medicine-final/20261201-015053-476/verify.engine.log`。
- 同包听风专项通过两种玉哨配方、旧世界界碑选择、升级存档及 8 秒真气标记；日志：`.local/integration-v0.12-wave1/probe-wind-final/20261201-015259-342/verify.engine.log`。同包皮影 `fight` / `reload` 与 `INNER_WAY_CHECK` 通过；日志在 `.local/integration-v0.12-wave1/probe-shadow-final/20261201-015112-152/` 和 `.local/integration-v0.12-wave1/probe-inner-way-final/20261201-015141-840/`。
- 这些联机结果来自独立专服和进程内客户端状态验证，不代表已完成两台真实客户端之间的现场对战；原版武器与原版主动治疗的精元来源识别仍限单人。该开发包未发行。

## PHOB-38 身法第三至五阶

从 PHOB-31 核准的 `e1857b827f57f6bceccac774111973bb4a2c2e1c` 开发，远端 `main` 和本地 `origin/main` 均为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`。已核对 PHOB-29、PHOB-34、PHOB-36 和 PHOB-53 的批准提交均为祖先。以宿主只读设计书第 IV.3 节实现配方和动作链。

```powershell
./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-38/verify-final
```

`ADVANCED_SWALLOW_STEP_CHECK` 检查三阶配方及替代材料，原版瓶类优先和两次连跃，靴翼资源，平台落地、护身和冷却，首领分段去重和气竭，精元单次入账，完美卸势与坠击的燕朝梁重置，以及模拟客户端按冲刺序号接收重置。保留千斤坠、燕朝梁、共享入口、姿态和精元的原有回归。实测构建、包散列与引擎日志随工单验收附件交付。

本单取万钧坠 35 点真气、1.5 秒 25% 减伤。踏月游龙佩按有效闪避和坠击分别回复 8 和 12 精元，联机闪避以服务端实际处理的 `Hurt` 为准。常规 V 卸势在共享 `MartialCombatPlayer.Accept` 成功提交时读取 `SwallowStepPlayer.ParryCooldownReductionTicks`：基础冷却为 165 tick，踏月游龙佩减为 150 tick，其他饰品与无饰品角色保持 165 tick，18 tick 格挡窗不变。共享入口回归覆盖了实际 V 输入。正式联机和图形演出有待客户端实测。

原创像素以燕行坠的现有尺寸及侧视动作作为本模组参考。三佩分别用青玉折翼、长翼和盘龙区分。燕三叠以脚底 52×24 的扇展帧标记起跳，万钧坠以落点 200×48 的宽震波标记接触范围，重置和精元分别用青色回旋与金色龙纹标记。离屏 1× 对照包括深浅背景及倒置重力图形，源图位于 `art/swallow-step/`。本轮未能取得可逐帧核对的原作片段或新包 Steam 客户端回执。

## PHOB-43 江湖手札整备与界碑

起始提交为 `e1857b827f57f6bceccac774111973bb4a2c2e1c`。本工单检出中的 `origin/main` 与 PHOB-31 宿主回执同为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`。回执所列六项依赖提交均可从起点追溯。私库直连在沙箱中无法走完凭据调用。

共享包沿用版本 1、世界会话令牌和连接递增序列。心法使用 130–132，战斗奇术使用 133–135，探索使用 136–137。138 与 139 回传心法操作和物品支出，140 请求界碑动作，141 回传调息后的生命和魔力。客户端请求解码后绑定发送连接与玩家，服务端执行前复核会话、存活状态以及各模块的地点、目标或资源规则。角色成长、药匣和皮影世界首胜沿用现有存档字段。最后一次调息位置与战败重试资格只在当前会话维持。

```powershell
$env:PHOB42_EXPLORATION_PROBE = '1'
./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-43/verify
```

- `PREPARATION_CHECK` 覆盖有效、残缺、重放及过期指令，手札锻造入口由 `DUST_CHECK` 继续回归。心法突破只扣一次材料，怒斩马在蛤蟆功和摄星拿月实际扣费后各返还一次。既有 `EXPLORATION_CHECK` 继续覆盖听风冷却与轮盘共用听风。
- 调息、地图传送、快捷归途、首次挑战、战败重试和首胜后免费再战使用同一测试世界。组合探针覆盖生命与魔力回满、普通负面状态移除、耐药性保留、手持药匣补满、乾坤金匣一次有效治疗回 8 + 25 精元及记录读回。原版首领应拦截界碑操作，旧档进入后可以按既有进度初始化角色与世界。
- 专服与模拟角色验证的范围为权威执行、数据读回和回执处理。真实客户端画面和双客户端同步待宿主验证。本工单的 Steam 查询工具在读取宿主客户端路径时报告不可访问，本轮包尚无正式实机回执。

## 2026-12-01 皮影·幕落选定图重绘

本轮按用户选定的透明图重组 4×6 姿势图集。源图 `art/bosses/shadow-puppet/selected-design.png` 为 1278×1230 RGBA，SHA-256 `b460ea734a661db2241545d160c3851c1a5652f7e75f8397fa29e0c93b12142b`。运行贴图为 640×960，每格 160×160。待机格保留源图造型，攻击姿势变换原图前臂与梭刃，提线随腕点移动；开背姿势以原图衣料遮住正面。`poses.ora` 的图层合成与运行贴图逐像素一致，24 格中有 15 种独立姿势。原分镜和历史图稿继续保留。

- 开发包 SHA-256：`34735e8ed0c1ed15b92dc16806413e2aec199afa117208828e376ce07253d8cb`；源码清单 SHA-256：`8a96b02926c67bc9664a77ca86227e0867c23a83794469e3446b5c7b944c9933`。对清单 463 个模组文件逐项复算，与编译输入一致。tModLoader 运行时 DLL SHA-256 为 `bf2ca4d53512d064fae664170a0d21ecc5e2ed51b5e917d871ec78cc449263e9`。
- `Build-Mod.ps1 -Verify` 的标准构建和专服回归通过。专用皮影探针使用同一包运行 `fight` 与 `reload`，覆盖界碑、传送、红 V、双侧梭刃、影偶、金红招式、处决和首胜修为存档；两阶段均 PASS。构建报告在 `D:\Project\YanyunTerraria\.local\shadow-puppet-redraw-20261201\verify\build-v3\reports\`，专项日志在 `D:\Project\YanyunTerraria\.local\shadow-puppet-redraw-20261201\verify\shadow-puppet-v3\20261201-104738-616\`。
- 同一夹具、世界、tModLoader 与触发节拍的客户端 8 帧前后对照通过，覆盖四个动作；图 1 实机画面为 `D:\Project\YanyunTerraria\.local\shadow-puppet-redraw-20261201\review\shadow-puppet-figure-1-in-game.png`，报告在 `D:\Project\YanyunTerraria\.local\shadow-puppet-redraw-20261201\review\client-check\client\`。这轮没有验证双客户端实战。
