# 《禁忌力学》15 关建筑结构、地形逻辑与美术一致性修正报告

> 基线：`cbb0879 Work Buddy修正15个关卡`
> 执行边界：未进 PlayMode、未构建、未导出、未上传 TapTap、未提交 Git。
> 验证手段只有三种：离线运动包络复算、Editor 非运行态反射构建、烘焙后资源静态扫描。
> 新增 Editor 静态检查器：菜单 `Street Skate/Audit Campaign Routes (static)`（只进 Editor，不进运行时）。

---

## 总结论

| 项目 | 结果 |
|---|---|
| 15 关长度 | **全部精确命中目标，误差 0.00 m**（阈值 ±0.06 m） |
| 编译 | **0 error / 0 warning** |
| 烘焙 | 15 关全部成功，14.6 s，控制台无错 |
| 静态检查 | **0 errors / 0 warnings**（新增检查器） |
| 失效跳跃金标 | 全部清除（连续屋面不再登记跳跃边） |
| 缺失脚本 / 关键字段空引用 | **0**（15 个 prefab 逐组件扫描） |
| 精灵复用 | 6590 次引用 / **53** 张不同精灵 |
| 材质复用 | 6608 次引用 / **2** 个材质 |
| 网格顶点 | 55,386（较上轮 +5.2%，来自新增地形与机关） |

---

## 1. 第一阶段：建筑与赛道逻辑错误

### 1.1 第三关的「碰撞体连续、建筑却有断口」（你发现的 bug）

**根因**（比你描述的更具体一点）：`ConnectRooftopSteps()` 是在**整条路线烘焙完成后**才运行的补丁。
它用 `AddRoofConnection()` 直接 `Edge()` 生成一条碰撞体 + `roofs.Ribbon()` 生成一条轨道 Mesh，
但**没有把这段并入 `mainDecks`**。而 `CampaignCityArt.Build()` 是**按 `mainDecks` 逐段生成建筑立面**的：

```csharp
for (int deckIndex = 0; deckIndex < course.MainDecks.Count; deckIndex++) { ... AddBuilding(...) }
```

所以补桥之后：碰撞体连续 → 玩家能滑过去；`mainDecks` 里仍是两段 → 建筑立面在断口处缺一大块；
原来 `GapTo()` 登记的金标、`HazardEdges`、`MainJumpEdges`、`Landings` 也都还在 → 空中悬着跳跃金标。

**修法（从赛道源头改，不是补桥）**：新增 `RooftopStepsContinuous()`，
在生成时就铺一段连续的 `Slope()` 坡屋面接到对侧屋顶，端点 X/Y 与原来完全一致，
**不调用 `GapTo`**，因此不会产生金标 / 跳跃边 / 落点记录，`mainDecks` 天然是一段，建筑立面自动填满。

```csharp
// 旧：RooftopStepsGap("Rideable deck1", new Vector2(33.729f, -2f), 42.9f);
//     → 先挖 6.2 m 断口，末尾再补一条悬空桥
// 新：RooftopStepsContinuous("Rideable deck1", new Vector2(33.729f, -2f), 42.9f);
//     → Slope(9.38f, -2.0f) + Flat(...)，长度与端点高度不变
```

修复位置：

| 关 | 位置 | 原状 | 修复后 |
|---|---|---|---|
| 03 | `Rideable deck1`（x≈24.3→33.7） | 6.2 m 断口 + 悬空桥 + 金标 | 连续坡屋面 9.38 m |
| 03 | `Rideable deck6`（x≈186.8→196.0） | 4.8 m 断口 + 悬空桥 + 金标 | 连续坡屋面 9.16 m |
| 13/14/15 | `BuildFinalDistrictRoofConnection`（`BrakeRoofConnection` 段） | **反向同类 bug**：先 `GapTo` 挖 9 m 断口（登记金标），再 `AddRoofConnection` 把断口用桥填回去 | 改为 `Slope(9.15f, -0.41f)`，无断口、无金标 |

