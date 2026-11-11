# Street Skate · LIFT 键语义的同类游戏对比研究

**核验日期：2026-11-11 · 用途：在实施前二次确认「复用 LIFT、地面作减速」这一输入方案**
**本文件只做调研与冲突分析，不改任何工程内容。**

---

## 1. 你的判断与调研范围

你提出：不新增按键，复用现有 LIFT；**不在空中时作为减速**，空中时用于空翻/旋转。并要求先比对同类游戏再回来确认。

选取三款在「滑板/横版滑行 + 空中动作 + 手机或手柄输入」上有代表性的作品，重点看三件事：输入键数量、空中旋转怎么触发、地面速度怎么管理。

| 作品 | 视角 / 平台 | 输入规模 | 空中旋转 | 地面减速 / 速度管理 | 是否按接地/腾空分流 |
| --- | --- | --- | --- | --- | --- |
| **Alto's Adventure**（Snowman, 2015） | 横版滑行 / 移动端单指 | **1 键** | 点击跳起，**空中按住同一键**触发后空翻；完美落地给加速与分数 | 无独立刹车键；地面按住影响起跳蓄力/蹲伏；速度由坡道与连段决定 | 是，同一个键两种状态语义 |
| **OlliOlli World**（Roll7, 2022） | 2.5D 自动前进 / 手柄 | 多键（无键鼠） | **LT / RT 独立 Spin Left / Right**；左摇杆 flick 负责 flip、grind、ollie | **不能刹车或后退**；靠 A/X 的 Push 补速，上下坡增减速；**旋转本身会消耗速度**；落地判定放宽 | 部分（摇杆在地面/空中语义不同） |
| **Tony Hawk's Pro Skater 1+2**（2020） | 3D / 手柄、键盘 | 多键 | **A / D（左摇杆）在地面转向、在空中旋转**；Q / E 另有快速旋转 | **S 键是独立 Stop / 减速**；W 推进 | 是，方向键按状态分流 |
| **当前 Street Skate** | 2D / 手机 H5（3 个触屏键） | LEFT / RIGHT / OLLIE | 无；`AlignBoard` 把角度强制归位 | 键盘 Shift 刹车，触屏无刹车；LIFT 反而在空中 **+6 m/s² 前向加速至 14 m/s** | LIFT 已是「地面翘头 13° / 空中翘头 23° + 前向加速」三合一 |

**来源**（均为 2026-11-11 可访问）：
- Alto's Adventure 官方站 https://altosadventure.com ；GeekWire 2015 评测 https://www.geekwire.com/2015/app-of-the-week-altos-adventure-is-a-fun-addictive-snowboarding-sidescroller ；操作说明 https://www.gameonbrowser.com/game/alto-s-adventure
- OlliOlli World 按键表 https://gameskeys.net/olliolli-world-controls-guide/ ；机制与自动前进说明 https://gamepressure.com/game.asp?ID=24332 ；速度与旋转耗速的社区指南 https://steamcommunity.com/sharedfiles/filedetails/?id=3044695748 ；落地放宽与检查点 https://rockpapershotgunssb.pages.dev/posts/olliolli-world-is-a-good-spirited-renovation-of-punishing-skateventures
- Tony Hawk's Pro Skater 1+2 官方按键表 https://support.activision.com/au/en/tony-hawks-pro-skater-1-2/articles/controls-and-tricks-in-tony-hawks-pro-skater-1-2 ；PC 键位 https://www.shacknews.com/article/120190/pc-controls-and-keybindings-tony-hawks-pro-skater-1-2

---

## 2. 结论：你的方向对，但有一个工程冲突要先解决

**支持你的判断**
1. 「按接地/腾空分流」是三款的共同做法（Alto's 单键、THPS 方向键、OlliOlli 摇杆），不是异想天开。
2. 「不无谓添加按键」有 Alto's Adventure 作标杆：整局只有一根手指，空中长按做空翻，仍撑起 180 个目标与高重玩性。3 键触屏比手柄更适合走这条路。
3. 速度管理上，OlliOlli World 明确**让旋转消耗速度**、并放宽落地惩罚，用检查点与分支路线而不是加按键来制造深度。把 LIFT 从「空中加速」改成「减速/旋转」，方向上更接近这类设计。

**不支持 / 需要先确认的部分**
1. **没有任何一款把「地面减速」和「空中旋转」压在同一个键上**：THPS 把减速单独给 S，OlliOlli 干脆不给刹车，Alto's 地面按住是蓄力而非减速。你的方案是三者的混合，属于新设计，**手感必须真机实测**，不能写成「同类验证过」。
2. 更关键的是：**当前 LIFT 不是空闲键，而是 20 关通关链的一部分**。

### 2.1 工程证据

| 位置 | 现状 |
| --- | --- |
| `Assets/StreetSkate/Scripts/RooftopSkater.Track.cs:34-55` | `ApplyNoseLift`：地面目标 13°、空中 23°；空中按住额外 `+6 m/s²` 前向加速度，直到 `14 m/s`；并给刚体施加翘头扭矩 |
| `Assets/StreetSkate/Scripts/RooftopSkater.cs:310` | 仅 `trackControls`（轨道战役 20 关）时调用 `ApplyNoseLift` |
| `Assets/StreetSkate/Scripts/RooftopSkater.cs:178-179` | 地面刹车是键盘 LeftShift / RightShift；触屏没有对应键；非轨道模式 LEFT 是反向滑行 |
| `Docs/Street-Skate-Track-Campaign.md:33-35` | 明确写「玩家可以在空中按 LIFT 拉长落点，入坡过慢时会滑回坡底」 |
| `CampaignTrackCourse.Routes.cs` 归纳 | 06/12/14/16/19 含 SteelLoop；05/08/15/18/19/20 含 WallTransfer；这些段落的入环速度与跨沟距离依赖 LIFT 加速 |

