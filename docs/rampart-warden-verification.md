# PHOB-45 断垣守·砾钺验证

PHOB-31 固定的起点为 `2b4a0f089a1ece1f1753c5217ab964fd438c0802`。查询时 GitHub `main` 和当前 `origin/main` 均为 `8e9853fa5f2657169b93dd36198ba0671c6e6aca`。当前起点包含该提交、PHOB-54 分镜 `be09482ea25ac1d9157f3f0656a0ccccd408f929` 和 PHOB-43 整备 `0001f6452b8ad2a939b5368f97e3476cdd744a7f`。PHOB-44 在相同起点完成独立验收，无新增源提交。

- 模组为 DrunkenTwinForms `0.10.6`，实际独立运行时为 Terraria `1.4.4.9` / tModLoader `2026.09.3.1 stable`。
- 本轮开发包 SHA-256 为 `1d03534f5962e6c5be91654652a7f6e90b8eb973caf50fc77ed7433bf374597a`。构建源码清单 SHA-256 为 `816f764731a8ee3e7890d6999e1a100e0411336b0537e41e20dddda6762e5be5`。
- 旧世界副本来自 `validation/fixtures/TestArena.wld`，原始文件 SHA-256 为 `7977e4674a7a166e7ab50b4ac9edc44bfb5a47f9a3a540917115616efbb10a6b`。

```powershell
./tools/Build-Mod.ps1 -Verify -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-45/build
./validation/RampartWardenVerification/Run-RampartWardenVerification.ps1 -TmlDirectory .local/tModLoader -SandboxDirectory .local/multica/PHOB-45/warden -VerifiedPackage .local/multica/PHOB-45/build/Mods/DrunkenTwinForms.tmod
```

| 覆盖 | 本轮结果 |
| --- | --- |
| 组合专服 | 主模组、共享探针和断垣守探针均为 0 错误、0 警告。现有武学、千斤坠和 F6 检查通过。姿态、界碑、皮影挑战／重试、整备、精元、身法与战斗奇术回归通过。 |
| 入口与旧档 | 旧世界无需新字段即可开档。地牢档、沙质荒原、地牢墙内、远离、未点亮、死亡、首领在场和客户端直接调用均覆盖。界碑动作 0–2 的既有入口保留，3–4 复用原单字节动作与会话校验。 |
| 服务端战斗 | 两名模拟玩家分别在不同红段尝试卸势。三段独立编号、提前和重复判定、取消后的续接与双人无伤均通过。冲锋停止在标线终点，烈地只击中落区内玩家。55% 换相清空当前招式，气竭处决仅生效一次。 |
| 重试与奖励 | 队伍战败后清理首领；原碑重试开启满状态新战。第一份《明晦同尘》和每胜玄铁／心得已核计数。重启专服后继续免费再战，首胜心法仍只发一份。玄铁可替代狱石锭制作神龙吐火卷轴。 |
| 接收端与像素 | 专服内分别执行发送、客户端快照读取，核对预警、取消、冲锋、换相、落点、朝向及首胜标志。24 格姿势、11 格提示和左右同帧锚点经 1× 深浅背景离屏核查。四张纹理逐像素比对包内 RGBA，八份中英文资源与源码一致。 |

实际 Steam 登记查询在服务客户端目录处失败。当前包的图形客户端、实际网络双端时序和游玩观感待验。专项的两名玩家和客户端快照均在同一专服进程内验证。
