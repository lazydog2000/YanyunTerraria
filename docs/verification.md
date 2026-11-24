# 验证记录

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

### 在项目根目录复验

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
