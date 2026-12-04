# 《禁忌力学》15 关赛道结构与机关逻辑重构报告

> 目标：把「15 关版本」被压缩成平路的赛道，恢复成大型、有表现力、机关与地形互为因果的极限滑板线路，
> 同时**不降低**难度曲线、**不缩短**关卡、**不改**移动手感与核心跳跃物理、**不撤销**性能优化。
>
> 结论先说：15 关全部重建完成，长度误差 0.00 m，编译 0 error，烘焙资源 0 缺失脚本 / 0 空引用。
> 02 关从「按住前进键」改成 21 个节拍的完整滑板公园；其余 14 关的**尾段**（合计 11.24 km，占总长度 38%）
> 由新的路段合成系统重建。**仍有遗留问题**：07–14 关的**手工路由主体**平路占比 83–95%，
> 是下一轮必须处理的对象，本报告第 9 节给出精确坐标清单与改法。

---

## 0. 执行边界（严格遵守）

| 约束 | 状态 |
|---|---|
| 进入 PlayMode / 任何运行态接口 | 未执行 |
| 构建项目 / 导出 WebGL / APK | 未执行 |
| 上传 TapTap / 提审 | 未执行 |
| Git commit / push / checkout | 未执行（仅 `git status` 只读查看） |
| 迁移 Unity 版本 / 图形 API | 未执行 |
| 虚构「已实机验证」结论 | 未发生；第 10 节明确列出仍需真机确认项 |

所有验证手段只有三种：
1. **离线数学**：用 `RooftopSkater` / `RooftopLoopTrack` / `RooftopSpringPlate` / `RooftopUpdraft` 的真实参数复算运动包络；
2. **Editor 非运行态反射构建**：在 `isPlaying=false` 下用反射构造 `CampaignTrackCourse` 并调用 `Build()`，
   读取 `Finish / Landings / MainJumpEdges / Loops / Checkpoints / SectionLog` 等只读结果（临时 GameObject 用完即销毁）；
3. **烘焙后资源静态扫描**：`AssetDatabase` 载入 15 个 stage prefab，逐组件检查空引用、缺失脚本、长度、检查点、顶点数。

烘焙通过既有菜单工具 `Street Skate/Bake Campaign Routes`（`CampaignTrackBaker.BakeCourses(1, 15)`），
耗时 12.3–17.2 s，控制台无 error（仅一条 MCP WebSocket 无关告警）。

---

## 1. 根因诊断：15 关为什么变平庸

旧实现的 `ExtendChaosRoute()` 不是玩法系统，而是**长度填充器**：

```
剩余长度 → 用 16 种 RhythmSection 符号切成固定宽度小块 → 每块内做几米断口
        → 块尾用 Roller() + QuietFlat() 把余量"补平"
```

于是每一段都长成同一个形状：**几米小缝 + 长平路**。玩家不需要读地形、不需要蓄力、不需要选线，
按住前进键即可通过。地形只占用了跳跃包络的 30%–50%，机关成了"贴纸"而不是"解法"。

**本次重构的核心置换**：把「块 + 补平」换成「路段合成」——
每个路段先声明**进入区 / 核心地形 / 机关 / 运动过程 / 落地区 / 衔接**，
再让**落地区吃掉本段全部余量**。落地区变宽是容错，不是填充；
余量不再用来摊平路面，而是变成更宽的接住范围。

### 量化对比（同一套度量：坡度 |dy/dx| < 0.012 记为平路）

| 关 | 手工段平路占比 | 合成段平路占比 | 最长连续平路 |
|---|---|---|---|
| 01 | 57% | 62% | 32 m |
| 02 | 67% | 72% | 71 m |
| 03 | 61% | 63% | 56 m |
| 04 | 68% | 52% | 82 m |
| 05 | 58% | 56% | 56 m |
| 06 | 60% | 60% | 63 m |
| 07 | **86%** | 73% | 40 m |
| 08 | **95%** | 69% | 57 m |
| 09 | **89%** | 66% | 96 m |
| 10 | **92%** | 83% | 78 m |
| 11 | **90%** | 49% | 52 m |
| 12 | **83%** | 71% | 53 m |
| 13 | **94%** | 76% | 53 m |
| 14 | **94%** | 64% | 61 m |
| 15 | **85%** | 51% | 52 m |

