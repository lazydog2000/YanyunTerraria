# YanyunTerraria

本项目的正式工作目录为 `D:\Project\YanyunTerraria`。后续在这个目录开发，使用中文沟通，项目、目录和文件使用英文名。

- 游戏模组在 `src/DrunkenTwinForms`，保留内部名称以兼容旧存档。
- 新增招式时同时更新简体中文和英文本地化。武学资料在 `docs/research`。
- `art` 存放美术源图，`docs` 存放玩家指南和验证记录。
- 设计、修改或评审武器像素图与招式特效时，可以使用本机的 `yanyun-pixel-art` 技能，入口为 `.agents/skills/yanyun-pixel-art/SKILL.md`。绘制武器时先打开《燕云十六声》可辨认的原作图标或整器图，把图片作为生成输入，注明同名武学标识、具体装备或通用器型；用《泰拉瑞亚》原版同类物品校准像素尺寸。动作和特效另找原作官方实机或用户指定的同招式片段，记录版本、作者与时间点，校对握点、方向和特效时序。可复用片段集中记录在本机的 `docs/research/gameplay-motion-references.md`。
- `tools` 存放构建和验证脚本，`validation` 存放引擎回归测试与测试世界。临时构建、验证存档和本机运行时放在 `.local`。
- `releases/DrunkenTwinForms.tmod` 是唯一的当前安装包，`archive` 保存历史版本。
- `wiki` 是简体中文与英文 VitePress 玩家百科；物品数据以发行版为基线，调整条目时检查双语路由、分类分页与既有攻略的链接。
- 新增或修改 Wiki 物品、获取方式、配方或图标时，先读 [Wiki 内容与配方规范](docs/wiki-format.md)。物品详情和专题使用同一套配方数据与组件。
- 提交前用 `git status --short` 核对文件范围。Wiki 源码和 `.github/workflows` 部署配置按项目文件管理，本机技能、内部参考、日志、缓存和临时构建按 `.gitignore` 留在本地。

## 验证

- 开发任务在 PowerShell 7 中执行 `./tools/Build-Mod.ps1 -Verify -SandboxDirectory .local/mod-verification`，用各任务自己的沙箱运行无界面专服，记录源码快照、专服日志与验证包的 SHA-256。
- 独立 tModLoader 副本放在 `.local/tml/<任务>` 等路径；避免绝对路径中有以小写 `runtime` 开头的目录名，因为 tModLoader 编译器会过滤这类路径下的依赖。
- 验证界面或特效时用 `./tools/Start-ValidationClient.ps1 -SandboxDirectory .local/client-verification` 启动，将示例目录换成当前任务的验证目录。启动器会在游戏打开前将测试存档的音乐、音效和环境音设为零。
- Wiki 从仓库根目录执行 `npm --prefix wiki run docs:build`；预览用 `npm --prefix wiki run docs:dev`，打开 `/YanyunTerraria/`。

## 打包与发布

- 日常交付源码修改及验证结果。发行打包、独立功能包或替换已安装模组均须用户明确授权。
- 用户要求发布时，将指定改动整合进同一个 `DrunkenTwinForms` 并引用对应的开发验证记录。发布新内容时推进版本号，在固定源码工作区执行 `./tools/Build-Mod.ps1 -SandboxDirectory .local/release`，再执行 `python -B tools/package_mod.py --sandbox-directory .local/release`。将示例路径换成本次发布的独立沙箱。发布构建只编译主模组，打包脚本核对本轮编译证明、源码清单和安装包。发布到 Steam 创意工坊前，`build.txt` 的 `author` 必须非空，并按用户指定或当前 Steam 稳定版 tModLoader 构建。发布包应检查 `Info`、Portable PDB 文档路径和 EmbeddedSource，避免包含源码快照目录或嵌入源码。
- 发布工单要求整合回归时，在编译命令加 `-Verify`。脚本要求的专服检查通过后，核对 `reports/verified-package.sha256` 并从同一沙箱打包。
- 每次发布只交付一个 `releases/DrunkenTwinForms.tmod`，包含全部流派、饰品与测试快捷键，沿用原内部名称。旧发行包归入 `archive/packages`。

## Multica 日常协作与内测

- 私有 `dev` 是日常集成分支，`main` 是正式发行基线。一张工单对应一项可独立验证的变更；不同工单可以按各自功能范围修改共享源文件。
- 工单开发提交由本机交付入口串行快进合入 `dev`；出现分叉时，在工单分支整合并复验。确认远端回执后，记录实际合入源码 SHA 和验证范围。
- 可从固定的 `dev` 源码 SHA 编译内部测试包，并记录源码 SHA、包 SHA 和验证范围。内部测试包保存在独立沙箱，不替换 `releases/DrunkenTwinForms.tmod`。
- 缺少开发引擎或版本不匹配时，先完成仍可验证的工作并记录限制；开发验证与正式发行验证分别说明。发行仍须用户明确授权，并验证同一发行候选包。
## 说明维护

- 每次项目更新，交付前检查 `README.md`、`AGENTS.md` 和相关 `docs`，同步更新受影响的玩法、键位、开发命令、验证流程及发布说明。
- 核对 README 中的源码版本、当前安装包版本与待发布改动。版本以构建配置和安装包为准，验证结论以对应源码快照的日志为准。
- 现行玩家指南只维护在 `docs/weapon-player-guide.md`。每件武器统一列出游戏内名称、获取方式、左键、X、C、地牢档和世花档。旧版指南归档到 `archive/docs/<版本>/`，同时修正安装包、配图、现行指南和研究资料的相对链接。
