# 《禁忌力学》障碍判定修复、玩家容错优化与全关卡可通关性检查报告

- 执行时间：2026-12-01 13:15 – 13:45（GMT+8）
- Unity 版本：2022.3.62f3c1；工程：`E:\PrivateFile\UnityProject\Street_Skate`（Product Name：禁忌力学）
- 操作方式：本地 MCP for Unity（HTTP `127.0.0.1:8080/mcp`）+ 直接编辑工程文件；**未提交、未推送 GitHub**
- 范围：只做操作公平性修复，未重新设计游戏、未改 UI / 美术风格 / 摄像机 / 音频 / 广告与 TapTap SDK

---

## 一、修改的脚本

### Runtime（Assets/StreetSkate/Scripts）

| 文件 | 修改内容 |
|---|---|
| `RooftopSkater.cs` | 新增独立 Hurtbox 系统：`Hurtbox`（世界 AABB，以脚底/滑板为锚点向上生长）、`HurtPose` 七态（Standing / Crouch / Charge / Tuck / Air / Grind / Transition）、`LowPoseInput` / `IsLowPose` 统一低姿态查询；`lowPoseReleaseGrace = 0.12s` 输入缓冲；`IntersectsOverhead()` 改为基于 Hurtbox；新增 `#if UNITY_EDITOR` 调试属性。**未改动 Rigidbody2D、BoxCollider2D、地面支撑、圆环、磨栏、坡道逻辑** |
| `SkateJumpStateMachine.cs` | 已有 Coyote Time / Jump Buffer，未重复实现。`GroundGraceDuration 0.16 → 0.15s`（进入建议 0.10–0.15 区间），`JumpBufferDuration 0.18s` 保持；修复"高速滑出平台边缘后才按/松蓄力键直接坠落"：coyote 窗口内按下跳跃登记一次短蓄力缓冲，窗口外不登记 |
| `RooftopCrouchDuct.cs` | 判定从 `IsOnDeck && IsCharging` 改为 `IsOnDeck && IsLowPose && Hurtbox.yMax <= 通道下沿 + 容差`；新增 `clearanceTolerance = 0.06f` 与 Editor 调试属性。下蹲布尔值不再等于免伤，几何净空才决定通过 |
| `Hazards/HazardTrigger.cs` | `RiderBounds` 改为读取 `skater.Hurtbox`（姿态感知），旧的站立 BoxCollider2D 计算保留为 `LegacyStandingBounds()` 仅作 Bind 前兜底；`Bind()` 保存 RooftopSkater 引用 |
| `Hazards/HazardBase.cs` | `CheckHit()` / `CheckExpandingHit()` 改为**逐帧插值受击尺寸**的扫掠检测（`IntersectsGrowing`），解决站→蹲切换时上一帧站立尺寸整段沿用；新增可配置 `edgeForgiveness = 0.06f` 擦边容错；Near Miss 用未收缩尺寸 + `0.32 + edgeForgiveness` 保持奖励阈值；新增 `#if UNITY_EDITOR` 预警/伤害范围调试接口 |
| `Hazards/ProjectileHazard.cs` | 暴露 `RotationSpeed`，新增 `HitSizeAt(elapsed)` 瞬时伤害尺寸钩子；`TickAttack` 使用它，保留相对运动扫掠 CCD；新增 Editor `DebugDamageArea`（瞬时范围，非轨迹包围盒） |
| `Hazards/SkateboardHazard.cs` | 见第三节参数表：判定盒改为可见实体 80%、按旋转姿态有限补偿；高位飞行高度 3.05 → 1.78 |
| `Hazards/ElectricArcHazard.cs` | 预警范围 / 电弧视觉 / 伤害核心三区分离：`hitLengthRatio = 0.90`、`hitThicknessRatio = 0.60`，`HitAreaFrom()` 与高度切换同步；`hitZone` 使用缩小后的核心；Gizmos 同时画预警与核心 |
| `Hazards/FallingObjectHazard.cs` | `HitSize` 从视觉 94% → 82% |
| `Hazards/CraneHazard.cs` | 新增 `HitSize = LoadSize × 0.82`，`hitZone` 与 `CheckHit` 使用核心尺寸；钢索、吊臂、拖影不参与判定 |
| `Hazards/SteamHazard.cs` | 新增 `HitWidth = Width × 0.70`，伤害宽度收窄、高度严格跟随 `reached` 喷射高度；预警阶段与消散残余粒子不造成伤害 |

