# 镇守首领造型与验证

本轮以皮影·幕落的图 1 实装为基点，分别制作断垣守·砾钺、霜衡使·岑白、碎砾巡使和断潮舵匠的角色图集。服饰、兵器和动作节奏取材于《燕云十六声》的官方首领展示和对战录像。角色贴图按模组各首领的面具、衣甲和机关设定制作。 [官网首领展示](https://www.wherewindsmeetgame.com/) · [官方容鸢与五牙大舰设计说明](https://www.yysls.cn/news/official/20240619/37780_1161869.html)

| 模组首领 | 参考动作 | 新贴图重点 |
| --- | --- | --- |
| 断垣守·砾钺 | Cairne493 的叶万山实战 117.90–120.10 秒，持重刃抬势后落击 | 城垛冠盔、宽肩层甲、楔垣刃和开甲通气缝 |
| 霜衡使·岑白 | ONE银PARK 的千夜实战 126.50–127.50 秒和 367.80–370.65 秒，深色身形转到浅白身形，弧形刃伸展 | 深色帷相长襟、霰相冰冠三翼，月钩连续刃口与分段握持 |
| 碎砾巡使 | 洋霉的田英实战 297.90–301.00 秒和 338.65–341.00 秒，宽阔投影和低身近战 | 裂口陶面、分尾长襟、层岩短刃，伏身与显形使用同款本体 |
| 断潮舵匠 | 小竹QAQ 的容鸢实战 8.65–9.45 秒和 93.10–96.00 秒，近战切入到燃烧机关展开 | 木舷、双桨轮、短舵、伸缩叉凿与开炉起身 |

[叶万山实录](https://www.bilibili.com/video/BV1ArgYenE4g/?t=119) · [千夜实录](https://www.bilibili.com/video/BV1vm42157CW/?t=368) · [田英实录](https://www.bilibili.com/video/BV12c6SYoEZE/?t=299) · [容鸢实录](https://www.bilibili.com/video/BV1gKrNY6Ecv/?t=93)

每位首领的图层、游戏图集、脚点和武器端点见对应美术说明。 [断垣守](../../art/bosses/rampart-warden/README.md) · [霜衡使](../../art/bosses/rime-arbiter/README.md) · [碎砾巡使](../../art/bosses/shaleveil-warden/README.md) · [断潮舵匠](../../art/bosses/breakwater-helmsmith/README.md)

## 原作名称

四位的日常显示名以括号标注原作原型。简中版使用叶万山、千夜、田英、容鸢，英文版使用 Ye Wanshan、Qianye、Tian Ying、Murong Yuan。八个本地化文件已从同一验证包重新读取，并核对与源码逐字节一致。 [官网英文首领名](https://www.wherewindsmeetgame.com/)

## 验证结果

- 组合源提交为 `7804a9b6cd412f275ae20cf4fab747e8537998d4`。PowerShell 7 执行 `./tools/Build-Mod.ps1 -Verify`，使用任务内独立引擎和构建目录。通用回归通过。
- 开发验证包 SHA-256 为 `81938706e15936b2a6483b06eda919f4dbf1111b81188bd8b39bc3a503989b34`。463 项源码清单对应 SHA-256 为 `9ec1beecc0b42c6db5f453c5885e1807257a70e62560d6c3e060cd3894b4d490`，清单所列文件已和组合源逐项核验。
- 同包的皮影、断垣、霜衡、碎砾、断潮专项均通过 `fight` 和 `reload`。各独立沙箱包含本次实测的专服日志，目录为任务内 `verify/boss-probes/`。
- 将四位首领分别放进 `ModValidation` 世界，在同一冻结 tModLoader 2026.09.3.1、同一客户端夹具中固定朝向和姿势取帧。两轮各 18 张 1100×760 的客户端画面，姿势、取样时点和脚点一一对应。包含断垣开甲、霜衡帷相与霰相、碎砾隐藏与显形、断潮合炉与开炉。
- 旧版画面使用皮影图 1 验证包 `34735e8ed0c1ed15b92dc16806413e2aec199afa117208828e376ce07253d8cb`。改后使用组合验证包。报告位于任务目录 `review/client-check/client/before/report.json` 和 `review/client-check/client/after/report.json`，实机图为 `review/boss-blueprints-in-game.png` 与 `review/boss-phases-in-game.png`。