### 2.2 量化影响（可复算）

- 现有水平速度上限 `TopSpeed = 9.4`；LIFT 可把空中 `vx` 推到 `14`；峰值 Ollie 滞空 `t = 2×11.8 / (9.81×2.65) ≈ 0.908 s`。
- 因此 LIFT 提供的**额外跨距上限 ≈ (14 − 9.4) × 0.908 ≈ 4.2 世界单位**。
- 当前 `Gap(distance)` 范围 2.95…4.45，`WallTransfer(gap)` 范围 3.05…5.4。**移除空中加速后，靠 LIFT 拉长的那部分跨沟会变短，部分关卡可能不再可通关**。
- 你已选择「允许微调全局物理」，正好可以用来补偿。三个可复算的补偿杠杆（单独或组合，均需 20 关演算验证）：

| 杠杆 | 改前 | 建议区间 | 补偿效果 | 风险 |
| --- | --- | --- | --- | --- |
| `TopSpeed` | 9.4 | 9.4 → 10.8…11.5 | 水平跨距直接 +15%…+22% | 所有关卡整体变快，镜头预判与金标位置需复核 |
| `gravityScale` | 2.65 | 2.65 → 2.35…2.50 | 滞空 0.908 → 0.963…1.024 s（+6%…+13%）；同时给空翻更多时间 | 落点、坡道、圆环支持力阈值全部要重算 |
| `peakJump` | 11.8 | 11.8 → 12.4…12.8 | 滞空 +5%…+8% | 蓄力峰值手感变化，需真机确认 |

极值验算（组合上限）：`TopSpeed=11.5, gravityScale=2.35, peakJump=12.8` → 滞空 `2×12.8/(9.81×2.35)=1.111 s`，水平跨距 `11.5×1.111=12.8` 单位，相对改前 `9.4×0.908=8.5` 提升约 50%，**明显过冲**，故不采用组合上限；建议只动 1–2 项、单次幅度控制在 10% 以内，以 20 关演算结果收敛。

---

## 3. 三个候选语义（都不新增按键）

| 案 | 地面 LIFT | 空中 LIFT | 翘头去哪 | 对 20 关的影响 | 语义清晰度 |
| --- | --- | --- | --- | --- | --- |
| **A 你的原意 · 彻底** | 纯减速（复用 braking，带可调减速曲线） | 纯旋转（420°/s，松开进入回正窗口） | 移除 | 大：失去 4.2 单位跨距补偿与 13° 起飞角，需物理微调 + 20 关全量重算 | 最干净：一键两态 |
| B 并存保留 | 减速 + 保留小角度翘头 | 旋转 + 保留少量前向补偿 | 保留 | 中：一键同时做两件事，回归可控 | 较模糊 |
| C 翘头迁移 | 纯减速 | 纯旋转 | 并入 OLLIE 蓄力 / 坡面自动抬板 | 中偏大：要改起跳逻辑 | 干净，但改动点更多 |

**推荐 A**：与你「不无谓添加按键」「激进改造」「允许微调全局物理」三个选择一致；语义最干净，也让「旋转耗速、减速控速」成为玩家可理解的一套速度管理语言（参照 OlliOlli World）。代价是 P2/P4 的回归工作量最大，但你会得到一套真正说得清的输入模型。

配套改动（A 案下必须做）：
- `RooftopSkater.Flip.cs` 新状态机 + `AlignBoard` 分支跳过归位；
- `RooftopSkater.Track.cs` 的 `ApplyNoseLift` 改为「地面减速、空中旋转」两条独立路径；
- `RooftopSkater.cs` 把 `braking` 从键盘 Shift 扩展为统一的逻辑动作 `BRAKE`，触屏 LEFT 与键盘 A/← 在非腾空时映射到它；
- 非轨道模式（01 关、旧回归场景）LEFT 的「反向滑行」要么保留并单独分流，要么一并按 BRAKE 处理——**需要你确认**；
- HUD 的 LEFT 按钮文案在轨道模式由 `LIFT` 改为 `BRAKE / SPIN` 或随状态动态切换（复用现有 `Text`，不新增资源）。

---

## 4. 仍需你确认的三件事

1. **最终选 A / B / C**（推荐 A）。
2. **物理补偿优先动哪一项**：优先提 `TopSpeed`、优先降 `gravityScale`、还是两项各小幅联动（推荐后者，单次 ≤10%）。
3. **非轨道模式的 LEFT 键**：保留「反向滑行」并单独分流，还是统一改成减速（影响 01 关与两个禁用的回归场景）。

确认后我会把方案升到 v3、冻结清单置为 `frozen`，按你选的「激进」档开工，并分阶段汇报；做完给你一份按关卡的自验清单，由你验收后再反馈改进点。
