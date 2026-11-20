# 07_SCAFFOLDLINE 重构 · 独立 QA 审计报告

| 项 | 内容 |
| --- | --- |
| 审计人 | 严守真（quality-lead） · 第二层独立 QA |
| 日期 | 2026-11-20 |
| 对象 | 第 7 关 07_SCAFFOLDLINE 重构（设计 v2.1 + 工程烘焙产物） |
| 基准 | `Docs/design/07_SCAFFOLDLINE-redesign.md` §6.3 验收清单 |
| 方法 | Unity MCP `execute_code`（additive 打开场景 / `SerializedObject` 逐字段遍历 / PreviewScene 物理演算）、`read_console`、`git diff`、源码逐行核对 |
| 写盘 | **无**。所有 MCP 调用均为只读或 PreviewScene 内存态；审计前后 `git status` 完全一致，未改任何 Assets 代码或场景 |
| **质量门判定** | **CONCERNS**（硬性验收项全部 PASS；存在 1 项 Major 设计意图风险 + 1 项未完成的动态通关验证；D3 静态核算已完成，结论为激励失效，见 §9） |

> 声明：本报告不采信工程成员自报数字。所有实测值均由本人使用上述工具重新取得。

---

## 1. 逐项实测 vs 目标（§6.3 验收清单）

### 1.1 场景实体（MCP 实测，非自报）

| 验收项 | 目标 | 独立实测 | 判定 |
| --- | --- | --- | --- |
| Spawn.x | 2.4 | **2.4000**（y=0.0500） | PASS |
| Finish.x | 906.78 | **906.7800**（y=-13.4100） | PASS |
| 跨度 Finish−Spawn | 904.38 ±0.02 | **904.3800** | PASS |
| 段落 / cues | 11 / 11 | `cues.arraySize = 11` | PASS |
| 检查点数量 | 5 | **5** | PASS |
| 检查点 X | 176/332/493/653/828（文档旧值）／812（§2/§9 正确值） | **176 / 332 / 493 / 653 / 812**（y 依次 0.050 / -8.800 / -9.110 / -9.910 / -8.010） | PASS（裁决见 §5） |
| pickups / Tags | 约 181–185 | **181** | PASS（数值），意图见 §6 |
| gates | 4 | **4** | PASS |
| lifts | 7 | **7** | PASS |
| rails（滑杆） | 11 | **11** | PASS |
| transferRails | 3（方案隐含） | **3** | PASS |
| wallTracks（墙抛） | 1 | **1** | PASS |
| loopTracks（圆环） | 2 | **2** | PASS |
| barriers | — | **12** | 记录 |
| twoStars / threeStars | 约 13900–14200（估算） | **8000 / 13600** | PASS（公式正确），风险见 §6 |
| Plan 配置 | `Plan(393.2085f,1.0f,empty,empty)` | `git diff` 确认第 7 项已改为该值；Finale/Extension 数组空 | PASS |

第 6 关同法实测（基线对照）：跨度 904.380、CP 7、pickups 129、cues 10、gates **2**、lifts **0**、rails **4**、transferRails 2、wallTracks **1**、loopTracks **2**。第 7 关在闸门/升降台/滑杆三项上与第 6 关显著不同，配置未复用。

### 1.2 大断口、窄台与深碗

主甲板 EdgeCollider2D 实测（PreviewScene 中按 X 排序后的 lip→landing）：