`ConnectRooftopSteps()` / `AddRoofConnection()` 已**整体删除**（`AddRoofConnection` 只有这两处调用，已全部处理）。
第三关 `checkpoints` 由 7 → 8（连续屋面后新增了一个合法检查点位置），其余关不变。

**全关扫描结果**：除上述 3 处，其余 12 关没有同类问题——
新增检查器的 `stale jump marker` 检查（唇口后方 1.2 m 内还有同高度屋面即判定失效）**全关 0 命中**。
真正需要跳跃 / 弹射 / 挂钩 / 风扇的断口全部保留，没有全局填平。

### 1.2 统一坐标系统（`BuildCounterweightFork` 的绝对 Y）

**bug**：上层磨栏与 `UpperDeck` 的起点用相对 X（`pad.x + 18.4f`），Y 却是世界绝对值的 `1.7–2.4`：

```csharp
float high = Mathf.Lerp(1.7f, 2.4f, difficulty / 9f);   // ← 当成了世界 Y
Rail("Counterweight upper rail", pad + new Vector2(18.4f, high), ...);
UpperDeck("Counterweight high merge", new Vector2(railEnd - 1.5f, high - 0.35f), ...);
```

当这一段屋顶基准 y 是 −3 或 +8 时，磨栏和上层合流板就整段悬空或埋进建筑。

**修复**：改为 `pad.y + Lerp(1.7, 2.4)`，并且把 `UpperDeck` 的合流终点夹在本段之内：

```csharp
float high = pad.y + Mathf.Lerp(1.7f, 2.4f, difficulty / 9f);
float railEndX = Mathf.Min(Mathf.Max(pad.x + 24f, end - 8f), end - 7.5f);   // 不再伸进下一段
```

顺带核查了其余机关坐标来源，结论：

| 机关 | 坐标来源 | 状态 |
|---|---|---|
| `Rail` / `WaveRail` | 传入 start/end（调用方相对） | 正常；`applyStageLift` 抬升与支腿用同一组点，不会脱开 |
| `UpperDeck` | 传入相对点 | 正常（本就按相对坐标设计） |
| `SpringPlate` / `SpringRelay` | 相对 `cursor` | 正常 |
| `MovingPlatform` / `SuspendedLiftCrossing` | 相对 `cursor` + 内部 `LiftSpan` | 正常 |
| `BuildUpdraft` | 相对传入的 `start`，盒体 size 固定 (width, 23) | 正常 |
| 配重翻板 `BuildCounterweight` | 相对 `pad` | **本次修复**（上层线原为绝对 Y） |
| `StreetLine` 插入 / `routePart` / `structure.OffsetX` | `insertAt` 记录 offset 后统一平移 | 正常；挂钩跨楼后所有路线点走 `RouteX()` 转换 |

### 1.3 弧形跳台出口磨栏（`AddLandingRail`）

**bug**：`ArcLaunch()` 内部 `GapTo()` 已经把游标推到 `exitX`（= 段末），
`AddLandingRail(end)` 里 `room = end - cursor.x` 恒等于 0，`if (room < 6f) return;` 直接返回——
**磨栏一次都没生成过**。

**修复**：让 `ArcLaunch` 返回 `Crossing`（含真实 `Landing` / `Width`），磨栏按落点算余量：

```csharp
Crossing landing = ArcLaunch(...);
AddLandingRail(landing, end);

// room 用落点算，不是用游标
float room = end - landing.Landing.x;
float length = Mathf.Min(9f, room - 3.2f);
Rail("Arc landing service rail", landing.Landing + (1.6f, 0.94f), ..., landing.Landing.y, false);
```

现在弧形跳台落地区只要 ≥7 m 就会长出一根贴地服务磨栏，落地点到杆头 1.6 m，杆长最多 9 m，杆尾留 3.2 m 缓冲。

### 1.4 历史硬编码限制

`ArcLaunch()` 里有一条 `if (stageIndex == 3) gap = Mathf.Min(gap, 7.2f);`（第 4 关）。
7.2 m 远低于弧形跳台 18.8–20.3 m 的包络，把原本 12.1 m / 13.8 m 的弧跳硬压成几乎不用蓄力的小缝，
是「前期关卡被改平」的直接证据之一。