读法：**合成段（本次新建）平路占比 49%–83%，手工段（15 关版本原有路由）07–14 关高达 83%–95%。**
这就是"按住前进键"的量化来源，也是第 9 节遗留清单的依据。

---

## 2. 代码改动清单

| 文件 | 改动 | 说明 |
|---|---|---|
| `Editor/CampaignTrackCourse.Sections.cs` | **新建 593 行** | 路段合成器：14 种 `SectionKind`、包络标定函数、预算反解、圆环可行速度校验、`SectionLog` 审计字段 |
| `Editor/CampaignTrackCourse.Chaos.cs` | **重写，232 → 约 30 行** | 删除 `RhythmSection` 枚举、`RhythmRoutes`、`BuildRhythmSection`、`DecodeRhythm`、`RhythmWidth`、`Roller/QuietFlat` 填充器；只保留 `AirGravity` 常量、`AddDensityRoof` 直通实现、`SpringRoof`（Kinetic 段依赖） |
| `Editor/CampaignTrackCourse.Routes.cs` | `RailSchool()` **整体重写**（100+ 行绝对坐标 → 相对坐标）；删除死代码 `RailSchoolBowl()` | 02 关主路由 |
| `Editor/CampaignTrackCourse.StreetLine.cs` | 新增 `HookCrossing()` | 不依赖绝对 X 的挂钩跨楼插入（复用了 `insertAt` 外插与 offset 平移） |
| `Editor/CampaignTrackCourse.Early.cs` | 删除 `ExtendRailSchool()`（41 行） | 仅 02 关使用，已被重写覆盖 |
| `Editor/CampaignTrackCourse.cs` | `LoopRadius()` 改为**下限语义**（02 关 ≥ 3.5）；`SteelLoop()` 入口加 `AssertLoopFeasible()` | 圆环半径变大必须走生成参数，禁止 Transform Scale |
| `Editor/CampaignStreetLineSections.cs` | 02 关计划改用哨兵 `at`（`SentinelSplice = -1e6`） | 修复 02 关挂钩被「按绝对 X 找平屋面」重复触发导致的 `IndexOutOfRangeException` |

**总新增 11.24 km 合成赛道（占总长 29.26 km 的 38%），外加 02 关 525 m 主路由重写（合计 ≈ 40%）。**
关卡数 15、难度曲线 `[3, 3.5, 4, 4, 5, 5, 6, 6, 7, 7, 8, 7, 7.5, 8, 9]`、玩家物理与全局速度参数**均未改动**。

---

## 3. 路段合成系统（14 种 SectionKind）

| SectionKind | 语义 | 名义宽度 | 核心机关 |
|---|---|---|---|
| `ArcBuilding` | 下坡蓄速 → 大型弧形跳台 → 跨楼 | 56 | `ArcLaunch` 弧坡口红跳 |
| `WindBuilding` | 短坡进风区 → 风扇跨楼 → 宽落台 | 68 | `VentRoof` / `RooftopUpdraft` |
| `SpringTower` | 屋脊弹簧 → 高空抛射 → 下层屋顶 + 磨栏 | 64 | `SpringCrossing` / `RooftopSpringPlate` |
| `BoostLoopBowl` | 大碗池 → 加速带 → 大半径圆环 | 82 | `Bowl` + `BoostStrip` + `SteelLoop` |
| `GravityLoopDrop` | 高位落差 → 重力环 → 下坡出环 → 补跳 | 64 | `GravityLoop` |
| `RailRelay` | 两段转杆接力跨街 | 58 | `RailCrossing` |
| `CounterweightFork` | 配重翻板分流：上层高分线 / 下层通过线 | 58 | `BuildCounterweight` + `UpperDeck` |
| `MovingSpan` | 移动平台承担跨楼连接 | 58 | `MovingPlatform` + `GapTo` |
| `CrackedRun` | 三块裂板，读塌陷节奏 | 64 | `CrackedRoofs` / `RooftopBreakawayDeck` |
| `PatrolLane` | 巡检车预警 + 窄落点 | 56 | `MaintenanceTrolley` |
| `DuctLaunch` | 低顶通道出口立刻起跳 | 60 | `DuctExit`（下蹲 1.22 / 站立 2.04 净空 1.39） |
| `BrakeBridgeLane` | 刹停开桥的限时窗口 | 60 | `BrakeBridgeCrossing` |
| `WallKicker` | 弧墙弹射跨楼 | 74 | `WallTransfer` + `AddWallTrack` |
| `CrownedHookLoop` | 拱形屋面 → 挂钩 → 大环 → 拱形屋面 | 158 | 复用 `BuildEndgameSection(GrabLoop)`（旧 20 关招牌组合） |