| 位置 | lip.x → landing.x | 实测宽度 | 目标 | 判定 |
| --- | --- | --- | --- | --- |
| S3 ArcLaunch | 219.50 → 232.90 | **13.40** | 13.4 ±0.3 | PASS |
| S4 GapTo | 275.00 → 288.80 | **13.80** | 13.8 ±0.3 | PASS |
| S6 长跳 | 439.40 → 451.20 | **11.80** | 11.8 ±0.3 | PASS |
| S7 长跳 | 546.30 → 558.05 | **11.75** | 11.75 ±0.3 | PASS |
| S11 出口跨 | 842.50 → 855.05 | **12.55** | 12.55 ±0.3 | PASS |
| S6 短跳 / 窄台 | 430.00→432.45 / 台宽 **6.95** | 2.45 / 6.95 | 2.45 / 6.9–6.95 | PASS |
| S7 短跳 / 窄台 | 537.00→539.40 / 台宽 **6.90** | 2.40 / 6.90 | 2.40 / 6.9–6.95 | PASS |
| S5 墙抛 | 391.48 → 396.46 | **4.98**（含 stage 加宽） | 约 5.0 | PASS |

- **深碗**：源码确认使用 `RooftopStepsBowl(new Vector2(617f, rim-16.6f), new Vector2(647f, rim+0.75f))`，**未使用 `Bowl()`**。实测 `fallHeight = -33.810`，反推主甲板最低点 -27.310，与 `rim - 16.6` 一致 → 深度 **16.6 m**（不是 `Bowl()` 会产生的约 24 m），且全关仅此 1 处。**PASS**。
- **S9 三杆接力**：主甲板确有 lip 662 → landing 716 的 **54 m 空洞**，由 `ScaffoldRelay()` 的三根 transfer rail（666.4–677.2 / 684.1–694.6 / 701–708）接续；`GapTo(..., 14.5f, ...)` 的第二参是**落台宽度**而非断口宽度。设计文档 §9 D5 已按此语义修正。**PASS（语义澄清）**，但属于全关最大空洞，见 §7 风险 R3。

### 1.3 断口间恢复距离

方案 §3 给出的 78 / 83 / 80 / 239 m 是**段落锚点间距**（176→254、332→415、493→573、573→812），按该口径全部 ≥55 m，**PASS**。

若改用更严格的「上一断口落点 → 下一大跳 lip」口径，实测为：

| 相邻大跳 | 落点→下一 lip | 评价 |
| --- | ---: | --- |
| S3 → S4 | **42.1 m** | <55 m 目标，但 ≥40 m 基线 |
| S4 → S6 长跳 | 150.6 m | PASS |
| S6 → S7 长跳 | 95.1 m | PASS |
| S7 → S11 | 284.5 m | PASS |

**CONCERN（Minor）**：S3→S4 在严格口径下仅 42.1 m（lip→lip 为 55.5 m）。不构成 §6.3 硬性失败，但建议主理人明确「恢复距离」口径，避免后续复核争议。

### 1.4 改动边界与「不照搬」

- `git status` 改动文件仅 7 个：3 个预期 `.cs`（`CampaignStageTuning.cs`、`CampaignTrackCourse.Routes.cs`、`CampaignTrackCourse.cs`）+ 4 个烘焙产物（07 场景、`Rooftop Campaign.asset`、07 的 `.asset` 与 `Masonry.asset`）。**第 1–6、8–20 关的场景/路线/配置均未改动。PASS**。
- `Rooftop Campaign.asset` diff 仅第 7 项 `twoStars: 2900→8000`、`threeStars: 5000→13600`。
- `git diff` 逐行核对：`ScaffoldLine()`（663 行起）及新增 `ScaffoldRelay()` 内**不存在** `CraneYard` / `CraneSignalLaunch` / `CraneGantrySplit` / `CraneRailRelay` 调用；四个 Crane 方法的定义与调用仍全部局限在 469–645 行的旧路线区。**PASS**。
- 差异证据：第 7 关闸 4 / 升降 7 / 滑杆 11 / 深碗 1 / 大断口 5；第 6 关 2 / 0 / 4 / 3 / 6。段落顺序、开场考题、地标形态均不同。**PASS**。

### 1.5 编译与控制台

