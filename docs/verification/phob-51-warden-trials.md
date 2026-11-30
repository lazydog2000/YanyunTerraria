# PHOB-51 浴血试剑验证

起点为 PHOB-31 批准的 `8fe1639ca9ce8d13dfb1adc4dbb4965bf9febfd8`。远端 main 与当前检出 `origin/main` 均为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`，已核实均可从起点追溯。五场普通镇守的来源提交也均可达。

## 复验

在 PowerShell 7 用当前检出的独立运行时和工作目录执行。

```powershell
$candidate = ./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-51/build |
    Select-Object -Last 1
./validation/WardenTrialsVerification/Run-WardenTrialsVerification.ps1 -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-51/trials -VerifiedPackage $candidate
```

| 覆盖 | 验证方法 |
| --- | --- |
| 五场解锁、场地和分流 | 在专服真实瓦片与界碑上走动作 0–15 的解析和五场实际挑战入口，核对初次锁定、普通胜利材料、原场地、独立生命／伤害缩放与浴血无材料掉落。 |
| 五首领血量同步 | 逐一调用五个适用首领的现有 `WardenTrialNPC` ExtraAI 钩子，核对试炼满血、受伤恰等普通生命上限时的新客户端状态、进一步受伤，以及同类型槽位回到普通首领后的上限和当前生命恢复。 |
| 计时和受击 | 用引擎 NPC 伤害结算和服务端受击钩子。跨整场保留先前有受击的计数，验证冷却、免疫、完整无伤、恰好到限和超限一 tick。操控引擎 tick 和探针战场以覆盖边界。 |
| 联机作用域 | 在专服模拟四个角色与连接，捕获实际发出的定向结果包，再用接收端解码和更新角色档。包含发起者、参战队友、观战者及断线后复用同一槽的另一角色。 |
| 失败和重载 | 只剩观战者时试剑退场，下一场从零计数。落盘并重新加载真实 `.wld`、`.twld`、`.plr`、`.tplr`，核对各场首胜、角色荣誉、展示选择和旧档默认值。 |
| 美术 | 图集共五列，每列一位镇守，首行为 24 × 24 荣誉牌，下四行为流光帧。深浅底检查用了原大和最近邻放大离屏合成。素材源为 [分层 ORA](../../art/warden-trials/WardenTrialHonors.ora)，游戏使用 [PNG](../../src/DrunkenTwinForms/Assets/Bosses/WardenTrialHonors.png)。 |

探针覆盖服务端与模拟接收端。真实客户端还需检查界碑面板、名牌和流光的绘制，真实双客户端还需检查按键、受击和断线时序。工单附件的当轮报告记录源码提交、验证包和复验结果。
