# PHOB-55 沙幕与海港机关原稿验证

本轮交付碎砾巡使和断潮舵匠的素材。双方各有两份 OpenRaster 源图、两张原生透明游戏图集、一张离屏分镜和简中／英文实装说明。画格、锚点、测试背景和建议时序分别见 [碎砾巡使](../../art/bosses/shaleveil-warden/README.md) 和 [断潮舵匠](../../art/bosses/breakwater-helmsmith/README.md)。

## 基线和取材

- Multica 起始提交 `09133a2d89969606fb74999e1635a11c6b417619` 与 PHOB-31 首轮总验收回执一致。`git ls-remote` 与 `origin/main` 同为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`，确认该提交及获批的前置提交均为起始 HEAD 的祖先。
- 玩法节奏取自父票、PHOB-49/50 和项目主副本的只读《燕云扩展设计方案》第 IV.4、V.3 节，读取文件 SHA-256 `6bfc76778f2165f2b455db2884555f578cbbe82f13121ea2d4109e382589d5a8`。参考 PHOB-17 和皮影的左右端点、剪影优先、预警与生效的形状分工。可编辑像素层按原生网格创作。两位首领、器械、美术场景色样均为项目原创。

## 本轮包与专服

```powershell
./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-55/verification
```

| 证据 | 值 |
| --- | --- |
| 主模组源码树 | `78c89e2768d64eb6bfcc881e3221e1df66409fa0` |
| 验证模组源码树 | `405bffc4fab4574a486f3a69c8038cfa66fc0a20` |
| 主模组及引擎 | DrunkenTwinForms `0.10.6`，Terraria `1.4.4.9`，tModLoader `2026.09.3.1` stable |
| 任务副本引擎 DLL SHA-256 | `bf2ca4d53512d064fae664170a0d21ecc5e2ed51b5e917d871ec78cc449263e9` |
| 本轮验证包 SHA-256 | `855bfe7529be970ec88bd00b55c9aa35544d18b7dedc9828031a08942fc5f369` |
| 构建源码清单 SHA-256 | `2e07110ce0eebf5312d5e992697525e3f70bd876c51df8e15992aa9e74e6213e` |
| `validation/fixtures/TestArena.wld` SHA-256 | `7977e4674a7a166e7ab50b4ac9edc44bfb5a47f9a3a540917115616efbb10a6b` |
| 专服 `verify.engine.log` SHA-256 | `e172e25dd21e3657e764dac3b6116c17240e2bcee233c34ac05c8b756723c0a2` |

两个模组均以 0 错误、0 警告编译。隔离世界的 `ZUN_CHECK`、`DUST_CHECK`、`SIX_SCHOOLS_CHECK`、`TEST_ITEMS_CHECK`、`HEAVY_LANDING_CHECK`、`PAIRED_SCHOOLS_CHECK` 均为 `ALL PASSED`。包散列与构建证明及专服通过记录一致，专服校验基线玩法可回归。四张包内 `.rawimg` 的 RGBA 与本轮源 PNG 逐字节相等。

## 像素和客户端范围

- 四张原图的 112 个可编辑层重合成后与成品一致。52 格中 50 格有画面，沙幕潜隐和破隐专用的两个本体格为透明。画格通过 0/255 Alpha、最少两像素安全边、左右像素锚点的检查。
- 暗沙、亮海、灰度中逐格查看 1× 合成。沙幕以尖针、闭环、破隐角标和压地投影区分事件，另用连通性核对闭环及撤销断口。海港的预警条纹、火焰、冷铆钉和安全括号在灰度下各有独立形状，横向像素全部收在各自的 96 px 地面条内。
- 两场新首领的图形客户端覆盖为离屏分镜。游戏内分辨率、背景遮挡、实际有效范围和时序、状态恢复及双客户端可见性由实装工单 PHOB-49/50 验证。本次游戏交付为四张可引用的贴图，简中和英文工作名见美术交接文档。