### Editor（Assets/StreetSkate/Editor）

| 文件 | 修改内容 |
|---|---|
| `HazardFairnessAudit.cs`（新增） | `Tools/Street Skate/Hazard Fairness/` 下 4 个菜单：Toggle Debug Overlay（Gizmos 可视化）、Scan All Stages、Apply Stage Fixes、Run Hitbox Regression。文件位于 Editor 目录，只进 Assembly-CSharp-Editor，**不进入 WebGL / 正式构建**；输出全部由菜单动作一次性产生，不在 Update / Scene GUI 持续打日志 |
| `CampaignHazardWaves.cs` | `FindSite()` 由固定 27/22m 改为按速度、预警+flightLead、蓄力、姿态切换、攻击持续、安全落地距离计算动作窗口；新增 `StanceOf` / `IsExclusivePair` / `MinSwitchDistance` / `ActionClearance`；相邻互斥动作无解时自动换成兼容机关（Drop / Steam）或跳过；`MakeAttack()` 电弧 `highHeight 2.44 → 1.85` |
| `CampaignTrackCourse.Advanced.cs` | `DuctExit()` 的 `QuietFlat(length + 1.55f)` → `QuietFlat(length + DuctExitRunway)`，`DuctExitRunway = 9.5f`，从源头消除"通道出口紧邻必须起跳断口" |
| `CampaignTrackCourse.Mechanics.cs` | `CrouchDuct()` 通道下沿 `0.87 → 1.39`（安全高度 ≈1.45m），与场景修复一致，避免重新生成时恢复旧净空 |

> 已检查但未改动：`RooftopSkater.Track.cs`、`RooftopSkater.Jump.cs`、`CampaignTrackCourse.Routes.cs`、`Extend.cs`、`FinalDistrict.cs`、`CampaignStageTuning.cs`、`CampaignTrackBaker.cs`（这些文件不包含本次缺陷的成因，避免无意义重构）。

## 二、修改的 Prefab（Assets/StreetSkate/Campaign/Hazards）

| Prefab | 修改 |
|---|---|
| `Electric Arc Hazard.prefab` | `highHeight 2.44 → 1.85`、`lowHeight = 0.58`、`hitLengthRatio = 0.90`、`hitThicknessRatio = 0.60` 写入默认序列化值 |
| `Skateboard Hazard.prefab` / `Falling Object Hazard.prefab` / `Crane Hazard.prefab` / `Steam Hazard.prefab` | 显式写入 `edgeForgiveness = 0.06`（ Inspector 可见，避免后续实例化时依赖隐式类默认值） |

`Player.prefab` 的 `BoxCollider2D`（0.6708 × 2.038）**未改动**；Hurtbox 是独立的只读查询，不写入物理碰撞体。

## 三、修改前后的伤害判定参数

| 项目 | 修改前 | 修改后 |
|---|---|---|
| 机关取用的角色受击范围 | 站立 `BoxCollider2D` 全高 2.038（下蹲也一样） | 姿态感知 Hurtbox：站立 2.038 / 下蹲 1.223 / 蓄力 1.223 / 压低 1.467 / 空中 1.834 / 磨栏 1.589 / 过渡 1.732（以脚底为基准） |
| 低空通道判定 | `IsOnDeck && IsCharging && position.y < 下沿`，布尔即通过 | `IsOnDeck && IsLowPose && Hurtbox.yMax <= 下沿 + 0.06`，几何净空决定 |
| 低空通道安全高度 | 0.93m（站立 2.04 撞、下蹲 1.22 也撞） | 1.45m（站立撞、下蹲过、蓄力过、speedTuck 1.467 仍撞） |
| 飞袭滑板 HitSize / VisualSize | 正方形 `1.145×1.145` vs 扁平 `1.270×0.469`，**判定高度是视觉的 2.44 倍** | `1.016×0.375` = 可见实体 80%，旋转时按可见 AABB 做 35% 有限补偿 |
| 飞袭滑板高/低位高度 | 高 3.05（打不到站立角色）/ 低 0.58 | 高 1.78（站立命中、下蹲过）/ 低 0.58（滑行命中、跳跃过） |
| 电弧预警 / 视觉 / 伤害 | 三者同一矩形 `(length, thickness) × 1.5` | 预警=视觉保持；伤害核心长度 ×0.90、厚度 ×0.60（第 10 关 `8.24×0.41` 为核心，视觉 `9.15×0.675`） |
| 电弧 highHeight（场景实例） | 2.44（高位电弧下沿 2.10 > 站立顶部 2.04，永不命中） | 1.85（站立命中、下蹲过） |
| 高空坠物 HitSize | 视觉 ×0.94 | 视觉 ×0.82 |
| 起重机 HitSize | `LoadSize × 0.95` | `LoadSize × 0.82` |
| 蒸汽伤害宽度 | 完整 `Width`（含 ×0.85 系数） | `Width × 0.70`，高度跟随 `reached` |
| 连续碰撞检测 | `Max(前帧, 当前帧)` 单一尺寸，站→蹲误判 | 逐帧插值 `IntersectsGrowing` + `edgeForgiveness 0.06`，CCD 保留 |
| 下蹲输入缓冲 | 无 | 松开后保持 0.12s（按住立即生效，不构成免伤） |
| Coyote / Jump Buffer | 0.16 / 0.18s，离台后按下按键不产生缓冲 | 0.15 / 0.18s，coyote 窗口内按下可登记起跳缓冲 |

