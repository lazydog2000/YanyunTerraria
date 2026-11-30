# YanyunTerraria

《泰拉瑞亚》非官方 tModLoader 模组 **Yanyun Martial Arts**，包含樽、尘、霖、玉、翊、虹六个流派的十二件武器、千斤坠挂坠和 PixelFX 招式特效。江湖手札可查看招式并逐件锻造武器。支持简体中文和英文。

玩家获取模组的渠道为 [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3847858159)。在 tModLoader 中按英文名 **Yanyun Martial Arts** 查找，作者为 **LazyDog**。

## 当前版本

- 当前安装包为 **v0.10.6**，开发源码沿用同一构建版本号。内部名称为 `DrunkenTwinForms`，作者字段为 `LazyDog`，构建基线为 Terraria 1.4.4.9、tModLoader v2026.09.3.1。 [当前安装包](releases/DrunkenTwinForms.tmod)
- v0.10.6 补齐 tModLoader 工坊发布需要的作者元数据，并按 Steam 当前稳定版 tModLoader 重新构建验证，玩法和像素内容沿用 v0.10.5。
- v0.11 开发线已加入听风辨位的一、二重。默认按 **G** 寻找未点亮的界碑，通过听风玉哨晋升二重。 [玩家指南](docs/weapon-player-guide.md#听风辨位v011-开发版)
- v0.10.5 更新樽拳、樽双刀、尘绳镖、霖扇、霖伞、玉扇、玉伞、翊扇和翊鼓的贴图与分帧招式特效。无名枪 X 从枪尖推出带红边的银白枪锋，C 冲刺时红白枪芒沿枪尖向前伸展。
- 樽系包含虎头粒子、训练假人与蛇元素双刀。双刀 X 命中挂蛇印，强化 C 腾空冲向鼠标位置，并以双蛇和 PixelFX 追击带印敌人。
- 双刀普攻周期为 25 帧，前手大弯刀在第 6–10 帧挥斩，后手小弯刀在第 14–18 帧反斩。刀尖 PixelFX 火星跟随挥斩。
- 玉扇、玉伞与翊扇加入浮空联动。玉扇可追击浮空或滞骨目标，玉伞靠繁花维持挂伞射击，翊扇的掷扇追击可以使可控敌人浮空，为自己或队友创造追击机会。
- 虹系的无名剑和无名枪沿用旧模组内部标识，显示名与招式按新设定更新。剑蓄力发射剑气，枪蓄力转枪；两者用流云衔接。

v0.9.0 重做无名剑、无名枪的四档招式。无名剑的地牢蓄力会伤敌，肉后缩短蓄力并将 X 改为居合突刺回血，世花档可持续发射且 X、C 释放期间无敌。无名枪从蓄力转枪发展为地牢格挡、肉后范围定身与火圈、世花枪风。v0.9.0 还降低了玉扇和玉伞的基础耗魔，调整了挂伞所需繁花，并提高了樽双刀强化 C 的起跳高度。

v0.10.0 的玉扇龙卷可命中贴身敌人。近战普攻和无名武学的出招特效更贴合实际攻击范围。技能收招时可预输入一次左键普攻，十二件武器的普攻都可以打破原版可斩断的物件。

v0.10.3 将无名剑 X 拆成两段。第一次按 X 举剑朝准星冲刺，结束后 1.5 秒内再按 X，依次下斩、上挑、下斩，角色随挥剑升降，每斩都带蓝白弧光。左键和 C 蓄力时剑尖随准星转动，蓄满时沿该方向发出剑气。

v0.10.4 将无名剑 X 第二段的弧光亮端贴到剑尖，沿用原先的弧长和粒子间距。无名枪换用独立的红白钢枪图标和持枪贴图，先举枪再蓄势，转枪时枪尖带火并划出银白弧线。X 有持续火圈，世花枪风呈白色长枪形并洒落银色碎粒。

尘伞 C 可在原有射程内按准星定点留下共鸣伞影。往返飞行时扁宽的粉紫伞冠绕竖直竹柄旋转。霖伞与玉伞分别使用浅绿叶纹和淡紫花纹的背包图标，按 C 挂起后各自旋转。

v0.10.0 重做牵丝翊。翊扇以掷扇、扶风法阵和流风追击辅助队友。翊鼓用飘带控场，敲腰鼓攒雅韵，也能飞行并用黄色鼓震打出范围伤害。

## 游玩

左键普攻，点按 X、C、V 分别使出武学技、特殊技和卸势。无名剑、无名枪按住左键蓄力。樽系饮酒在点按 C 后自动完成。玉扇可右键追击浮空或滞骨敌人。单人世界按 **F6**，会在脚边生成十二件武器、一本江湖手札和千斤坠挂坠，共 14 件。武学、特殊技和卸势的键位可在「设置 → 控制 → 模组控制」修改。

翊扇和翊鼓使用右键派生。翊鼓飞行时用方向键移动，向上键或跳跃可升空，松开方向键即可悬停。左键敲鼓，右键提前结束飞行。

手持江湖手札左键打开，查看锻造材料并选择要强化的武器。装备千斤坠挂坠后，在空中快速双点向下键，落地可震击附近敌人。

[完整操作与锻造指南](docs/weapon-player-guide.md)

## 与朋友协作

朋友要直接向仓库推送改动，请在仓库设置中邀请其加入并等对方接受。也可以由朋友 Fork 仓库、在自己的分支修改，再向这里提交 Pull Request。建议按功能新建分支，并在 Pull Request 中附上改动说明和验证结果。

## 历史、原作与验证资料

- [旧版指南与项目归档](archive/README.md)
- [武学研究资料索引](docs/research/README.md)
- [历次构建与验证记录](docs/verification.md)

## 后续开发

| 目录 | 内容 |
| --- | --- |
| `src/DrunkenTwinForms` | C#、本地化和游戏贴图。内部模组名沿用 `DrunkenTwinForms` |
| `art` | 当前美术源图 |
| `docs` | 游玩指南、武学资料和验收记录 |
| `tools` | 构建、验证和发布入口 |
| `validation` | 统一的引擎验证模组与测试世界 |
| `releases` | 当前可安装的 `DrunkenTwinForms.tmod` |
| `archive` | 历史发布和开发资料 |
| `.local` | 隔离运行时、构建输出和测试日志 |

在项目根目录使用 PowerShell 7。将示例目录换成当前任务的 `.local` 子目录，可用 `-TmlDirectory` 指定 tModLoader 安装目录。开发时用独立测试世界运行无界面专服，并记录源码快照、专服日志和验证包的 SHA-256。

```powershell
./tools/Build-Mod.ps1 -Verify -SandboxDirectory .local/mod-verification
```

验证界面或特效时，静音启动器在打开游戏前将测试存档的音乐、音效和环境音设为零。

```powershell
./tools/Start-ValidationClient.ps1 -SandboxDirectory .local/client-verification
```

v0.10.6 使用 Steam 当前稳定版 tModLoader 2026.09.3.1 构建。尘、樽、六流派、千斤坠及 F6 五组专服回归通过，包内作者字段为 LazyDog。整合包 SHA-256、工坊下载校验与实机测试详见[发行验证记录](docs/verification.md#v0106-工坊发行)。

日常交付源码和验证结果。用户明确要求发布时，引用纳入改动的开发验证记录，发布新内容先提升版本号。以下命令在固定源码工作区运行，使用同一个独立发布沙箱。第一条命令只编译主模组，第二条命令根据源码清单和编译证明核对产物，并将旧包归入 `archive/packages`。

```powershell
./tools/Build-Mod.ps1 -SandboxDirectory .local/release
python -B tools/package_mod.py --sandbox-directory .local/release
```

发布工单要求整合回归时，在第一条命令加 `-Verify`，核对 `reports/verified-package.sha256`，然后从该沙箱直接打包。v0.10.5 和 v0.10.6 都使用这条流程。

### 燕云工坊发布流程

从 Multica 项目发行工单运行「准备燕云工坊发布」。Codex 智能体「燕云模组发布」在项目内后台完成版本核对、回归、发行包 SHA-256 和素材交接。由本机 Codex 使用当前已登录的 Steam 发布者 **小坏蛋**，通过 tModLoader 随附的 Steamworks 接口或本机工坊界面更新同一条目 **3847858159**。上传后分别核对平台回执、访客订阅页面、工坊下载包 SHA-256，并将结果记入工单。

首次投稿可用独立 SteamCMD 执行 `+login anonymous +workshop_download_item 1281930 3847858159 validate +quit` 验证访客下载。查看下载结果并复算 `.tmod` 哈希。若平台返回 `Access Denied`，保留原条目，检查当前 Steam 账号的作品确认邮件和审核状态。

B 站和抖音的剪映草稿、实机素材和审片视频保存在 F 盘，媒体缓存和代理文件放在 D 盘。剪映界面操作与最终投稿由本机处理，按工单约定的审片或投稿范围执行。

重新导入伞与绳镖美术时执行 `./tools/Import-DustSprites.ps1`。尘伞的物品、飞行与伞面源图分别是 `art/dust/umbrella.png`、`art/dust/umbrella-flight.png` 和 `art/dust/paper-canopy.png`。霖伞和玉伞的源图在 `art/lin` 和 `art/yu`。三套飞行或挂伞源图均从上到下排列八帧，每帧 28×24，导入时将每个像素放大为 2×2。 [tModLoader 官方 ExampleMod](https://github.com/tModLoader/tModLoader/tree/v2025.12.3.0/ExampleMod)