- `read_console(types=["error","warning"])` → **0 条**；`EditorApplication.isCompiling = False`、`isUpdating = False`。
- 全量日志仅 1 条信息：`More than one global light on layer Default for light blend style index 0`。
  - 判定：**非真问题**。07 与 06 场景均只有 1 个 global Light2D；该日志来自编辑器预览/其他场景叠加，与本次轨道重构无因果关系，且无 Error/Exception。**PASS**。

---

## 2. 已知工程实现偏差复核

| 偏差 | 独立复核 | 判定 |
| --- | --- | --- |
| S10 两环吸收前序平段 | `GravityLoop(3.2)` 实测占 54.153 m（732→786.153），`BoostLoop(3.35)` 占 22.903 m（788.153→811.056），末端 `QuietFlat(812−811.056)=0.944 m`。与自报一致；未出现负宽度，终点仍精确收口 | **PASS**（但余量仅 0.944 m，见 R4） |
| 检查点去重 | 11 段 `Segment()` 全为 `checkpoint:false`；5 个 CP 仅由 S3/S5/S7/S9/S11 的 `AddCheckpoint` 产生。实测 `checkpoints=5` 且 X 精确 | **PASS** |
| 三星阈值 13600 / Tags 181 | 公式 `round(181×lerp(0.60,0.75,1.0))×100 = 13600` 正确；数值比方案估算低约 2%，工程未手改 Tag | 数值 **PASS**，设计意图 **CONCERN**（见 §6） |
| `FinaleHurdle` 内含 `Flat(11f)` | 源码确认；S1/S2/S4 的段长计算已包含这 11 m，实测锚点无偏移 | **PASS** |

---

## 3. 可通关性验证（尽力而为 · 未获全通关证据）

### 3.1 已做

1. 用 MCP `execute_code` 在 **PreviewScene**（内存态、不写盘）中运行了两版自动物理机器人，逻辑参照 `CampaignReviewOnce.Normal()`，但修正了场景路径并使用 07 场景实际组件：按主甲板 lip→landing 生成目标序列，驱动 `driveDirection`、闸门刹车、移动平台/闸门 FixedUpdate、蓄力起跳，逐 fixed tick 调用 `scene.GetPhysicsScene2D().Simulate()`。
2. 两版结果：
   - 原参数：到 **x=561.02**、y=-33.97、47.5 s、9 次跳跃，无 `HitBarrier` / `LoopFallImpact` / `FlipBailed`；
   - 调参版：到 **x=561.46**、y=-34.11、47.4 s，同样无异常标志。
   - 失败点均位于 **S7 第二次窄台长跳（lip 546.3 → landing 558.05）**。机器人蓄力仅 0.08–0.14 s，起跳不足而坠落。
3. 判定：**这是机器人启发式在「短跳后 6.9 m 平台立刻再蓄力」场景下的调优不足**，不是关卡不可通关的证明。机器人成功通过了 S1 双低栏、S3/S4 两大跨、S5 墙抛、S6 短跳+窄台+长跳、S7 短跳；未触发任何闸门/环/摔板异常。

### 3.2 静态跳跃包络核验（MCP 实测参数）

`gravity = 24.525`（`Physics2D.gravity.y × gravityScale=2.5`）、`chargeDuration=0.7`、`shortJump=6.6`、`peakJump=11.8`、`jumpSpeedTransfer=0.06`（上限 1.4）。按 v=11.3 计算：

| 项目 | 计算值 | 需求 | 结论 |
| --- | ---: | ---: | --- |
| 满蓄平跳跨距 | 11.50 m | 11.75/11.8/12.55（均有 2.15–2.85 m 落差） | 落差把跨距提升到约 13.2–13.7 m，**可达** |
| 低速(9.4)满蓄平跳 | 9.57 m | 同上 | 需接近顶速，设计已有长坡/加速引导 |
| 短跳平跳跨距 | 6.71 m | 2.45 / 2.40 | **可达** |
| S3/S4 大跨 | 满蓄+落差≈13.2 m；机器人入跳速度实测 18.6–19.2 m/s | 13.4 / 13.8 | **可达** |
| S9 杆间跳 677.2→684.1（+1.1 m 高差） | 满蓄约 10.4 m @11.3 | 6.9 m | **可达**，但需接近满蓄 |