### 3.1 断口宽度不再按关号拍脑袋，而是按运动包络取

玩家实际参数（`Player.prefab` + `RooftopSkater`，全部只读核对，未修改）：

- `gravityScale = 2.5`，`Physics2D.gravity.y = -9.81` → **空中重力 24.525 m/s²**
- `SkatePace = 1.3`，`TopSpeed = 11.28 × 1.3 = 14.664 m/s`
- 短跳 6.6 / 满蓄 11.8，`ChargePeak = 0.8 ± 0.07`，`jumpSpeedTransfer = 0.06`（cap 1.4）
- 空中重力偏置：|vy| < 2 用 0.8×，下落 1.2×，下蹲速降 1.45×
- 弧形坡口红跳额外抬升 `rampLift = Clamp(-vx·nx/ny, 0, 2.3)`

离线复算包络：

| 运动方式 | 平飞距离 |
|---|---|
| 满蓄 @14.66 | **15.28 m** |
| 满蓄 @12 | 12.36 m |
| 满蓄 @10 | 10.20 m |
| 短跳 @14.66 | 9.32 m |
| 弧形坡口红跳（+2.3） | **18.8–20.3 m** |
| 弧形坡口只顺坡滚出 | 8.5 m |
| 弹簧 (19.7, 24.8) | **39.6–40.8 m** |
| 风扇（12→17.4 m/s，升力 30） | **50–61 m** |

由此标定生成区间（括号内为占包络比例）：

| 断口类型 | 生成区间 | 占包络 | 通过机制 |
|---|---|---|---|
| `PlainSpan` | 8.6 → 13.4 m | 56% – 88% | 满蓄跳（默认无机关） |
| `ArcSpan` | 14.6 → 18.6 m | 78% – 92% | **必须**坡口红跳 |
| `SpringSpanFor` | 29.5 → 35 m | 74% – 88% | 屋脊弹板 |
| `WindSpan` | 38 → 50 m | 76% – 82% | 风扇气流 |
| `BrokenSpan` | 7.4 → 10.4 m | 49% – 68% | 裂板间距（读节奏） |
| `WallKicker` | 5.5 → 10.5 m + 阶段放宽 1.15–2.05 m | — | 弧墙弹射 |

**任何超过普通包络（15.28 m）的断口，生成时必有机关在场**——这是代码层面的约束，不是设计口号：
`WindBuilding` 只能出风、`SpringTower` 只能出弹板、`ArcBuilding` 只能出弧坡。

### 3.2 圆环可行速度校验（新增）

```csharp
// 入环门槛 sqrt(6.1·g·R_eff)，加速带目标 sqrt(6.5·g·R_eff)
// 把速度从巡航 14.66 推到目标所需加速度必须 < 22 m/s²（脚本上限）
private void AssertLoopFeasible(float radius, float stripLength, string owner)
```

`SteelLoop()` 入口一旦 `boostLength > 0` 就校验，半径写太大直接抛错，
不会烘焙出「入环必掉」的圆环。

### 3.3 长度零误差的三处修正

烘焙器对长度是硬校验（`|span - ChaosTargetSpan| > 0.06` 直接抛错）。过程中修掉三类记账错误：

1. **重复分配助跑长度**：`BuildBoostLoopBowl` 用助跑**之前**的 `remain` 算碗池预算，
   等于把助跑那段重复分配一次 → S02/S04/S12 各超长 8.6–9.1 m。
   改为助跑后重算 `budget = end - cursor.x`。
2. **忘记跨越会推进游标**：`WallTransfer` 内部 `gap += Lerp(1.15, 2.05)`，
   而 `Add(landing)` 会把游标推到 `lip + gap`，这段必须计入 fixedCost
   → S03/05/06/09/11/15 各超长 0.69–1.26 m（超长量正好等于 `Lerp(1.15,2.05) - 0.55`）。
3. **余量收口丢尾**：`CloseSection` 原来 `remaining < 1 m` 直接 return，
   每段最多丢 1 m → S04 少 0.20 m、S05 少 0.45 m。改为吃掉全部余量（含不足 1 m 的小段）。

