# 燕云奇术与战斗资料

**截至 2026 年 11 月 23 日，整理 58 个有出处的奇术、身法与娱戏资料项。** 国际图鉴与简中图鉴各有 54 个编号，重合 51 个，并集为 57 个。国服公告另证实「千灯一月」。原表把轻功、被动、关系动作和限时玩法也放在奇术页，因此 58 不能当作今天可同时学会的战斗主动技数。[奇术索引](https://piglife.tw/where-winds-meet/mystic-skills/) · [简中奇术](https://yysls.dvg.cn/catalog.php?type=qishu) · [九月更新](https://www.yysls.cn/news/update/20260924/40412_1314982.html) · [千灯特效](https://www.yysls.cn/news/official/20261113/37780_1319525.html)

这里按用途分组，JSON 同时保留图鉴原分类。明细来源为每行末尾的链接，未确认的当期活动开放情况留空。国服称「黄金膝」，另一图鉴记作「鹅之膝」，同一条目仅计一次。[霆演示](https://www.yysls.cn/news/official/20261101/37780_1318329.html) · [奇术索引](https://piglife.tw/where-winds-meet/mystic-skills/)

配套资料有 [武学与心法目录](martial-arts-and-inner-ways.md)、[泰拉复刻路线](terraria-progression-design.md) 和 [JSON 资料库](martial-arts-catalog.json)。

## 怎样把原作战斗拆成可制作的规则

| 原作概念 | 开发前需要记录什么 | 在泰拉里的落点（设计建议） | 依据 |
| --- | --- | --- | --- |
| 气血、耐力与真气 | 区分生命、角色动作耗耐、敌方真气以及气竭时才能接的处决。 | 原版生命照用。重击及卸势用耐力。可破势敌人才显示真气。 | [平衡](https://www.yysls.cn/news/official/20260911/37780_1313677.html) · [武学索引](https://piglife.tw/where-winds-meet/martial-arts/) |
| 精元与流派资源 | 奇术消费精元。狂饮、繁花、刀势、露水等要逐流派定义获得和消耗条件。 | 精元限制奇术频率。武学资源随装备显示。扇伞若定为魔法仍遵从原版魔力。 | [奇术索引](https://piglife.tw/where-winds-meet/mystic-skills/) · [武学索引](https://piglife.tw/where-winds-meet/martial-arts/) |
| 卸势、闪避、强韧、霸体 | 卸势判定攻击到达的时间。完美闪避、免控、抗打断与免伤是不同效果。 | 只给可识别的攻击做卸势。连续接触伤害设来源间隔，免击退不同时赋无敌。 | [平衡](https://www.yysls.cn/news/official/20260911/37780_1313677.html) · [九月更新](https://www.yysls.cn/news/update/20260924/40412_1314982.html) |
| 感知、派生、易武 | 记录所需状态、前一招、输入窗口、收招可取消点和换武后哪些标记保留。 | 在角色旁显示下一招图标。空中、着地、有墙、目标脱离分别处理。 | [霆演示](https://www.yysls.cn/news/official/20261101/37780_1318329.html) · [樽演示](https://www.yysls.cn/news/official/20260814/37780_1311206.html) |
| 属性与伤害 | 鸣金、裂石、牵丝、破竹属于流派属性。会心、会意、穿透、直接伤害和持续伤害要逐条辨别。 | 只选影响操作的词条。会心类可接原版暴击，额外结算设独立标记，避免触发自身。 | [平衡](https://www.yysls.cn/news/official/20260911/37780_1313677.html) · [心法索引](https://piglife.tw/where-winds-meet/inner-arts/) |
| 偷师、求学与突破 | 武学可以通过探索、拜师或偷师等路径获得，心法领悟、心得突破与武器本身分开。 | 用遗迹、观察招式、交手试炼领悟。突破用沙盒材料。配方允许腐化/猩红、铁/铅两套世界。 | [武学体系](https://www.yysls.cn/news/official/20230605/37780_1091632.html) · [11月6日公告](https://www.yysls.cn/news/update/20261106/40412_1318985.html) |
| 单人、多人首领、止戈 | 同一招对普通敌人、首领、玩家的控制和收益经常分开写。 | PvE 首轮单独标定，队伍治疗和仇恨另测。原版 PvP 默认留在独立规则。 | [平衡](https://www.yysls.cn/news/official/20260911/37780_1313677.html) · [11月21日修复](https://www.yysls.cn/news/update/20261106/40412_1319024.html) |

## 伤害与连段（14 项）

| 名称 | 图鉴功能／用途 | 一句话机制 | 出处 |
| --- | --- | --- | --- |
| 神龙吐火 | 灼烧 | 喷出火焰并留下爆燃，能和醉月联动。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=2) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/2/) |
| 太白醉月 | 伤害 | 以醉态连击，多次点按延伸攻击段数。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=3) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/3/) |
| 金蟾腾跃 | 伤害 | 连续扑袭并退回，终段跃起压地。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=11) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/11/) |
| 韦陀正法 | 伤害 | 以落地重击打出范围伤害。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=14) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/14/) |
| 自在无碍 | 连段 | 连环腿挑空、追打，最后用范围打击收招。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=36) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/36/) |
| 骑龙回马 | 位移 | 突刺后回马再刺，附带减疗。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=38) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/38/) |
| 流星坠火 | 伤害 | 跃起掷出火刀，在落点爆炸。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=39) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/39/) |
| 叶龙骧首 | 伤害 | 聚成龙首打出范围冲击并击飞。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=41) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/41/) |
| 箫吟千浪 | 伤害 | 奏箫牵引音律作战，可形成跟随的声漪。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=45) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/45/) |
| 衍九矢 | 异常 | 铜箭散开成箭雨，附断筋。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=52) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/52/) |
| 万物为锋 | 溢出治疗 | 随身古剑把过量治疗积成可释放的气刃。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=53) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/53/) |
| 墨洗翰华 | 伤害 | 以笔突进连攻。脱战且附近无敌时可泼墨。 | [条目](https://piglife.tw/where-winds-meet/mystic-skills/58/) · [报道](https://news.17173.com/content/05292026/175603681.shtml) |
| 对剑如晤 | 伤害 | 剑扇多段命中积剑魄，以出鞘剑气收束。 | [条目](https://piglife.tw/where-winds-meet/mystic-skills/60/) |
| 千灯一月 | 范围伤害 | 放飞孔明灯，战斗中可作范围打击。原招和外观灯宵浮锦分别记录。 | [国服公告](https://www.yysls.cn/news/update/20260924/40412_1314982.html) · [国服外观公告](https://www.yysls.cn/news/official/20261113/37780_1319525.html) · [取得](https://332yx.com/gl/yan-yun-shi-liu-sheng-qian-deng) |

## 攻防与控制（14 项）

| 名称 | 图鉴功能／用途 | 一句话机制 | 出处 |
| --- | --- | --- | --- |
| 凌虚一指 | 暗杀 | 绕身从背后发起突袭，对弱敌有特殊收益。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=1) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/1/) |
| 狮吼正声 | 击退 | 落钟后向前方发出多段声浪，施展期间有防护。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=4) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/4/) |
| 红尘障目 | 暗杀 | 用迷雾遮蔽视线，可为背袭制造机会。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=6) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/6/) |
| 百鬼打穴手 | 控制 | 闪到敌侧，对多个目标点穴并可破罩门。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=10) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/10/) |
| 鹰爪连凿 | 破防 | 爪击破防后接连续追击。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=13) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/13/) |
| 回风照影 | 反击 | 防住玩家攻击后反击，与止戈规则相关。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=31) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/31/) |
| 清风霁月 | 解控 | 受控时可用来解控，反击会影响对手耐力恢复。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=32) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/32/) |
| 药叉破魔 | 破防 | 前冲破防，命中合适目标时击飞。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=33) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/33/) |
| 移星换斗 | 辅助卸势 | 耗洞识值辅助卸势，需要在攻击到达前发动。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=35) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/35/) |
| 狗嘴夺食 | 连段 | 以棒击倒目标，再接后续攻势。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=37) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/37/) |
| 无相金身 | 护盾 | 短期提供护盾和真气回复。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=40) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/40/) |
| 阴阳迷踪步 | 闪避 | 迷踪状态强化地面闪避的续航与规避窗口。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=42) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/42/) |
| 以鹅之鸣 | 屏息 | 用鹅鸣打范围并制造屏息时机。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=44) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/44/) |
| 停渊止水 | 强化 | 耗耐短时缓慢环境节奏，联机改编需单独处理。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=401) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/401/) |