静态包络显示所有断口/杆间跳均在玩家能力范围内。

### 3.3 未做 / 原因（如实声明）

- **未做真人首通与熟练两趟通关，未记录 120–145 s 时长**，因此 §6.3 最后一项「编辑器物理演算可到终点，首通与熟练两趟均记录」**未获通过证据**，状态为 **NOT VERIFIED**（不是 FAIL）。
- 项目内无针对本作的 PlayMode/EditMode 自动化测试程序集；`CampaignReviewOnce` 的 `Normal()` 等方法硬编码了错误路径 `Assets/StreetSkate/Campaign/Stages`，直接调用会得到 0 场景；`Library/StreetSkateCameraReview/campaign-physics.json` 时间戳为 11-18，属于重构前旧数据，不可用于本次验收。
- `Docs/audit/audit_levels.py` 的 `STAGES` 同样指向旧路径，直接跑会得到 0 场景；按主理人指示**未修改原脚本**，且以 MCP 实测为准，故本次未运行它。
- 建议下一步：由真人/可控机器人完成 S7 双跳段专项试玩，再补一次全程通关；在此之前不应把「可通关」写进验收结论。

---

## 4. 发现的问题与严重度

| 编号 | 问题 | 严重度 | 证据 | 建议 |
| --- | --- | --- | --- | --- |
| I1 | **三星激励失效（静态已证实）**：`RatingScore = collected×100 + trickScore`，阈值 13600 ≡ 136 个金标；静态核算主线可达 **141** 个（含必经三杆接力），已超过阈值。当前 `lerp(0.60,0.75,Demand)` 在 Tags=181、Demand≤1.0 下上限就是 13600，无法通过 Demand 抬到 16000 | **Major** | 场景 pickups=181；主线/高线逐 Tag 归类见 §9；campaign threeStars=13600；`RooftopRun.cs:78`、`RooftopCampaign.cs:55`；设计 §5/§9 D3 | 优先削减主线 Flat/Gap 自带 Tag 密度，使主线 <136（需重烘焙并重测阈值）；调整全局阈值公式须主理人审批；**禁止手改烘焙后的 threeStars** |
| I2 | 未完成动态全通关验证；自动机器人在 S7 长跳失败（x≈561） | **Minor（证据缺口）** | §3 | 补 S7 专项 + 全程试玩，记录首通/熟练时长 |
| I3 | 「恢复距离 ≥55 m」口径歧义；严格口径下 S3→S4 = 42.1 m | **Minor** | §1.3 | 主理人确认口径；若采用严格口径，需在 S3/S4 之间补约 13 m 缓冲，但会牵动锚点，不建议本次改 |
| I4 | S9 主甲板 54 m 空洞完全依赖 3 根 transfer rail，无低线兜底 | **Minor（风险）** | §1.2 | 试玩重点观察三杆落点判定与相机取景；若失败率过高，考虑增加一根接应杆 |
| I5 | S10 末端余量仅 0.944 m | **Info** | §2 | 后续任何 S10 调整都必须重新烘焙并复核终点 |
| I6 | 控制台 global light 信息日志 | **Info** | §1.5 | 非本次引入，可不处理 |

---

## 5. CP5 锚点独立裁决：812 正确

**裁决：工程落在 X=812 是正确的；828 是文档笔误（现已修正）。**

理由：