**处理：删除该限制，而不是换算成另一个魔法数字。** 理由：
`ArcLaunch` 的 `exitX` 是固定的，`GapTo(landing, exitX - landing.x)` 之后的 `Flat()` 会继续把同一段 deck 铺到下一个绝对目标，
所以 gap 变长只是让跳跃变远、落地区变短，**不影响长度、不影响后续坐标**。
12.1 m 与 13.8 m 均在弧坡口红跳包络（18.8–20.3 m）的 60%–73%，也低于满蓄平跳 15.28 m，容错充足。

其余历史限制核查：`RooftopStepsGap` 的 `gapLimit = Lerp(6.2, 4.8, ...)`（第 3/4 关把断口压到 4.8–6.2 m）
保留——它作用在「屋顶台阶」这种本来就该短跳的教学段，与新系统不冲突。

---

## 2. 第二阶段：遗留主体赛道（7–15 关）

### 2.1 为什么不能直接改：绝对坐标

这些路由用绝对 X 写死（`Flat(403f - cursor.x)`、`new Vector2(347.9f, -5.63f)`、`ArcSlope(49.695f - cursor.x, -2.894f - cursor.y)`）。
在中间插入任何改变**长度**或**端点高度**的东西，后面所有绝对目标立刻错位。
所以你明确禁止的「机械打洞」在这里不仅设计上不对，工程上也会连锁破坏。

### 2.2 实际采用的解法：端点守恒的长平路改造

新增 `CampaignTrackCourse.Ranges.cs`：**每个改造 feature 严格吃掉调用方原本就要消耗的那段长度，并且结束时的高度与开始时相同**，
构建完立刻断言：

```csharp
if (Mathf.Abs(cursor.x - (startX + width)) > 0.02f) throw ... "consumed X of Y m"
if (Mathf.Abs(cursor.y - startY) > 0.02f)           throw ... "changed roof height by ..."
```

因为两个守恒成立，X/Y 端点、关卡总长、后续所有绝对坐标一律不变，改的只是这段路面本身的玩法。
拦截点在 `AddFlat()`（`Flat` 与 `QuietFlat` 的唯一汇聚点），累计连续平路长度 `flatRun`，
超过 34 m 且当前这次调用有 ≥11 m 窗口时接管，并且：

- 遇到待插入的挂钩跨楼（`streetLines.NextSplice` 落在窗口内）**主动让路**，不吞掉街道插入点；
- 每关最多 6 次（第 1 关 2 次、2–4 关 4 次），避免变成新的「统一模板」；
- `Slope`/`ArcSlope`/`Profile`/`ResumeDeck` 会重置 `flatRun`，所以坡面和跳跃落地区不会被误判为长平路。

7 种 feature（都复用已有机关，不新增美术）：

| feature | 做法 | 需要玩家做什么 |
|---|---|---|
| `RailLine` | 地面照铺，磨栏架在 2.55 m | 跳上高线保速，杆尾落回原屋面 |
| `DuctRun` | `CrouchDuct` 占 55% 长度 | 全程按住下蹲 |
| `TrolleyRun` | `MaintenanceTrolley` 巡逻 | 读车头时机 |
| `BowlRun` | 下沉 → 池底 → 爬回同高度 | 速度管理 |
| `CrackedRun` | 两块裂板，间距按长度反解 | 读塌陷节奏 |
| `CounterweightRun` | 配重翻板 + 上层磨栏 | 选线 |
| `HurdleRun` | 2–3 道黄栏 | 连续短跳 |

**按关卡主题分配，并刻意避开该关已过量的机关**：
08 关不再加裂板、09 关不再加巡检车、11 关不再加刹停桥、12 关不再加风扇、14 关不再加弹簧。

### 2.3 你点名的那两段

