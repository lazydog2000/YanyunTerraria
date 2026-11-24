# YanyunTerraria

《泰拉瑞亚》非官方 tModLoader 模组 **Yanyun Martial Arts**，包含樽、尘、霖、玉、翊、虹六个流派的十二件武器、千斤坠挂坠和 PixelFX 招式特效。江湖手札可查看招式并逐件锻造武器。支持简体中文和英文。

## 当前版本

- 当前安装包和源码均为 **v0.8.0**，内部名称为 `DrunkenTwinForms`，构建基线为 Terraria 1.4.4.9、tModLoader v2025.12.3.0。 [当前安装包](releases/DrunkenTwinForms.tmod)
- 樽系包含虎头粒子、训练假人与蛇元素双刀。双刀 X 命中挂蛇印，强化 C 腾空冲向鼠标位置，并以双蛇和 PixelFX 追击带印敌人。
- 双刀普攻周期为 25 帧，前手大弯刀在第 6–10 帧挥斩，后手小弯刀在第 14–18 帧反斩。刀尖 PixelFX 火星跟随挥斩。
- 玉扇、玉伞与翊扇加入浮空联动。玉扇可追击浮空或滞骨目标，玉伞靠繁花维持挂伞射击，翊扇可以击飞近处可被控制的普通敌人，为自己或队友创造追击机会。
- 虹剑 C 朝锁定方向发出接近两倍角色身高的青白弧形剑气，带有淡色残影。剑气可贯穿路径上的敌人，每个敌人命中一次，碰到实心地形时停止。命中敌人与碰墙有各自的特效。

## 游玩

左键普攻，点按 X、C、V 分别使出武学技、特殊技和卸势。樽系喝酒与虹剑短蓄都在点按 C 后自动完成。玉扇可右键追击浮空或滞骨敌人。单人世界按 **F6**，会在脚边生成十二件武器、一本江湖手札和千斤坠挂坠，共 14 件。武学、特殊技和卸势的键位可在「设置 → 控制 → 模组控制」修改。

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

在项目根目录使用 PowerShell 7。将示例目录换成当前任务的 `.local` 子目录，可用 `-TmlDirectory` 指定 tModLoader 安装目录。日常回归用独立测试世界运行无界面专服。

```powershell
./tools/Build-Mod.ps1 -Verify -SandboxDirectory .local/mod-verification
```

验证界面或特效时，静音启动器在打开游戏前将测试存档的音乐、音效和环境音设为零。

```powershell
./tools/Start-ValidationClient.ps1 -SandboxDirectory .local/client-verification
```

v0.8.0 固定源码快照通过了尘、樽、六流派、千斤坠及 F6 五组专服检查。同一安装包在静音客户端通过双刀普攻节奏验收。玉系联动的实机和双客户端测试见[验证记录](docs/verification.md)。

日常交付源码和验证结果。用户明确要求发布时，发布新内容先提升版本号，再对固定源码快照执行以下命令。验证产物放在默认的 `.local/build`，验收后交付一个 `DrunkenTwinForms.tmod`，旧包归入 `archive/packages`。

```powershell
./tools/Build-Mod.ps1 -Verify
python -B tools/package_mod.py
```

重新导入伞与绳镖美术时执行 `./tools/Import-DustSprites.ps1`。 [tModLoader 官方 ExampleMod](https://github.com/tModLoader/tModLoader/tree/v2025.12.3.0/ExampleMod)