---

## 4. 15 关逐关结构（最终烘焙结果）

`手工段` = 关卡原有路由；`合成段` = 本次新建的路段合成器；`合成序列` = 实际生成的路段类型顺序（`>` 为衔接方向）。

| 关 | 总长 | 手工段 | 合成段 | 路段数 | 合成序列 |
|---|---|---|---|---|---|
| 01 FIRSTPUSH | 738.35 | 421.9 | 316.5 | 3 | ArcBuilding > CrackedRun > RailRelay |
| 02 RAILSCHOOL | 1406.90 | 524.9 | 882.0 | 10 | BoostLoopBowl > ArcBuilding > WindBuilding > SpringTower > CounterweightFork > MovingSpan > ArcBuilding > WindBuilding > SpringTower > CounterweightFork |
| 03 ROOFTOPSTEPS | 1400.25 | 894.9 | 505.4 | 6 | CrackedRun > WindBuilding > RailRelay > WallKicker > PatrolLane > WindBuilding |
| 04 MORNINGCIRCUIT | 1464.23 | 894.9 | 569.3 | 6 | BoostLoopBowl > ArcBuilding > GravityLoopDrop > SpringTower > MovingSpan > ArcBuilding |
| 05 LOADINGDOCKS | 1522.05 | 894.9 | 627.2 | 6 | WallKicker > BrakeBridgeLane > WindBuilding > CrackedRun > ArcBuilding > BrakeBridgeLane |
| 06 CRANEYARD | 1404.38 | 894.9 | 509.5 | 6 | MovingSpan > CounterweightFork > WallKicker > SpringTower > RailRelay > CounterweightFork |
| 07 SCAFFOLDLINE | 1940.75 | 1193.0 | 747.8 | 9 | RailRelay > MovingSpan > CrackedRun > ArcBuilding > SpringTower > MovingSpan > CrackedRun > ArcBuilding > SpringTower |
| 08 SHIFTCHANGE | 1850.59 | 1163.9 | 686.7 | 8 | CrackedRun > PatrolLane > MovingSpan > BoostLoopBowl > ArcBuilding > PatrolLane > MovingSpan > BoostLoopBowl |
| 09 WATERFRONT | 2133.53 | 1283.7 | 849.8 | 9 | PatrolLane > CounterweightFork > WallKicker > SpringTower > RailRelay > CounterweightFork > WallKicker > SpringTower > RailRelay |
| 10 BREAKWATER | 2311.07 | 1595.9 | 715.2 | 8 | DuctLaunch > WindBuilding > CrackedRun > PatrolLane > ArcBuilding > WindBuilding > CrackedRun > PatrolLane |
| 11 CONTAINERROOFS | 2508.24 | 1577.6 | 930.6 | 11 | BrakeBridgeLane > MovingSpan > WallKicker > GravityLoopDrop > RailRelay > MovingSpan > WallKicker > GravityLoopDrop > RailRelay > BrakeBridgeLane > WallKicker |
| 12 HARBORCIRCUIT | 2554.75 | 1592.2 | 962.6 | 11 | WindBuilding > ArcBuilding > CounterweightFork > BoostLoopBowl > SpringTower > ArcBuilding > CounterweightFork > BoostLoopBowl > SpringTower > WindBuilding > CounterweightFork |
| 13 AMBERLINE | 2299.78 | 1489.6 | 810.2 | 9 | SpringTower > RailRelay > PatrolLane > ArcBuilding > BrakeBridgeLane > **CrownedHookLoop** > RailRelay > PatrolLane > ArcBuilding |
| 14 SUNSETRELAY | 2923.06 | 1849.4 | 1073.7 | 10 | SpringTower > WindBuilding > CounterweightFork > CrackedRun > GravityLoopDrop > **CrownedHookLoop** > WindBuilding > CounterweightFork > CrackedRun > GravityLoopDrop |
| 15 LONGSHADOWS | 2806.44 | 1754.7 | 1051.7 | 10 | GravityLoopDrop > WallKicker > SpringTower > WindBuilding > ArcBuilding > BoostLoopBowl > **CrownedHookLoop** > WallKicker > SpringTower > WindBuilding |

**防模板化**：路段环每跑完一轮就把起点旋转一格（`KindAt()`），
所以 07/09/11/12 这类「段数 ≈ 环长 × 2」的关卡不会出现「同一串路段原样重复两遍」。
相邻两段保证不同型（环内元素互异 + 旋转后边界仍互异）。