1. 设计自身的硬性规则（§5「失败成本过高」与 §6.2）规定：检查点放在困难段**入口**，即 S3/S5/S7/S9/S11 的 `Segment()` 起点。
2. S10 以 `QuietFlat(812f - cursor.x)` 收口，故 S11 的 `Segment()` 在 `cursor.x = 812` 被调用；实现中的 `AddCheckpoint(new Vector2(812f, cursor.y))` 正位于该 `Segment()` 起点。
3. MCP 实测 CP5 = (812.000, -8.010)。若放在 828，则位于 S11 段内 16 m 处（已过 6 m 静默平段和第一块移动平台），不再是段入口，会把「读两块平台 + 坡口大跨」这一整段考题从中间切开，与规则冲突。
4. 设计文档头部表、§3、§6.2、§6.3、§8 原写 828，与 §2 段表 S11 的「CP5 @812」矛盾；design-strategist 已在 §9 D4 记录并统一修正为 812。审计确认修正后全文一致。

---

## 6. 三星阈值独立裁决：数值正确，但设计意图未成立

- **数值层面 PASS**：Tags=181，Demand=1.0，`round(181 × 0.75) × 100 = 13600`；twoStars=`round(181×0.44)×100=8000`。烘焙器公式执行正确，工程未手改 Tag。
- **意图层面 CONCERNS**：
  - 评分口径为 `RatingScore = collected × 100 + trickScore`（`RooftopRun.cs:78`），三星比较的是 `RatingScore`（`RooftopCampaign.cs:55`）。因此 13600 ≡ **136 个金标**，且额外 trickScore 只会进一步降低所需 Tag 数。
  - 设计 §5 原写「低线预估 150–160 Tags → 11200–12000 分，够二星不够三星」，该算式错误：150 Tags 已是 **15000 分**，超过 13600。即按设计自身的低线估计，**不走高线也能拿三星**。
  - 当前公式在 Demand 上限 1.0 时的阈值上限就是 0.75×Tags；以 181 Tags 计无法抬到 16000。所以这不是「阈值差 300 分」的小误差，而是**高线价值论证失效**的结构性问题。
- **结论**：接受 13600 作为烘焙产物（不改数值），但把「三星是否需要走高线」列为 **Major**。§9 的静态核算已证明主线可达金标 **141 ≥ 136**，因此**激励失效不再只是试玩假设**：即使完全不走可选高线、且 trickScore=0，也足够三星。需要设计成员给出不依赖手改阈值的修正方案；试玩只用于确认实际收集率，而非判定该风险是否存在。

---

## 7. 已知限制

1. 本报告只证明**静态结构与数值达标**，不证明**真人可通关**；动态通关证据缺失，见 §3。
2. 自动物理机器人使用 PreviewScene 内存态，未写盘；其失败点可能受启发式参数影响，不能反向证明关卡有缺陷。
3. 未运行 `Docs/audit/audit_levels.py`（路径失效，且按指示不改原脚本）；未采信任何旧物理 json。
4. 未做手机端读图/可读性试玩，S2 双闸与 S9 三杆的认知负荷仍待 Playtest 验证。
5. 质量门为**建议性门控（advisory）**：本审计给出 CONCERNS，最终放行由用户决定。

---

## 8. 审计结论

- §6.3 中**所有可静态验证的硬性验收项全部 PASS**：跨度、CP 数量与锚点、11 段 cues、五大断口宽度、窄台宽度、16.6 m 单深碗、机关配比、无 Crane 复用、配置与改动边界、编译与控制台。
- 存在 **1 项 Major（三星激励已静态证实失效，见 §9）** 与 **1 项证据缺口（动态通关未验证）**，另有 3 项 Minor/Info。
- **质量门：CONCERNS**。建议：可以进入人工试玩/交付评审，但**不应再对外宣称「三星需要走高线」**；如需正式放行，请由用户对 I1/I2 做明确取舍。

---

## 9. D3 补充：181 个金标的主线 / 高线静态核算

> 按 team-lead 补充要求执行；只读，未加临时代码、未改 Assets。方法：MCP `SerializedObject` 导出 181 个 pickup 的完整 X/Y；再从场景中的 Rail / UpperDeck `EdgeCollider2D` 端点按原语公式反推高线 Tag 坐标，与 pickup 坐标做容差 0.06 匹配。