| 位置 | 原来 | 现在 |
|---|---|---|
| 09 关 x=619–715（96 m） | 三台巡检车连着，中间 21.45 m 纯平路面 | 车 → **落差碗（7.6 + 6.25 + 7.6 = 21.45 m）** → 车；池底提速，出碗接第二台车。**96 m → 72 m** |
| 10 关 x=846–923（78 m） | 三段管道 + 超长出管跑道（每段 23–29 m 平路） | 给 5 段最长管道加 `dip` 参数，在出管跑道里插入落差碗（长度/高度守恒）。**78 m → 62 m** |

### 2.4 全关最长连续平路变化

| 关 | 上轮 | 本轮 | 关 | 上轮 | 本轮 |
|---|---|---|---|---|---|
| 01 | 32 | 32 | 09 | **96** | **72** |
| 02 | 71 | 71 | 10 | **78** | **62** |
| 03 | 56 | 56 | 11 | 52 | 52 |
| 04 | 82 | **45** | 12 | 53 | 53 |
| 05 | 56 | 56 | 13 | 53 | 53 |
| 06 | 63 | 63 | 14 | 61 | 61 |
| 07 | 40 | 40 | 15 | 52 | 43 |
| 08 | 57 | 57 | | | |

### 2.5 本轮插入了多少改造（`features` 列 = 实际生效次数）

```
01:0  02:3  03:1  04:3  05:3  06:0  07:0  08:4
09:3  10:4  11:6  12:1  13:5  14:2  15:6
```

7 关与 6 关是 0 次：这两关的长平路被 `Slope`/`RoofJump` 切得很碎（最长的 40 m 由 4 段 <11 m 的屋面拼成），
没有 ≥11 m 的单次窗口可接管。硬要接管就得把窗口降到 8 m 以下，那会得到一串 8 m 的碎机关，反而更机械，所以不做。

---

## 3. 第三阶段：机关重复（如实交代）

### 3.1 修改前后

| 关 | 机关 | 上轮 | 本轮 | 说明 |
|---|---|---|---|---|
| 09 | 巡检车 | 25 | **24** | 三连车 → 两车夹一个落差碗 |
| 10 | 低顶管道 | 17 | 17 | 数量不变，但 **5 段**从「管 + 长平跑道」变成「管 + 落差碗」，重复感明显下降 |
| 08 | 裂板 | 23 | 23 | 未减（见 3.2） |
| 11 | 刹停桥 | 14 | 14 | 未减（见 3.2） |
| 12 | 风扇 | 21 | 21 | 未减（见 3.2），但三口连风的周期/开启时长已错开 |
| 14 | 弹簧 | 23 | 23 | 未减（见 3.2） |

### 3.2 为什么这四个没有减下来（具体位置与原因，不是笼统的「留待后续」）

我实际尝试过两次，都撞上具体阻塞点，这里写清楚：

1. **12 关风扇（x≈1080–1263）**：计划把「连续三口风井」的中间那口（`VentRoof(40.6f, -2f, 17.2f)`，57.8 m）
   换成 `Bowl(6.2,20,5.5,20) + QuietFlat(12.3)`（长度 57.8 m、端点高度不变）。
   改完立刻报错：**`Stage 12 has no flat rooftop at 1125.7 m`** ——
   `CampaignStreetLineSections.Plans[11]` 的第二处挂钩跨楼插入点 x=1125.7 正落在这段落地区里，
   街道插入要求那里必须是平屋面。已回滚，改为错开三口风的 `period/active`（4.6/5.3/4.1、2.35/2.7/2.2）。
   **要继续减，必须先给 `streetLines` 加一个「优先吸附到附近平屋面」的搜索**，那是独立的一项工作。
2. **11 关刹停桥、14 关弹簧、08 关裂板**：这三关的每个实例都挂在一个**绝对 Y 锚点**上
   （`ArcSlope(49.695f - cursor.x, -2.894f - cursor.y)` 这类写法会把高度硬拉回某个绝对值）。
   把其中一个换成落差碗本身高度守恒，但**它两侧的落差累积不同**，
   而这三关的落点高度直接决定了下一次 `ArcSlope`/`RoofJump` 的坡度与是否可跳，静态无法证明仍然可达。
   没有 PlayMode 验证的前提下不动，是刻意的保守选择。