**`CrownedHookLoop`（旧 20 关招牌组合回归）**：拱形屋面起飞 → 挂钩跨楼 → 大环 → 拱形屋面落地，
13/14/15 关各一次，长度 161–168 m，直接复用已验证的 `BuildEndgameSection(GrabLoop)`，
没有复制第二套机关拼装代码。

---

## 5. 02 关专项（这次的重点）

### 5.1 重写前的问题

- 主体是绝对坐标手摆的 `RailSchool()`，难度 3.5 但节奏破碎；
- 圆环传入半径 2.45，`LoopRadius` 无下限，圆环小到读不出尺度；
- 中段大段「长下坡 + 平屋脊」，只需按键；
- 挂钩插在固定 X 的平屋面上，`at = 0` 时被位置匹配重复触发 → 直接 `IndexOutOfRangeException`，02 关根本生成不出来。

### 5.2 重写后的 21 个节拍（实测 x 位置）

| x | 节拍 | 机关 |
|---|---|---|
| 2.5 | 黄色路障短跳 → 缓坡上屋顶 | 教学 |
| 15.5 | 长下坡攒速 → 推上公园屋顶 | 蓄速区 |
| 75.5 | 深碗（`Bowl(8.6, 21, 6, 21)`） | 大碗池 |
| 125.2 | 加速带 → **大环 R=3.90** | BoostStrip + SteelLoop |
| 167.8 | 弧坡口红跳跨楼（span 16.5 m） | ArcLaunch（78–92% 包络） |
| — | 挂钩跨楼 ① | HookCrossing |
| 320.8 | 屋脊弹板 → 高空磨栏 | SpringPlate + UpperDeck + Rail |
| 360.8 | 风扇跨楼（42 m） | VentRoof |
| 428.8 | 配重翻板分流（上层磨栏 / 下层直通） | Counterweight |
| 474.8 | 移动平台换层 | MovingPlatform |
| 508.3 | 检修车预警 | MaintenanceTrolley |
| 546.3 | 转杆接力跨街 | RailCrossing |
| — | 挂钩跨楼 ② | HookCrossing |
| 527.3 起 | 10 段合成：碗池环 / 弧跳 / 风扇 / 弹板 / 配重 / 平台 ×2 轮 | 见第 4 节 |

节奏覆盖了任务要求的全部元素：**简单起步 → 下坡蓄速 → 大型碗池 → 加速圆环 → 弧形弹射跨楼 →
弹簧辅助抬升 + 高空磨栏 → 风扇跨楼 → 配重路线分流 → 移动平台 → 预警攻击 → 挂钩跨楼 → 综合衔接 → 终点**。

### 5.3 02 关圆环

| 圆环 | 半径 | 类型 | 加速带 |
|---|---|---|---|
| 公园大环 | **3.90** | 加速环 | 17 m |
| 合成段大环 | **4.05** | 加速环 | 16 m |

两座圆环都在任务要求的 3.5–4.5 世界单位区间，且**大小不同**（读得出尺度差别）。
可行性：R=4.05 时目标速度 `sqrt(6.5 × 24.525 × 3.41) = 23.3 m/s`，
从巡航 14.66 在 16 m 加速带内推到 23.3 需要 10.3 m/s²，低于脚本上限 22 m/s² ✔。

---

## 6. 全关圆环半径（烘焙后实测，`b` = 加速环，`g` = 重力环）

| 关 | 半径 |
|---|---|
| 01 | — |
| 02 | 3.90b, **4.05b** |
| 03 | 2.65b |
| 04 | 2.80b, 3.10g, 3.20g, 3.35b, 3.32b, 2.70g |
| 05 | — |
| 06 | 3.00b, 3.20g |
| 07 | — |
| 08 | 3.75b, 2.90b |
| 09 | — |
| 10 | — |
| 11 | 4.18g, 3.10g |
| 12 | 3.97b, 3.00b |
| 13 | 2.80b |
| 14 | 4.18g, 2.82b, 4.18g |
| 15 | **4.40g**, 3.20b, 2.84b |