### 9.1 归类结果（精确匹配，非估算）

| 类别 | 原语 / 名称 | 数量 | 是否必经 |
| --- | --- | ---: | --- |
| 可选高线 | 8 根可选 Rail ×4 Tags：`Scaffold service rail`、`Catwalk launch rail`、`Tier-3 rail`、`Wall-exit rail`、`Narrow platform rail`、`Bowl approach rail`、`Bowl exit rim rail`、`Final service rail` | 32 | 否 |
| 可选高线 | 4 座 UpperDeck ×2 Tags：`Gate bypass`、`Tier-2 catwalk`、`Broken scaffold bridge`、`Upper transfer landing`（含 `WallTransfer` 上层台） | 8 | 否 |
| **可选高线合计** | — | **40** | 可全部跳过 |
| 主线 | `Flat` 自带 Tags、各 `GapTo`/`ArcLaunch`/`MorningNarrowTransfer` crossing Tags、7 个 `MovingPlatform` Tags、2 个 `WallTransfer` 墙面 Tags、2 个圆环 `SteelLoop` Tags、落台平段 Tags | 129 | 是 / 主线操作可得 |
| 主线 | **`ScaffoldRelay` 三根 transfer rail ×4 Tags**（S9 跨越 54 m 主甲板空洞的唯一通路，不是可选高线） | 12 | **必经** |
| **主线可达合计** | 129 + 12 | **141** | — |

交叉校验：40（高线）+ 141（主线）= **181**，与场景 `pickups.arraySize` 完全一致；40 个高线 Tag 的预期坐标与场景 pickup **40/40 全部匹配**，无误判或无主。

### 9.2 裁决

- **主线可达金标 = 141（78.9%）≥ 136（三星门槛）**。即使玩家完全不走上述 40 个高线 Tag、且 `trickScore = 0`，`RatingScore = 141×100 = 14100 > 13600`，仍可拿三星。
- 对照判据（≤120 必需 / ≥136 失效 / 121–135 灰区）：**落入 ≥136，判定激励失效**。
- 121–135 灰区不成立：若把 S9 三根必经 relay rail 的 12 个 Tag 误算为高线才会得到 129，但那 12 个 Tag 位于唯一通路上，玩家不走就无法跨越 lip 662→landing 716 的 54 m 空洞，不能视为「高线」。
- 因此 D3 **不需要真人试玩即可判定**：风险是结构性的，不是「尚未证实」。试玩仍应做，但目的改为测量实际主线收集率以校准缓解幅度。

### 9.3 缓解建议（按优先级，均未执行）

1. **首选**：削减主线 Flat / Gap 自带 Tag 密度（`Flat()` 每 4.7 m 一个、每次 `GapTo` 3 个 crossing Tags 是主要来源），使主线可达数降到 <136；建议目标 ≤125，为 `trickScore` 留出余量。必须重新烘焙并重跑本审计。
2. 若削减后仍不足，可考虑把部分 crossing Tags 上移到高线路径（需设计成员确认可读性）。
3. **备选（需用户决策，禁止自行执行）**：调整 `CampaignTrackBaker` 的 `lerp(0.60,0.75,Demand)` 系数。这是全局公式，会影响全部 20 关的三星阈值，须主理人/用户明确审批。
4. **禁止**：直接手改烘焙后的 `threeStars`（违反 §7 与 baker 公式约定）。

### 9.4 静态数据的边界

- 本核算回答的是「主线**可达**上限」，不回答「普通玩家实际会吃到多少」。若玩家在移动平台/圆环上漏吃部分 Tag，实际收集可能低于 141；但只要存在一条不碰高线仍能拿到 ≥136 的走法，三星对高线的强制力就不成立。
- 未据此判定关卡不可通关；动态通关状态仍为 §3 的 **NOT VERIFIED**。