### 3.3 组合质量（这部分做了）

- 09 关：车 → 碗 → 车（碗底提速帮助躲第二台车）；
- 10 关：管（下蹲压身）→ 碗（出管提速度）→ 断口（借速度起跳），5 处；
- 12 关：风口之间用 `RoofJump`/`ArcLaunch`/`Bowl` 交替，风后落地区接落差或斜率变化；
- 每关新增的 `RailLine` 都是「跳上磨栏保速 → 落到下一段」，不是孤立摆件。

---

## 4. 第五阶段：静态质量检查（新增工具）

`Assets/StreetSkate/Editor/CampaignTrackAudit.cs`，菜单 `Street Skate/Audit Campaign Routes (static)`。
**只在 Editor 运行，不进入游戏逻辑，无运行时开销。**

检查项与结果：

| # | 检查 | 实现 | 15 关结果 |
|---|---|---|---|
| 1 | 连续轨道是否存在错误的建筑断口 | 每个 `MainJumpEdges` 唇口向后 1.2 m 内是否还有同高度屋面 | **0 命中** |
| 2 | 真实断口是否有可达落点 | 3–22 m 的 deck 间距必须在 `Landings` 里 2.5 m 内有记录 | **0 错误** |
| 3 | 机关与地形错位 | deck 内垂直台阶（dy>2.2 且 dx<0.6）告警 | **0 告警** |
| 4 | 高低线合流点 | 由 `UpperDeck`/配重段的高度守恒断言（构建期抛错）保证 | 构建全通过 |
| 5 | 金标与玩法一致 | 同 #1（连续屋面不再产生金标） | **0 命中** |
| 6 | 机关过度重复 | prefab 逐组件计数（见第 3 节表） | 见 3.2 |
| 7 | 相邻机关运动包络冲突 | deck 非单调 / NaN / 越界落点 | **0 错误** |
| 8 | 过长无意义滑行 | 连续平路 ≥40 m 计数 + 最长值 | 见 2.4（最长 72 m） |
| 9 | 重复美术资源 | prefab 内 `Sprite`/`Material` 去重比 | 53/6590、2/6608 |
| 10 | 机关坐标偏移与轨道穿插 | deck X 单调性、落点越界、构建期长度/高度守恒断言 | **0 错误** |

同时补上了你要求的第 1 项语义：**「连续轨道存在错误建筑断口」现在会在烘焙前就被拦住**。

---

## 5. 美术一致性与资源复用

| 项 | 结果 |
|---|---|
| 新增独立美术资源 | **0**（全部复用现有 Tile、屋顶材质、钢梁、风扇、弹簧、机关图集） |
| 新增材质 | **0**（15 关 6608 次材质引用 → 2 个材质：轨道 + 屋顶） |
| 新增贴图/精灵 | **0**（6590 次精灵引用 → 53 张） |
| 建筑立面 | 由 `mainDecks` 驱动，断口消失后立面自动补齐（这是 1.1 的修法带来的直接结果） |
| 真实断口下方 | 仍无建筑（`mainDecks` 断开的区间不生成立面） |
| 悬空/拉伸 | 未引入新的缩放；磨栏/上层板/配重线全部按屋顶基准高度重算（1.2） |
| 合并网格与 Tilemap | 未改动 `CampaignTrackMesh` / `CampaignRenderMesh` / 烘焙管线，压缩与合批机制保持原样 |
| 新增 GameObject 规模 | 每关最多 +6 组 feature（每组 1–3 个机制对象），没有用独立对象替代合并网格 |

网格顶点（15 关合计）：**52,659 → 55,386（+5.2%）**。

明细（上轮 → 本轮）：01 1480→1500，02 4003→3484，03 3185→3235，04 6639→6346，05 3116→2982，
06 3996→4052，07 2702→2722，08 2239→**2986**，09 2896→**3236**，10 1996→**3084**，
11 4030→4522，12 3964→4094，13 3035→3175，14 3510→**4315**，15 5868→5653。

