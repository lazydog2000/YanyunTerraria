# PHOB-50 断潮舵匠开发验证

起始检出为 `3f28621f83f9d32762e4030299ff6955a7f5d3ce`。远端 `main` 与 `origin/main` 均为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`，是起始提交的祖先。起始提交包含 PHOB-31 核准的 PHOB-45/46/47 以及 PHOB-55 原稿 `827d31e262c08c33fea4413a7526cb2fc3ced283`，与 PHOB-48 回执一致。

| 证据 | 本轮值 |
| --- | --- |
| 主模组版本 | DrunkenTwinForms 0.10.6 |
| 实际引擎 | Terraria 1.4.4.9，tModLoader 2026.09.3.1 stable |
| 任务引擎 DLL SHA-256 | `bf2ca4d53512d064fae664170a0d21ecc5e2ed51b5e917d871ec78cc449263e9` |
| 主模组源码树 | `3a9ee7dea2cca0ea4b6b4f32428b0f27372a650c` |
| 专项验证源码树 | `32718e707e2468fe57cea3c50bf95aca603b7b62` |
| 编译源码清单 SHA-256 | `b0b29c39ebb2c394307b2136e04f8aaca335d92fe1b3fc30635c1cd15b4f65e4` |
| 同一测试包 SHA-256 | `86f791bb837a996ae684ddf60348e65debf29e6f4888ea2ceb6a9f5d7a0684b4` |
| 组合专服日志 SHA-256 | `bf7d87f126ea1e1b387e3d3f698f90163f3456b697fbd2e0e8bf4506575ddbbc` |
| 断潮舵匠战斗日志 SHA-256 | `c2024f664b41c4d707388576c3ec7c5d04b221fade54053b6c6efa1963638a01` |
| 存盘重启日志 SHA-256 | `49d33dbeeb5262d5e2e522722328f86645ca6024b2a00c4342615c3c20b8853b` |

任务引擎由只读主副本复制，以下两条命令使用本任务的独立沙箱和测试世界。

```powershell
./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-50/build
./validation/BreakwaterHelmsmithVerification/Run-BreakwaterHelmsmithVerification.ps1 `
    -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-50/probe `
    -VerifiedPackage .local/multica/PHOB-50/build/Mods/DrunkenTwinForms.tmod
```

- 组合专服与断潮舵匠专项均通过，主模组和两个探针均以零错误、零警告编译。组合覆盖原界碑、皮影、对招、武学、精元、调律、境界及旧物品读回。
- 专项使用带半砖、单格台阶、原版斜坡和外侧断口的沙地。验证 8 档与已点亮海滩准入、内陆及积液场地拒绝、独立动作 9/10、车轮沿地移动、金光冲车和急停、开炉前两锤与开炉后三锤可逐段卸势、跳过火线和冷区无伤。
- 两个专服进程内玩家验证一次卸势截断整段、原版击中归属、玩家槽重用和不同位置的伤害分歧。将战斗中途的 ExtraAI 读入客户端副本，验证断线重进所需的火区遮罩、地面样本和倒计时，并确认客户端只推进视觉计时。
- 破坏战场和全队失败均触发退场。重试记录绑定本次连接和原界碑，重试清空旧战斗。首胜掉落 7–9 枚，复刷掉落 3–5 枚。停服重新读取世界后首胜标记仍存在。验证潮炉调律匣的材料、工作台、世界进度和四条保证掉落。
- 两张 PHOB-55 图集、地图头像、潮炉余芯和潮炉调律匣的五份包内纹理与 PNG、OpenRaster 合成图逐像素一致。工单附件含明暗底、灰度、左右锚点和地形标记的离屏 1× 合成。真实图形入场、实战画面及双客户端操作待宿主覆盖。按本机流程查询同包 `client-smoke` 登记时，当前沙箱无法访问 Steam 验证客户端目录。

PHOB-51 可以读取 `BreakwaterHelmsmithEncounter.FirstVictory`，订阅服务端 `Started`、`PlayerDamaged` 和 `Ended`，以及读取 `BreakwaterHelmsmithBoss.StartedAtTick` 和查询 `HasParticipated(player)`。伤害事件只报告此首领实际造成的伤害。世界全来源受击可由评级模块按自己的规则继续采集。

终局调律材料内容 ID 为 `DrunkenTwinForms/TidefireCore`，远古操纵机产物为 `DrunkenTwinForms/TidefireTuningCache`。匣子开启后各给一枚已登记的定向调律石，沿用原有铭刻和角色保存流程。