`AttackScale = 1.5`、机关放大视觉、预警机制、全屏危险提示、滑行速度（TopSpeed 14.66）**全部保持不变**。

## 四、修改的关卡与场景对象

共修改 **15 个关卡场景**（`git status` 可核对），累计对象改动：

- **39 个 `Low clearance duct`**：`Crouch duct` 子 SpriteRenderer 的 `localPosition.y += 0.52m`，安全高度 0.93 → 1.45。
- **24 个 `Low clearance duct`**：出口紧邻需起跳断口，缩短 `length`（sprite 同步缩放/重定位），必要时整体前移，使出口跑道 ≥ 9.10m。
- **113 个 `Electric Arc Hazard`**：`highHeight 2.44 → 1.85`。
- 明细见 `Docs/HazardFairnessFixLog.md`（含每个场景对象名与坐标）。修复脚本幂等，可重复执行。

涉及关卡：`03_ROOFTOPSTEPS`、`04_MORNINGCIRCUIT`、`05_LOADINGDOCKS`、`07_SCAFFOLDLINE`、`09_WATERFRONT`、`10_BREAKWATER`、`12_HARBORCIRCUIT`、`13_AMBERLINE`、`14_SUNSETRELAY`、`15_LONGSHADOWS`、`16_LASTLIGHT`、`17_NEONENTRY`、`18_NIGHTFREIGHT`、`19_SKYLINERELAY`、`20_MIDNIGHTRUN`。其余 5 关（01/02/06/08/11）静态检查无冲突，未改动。

## 五、已确认并修复的无解组合

1. **系统性组合（24 处，10/16/17/18/19/20 关）**：低空通道末端仅 **1.55m** 后就接 8–10m 宽的必须起跳断口，玩家刚结束下蹲就要满蓄起跳。根因定位到 `CampaignTrackCourse.Advanced.cs` 的 `DuctExit()`：`QuietFlat(length + 1.55f); RoofJump(...)`。修复：场景侧缩短/前移通道补足跑道，生成器侧改为 9.5m 跑道。修复后全关卡静态扫描为 **0 条冲突**。
2. **高位电弧 / 高位滑板打不到人**：`highHeight 2.44`、`high 3.05` 均高于站立 Hurtbox 顶部 2.04，视觉有攻击但永远不命中，且低位判定盒又过大。修复后站立必中、下蹲可过。
3. **下蹲无效**：`RooftopCrouchDuct` 只认 `IsCharging`，S/方向键/速度压低等合法低姿态被判失败；`HazardTrigger.RiderBounds` 始终用站立碰撞体。修复为统一低姿态 + 姿态感知 Hurtbox。
4. **站→蹲切换误判**：`CheckHit` 用前后两帧最大尺寸，上一帧站立范围会延续到下一帧下蹲。改为逐帧插值扫掠。
5. **Cable terminal 等装饰物**：扫描工具逐一输出 `terminal` / `boom` / `manifold` 上的 `Collider2D`；本次扫描未发现带额外碰撞体的装饰物（这些对象由 `AddArt()` 创建，只有 SpriteRenderer）。电弧两端子物体无额外伤害判定。