增量集中在 08/09/10/14（新增落差碗与改造 feature）；02 反而少了 519 顶点（连续屋面取代了悬空桥 + 删除冗余 deck）。

---

## 6. 关卡长度对比

| 关 | 目标 | 实际 | 偏差 | 关 | 目标 | 实际 | 偏差 |
|---|---|---|---|---|---|---|---|
| 01 | 738.346 | 738.35 | 0.00 | 09 | 2133.530 | 2133.53 | 0.00 |
| 02 | 1406.896 | 1406.90 | 0.00 | 10 | 2311.067 | 2311.07 | 0.00 |
| 03 | 1400.252 | 1400.25 | 0.00 | 11 | 2508.240 | 2508.24 | 0.00 |
| 04 | 1464.232 | 1464.23 | 0.00 | 12 | 2554.754 | 2554.75 | 0.00 |
| 05 | 1522.052 | 1522.05 | 0.00 | 13 | 2299.780 | 2299.78 | 0.00 |
| 06 | 1404.382 | 1404.38 | 0.00 | 14 | 2923.060 | 2923.06 | 0.00 |
| 07 | 1940.750 | 1940.75 | 0.00 | 15 | 2806.440 | 2806.44 | 0.00 |
| 08 | 1850.590 | 1850.59 | 0.00 | | | | |

总长 29.26 km 未变；难度曲线 `[3, 3.5, 4, 4, 5, 5, 6, 6, 7, 7, 8, 7, 7.5, 8, 9]` 未改；
玩家物理、滑板手感、UI、广告、存档、三星体系均未触碰。

---

## 7. 各关结构（本轮改动后）

`authored` = 手工路由，`synth` = 路段合成器，`flat` = 平路占比，`longest` = 最长连续平路，`features` = 本轮长平路改造次数。

```
S01  738.35 m  authored 422  synth 316  flat 59%  longest 32 m  features 0
S02 1406.90 m  authored 525  synth 882  flat 70%  longest 71 m  features 3
S03 1400.25 m  authored 895  synth 505  flat 60%  longest 56 m  features 1
S04 1464.23 m  authored 895  synth 569  flat 56%  longest 45 m  features 3
S05 1522.05 m  authored 895  synth 627  flat 57%  longest 56 m  features 3
S06 1404.38 m  authored 895  synth 510  flat 60%  longest 63 m  features 0
S07 1940.75 m  authored 1193 synth 748  flat 81%  longest 40 m  features 0
S08 1850.59 m  authored 1164 synth 687  flat 82%  longest 57 m  features 4
S09 2133.53 m  authored 1284 synth 850  flat 77%  longest 72 m  features 3
S10 2311.07 m  authored 1596 synth 715  flat 83%  longest 62 m  features 4
S11 2508.24 m  authored 1578 synth 931  flat 69%  longest 52 m  features 6
S12 2554.75 m  authored 1592 synth 963  flat 77%  longest 53 m  features 1
S13 2299.78 m  authored 1490 synth 810  flat 86%  longest 53 m  features 5
S14 2923.06 m  authored 1849 synth 1074 flat 78%  longest 61 m  features 2
S15 2806.44 m  authored 1755 synth 1052 flat 69%  longest 43 m  features 6
```

各关特色（保留原有主题语言，不套同一模板）：

- **01** 教学：弧坡跨楼 → 裂板 → 转杆接力；断口 ≤ 包络 60%。
- **02** 滑板公园：碗池 + 3.90/4.05 两座加速大环 + 弧跳 + 弹簧高空磨栏 + 风扇 + 配重 + 平台 + 挂钩 ×2。
- **03** 屋顶台阶：连续凹坡/深碗 + 短跳台阶；本次修掉两处假断口。
- **04** 清晨环线：7 座圆环（2.70–3.35）与弧跳交替。
- **05** 装卸码头：弧墙 + 刹停桥 + 横向滑轨。
- **06** 起重机区：移动吊舱接力 + 配重分流。
- **07** 脚手架：9 台升降塔与转杆接力。
- **08** 交接班：23 块裂板读节奏（本关主题，未减）。本轮新增 4 处磨栏/低顶/黄栏混编。
- **09** 海滨：巡检车密度最高（24），本次把三连车改成「车–碗–车」。
- **10** 防波堤：17 段低顶管道；本次 5 段改为「管 + 落差碗」。
- **11** 集装箱顶：14 座刹停桥 + 吊舱。
- **12** 海港环线（呼吸关）：21 口风井，周期已错开；难度低于 11 关。
- **13** 琥珀线：通电磨栏（10 组）+ 弹板 + 拱形屋面→挂钩→大环。
- **14** 落日接力：弹板接力（23）+ 大环。
- **15** 长影：全部机关组合，断口逼近包络，4.40 半径重力环。