同一关内大小分两档（按「本关已生成的圆环数」交替，而不是按路段序号——
按序号时 02 关两次都取到 3.5，4.05 一次没用上，已修）。
重力环不需要加速带：落差 `3.15 × (R - 0.64) - 0.8` 自带能量，
R=4.18 时落差 10.35 m，入环速度 `sqrt(14.66² + 2 × 24.525 × 10.35) = 26.9 m/s`，
远高于门槛 23.0 m/s ✔。

---

## 7. 大断口：靠什么过去（逐类说明）

| 断口 | 生成区间 | 静态包络 | 结论 |
|---|---|---|---|
| 普通跨楼（8.6–13.4 m） | `PlainSpan` | 满蓄 15.28 m | 静态可通过；只要求按住蓄力，不要求时机 |
| 弧形跳台（14.6–18.6 m） | `ArcSpan` | 坡口红跳 18.8–20.3 m | **必须**在坡口满蓄离地；顺坡滚出只有 8.5 m，会掉 |
| 风扇跨楼（38–50 m） | `WindSpan` | 风扇 50–61 m | 仅靠风扇气流；未起跳时气流无效（`!IsOnDeck`），必须在风口抬板 |
| 弹簧抛射（29.5–35 m） | `SpringSpanFor` | 弹簧 39.6–40.8 m | 弹板自动发射（19.6–20.5, 24.4–25.2），落点由 `upperLandingOffset` 定向 |
| 弧墙弹射（5.5–10.5 m + 放宽） | `WallKicker` | 弧墙离墙速度 (11, 5.4) | 沿弧墙离心，离墙后平飞；落台宽 9 m 以上 |
| 裂板（7.4–10.4 m） | `BrokenSpan` | 短跳 9.32 / 满蓄 15.28 | 读塌陷节奏，不是读距离 |
| 转杆接力（24–33 m） | `RailRelay` | 杆尾跳跃 + 释放加成 | 两段杆接力，第一段 42% 长、第二段 ≥ 8 m |
| 移动平台（11–17.9 m） | `MovingSpan` | 平台承载 | 等平台靠近落脚高度再过去 |
| 挂钩跨楼（20–27 m） | `StreetLine` | `StreetLineReelStart 5.8`、`ReleaseBoost 2.4`、释放 10.5–19 m/s | 抓杆后自动收线，杆尾弹射 |
| 刹停桥（16.5–18.5 m 桥 + 6.5–10.5 m 出口） | `BrakeBridgeLane` | 桥扣合后正常跳跃 | 限时窗口，刹停等绿灯 |

**静态计算通过 ≠ 实际游玩通过**。以上都是「给定正确输入时轨迹成立」，
即：满蓄在坡口、风口起跳、弹板正中、等平台到位、抓杆时机正确。
玩家操作失误会掉，这是设计意图，不是缺陷。

---

## 8. 静态验收结果

### 8.1 长度（硬校验）

15 关**全部精确命中** `CampaignStageTuning.ChaosTargetSpan`，误差 `0.00 m`（阈值 ±0.06 m）：

```
01 738.35  02 1406.90  03 1400.25  04 1464.23  05 1522.05
06 1404.38 07 1940.75  08 1850.59  09 2133.53  10 2311.07
11 2508.24 12 2554.75  13 2299.78  14 2923.06  15 2806.44
```

无关卡缩短（烘焙器 `span < previousSpan - 0.02` 校验通过）。

### 8.2 资源完整性（15 个 stage prefab 逐组件扫描）

- **缺失脚本 0**、**关键字段空引用 0**
  （检查项：`RooftopLoopTrack.risingArc/returnArc`、`RooftopWallTrack.surface`、
  `RooftopSpringPlate.plate`、`RooftopBrakeBridge.bridge`、`RooftopBreakawayDeck.floor`、
  `RooftopMaintenanceTrolley.vehicle`、`RooftopCounterweightRamp.ramp`）
- 检查点数量 3–17 个/关，全部落在 spawn 与 finish 之间且严格递增（烘焙器校验）
- 网格顶点数 1480–6639/关（含美术网格），未超出既有量级

### 8.3 编译

`refresh_unity(compile=request)` 后控制台 **0 error / 0 warning**。

### 8.4 机关分布（烘焙后实测，含关卡原有机关）