## 江湖与探索（8 项）

| 名称 | 图鉴功能／用途 | 一句话机制 | 出处 |
| --- | --- | --- | --- |
| 萤光晖夜 | 光照 | 招出跟随自身的萤火照亮周围。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=17) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/17/) |
| 听风辨位 | 观察 | 观察目标弱点，调查场景痕迹。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=27) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/27/) |
| 杳无形 | 潜行 | 短时隐匿，正面交战时效果有限。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=34) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/34/) |
| 太极 | 太极 | 战时借力转投敌人，战外可震鱼或操纵特定机关。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=101) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/101/) |
| 金玉手 | 点穴 | 非战斗点穴触发不同反应，入战后用于定身或破罩门。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=102) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/102/) |
| 摄星拿月 | 取物 | 隔空取物可用于机关或拾取。战斗有不同用法。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=103) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/103/) |
| 凌云踏 | 轻功 | 借力高跳或踩踏对手，可接指定地形点。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=106) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/106/) |
| 缩骨功 | 缩骨 | 缩小身体通过狭处，形态限制攻击和移动方式。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=107) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/107/) |

## 轻功与地形（13 项）

| 名称 | 图鉴功能／用途 | 一句话机制 | 出处 |
| --- | --- | --- | --- |
| 燕三叠 | 轻功 | 连续跳跃，最多三次。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=301) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/301/) |
| 燕朝梁 | 轻功 | 起跳后向行进方向作空中冲刺。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=302) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/302/) |
| 千斤坠 | 轻功 | 在空中主动下坠，结束身法。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=303) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/303/) |
| 万钧坠 | 轻功 | 强化千斤坠落地，提供相应防护。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=304) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/304/) |
| 一剑千里 | 轻功 | 剑系长距离大轻功，受区域探索条件限制。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=305) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/305/) |
| 飒沓流星 | 轻功 | 御枪远行的大轻功，受区域许可限制。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=306) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/306/) |
| 玉扇游山 | 轻功 | 用扇远行的大轻功，受区域许可限制。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=307) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/307/) |
| 冯虚御风 | 轻功 | 御风远行的大轻功，受区域许可限制。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=310) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/310/) |
| 飞檐·步仞 | 轻功 | 沿墙面和屋檐通行，与区域探索有关。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=311) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/311/) |
| 飞檐·逐影 | 轻功 | 利用地势高速奔行。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=312) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/312/) |
| 鱼翔潜底 | 潜水 | 在特定水域潜游。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=314) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/314/) |
| 锦鳞逐月 | 滑沙 | 化为锦鲤在河西沙地行进。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=315) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/315/) |
| 闲风追月 | 化风 | 在秦川区域化风穿行。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=316) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/316/) |