### 第 10 关六处重点坐标的精确核对

用户给出的坐标是**波次根物体 ArmX / 通道对象位置，不等于攻击命中位置**。扫描工具按 `encounterX = ArmX + encounterOffset`、`预警起点 = encounterX − v × (warningTime + flightLead)` 计算（`Docs/HazardFairnessScan.md` 第 10 关明细）：

| 场景对象 | ArmX / 通道区间 | 实际 encounterX 与预警起点 | 结论 |
|---|---|---|---|
| Wave 03 · Cable → Low | ArmX 245.70 | Cable 297.70（预警 282.75）、Low 滑板 332.70（预警 312.62） | 均在通道之后 ≥23m，无动作冲突 |
| Low clearance duct | 264.55..274.05 | — | 修复后安全高度 1.45，与该波次不重叠 |
| Wave 06 · Low | ArmX 677.86 | 729.86（预警 709.78） | 与 692.41 通道不重叠 |
| Low clearance duct | 692.41..702.21 | — | 属 24 处跑道修复之一（缩短 + 前移 0.75m，跑道 9.10m） |
| Wave 09 · Crane → Low | ArmX 955.06 | Crane 1007.06（预警 987.86）、Low 滑板 1043.06（预警 1022.98） | 与 974.81 通道不重叠 |
| Low clearance duct | 974.81..985.01 | — | 修复后安全高度 1.45，未被删除、未替换为其他机关 |

**六处坐标均未发现"必须下蹲同时必须跳跃"的无解重叠**；真正有问题的是另外 5 处通道出口紧邻断口（82.15 / 702.21 / 935.56 / 1277.01 / 1442.61），已按上表跑道修复。

## 六、全 20 关静态检查

`Tools/Street Skate/Hazard Fairness/Scan All Stages` 逐个加载 `01_FIRSTPUSH` ~ `20_MIDNIGHTRUN`，读取组件序列化数据（不靠物体名称猜测机关类型），输出：

- 波次 / 攻击 / 低空通道 / 断口数量与每个 `encounterOffset`、`flightLead`、预警时间、持续时间、动作窗口、预警起点、伤害核心尺寸
- 潜在无解组合（互斥动作重叠、通道与断口间距、姿态切换间距、8m 内互斥攻击、落地即命中、异常断口与衔接机制）
- 波次根与邻近通道的对照，供人工核对坐标

最终结果：**20 关全部完成静态检查，疑似冲突 0 条**（`Docs/HazardFairnessScan.md`）。检查过程中曾出现 632 条与 24 条报警，均通过收紧"预警窗口 vs 执行窗口"、按高度分桶断口、识别弹射板/桥/磨栏等衔接机制、区分小间隔与需起跳断口逐轮校准，避免误报。宽间隔若未发现衔接机制，报告中标注为"需复核"，不计为已确认无解。

## 七、Editor 调试工具

`Tools/Street Skate/Hazard Fairness/`：

- **Toggle Debug Overlay**：SceneView 叠加层，显示角色当前 Hurtbox（青）、机关预警范围（橙）、机关实际伤害范围（红）、低姿态状态文字、低空通道安全高度线（绿）、波次 ArmX（黄点）。开关存 `EditorPrefs`。
- **Scan All Stages**：输出 `Docs/HazardFairnessScan.md`。
- **Apply Stage Fixes**：幂等批量修复，输出 `Docs/HazardFairnessFixLog.md`。
- **Run Hitbox Regression**：输出 `Docs/HazardFairnessRegression.md`。

工具文件在 `Assets/StreetSkate/Editor/`，不在运行时程序集，不会进入 WebGL；调试属性用 `#if UNITY_EDITOR` 包裹；无 Update 持续日志。

## 八、实际测试结果