| 关 | 环 | 弧墙 | 弹板 | 风扇 | 升降台 | 巡检车 | 刹停桥 | 裂板 | 挂钩 |
|---|---|---|---|---|---|---|---|---|---|
| 01 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 3 | 1 |
| 02 | 2 | 0 | 3 | 5 | 2 | 1 | 0 | 0 | 2 |
| 03 | 1 | 1 | 0 | 4 | 0 | 1 | 0 | 3 | 1 |
| 04 | 6 | 0 | 1 | 1 | 1 | 0 | 0 | 0 | 2 |
| 05 | 0 | 1 | 0 | 1 | 0 | 0 | 2 | 3 | 2 |
| 06 | 2 | 2 | 1 | 1 | 1 | 0 | 0 | 0 | 1 |
| 07 | 0 | 0 | 2 | 1 | 9 | 0 | 0 | 7 | 2 |
| 08 | 2 | 0 | 0 | 0 | 4 | 3 | 0 | 23 | 2 |
| 09 | 0 | 2 | 2 | 2 | 0 | 25 | 0 | 0 | 3 |
| 10 | 0 | 0 | 0 | 3 | 0 | 3 | 0 | 8 | 2 |
| 11 | 2 | 3 | 1 | 1 | 4 | 1 | 14 | 0 | 3 |
| 12 | 2 | 0 | 3 | 21 | 0 | 0 | 0 | 0 | 3 |
| 13 | 1 | 0 | 2 | 1 | 0 | 2 | 1 | 0 | 4 |
| 14 | 3 | 0 | 23 | 4 | 0 | 0 | 0 | 6 | 5 |
| 15 | 3 | 3 | 3 | 5 | 2 | 0 | 0 | 2 | 5 |

（09 的 25 台巡检车、12 的 21 个风口、14 的 23 块弹板、11 的 14 座刹停桥主要来自关卡原有路由，
是那几关原本的主题语言，本次未删减。）

### 8.5 11/12 关松紧关系

任务要求 12 关比 11 关轻松。当前结构依据：

- 11 关靠 `BrakeBridgeLane`（限时窗口）×3 + `MovingSpan`（等平台）×2 + `WallKicker`×2 + `GravityLoopDrop`×2 + `RailRelay`×2
  → 全部是**需要等待/时机**的机关；
- 12 关靠 `WindBuilding`×2 + `ArcBuilding`×2 + `CounterweightFork`×2 + `BoostLoopBowl`×2 + `SpringTower`×2
  → 全部是**给速度/给高度**的机关，容错更大。

合成段平路占比 11 关 49%、12 关 71%，也印证 12 关收口更宽松。但**这是结构推断，不是实机体感**，列入第 10 节待确认。

---

## 9. 遗留问题（必须写清楚）

### 9.1 07–14 关的手工路由主体仍然平

本次重建的是 `ExtendChaosRoute()` 之后的**尾段**（11.24 km）。
尾段之前的**手工路由**是「15 关版本」原有的，未重写，平路占比 83%–95%：

| 关 | 手工段长度 | 手工段平路占比 | 最长连续平路 |
|---|---|---|---|
| 07 | 1193 m | 86% | 40 m |
| 08 | 1164 m | 95% | 57 m |
| 09 | 1284 m | 89% | **96 m** |
| 10 | 1596 m | 92% | 78 m |
| 11 | 1578 m | 90% | 52 m |
| 12 | 1592 m | 83% | 53 m |
| 13 | 1490 m | 94% | 53 m |
| 14 | 1849 m | 94% | 61 m |

**为什么没有直接改**：这些路由用**绝对坐标**写死（`Flat(403f - cursor.x)`、`new Vector2(347.9f, -5.63f)`），
在长平路中间插入任何东西都会把游标推歪，后面所有绝对目标全部错位。
要改必须逐路由重写为相对坐标（02 关已经这么做过，525 m 用了完整一轮）。
在没有 PlayMode、无法实机验证的前提下，盲改 8 条长路由的失败面（断口无解、
机关悬空、落点错位）远大于收益，因此把清单列清楚，等确认后再动。

### 9.2 精确坐标清单（可直接照单施工）

**10 关 BREAKWATER（最严重，14 条 ≥ 40 m 平路，手工段 92% 平）**

```
-7~43(50m)  54~100(46)  213~259(46)  268~315(47)  400~446(46)  486~533(47)
714~775(61) 785~834(49) 846~923(78)  984~1033(48) 1218~1269(51) 1346~1398(51)
1449~1486(37) 1525~1579(55)
```

**09 关 WATERFRONT（最长连续平路 96 m @ x=619–715）**