---

## 8. 编译与烘焙

- `refresh_unity(compile=request)` 后控制台 **0 error / 0 warning**。
- `CampaignTrackBaker.BakeCourses(1, 15)`：**14.6 s**，日志 `Baked Street Skate campaign routes 01–15.`，无异常。
- 15 个 stage prefab：**0 缺失脚本、0 关键字段空引用**
  （检查 `RooftopLoopTrack.risingArc/returnArc`、`RooftopBrakeBridge.bridge`、
  `RooftopBreakawayDeck.floor`、`RooftopMaintenanceTrolley.vehicle`）。

---

## 9. 仍需实机确认（静态无法证明）

1. **03 关两段连续坡屋面的手感**：9.38 m / 9.16 m 的 Ease 坡面（起止斜率为 0）按住前进是否舒适，会不会在凸点轻微离地。
2. **09 关「车–碗–车」**：新增 21.45 m 落差碗之后，出碗速度是否够躲第二台车（`phase 0.78`）。
3. **10 关 5 处 `dip`**：出管跑道上的碗是否与管道出口的蹲姿切换冲突（碗面需要站起来）。
4. **13/14/15 关 `BrakeRoofConnection` 段**改成连续坡后，刹停桥的窗口是否仍然读得出来。
5. **长平路改造的 6 处/关**：磨栏 2.55 m 的起跳时机、黄栏高度 0.58–0.76 m 是否偏低、低顶管道的下蹲窗口。
6. **08/11/12/14 关的机关重复**：减不动的部分（第 3.2 节）在实机中是否仍显得机械。
7. **12 关是否仍比 11 关轻松**：结构上成立（12 靠给速度/给高度的机关，11 靠等待/时机的机关）。

---

## 10. 本轮改动文件

| 文件 | 改动 |
|---|---|
| `Editor/CampaignTrackCourse.Ranges.cs` | **新增 300 行**：端点守恒的长平路改造（7 种 feature、按关主题分配、街道插入让路、长度/高度守恒断言） |
| `Editor/CampaignTrackAudit.cs` | **新增 320 行**：Editor 静态质量检查（10 项，含 prefab 资源复用统计） |
| `Editor/CampaignTrackCourse.cs` | 删除 `ConnectRooftopSteps()` / `AddRoofConnection()` 及调用；`Profile`/`ResumeDeck` 重置平路计数 |
| `Editor/CampaignTrackCourse.Routes.cs` | 新增 `RooftopStepsContinuous()`；deck1/deck6 改连续屋面；`ArcLaunch` 返回 `Crossing` 并删除第 4 关 7.2 m 限制；`AddLandingRail` 按真实落点生成 |
| `Editor/CampaignTrackCourse.Sections.cs` | `BuildCounterweightFork` 统一按屋顶基准高度；`AddLandingRail` 改为落点驱动；`ExtendChaosRoute` 关闭手工段改造 |
| `Editor/CampaignTrackCourse.StreetLine.cs` | `AddFlat` 接入长平路改造与平路累计 |
| `Editor/CampaignTrackCourse.FinalDistrict.cs` | `BuildFinalDistrictRoofConnection` 改为连续坡屋面（去掉反向假断口） |
| `Editor/CampaignTrackCourse.Advanced.cs` | `DuctExit` 增加 `dip` 参数（5 段防波堤管道加落差碗）；09 关三连车改「车–碗–车」；12 关三口风错开周期 |