## 娱戏与社交（9 项）

| 名称 | 图鉴功能／用途 | 一句话机制 | 出处 |
| --- | --- | --- | --- |
| 黄金膝（又名鹅之膝） | 特殊 | 特定镇守中有概率特别通关，国服官方亦称黄金膝。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=46) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/46/) · [官称](https://www.yysls.cn/news/official/20261101/37780_1318329.html) |
| 鹅童诀 | 特殊 | 非战斗时变成孩童，进战后解除。图鉴记为限时。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=47) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/47/) |
| 不凉人 | 娱戏 | 给玩家解暑，可与同伴合作扩大作用范围。游戏资料注明限时。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=48) |
| 相携照影 | 特殊 | 侠缘结伴传到队友附近，限指定组队场景。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=49) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/49/) |
| 风火抡 | 特殊 | 师徒组队组合动作，需相应关系等级。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=50) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/50/) |
| 同心术 | 娱戏 | 邀请同伴做两次默契选择，配合成功可完成动作。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=51) |
| 化身为墩 | 特殊 | 凉州区域变成雪墩墩，使用变身本领。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=54) · [条目](https://piglife.tw/where-winds-meet/mystic-skills/54/) |
| 财多多 | 娱戏 | 特定多人场景撒出钱堆供拾取，与活动道具相关。 | [简中](https://yysls.dvg.cn/detail.php?type=qishu&id=56) |
| 梦幻泡影 | 特殊 | 特定镇守用泡泡封住首领，受活动与关卡限制。 | [条目](https://piglife.tw/where-winds-meet/mystic-skills/59/) |

## 模式专属、百兵技与奇术外观

| 记录位置 | 可核实例 | 使用边界 | 出处 |
| --- | --- | --- | --- |
| 藏锋志 · 玩法专用武学 | 无名枪法·凛、九曲惊神枪·狂 | 玩法内强化、单独培养，记录为常驻招式的变体。 | [出处](https://www.yysls.cn/news/official/20261106/37780_1319027.html) |
| 觉障林 · 模式心法 | 气血·珍、九曲惊神 | 在本模式的成长与平衡规则内解释。 | [出处](https://www.yysls.cn/news/update/20260924/40412_1314982.html) · [补充](https://www.yysls.cn/news/update/20261106/40412_1318985.html) |
| 觉障林 · 模式奇术 | 无相有相、啸鸢弄影、诡影迷踪 | 九月版本在觉障林体验优化中单列，未纳入常规奇术目录数量。 | [出处](https://www.yysls.cn/news/update/20260924/40412_1314982.html) |
| 百业战 · 模式技艺 | 九曲惊神枪·绝、明川药典·绝、八方风雷枪·绝 | 专用团队玩法条目。 | [出处](https://www.yysls.cn/news/update/20260924/40412_1314982.html) |
| 百兵技 · 探索与兵器技艺 | 踏水绫音 | 舞绫鼓相关水上轻功，归入兵器探索技艺。 | [出处](https://news.17173.com/content/05292026/175603681.shtml) |
| 奇术分支与外观 · 分支或外观 | 阴阳迷踪步·影、灯宵浮锦 | 前者为招式分支，后者为千灯一月外观。 | [出处](https://www.yysls.cn/news/update/20261106/40412_1319024.html) · [补充](https://www.yysls.cn/news/official/20261113/37780_1319525.html) |

## 适合先做的三组联动

- **神龙吐火 × 太白醉月**。原作有爆燃与后续醉招的联系，适合验证跨奇术联动。樽的狂饮是另一条资源，是否让奇术给狂饮应当单独定价。[神龙吐火逐重与分支](https://piglife.tw/where-winds-meet/mystic-skills/2/)

- **听风辨位 × 摄星拿月**。在一座有回头路的小遗迹里，先发现另侧机关，再隔栅栏取到任务物。脚下仍可放平台、身后仍可搭绳，玩家手工搭建的路也应成立。[听风辨位](https://piglife.tw/where-winds-meet/mystic-skills/27/) · [摄星拿月](https://piglife.tw/where-winds-meet/mystic-skills/103/)

- **燕朝梁 × 千斤坠**。保留从空中向前或主动落地的选择，首版限定次数，不增加永久飞行。穿气球、火箭靴、翅膀分别测试，确保原版机动饰品仍有价值。[燕朝梁](https://piglife.tw/where-winds-meet/mystic-skills/302/) · [千斤坠](https://piglife.tw/where-winds-meet/mystic-skills/303/)

## 后续采集记录格式

每条新资料记下名称、国服版本、出处、获得条件、可用模式、资源、触发事件与受益对象。动作样本另记起手、命中、落地、取消时刻和敌人类型。描述没有给出帧数时保留空值。在实测栏注明录屏帧率和是否联机。这个格式也适用于给既有武学补截图或纠正译名。