```
-7~30(37)  39~100(61)  221~270(49) 299~337(38) 349~422(72) 619~715(96)
756~816(60) 840~884(43) 1119~1188(69) 1218~1275(57)
```

**02 关（重写后仍有 3 条 > 40 m 的蓄速段，属设计意图，可不动）**

```
129~171(43) 307~372(65) 414~485(71)
```

### 9.3 建议改法（三条，按侵入性排序）

1. **低侵入 / 高确定性**：把 `Flat(L)` 在 `L ≥ 40` 时拆成
   `Flat(a) + 断口(8.6–11 m) + Flat(L - a - gap)`。
   写法本身长度与高度**完全守恒**（断口只是 `Add(landing)` 推进游标），
   后续绝对坐标不受影响；断口宽度落在包络 56%–72%，不改变关卡难度量级。
   风险点：断口位置必须避开机关承载体（刹停桥踏板、低顶通道、巡检车道、加速带），
   需要按 9.2 的清单逐条选位，不能一把梭。
2. **中侵入**：对 9.2 中的长平路叠加**高线磨栏**（`Rail`）与加速带。
   纯叠加、不动地面，玩家永远可以走低线；但要检查与既有结构的净空，避免"悬空错位机关"。
3. **高侵入**：把 8 条路由重写成相对坐标（像 02 关那样），用路段合成器重排。
   效果最好，工作量 ≈ 本次全部工作量的 1.5 倍。

### 9.4 其它需要留意的点

- **02 关圆环只有 2 座**（原计划 3 座）：旋转排布后 `BoostLoopBowl` 只落在 1 个合成段上。
  若希望公园里有两座合成大环，在 `SectionRings[1]` 里再加一个 `BoostLoopBowl` 即可。
- **14 关两座重力环半径同为 4.18**：`LoopRadiusFor` 按「已生成圆环数」奇偶交替，
  中间没有其它圆环时会取到同一档。如需差异，把交替依据改成「该关第几个 `GravityLoopDrop`」。
- **13/14/15 关的 `CrownedHookLoop` 长度**由 `BuildEndgameSection` 内部决定（161–168 m），
  如果后续调整这三关的合成长度，`NominalWidth(CrownedHookLoop)=158` 需要同步复核，
  否则会触发 `crowned hook loop needs X m`。
- **`SectionLog` / `AuthoredEndX`** 是本次新增的**审计字段**（非 `[SerializeField]`、不参与烘焙），
  用于离线核对结构；不需要可以删。

---

## 10. 仍需实机确认（未做，也不能假装做过）

| # | 待确认项 | 为什么必须实机 |
|---|---|---|
| 1 | 02 关 21 个节拍的实际体感节奏（尤其 bowls→loop 的入环速度） | 入环成功率依赖玩家在加速带上的实际输入，静态只能证明"速度可达" |
| 2 | 弧坡口红跳（14.6–18.6 m）在 03–15 关的容错窗口 | `rampLift` 依赖起跳瞬间的接触法线，静态算法只能给出上限 |
| 3 | 风扇跨楼（38–50 m）在 10/12 关的实际气流手感 | 风口盒体 size 与 `activeSeconds` 相位需要体感微调 |
| 4 | 移动平台与刹停桥的等待节奏（07/08/11 关平台多） | `period / phaseOffset` 与实际跑步速度的匹配 |
| 5 | 12 关是否真的比 11 关轻松 | 结构上成立，但"轻松"是体感结论 |
| 6 | 15 关 4.40 半径重力环是否有视觉压迫/镜头越界 | 大环高度 8.8 m，需要看相机 framing |
| 7 | 长平路（第 9 节）改造后的断口落点是否被机关占用 | 需要逐条看建筑与踏板位置 |

---

## 11. 一句话总结

把「长度填充器」换成了「路段合成器」：断口宽度按真实运动包络取值，
超过包络的断口必须由风扇/弹簧/弧坡/挂钩承担，落地区吃掉全部余量而不是摊平路面。
15 关全部重建并烘焙成功、长度零误差、资源零缺失；02 关从平路重写为 21 拍滑板公园，
旧 20 关的「拱形屋面→挂钩→大环」招牌组合在 13/14/15 关回归。
剩下的问题只有一个，但很大：**07–14 关的手工路由主体还是平的**，清单和改法都已列在第 9 节。