| 测试 | 方法 | 结果 |
|---|---|---|
| 编译 | 每次改动后 `refresh_unity(force, compile=request)` + `read_console(types=error)` | **0 编译错误**（含最后一次全量刷新） |
| 全 20 关静态扫描 | Editor 工具逐场景加载 + 组件序列化读取 | 20/20 完成，疑似冲突 **0 条** |
| 受击范围几何回归 | 读取 Player / Electric Arc / Skateboard Prefab 真实序列化参数计算 | **12/12 PASS**（`Docs/HazardFairnessRegression.md`）：高位电击站立命中/下蹲安全、低位电击滑行命中/跳跃安全、高位滑板站立命中/下蹲安全、低位滑板滑行命中/跳跃安全、通道站立撞/下蹲过/蓄力过/压低撞 |
| Play Mode 冒烟 | MCP 加载 `10_BREAKWATER` → 进入 Play 6s → `read_console` | **0 error、0 exception**，退出 Play 正常 |
| 运行时 Hurtbox | Play Mode 中用 `execute_code` 读取真实组件 | 初始 `HurtPose=Transition, height=1.732`（2.038×0.85）、`bottom=0.115`、`width=0.644`（0.6708×0.96），证明以脚底为基准且不改物理碰撞体 |
| 运行时姿态映射 | Play Mode 中反射置 `crouching=true` 后读取 | `HurtPose=Crouch, low=True, height=1.223`（站立 2.038 的 60%），与设定一致 |
| 场景修复 | Apply Stage Fixes | 15 关修改、39 处天花板、24 处跑道、113 处电弧；修复后复扫冲突归零 |
| 版本控制 | `git status --short` | 39 项变更，**未 commit / 未 push**，交由用户检查后自行提交 |

## 九、尚未验证的问题（如实记录，未虚构）

以下项目**没有**通过自动化实机测试验证，需要人工在 Editor / 真机上复核：

1. **全 20 关 Play Mode 通关验证未完成**。MCP 无法注入 PC 键盘（S / DownArrow / Space / 蓄力）与移动端触控蓄力按钮，自动化不能模拟玩家在特定 X 坐标执行"下蹲→松开→蓄力→起跳"的精确操作。仅 `10_BREAKWATER` 做过无输入的 6 秒 Play Mode 冒烟；其余 19 关未进入 Play Mode。
2. **验收表中的实机手感项未逐项验证**：高位电击/滑板"站立命中、下蹲通过"、低位"滑行命中、跳跃通过"目前只有**几何自检 PASS**，没有按键实机录像或帧级碰撞日志。
3. **PC 与移动端输入链路**：代码层面 `ReadControls()` / `SetJumpInput()` / `touchJump` 未改动，静态确认保留；但未在键盘与触控设备上实测 S 键、方向键、蓄力按钮响应。
4. **轻微边缘擦碰 / Near Miss 奖励频率**：`edgeForgiveness = 0.06` 与 dodge margin 已参数化并保留奖励逻辑，但未实测擦边命中边界与闪避分触发频率。
5. **高速连续碰撞不穿透**：CCD 仍使用相对运动扫掠 `IntersectsGrowing`，但未用 14.66 m/s 实机跑过高/低位滑板与旋转姿态的最坏情况。
6. **圆环、坡道、磨栏、挂钩、蓄力跳跃、自动动作**：物理碰撞体与相关代码未修改，静态确认保持；未做实机连贯跑图。
7. **检查点恢复后攻击、全屏危险提示、预警动画同步**：未逐一实机验证；代码中三区同步由 `BeginAttack()` 每次读取 `CurrentArea` 保证。
8. **扫描工具中"宽间隔且未发现衔接机制"的条目**（见 `Docs/HazardFairnessScan.md` 各关明细）标为"需复核"，不等于已确认无解；游戏内存在弹射板、桥、磨栏、升降机等机制，静态名称+组件识别可能漏判。
9. **生成规则改动后未重新烘焙全部关卡**（用户要求"不要全量重新生成美术和场景资源"）。`CampaignHazardWaves.FindSite()` / `DuctExit()` / `CrouchDuct()` 已同步修复，但下一次执行 `CampaignTrackBaker` 后的完整产物未验证。

## 十、编译错误

**无。** Unity Console 在每次脚本刷新后均返回 0 条 error；Play Mode 期间 0 error、0 exception。

---

### 附：本次新增/修改的文档

- `Docs/HazardFairnessReport.md`（本报告）
- `Docs/HazardFairnessScan.md`（20 关静态扫描明细）
- `Docs/HazardFairnessFixLog.md`（场景对象级修复日志）
- `Docs/HazardFairnessRegression.md`（12 项几何回归自检）
