# 绳镖与皮影画面调整记录

基线为 `0913318fed4ad7b426748558c062d60fefdbe265`，工作分支为 `codex/live-reference-rope-art`。本次修改集中在绘制层，不调整伤害判定、范围、时序、配方、物品 ID 或同步逻辑。

## 参考与改动

- 对照原作「粟子行云」绳镖起手、接触、收势帧（2025-03-22，0.84、1.38、2.70 秒）及普通轻攻击帧（2024-12-22，0.45、0.69、1.79 秒）。只参考动作相位、运动轨迹和亮端分层，未复用原作人物或图元。帧文件见任务目录 `../../../reference/rope-sweep-20250322-{windup,contact,recover}.png` 与 `../../../reference/rope-normal-20241222-{windup,contact,recover}.png`。
- 尘绳镖 X 横扫增加贴随镖头的宽弧与两层淡出尾迹，让亮端落在实际镖头前缘。其他尘绳镖招式保持原绘制。
- 风镖起手、投掷标记与回绳改为随朝向镜像的轻微弧线；标记沿绳移动为单个亮点。风镖之外的绳类维持原直线分段绘制。
- 参考皮影师录像（2023-12-16，67.75、68.50、69.25 秒）中抬刃、落下、消散的相位，为皮影·幕落预警补充贴在梭刃尖端的暖金短亮点，并校正该姿势的绘制锚点。原金色危险环和烟尘保持不变。录像帧见 `../../../reference/puppet-live-20231216-{windup,contact,recover}.png`。

## 验证

- PowerShell 7 独立引擎验证命令：`./tools/Build-Mod.ps1 -Verify -TmlDirectory ../verify/tml-engine -SandboxDirectory ../verify/build-3`。五组默认回归及 DUST、PAIRED_SCHOOLS、PREPARATION、SIX_SCHOOLS、TEST_ITEMS、ZUN 专项通过；完整日志和核对清单位于 `../../../verify/build-3/reports/`。
- 验证包 SHA-256：`01e73f509b976d194d0793a089118ef6a1f09005fadb98c179bcc1b2d54e19a6`；源码清单 SHA-256：`2f13a55242a1e98e8b1b6611baabc035b93da8e6c03fb4a2272b807fe06ac416`。捕获和构建使用同一份引擎快照 tModLoader `2026.09.3.1` / build `26394429`，`tModLoader.dll` SHA-256 为 `bf2ca4d53512d064fae664170a0d21ecc5e2ed51b5e917d871ec78cc449263e9`。另记录 Steam 安装当前观察到 build `27046212`，客户端复拍运行于上述冻结副本。
- 同一测试世界、捕获夹具及 1100×760 游戏画面下完成基线与改稿各 67 帧，阶段触发 tick 一致。基线包为 `c0a2e905e77bf4c9e797fe6a2ee7f2e4692e31c037c763574dfde9af647fe539`，改稿包为上述 SHA。前后尘镖 X、风镖投掷/标记、皮影预警与落地画面及阶段记录见 `../../../client/baseline-shadow/captures/live-reference-rope-art/`、`../../../client/after/captures/live-reference-rope-art/` 和对应目录的 `report.json`、`reports/client.log`。尘镖、风镖接触阶段均实际触发命中；风镖浮动伤害值存在随机差异，本轮只核对触发命中与绘制效果。

本记录涵盖绘制回归和实际客户端捕获，不代表完整手动流程或多人联机验收。皮影画面在测试场景分别固定到举刃预警和落地姿势取样。
