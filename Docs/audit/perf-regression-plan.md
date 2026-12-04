# 《禁忌力学》离线回归证据口径与验收计划（Wave 1 · 只读设计）

> 文档控制
> - 产出方：`quality-lead`（严守真 · 质量保障与测试）｜Task T3 · P1 · Wave 1
> - 配套文档：`Docs/audit/perf-startup.md`（启动链路审计 / 长帧归因 / 埋点 / 优化方案）
> - 目标：为 **Wave 2 落改后**提供一套**纯离线、可复现、不进 PlayMode、不构建**的证据口径，用以证明「资源复用与启动性能优化没有破坏玩法」。
> - **本波不写任何代码、不改任何资源、不新建采集脚本**；文中所有代码块均为**设计示意**，待主理人/用户批准后由 Wave 2 落地。
> - 硬约束：不进 PlayMode、不构建/导出/上传、不提交 Git、不配置 CDN、不开 WASM 分包、无 Unity MCP Editor 权限。
> - 证据等级：`[离线已采]` = 本波用离线文本解析得到的真实数值；`[静态推断]` = 未经实测；`[未验证]` = 离线无法验证。
> - **质量门是建议性（advisory）**：本文给判定，最终放行由用户决定。

---

## 1. 目标、原则与判定标准

### 1.1 目标

| 目标 | 说明 |
| --- | --- |
| G1 | Wave 2 改动前 / 后，20 关关卡内容**逐字段一致**（结构、几何、机关、路线、美术） |
| G2 | 公共 Prefab 引用完整、序列化 GUID 无新增断链、关卡→Prefab 映射不变 |
| G3 | 初始化顺序与关键运行时不变量不变（尤其 `SetupStage` 的「同帧按序激活」） |
| G4 | 物理手感、预警机制、碰撞判定、广告 / 音频 / 存档 **行为不变** |
| G5 | 明确划出「离线证据的边界」——**不假装已验证**任何需要运行时才能证明的项目 |

### 1.2 三条原则

1. **同一把尺子量两次**：before 与 after 必须用**同一脚本、同一版本、同一归一化规则、同一排除列表**采集；任何工具/规则变更都要重新采 before。
2. **指纹 = 结构化归一化 + 逐字段 diff + 内容哈希**，不是「文件大小相同」或「看起来差不多」。
3. **差异必须可解释**：任何 diff 都要能对应到一张**已批准的变更单**；无变更单的差异一律判为回归，不接受「应该是优化引起的」这类口头解释。

### 1.3 逐检查项判定

| 判定 | 含义 |
| --- | --- |
| **ADEQUATE** | before/after 指纹完全一致；或所有差异均有一一对应的已批准变更单，且未触碰 §6 不变量 |
| **INCOMPLETE** | 指纹一致但证据缺项（缺某关、缺某字段层、缺对比报告、缺签核），不足以签收 |
| **MISSING** | 无 before 基线 / 无 after 采集 / 关键字段未纳入采集 / 工具链失配导致结果为空 |

> Wave 2 放行建议：20 关 + 公共 Prefab + 首页场景 **全部 ADEQUATE**，且 §10「离线无法验证」清单由用户在真机 / PlayMode 逐项签收后，方可声明「未破坏玩法」。任一 MISSING → **FAIL**；仅 INCOMPLETE → **CONCERNS**。

---

## 2. 现有基线与工具链现状审计（**本波最重要的发现**）

| # | 发现 | 证据 `[离线已采]` | 影响 | 处置 |
| --- | --- | --- | --- | --- |
| **F1** | **`Docs/audit/audit_levels.py` 已与工程结构失配，现跑不出 20 关数据** | 脚本 L32 `STAGES = ROOT/"Assets/StreetSkate/Campaign/Stages"`、L258 `STAGES.glob("*.unity")`；当前 `Stages/*.unity` = **0 个**，`Stages/*.prefab` = **20 个** | 现成的 `--label before/after --compare` 流程**不可直接使用** | **必须重建采集器**：改为面向 `.prefab`，或新增独立 `audit_prefabs.py`（Wave 2，需批准） |
| **F2** | **旧基线 `levels-before.json` / `.md` 已过期，不可复用** | 采集时间 2026-11-11T13:32:10；`levels-before.json` 的 `threeStarsScore[0..3]` = `1440/2000/2700/2700`；当前 `Rooftop Campaign.asset` 的 `threeStars[0..3]` = `3800/10100/13800/15700` → **20/20 关分数全部漂移** | 若拿旧 json 做 diff，会误报 20 关全部「被改动」 | **Wave 2 改动前必须重新采集 before**；旧文件仅作历史留档，标注 `SUPERSEDED` |
| **F3** | 旧基线采集的是 `.unity` 场景（DI 难度指数），而**运行时关卡实体是 `.prefab`** | `EditorBuildSettings.asset` L8–13 仅 2 个场景（Home / Stage）；`ForbiddenMechanicsStage.unity` 仅 **129 行、0 个 GameObject**（空壳），关卡内容由 `RooftopStageDefinition.stagePrefab` 在运行时 `Instantiate` 填充 | 场景级 DI 指标**无法证明 Prefab 级玩法未变** | 回归指纹以 `.prefab` 为主对象；`.unity` 仅保留首页场景检查 |
| **F4** | `unity-check-before.json` 报「38 个 GUID / 1543 处引用疑似断链」；本波独立扫描口径为「**23 个 / 6454 处**」 | 本波扫描 29 个文件（首页场景 + 20 关 Prefab + 3 类公共 Prefab）、502 个 `.meta` guid、68758 处 guid 引用；排除内置全零前缀后 23 个未解析 | 两个口径不一致，直接沿用会误判 | 统一扫描范围与 `builtinGuidAllowlist`；**需 Editor 侧确认**（见 §11 E1/E2），离线不得断言「真断链」 |
| **F5** | `Docs/snapshots/` 有 `2026-11-11-P0/` 与 `bake-20261111-*` 两套 20 关 `.unity` + TrackGeometry 快照，以及一批旧版脚本快照 | 目录清单已核对 | 可作**历史参考**，但**不是当前运行时的 before 基线** | 仅作辅助证据，禁止当作基线 |
| **F6** | 工程已有 5 个 `ProfilerMarker`（`Home.Initialize` / `Home.BuildLevelRows` / `Stage.Initialize` / `Stage.SampleRoute` / `WarmSurfaceFeedback`） | `RooftopHome.cs` L18–19、`RooftopRun.cs` L12–13、`RooftopSurfaceFeedback.cs` L9 | 埋点方案可复用，不必重造 | 见 `perf-startup.md` §7.2 |

> **结论（质量门输入）**：Wave 1 结束时，可用于 Wave 2 的**有效回归基线为 0 套**。这是当前最需要主理人协调解决的阻塞项 —— 若不在改动前重新采 before，Wave 2 将无法证明「没破坏玩法」。

---

## 3. 20 关 Prefab 结构指纹口径

### 3.1 采集对象与文件集（冻结）

| 集合 | 路径 | 数量 |
| --- | --- | --- |
| 关卡 Prefab | `Assets/StreetSkate/Campaign/Stages/*.prefab` | 20 |
| 关卡 Definition | `Assets/StreetSkate/Resources/Campaign Stages/*.asset` | 20 |
| 赛道几何（路线） | `Assets/StreetSkate/Campaign/Track Geometry/{ID}.asset`（`!u!43` Mesh） | 20 |
| 赛道附属 | `Track Geometry/* Street Line.asset` / `* Masonry.asset` / `* Sky.asset` | 若干，纳入哈希 |
| 公共 Prefab | `Campaign/Shared/{Campaign HUD, Player}.prefab`、`Campaign/Hazards/*.prefab` | 8 |
| 首页场景 | `Assets/Scenes/ForbiddenMechanicsHome.unity` | 1 |
| 关卡定义主表 | `Assets/StreetSkate/Campaign/Rooftop Campaign.asset` | 1 |
| 运行时脚本 | `Assets/StreetSkate/Scripts/**/*.cs`（含 partial 全部） | ~80 |
| 物理 / 时间设置 | `ProjectSettings/{Physics2DSettings,TimeManager}.asset` | 2 |

### 3.2 指纹分层（每层独立出哈希 + 逐字段 diff）

| 层 | 采集字段（YAML 原文键） | 归一化规则 | 输出 |
| --- | --- | --- | --- |
| **L1 结构** | `--- !u!<class> &<fileID>` 的 class 直方图；`!u!1` GameObject 数、`!u!4` Transform 数、`!u!114` MonoBehaviour 数、`!u!212` SpriteRenderer 数；`m_Name`；`m_IsActive`；`m_Layer`；`m_TagString` | 按 fileID **排序后**输出；忽略 YAML 行尾空格 / 序列化版本号差异（需列入白名单） | `struct.json` + `struct.sha256` |
| **L2 Transform 层级与坐标** | `m_LocalPosition` / `m_LocalRotation` / `m_LocalScale` / `m_Father` / `m_Children` / `m_AnchorMin|Max` / `m_AnchoredPosition` / `m_SizeDelta` / `m_Pivot` | **浮点统一量化到 1e-4**（避免文本序列化尾数噪声）；fileID 用「对象路径」替换（防止 fileID 重排造成假 diff）；按层级路径字典序输出 | `transforms.json` + `transforms.sha256` |
| **L3 Tilemap 格子数据** | `!u!1839735485`（Tilemap）×1800、`!u!483693784` ×1800、`!u!156049354` ×1800；`m_Tiles`（1800）、`m_TileAssetArray`（1800）、`m_TileIndexArray`、`m_TileMatrixArray`、`m_TileColorArray`、`m_TileObjectToInstantiateArray`、`m_AnimatedTiles` | 逐格 `(tileIndex, matrix, color, tileAssetGuid)` 序列；按 `(gridPath, cellPosition)` 字典序；tileAsset 用 **guid + fileID** 而非对象引用 | `tilemap.json` + `tilemap.sha256`（**每关一格一记录**） |
| **L4 Collider 几何与位置** | `!u!68`(EdgeCollider2D)×1790、`!u!61`(BoxCollider2D)×860、`!u!60`(PolygonCollider2D)×19、`!u!50`(Rigidbody2D)×120、`!u!251`(PlatformEffector2D)×618；`m_Points`(1809)/`m_Paths`(19)/`m_Size`(18261)/`m_Offset`(2669)/`m_IsTrigger`(2669)/`m_UsedByEffector`/`m_UsedByComposite`/`m_AutoTiling` | 点坐标量化 1e-4；按 `(对象路径, 组件索引, 点序)` 输出；`class id → 组件名` 的映射**不在离线断言**（见 §11 E6），只比对 class id + 字段值 | `colliders.json` + `colliders.sha256` |
| **L5 机关类型与位置** | 每个 `!u!114` 的 `m_Script.guid` → `.cs.meta` 反查脚本名；`m_Enabled`；组件所在 GameObject 的 `m_Name` 与 L2 世界坐标；全部序列化自定义字段（如 `HazardTrigger` / `RooftopLift` / `RooftopBreakawayDeck` 等的参数） | 按 `(世界坐标.x, 世界坐标.y, 脚本名)` 排序；自定义字段按 key 字典序；**guid 必须能解析到 Assets 内 `.cs.meta`** | `mechanisms.json` + `mechanisms.sha256` |
| **L6 玩家可通行路线哈希** | `Track Geometry/{ID}.asset` 的 `!u!43` Mesh：`m_SubMeshes[].indexCount/vertexCount/firstByte`、`m_VertexData`（顶点缓冲）、`m_IndexBuffer`、`m_CompressedMesh`、`m_LocalAABB`；辅以 Prefab 中名含 `Rideable deck` / `Start` / `Finish` / `Checkpoint` 的对象世界坐标序列 | **对 Mesh 二进制数据做 SHA256**（`m_VertexData` 与索引缓冲按规范化字节序拼接）；路线点按 `x` 升序输出并量化 1e-3 | `route.json` + `route.sha256` |
| **L7 美术层**（见 §4） | `m_Sprite`(15621) / `m_Material`(2829) / `m_Color`(17461) / `m_SortingLayer`(17464) / `m_SortingOrder`(17484) / `m_SortingLayerID`(17484) / `m_FlipX|Y` / `m_DrawMode` / `m_Size` / `m_Layer` | Sprite/Material 用 **guid + fileID**；颜色量化到 1/255；按 `(对象路径, 组件索引)` 排序 | `art.json` + `art.sha256` |
| **L8 引用完整性** | 全部 `guid: <32hex>`；`m_SourcePrefab`(629)、`m_CorrespondingSourceObject`、`m_PrefabInstance`、`stagePrefab` 映射 | 见 §5 | `refs.json` + `refs.sha256` |

> 字段存在性已核实 `[离线已采]`：上述键在 20 关 Prefab 中的出现次数见括号数字（例如 `m_Tiles: 1800` = 每关约 90 个 Tilemap）。**Tilemap 格子数据、Collider 几何、机关位置、路线 Mesh 全部可做离线指纹**，不需要 Editor。

### 3.3 归一化与哈希算法（冻结口径）

```
1. 解析：按 /(?m)^(?=--- !u!\d+ &-?\d+)/ 切 YAML 文档块，取 (classId, fileID, body)
2. 建索引：fileID -> 对象路径（由 m_Father/m_Children 递归拼出，根为 Prefab 根名）
3. 归一化：
   - 浮点：round(value, 4)；-0.0 与 0.0 统一
   - 引用：{fileID, guid} -> "guid:fileID"（不解析为对象名，避免重排假 diff）
   - 排序：所有列表按 (对象路径, 组件 classId, 组件索引, 字段 key) 字典序
   - 排除白名单（必须显式记录并版本化）：serializedVersion、m_ObjectHideFlags、
     m_EditorHideFlags、m_PrefabAsset、m_Name 中携带的时间戳/临时编号
   - 不排除：m_IsActive、m_Enabled、m_Layer、m_TagString（这些影响玩法/渲染）
4. 序列化：json.dumps(ensure_ascii=False, sort_keys=True, separators=(',',':'))
5. 哈希：sha256(utf8(json)).hexdigest()，每层一个；总指纹 = sha256(8 个层哈希按层序拼接)
6. 对比：先逐层比哈希；不同则做结构化 diff（新增/删除/改值），输出逐关差异表
```

**差异报告最小字段**：`关卡ID | 层 | 对象路径 | 字段 | before | after | 变更单号 | 判定`。无变更单号的差异一律标 `REGRESSION`。

### 3.4 当前 before 基线数值（**本波离线已采，可直接作为 Wave 2 的参考基线**）

> 采集方式：离线解析 `.prefab` 文本；不打开 Unity、不修改 Assets。`B`=字节、`GO`=`!u!1`、`TR`=`!u!4`、`MB`=`!u!114`、`SR`=`!u!212`、`refs`=唯一 guid 引用数。**Wave 2 仍须在改动前用最终定版脚本重采一次正式 before**（本表为 Wave 1 参考值）。

| 关 | Prefab | B | GO | TR | MB | SR | refs | 主要机关类型（次数） |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| 01 | 01_FIRSTPUSH | 1477599 | 235 | 233 | 14 | 114 | 52 | LandingSwitch 2, StreetLineCrossing 1 |
| 02 | 02_RAILSCHOOL | 2623834 | 513 | 524 | 47 | 293 | 70 | HazardTrigger 10, SkateboardHazard 7 |
| 03 | 03_ROOFTOPSTEPS | 3021005 | 562 | 576 | 51 | 344 | 72 | HazardTrigger 11, StampBridge 2 |
| 04 | 04_MORNINGCIRCUIT | 2997294 | 602 | 614 | 51 | 370 | 71 | HazardTrigger 12, LoopTrack 4 |
| 05 | 05_LOADINGDOCKS | 2914538 | 576 | 588 | 47 | 349 | 70 | HazardTrigger 12, ElectricArcHazard 6 |
| 06 | 06_CRANEYARD | 3221752 | 608 | 620 | 48 | 375 | 75 | HazardTrigger 11, CraneHazard 7 |
| 07 | 07_SCAFFOLDLINE | 4574918 | 928 | 948 | 68 | 617 | 76 | HazardTrigger 17, SteamHazard 10, Lift 7 |
| 08 | 08_SHIFTCHANGE | 3259888 | 822 | 839 | 79 | 541 | 76 | BreakawayDeck 20, HazardTrigger 15 |
| 09 | 09_WATERFRONT | 4237695 | 826 | 854 | 96 | 503 | 77 | MaintenanceTrolley 24, HazardTrigger 19 |
| 10 | 10_BREAKWATER | 4400974 | 1013 | 1039 | 88 | 653 | 80 | HazardTrigger 20, CrouchDuct 15 |
| 11 | 11_CONTAINERROOFS | 4300732 | 1022 | 1045 | 83 | 672 | 81 | HazardTrigger 20, BrakeBridge 12 |
| 12 | 12_HARBORCIRCUIT | 4286602 | 1131 | 1156 | 93 | 699 | 76 | HazardTrigger 23, Updraft 18 |
| 13 | 13_AMBERLINE | 3758801 | 996 | 1017 | 75 | 664 | 82 | HazardTrigger 18, GrindInterlock 10 |
| 14 | 14_SUNSETRELAY | 4340704 | 1004 | 1033 | 104 | 660 | 83 | HazardTrigger 24, SpringPlate 22 |
| 15 | 15_LONGSHADOWS | 5447064 | 1159 | 1194 | 105 | 771 | 88 | HazardTrigger 23, StuntBeacon 12 |
| 16 | 16_LASTLIGHT | 10064060 | 2394 | 2449 | 195 | 1616 | 98 | HazardTrigger 40, Lift 12, BreakawayDeck 10 |
| 17 | 17_NEONENTRY | 10841609 | 2336 | 2387 | 189 | 1571 | 98 | HazardTrigger 38, SteamHazard 15, Lift 12 |
| 18 | 18_NIGHTFREIGHT | 10222616 | 2366 | 2420 | 194 | 1595 | 98 | HazardTrigger 39, SkateboardHazard 18, Lift 12 |
| 19 | 19_SKYLINERELAY | 10892822 | 2393 | 2445 | 189 | 1609 | 98 | HazardTrigger 38, ElectricArcHazard 13 |
| 20 | 20_MIDNIGHTRUN | 10597335 | 2357 | 2411 | 190 | 1585 | 98 | HazardTrigger 37, FallingObjectHazard 15 |

- 20 关 guid 引用并集 = **176** 个 `[离线已采]`。
- 首页场景：**102 GO / 125 MB / 42 Text / 48 Image / 16 Button / 90 CanvasRenderer / 8968 行** `[离线已采]`。
- 公共 Prefab 基线：

| Prefab | B | GO | MB | SR | refs |
| --- | ---: | ---: | ---: | ---: | ---: |
| `Shared/Campaign HUD.prefab` | 514724 | 204 | 243 | 0 | 32 |
| `Shared/Player.prefab` | 40942 | 16 | 1 | 13 | 12 |
| `Hazards/Crane Hazard.prefab` | 60252 | 25 | 10 | 6 | 9 |
| `Hazards/Electric Arc Hazard.prefab` | 167072 | 21 | 10 | 2 | 9 |
| `Hazards/Falling Object Hazard.prefab` | 44332 | 18 | 10 | 2 | 12 |
| `Hazards/Pooled Hazard Projectile.prefab` | 2312 | 1 | 0 | 1 | 1 |
| `Hazards/Skateboard Hazard.prefab` | 41795 | 17 | 10 | 1 | 10 |
| `Hazards/Steam Hazard.prefab` | 284656 | 23 | 10 | 4 | 9 |

### 3.5 采集器骨架（**设计示意，本波不落文件**）

```python
# 仅示意：Wave 2 新建 Docs/audit/audit_prefabs.py（需主理人/用户批准）
# 用法：python Docs/audit/audit_prefabs.py --label before
#       python Docs/audit/audit_prefabs.py --label after
#       python Docs/audit/audit_prefabs.py --compare before after
# 产出：Docs/audit/fingerprint-<label>.json / .md / diff-before-vs-after.md
# 约束：只读 Assets 文本；不打开 Unity；不写 Assets；脚本自身版本写入 meta.collector
STAGES = "Assets/StreetSkate/Campaign/Stages/*.prefab"
GEOM   = "Assets/StreetSkate/Campaign/Track Geometry/*.asset"
SHARED = "Assets/StreetSkate/Campaign/{Shared,Hazards}/*.prefab"
HOME   = "Assets/Scenes/ForbiddenMechanicsHome.unity"
# 层：L1 struct / L2 transforms / L3 tilemap / L4 colliders
#     / L5 mechanisms / L6 route(Mesh) / L7 art / L8 refs
# 每层独立 sha256；总指纹 = sha256(拼接 8 层哈希)
# diff 必须输出：关卡ID / 层 / 对象路径 / 字段 / before / after / 变更单号 / 判定
```

> **注意**：`Docs/audit/audit_levels.py` 的 DI 难度指数 / `parse_routes()` 面向旧 `.unity` + `CampaignTrackCourse.Routes.cs`，**不得与新采集器混用**；若还要保留难度曲线回归，需单列一条「数值口径」检查并与本文结构指纹分开判定。

---

## 4. 美术构图与画质不变的比对口径

| 维度 | 采集项 | 判定标准 | 常见「静默回归」 |
| --- | --- | --- | --- |
| Sprite 引用 | 每个 `SpriteRenderer.m_Sprite` 的 `guid + fileID`；`m_Sprite` 总数（20 关合计 15621） | before/after 完全一致；允许「同图多引用」但不允许替换 guid | 复用优化把共享图换成另一张视觉近似图 |
| 材质 | `m_Material`（2829）的 `guid + fileID`；`Warning Stripe.mat` 等 Resources 材质 | 完全一致 | 换默认材质导致 URP 光照/颜色差异 |
| 颜色 | `m_Color`（17461）RGBA，量化 1/255 | 完全一致 | 复用时 tint 被统一化 |
| 尺寸 / 翻转 | `m_Size`、`m_DrawMode`、`m_FlipX/Y`、`RectTransform.sizeDelta`、Sprite `rect/pixelsPerUnit` | 量化 1e-4 后一致 | 图集重切导致 uv/size 变化 |
| 渲染层 | `m_Layer`（23843）、`m_SortingLayer`（17464）、`m_SortingLayerID`（17484）、`m_SortingOrder`（17484） | 完全一致 | 合批/改层级导致遮挡关系变化 |
| 层级与构图 | L2 世界坐标 + `m_Children` 顺序 + `SetAsFirstSibling` 相关顺序 | 完全一致 | 首页 `screenBackdrop.SetAsFirstSibling()`（`RooftopHome.cs` L102）类改动 |
| 资源导入设置 | 所有 `.png.meta` / `.ttf.meta` / `.mp3.meta` 的 `maxTextureSize`、`textureCompression`、`compressionQuality`、`mipmaps`、`isReadable`、`sRGBTexture`、`loadType`、`preloadAudioData` | 完全一致（**画质不变的关键**：改压缩格式会改画质，属 art-director T2 范围，需单独变更单） | 为省内存偷偷降 `maxTextureSize` / 改压缩质量 |
| 首页大图 | `Home Poster.png`（2556502 B，maxTextureSize 2048、compressionQuality 50/100 分平台）及其 meta | 文件字节 SHA256 + meta 全字段 | 被换图 / 被降采样 |
| 字体 | `NotoSansSC-UI.ttf`（235112 B）+ 首页/HUD 的 `webChineseFont` 引用 guid（`Home.unity` L3601） | 文件 SHA256 + guid 不变 + 42 个 Text 的 `m_FontData` 与 `fontStyle` 不变 | 换字库 / 改字重导致缺字或视觉变化 |

**离线比对的边界**：以上只能证明「序列化数据一致」，**不能证明像素级画面一致**（见 §10）。

---

## 5. 公共 Prefab / GUID / 映射完整性

### 5.1 检查项

| # | 检查 | 方法 | before 基线 `[离线已采]` |
| --- | --- | --- | --- |
| C1 | 8 个公共 Prefab 各自 L1–L8 指纹 | §3.3 同口径 | 见 §3.4 表 |
| C2 | 20 个 `Campaign Stages/*.asset` 的 `stageId` 与 `stagePrefab.guid` 映射不变 | 逐个解析 `stageId:` / `stagePrefab:`（L16），校验 `stageId` 与文件名一致、guid 能解析到 `Stages/*.prefab` | 20 个 guid 已采（例：`16_LASTLIGHT` → `5344c416e3d39b14fa4aff526a9daa54`） |
| C3 | `m_SourcePrefab` 引用完整（PrefabInstance `!u!1001` ×629） | 每个 `m_SourcePrefab` 的 guid 必须解析到 Assets 内某个 `.prefab`；记录「关卡 → 公共 Prefab」引用矩阵 | 629 处 `[离线已采]` |
| C4 | `Rooftop Campaign.asset` 20 关定义不变 | 逐字段比对 `sceneName/title/district/twoStars/threeStars/unlockAllLevels`；**当前值**：`twoStars[0..3]=2100/5800/8000/9200`、`threeStars[0..3]=3800/10100/13800/15700`、`unlockAllLevels: 1`（L116） | 116 行，`unlockAllLevels: 1` |
| C5 | 首页场景序列化引用不变 | `campaign`(L3573 `d5cb24e3…`)、`audioFeedback`(L3574)、`webChineseFont`(L3601 `b7845daa…`)、`backgroundMusic`(L3635 `c8023e0b…`)、`menuClick`(L3641) 等全部 `{fileID,guid}` | 首页 102 GO / 125 MB |
| C6 | 序列化 GUID 断链检查 | 收集 Assets 内**全部 `.meta` 的 guid 全集** → 扫描目标文件全部 `guid:` 引用 → 排除内置全零前缀 → 输出「未解析 guid 清单 + 出现次数 + 涉及文件」→ 与 before 清单**逐项比对（只增不减即 FAIL）** | 502 个 meta guid；29 文件 / 68758 处引用；**23 个未解析 / 6454 处**，其中 `a97c105638bdf8b4a8650670310a4cd3` 独占 5844 处 |
| C7 | `unity-check-before.json` 白名单统一 | 把 38 个 GUID 清单与本波 23 个清单合并，标注「内置 / 包内 / 真断链」三态 | **待 Editor 侧确认（E1/E2）** |
| C8 | `.meta` 文件配对与 guid 唯一性 | 每个资源有 `.meta`；guid 无重复 | 既有 `unity-check-before.json`：132 文件 + 14 目录配对完整、146 个 GUID 全部唯一（口径较旧，需重采） |

### 5.2 断链判定的红线

- **离线一律不判定「真断链」**：`a97c1056…`（5844 处）、`fe87c0e1…`(243)、`5f7201a1…`(107)、`4e29b1a8…`(45) 等极可能是 Unity UI 包 / URP / 内置资源 guid，离线无法访问 `Library/PackageCache`。
- 判定规则：**after 的未解析 guid 集合必须是 before 的子集**（允许减少，不允许新增）。新增项 → `MISSING`，需 Editor 侧 `AssetDatabase.GUIDToAssetPath` 确认。
- 该清单必须**版本化**并随 diff 报告一起归档，禁止「看着像包内资源就忽略」。

---

## 6. 初始化顺序不变的检查项（**玩法正确性不变量**）

> 离线只能验证「代码文本与序列化配置一致」，**不能验证引擎实际调度顺序**（见 §10）。以下不变量任何一条被破坏 → 直接判 `REGRESSION`，不接受「优化了启动」作为理由。

| # | 不变量 | 证据位置 | 离线检查方法 |
| --- | --- | --- | --- |
| I1 | **`SetupStage` 的所有 root 在同一帧、按原顺序激活** | `RooftopStageLoader.cs` L140–145，注释「Activate in the same frame and order so no gameplay Start observes a partial scene」 | 代码文本 diff：`roots[]` 顺序、`enabled[]` 逻辑、`yield return null` 位置、`SetActive(true)` 循环必须保持不变 |
| I2 | `RuntimeInitializeOnLoadMethod` 注册顺序与时机 | `RooftopCanvasGuard.cs` L23 `BeforeSceneLoad`；`ProjectileHazard.cs` L89 `SubsystemRegistration` | 扫描全部 `[RuntimeInitializeOnLoadMethod]` 的 `LoadType` 与所在方法，集合不变 |
| I3 | 场景加载 / `Awake` / `Start` / `LateUpdate` 的方法存在性与调用关系 | `RooftopHome.cs` L82/133/154、`RewardedVideoManager.cs` L90/103、`RooftopRun.cs` L85 | 方法签名 + 关键调用行（如 `RooftopHome.Start` L136 手动 `LateUpdate()`）逐行 diff；**若按 `perf-startup.md` P0-4 改动，必须有变更单 + 构图签收** |
| I4 | **`TJReportGameStart` 启动完成上报链路不变** | `RooftopHome.cs` L21–26 / L140–152；`StreetSkateMiniGame.jslib` L33–42 | `reportedHomeReady` 标志、`yield return null`、`StreetSkateReportHomeReady()` 调用顺序、`TJWASMSDK.TJReportGameStart()` **逐字不变**。**禁止以提前上报来「改善」平台启动数据**（数据造假红线） |
| I5 | 广告预加载与失败诊断行为 | `RewardedVideoManager.cs` L38–41 / L103–110 / L219–297 / L177–190 | 若按 P0-1 延后预加载，需变更单 + 用户批准；`Show()` L117 的失败/发奖回调顺序（`OnAdClosed` L449–463：先发奖再通知关闭）不得变 |
| I6 | 存档读写契约 | `RooftopPreferences.cs` L46–131；`StreetSkateMiniGame.jslib` L2–31；`RooftopCampaign.Key()` L84–87 | key 格式 `StreetSkate.Campaign.{SceneName}.{record}`、`+`/`-` 前缀语义、`HostEntries` 缓存、`PlayerPrefs.Save()` 调用点全部不变 |
| I7 | 音频绑定与开关契约 | `RooftopAudio.cs` L53–89 / L96–135 / L242–250；`RooftopHome.PlayClick()` L516–520 | `MusicEnabled`/`EffectsEnabled` 默认值、`Bind(gameplay:false)` 行为、WebGL 下 `StartMusic()` 的触发条件（L88）不变 |
| I8 | 物理 / 时间设置 | `ProjectSettings/Physics2DSettings.asset`、`TimeManager.asset`；`RooftopSkater.cs` 常量 | 重力 `-9.81`、固定步长 `0.02`、速度上限 `9.4`、跳跃冲量 `6.6~11.8` 等（既有基线 `levels-before.json` 记录）**逐值不变**；注意该 json 已过期（F2），需重新采 |
| I9 | `CanvasScaler` 运行时统一策略 | `RooftopScreenLayout.ConfigureScaler()` L112–123；`RooftopCanvasGuard.Refresh()` L47–95 | 目标配置 `ScaleWithScreenSize/Expand` 与去抖逻辑（若按 P0-2 改动）需变更单 + 安全区/宽高比回归 |
| I10 | `#if UNITY_WEBGL && !UNITY_EDITOR` 条件分支集合 | `RooftopHome.cs` L8/21/140、`RooftopPreferences.cs` L4/13、`RewardedVideoManager.cs` L4/68 等 | 预处理分支集合不变；`ProjectSettings.asset` L785 WebGL 宏不变 |

---

## 7. 「不改物理手感 / 预警 / 碰撞 / 广告 / 音频 / 存档」验收清单

> 以下每项均需「离线证据 + 变更单」；**离线证据只覆盖静态层面**，运行时层面见 §10 由用户签收。

| 域 | 离线检查项 | 判定 |
| --- | --- | --- |
| **物理手感** | ① `Physics2DSettings.asset` 全字段；② `TimeManager.asset` 固定步长；③ `RooftopSkater*.cs` 全部常量与 `Move/FixedUpdate` 逻辑文本；④ `Player.prefab` 的 `Rigidbody2D`/Collider/`RooftopSkater` 序列化参数；⑤ `RooftopWorkshopCatalog.asset` 的 `Effect`/`Multiplier`（`RooftopWorkshopCatalog.cs` L8–11、L39） | 逐字段 0 差异 |
| **预警机制** | ① `Hazards/HazardWarning.cs`（`Resources.Load<Material>` L48、`Canvas.willRenderCanvases += PlaceIndicator` L77 / `-=` L160）；② `HazardScreenAlert.cs`；③ `HazardTrigger.cs` 在 20 关 Prefab 中的**数量、位置、参数**（L5 机关层）；④ `RooftopAudio.PlayHazardAlarm/PauseHazardAlarm/StopHazardAlarm` L150–177 | 机关层 L5 完全一致；脚本文本 0 差异 |
| **碰撞判定** | ① L4 Collider 层（几何点、offset、size、isTrigger、UsedByEffector/Composite、AutoTiling）全字段；② `m_Layer` 与 `Physics2DSettings` 层碰撞矩阵；③ 公共 Hazard Prefab 的 Collider | L4 完全一致；层矩阵 0 差异 |
| **广告** | ① `RewardedVideoManager.cs` 全文文本；② `adUnitId` / `testAdUnitId` / `useTestAdUnitInDebug` / `preloadOnStart` / `requestTimeoutSeconds` 在 `TapTapAds` 场景对象上的序列化值；③ `StreetSkateMiniGame.jslib` 与广告无关但同文件，需整文件 hash；④ `OnAdClosed` 发奖顺序 L449–463 | 0 差异；若 P0-1 改动需变更单 |
| **音频** | ① `RooftopAudio.cs` 全文；② 首页 `audioFeedback` 组件序列化引用（L3635 BGM / L3641 menuClick）；③ 全部 AudioClip `.meta` 的 `loadType`/`preloadAudioData`/`compressionFormat`；④ `RooftopPreferences` 音乐/音效 key | 0 差异 |
| **存档** | ① `RooftopPreferences.cs` + jslib L2–31 全文；② `RooftopCampaign.cs` 的 `Key()` / `RecordClear()` / `EarnedStars()` / `IsUnlocked()` 全文；③ `RooftopWorkshopSave.cs` 全文 | 0 差异 |
| **玩法数据** | ① `Rooftop Campaign.asset` 20 关分数/标题/区域/解锁标志；② 20 关 TrackGeometry Mesh 哈希（L6）；③ 关卡→Prefab 映射（C2）；④ 检查点 / 金标 / 三星步对象数量与坐标（L2+L5） | 0 差异；**必须重新采 before**（F2） |

---

## 8. 离线回归执行 SOP（Wave 2）

| 步 | 动作 | 责任 | 产出 | 门禁 |
| --- | --- | --- | --- | --- |
| S1 | 冻结采集器版本（§3.5），在**改动前**重新采 before（含 20 关 Prefab / 8 公共 Prefab / 首页场景 / Campaign.asset / TrackGeometry / 脚本全文 / ProjectSettings） | `engineering-lead`（经用户批准） | `fingerprint-before.json` + `.md` | 缺任一集合 → MISSING，禁止开始改动 |
| S2 | 把旧 `levels-before.*` 标注 `SUPERSEDED`，归档不删除 | 主理人 | 归档记录 | — |
| S3 | 按 `perf-startup.md` §8 落改；**每个改动对应一张变更单**（写明预期改变的指纹层与字段） | `engineering-lead` | 变更单集合 | 无变更单禁止落改 |
| S4 | 同一脚本、同一规则重采 after | `engineering-lead` | `fingerprint-after.json` + `.md` | 脚本版本不一致 → 重采 before |
| S5 | 跑 `--compare before after`，输出逐关差异表 | `quality-lead` | `diff-before-vs-after.md` | 任何无变更单差异 → REGRESSION |
| S6 | 按 §4 / §5 / §6 / §7 逐项判定 ADEQUATE / INCOMPLETE / MISSING | `quality-lead` | 逐检查项判定表 | 任一 MISSING → FAIL |
| S7 | 离线证据评审结论（ADEQUATE/CONCERNS/FAIL）回传主理人 | `quality-lead` | 评审报告 | advisory，用户放行 |
| S8 | §10 清单由用户在真机 / PlayMode 逐项签收 | 用户 | 签收记录 | 未签收不得声明「未破坏玩法」 |
| S9 | 平台侧重新测启动 / 长帧，与 `[平台实测]` 基线对比 | 用户 | 平台报告 | 达标线 8.5s，用户判定 |

**复现性要求**：before/after 两份 json 内必须记录 `collector 版本`、`git HEAD`、`采集时间`、`排除白名单版本`、每文件 `字节数 + sha256`；diff 报告可脱离任何工具独立人工复核。

---

## 9. 逐检查项判定表（模板，Wave 2 填写）

| 检查项 | 层 | before | after | 差异数 | 变更单 | 判定 |
| --- | --- | --- | --- | --- | --- | --- |
| 01–20 关 L1 结构 | L1 | 待采 | 待采 | — | — | 待填 |
| 01–20 关 L2 Transform | L2 | 待采 | 待采 | — | — | 待填 |
| 01–20 关 L3 Tilemap | L3 | 待采 | 待采 | — | — | 待填 |
| 01–20 关 L4 Collider | L4 | 待采 | 待采 | — | — | 待填 |
| 01–20 关 L5 机关 | L5 | 待采 | 待采 | — | — | 待填 |
| 01–20 关 L6 路线 Mesh | L6 | 待采 | 待采 | — | — | 待填 |
| 01–20 关 L7 美术 | L7 | 待采 | 待采 | — | — | 待填 |
| 8 公共 Prefab | L1–L8 | 待采 | 待采 | — | — | 待填 |
| 首页场景 | L1–L8 | 待采 | 待采 | — | — | 待填 |
| Campaign.asset / Definition 映射 | C2/C4 | 待采 | 待采 | — | — | 待填 |
| GUID 断链集合 | C6 | 23 个 / 6454 处 | 待采 | 只增即 FAIL | — | 待填 |
| 初始化不变量 I1–I10 | §6 | 待采 | 待采 | — | — | 待填 |
| 验收清单 §7 七域 | §7 | 待采 | 待采 | — | — | 待填 |

---

## 10. **离线无法验证的项目清单（明确标注「未验证 / 需用户后续真机或 PlayMode 验证」）**

> 以下项目**本波及 Wave 2 的离线指纹均无法证明**。禁止把「序列化数据一致」写成「运行时行为一致」。每一项都需用户在真机 / PlayMode 或平台侧签收。

| # | 无法验证项 | 原因 | 需要的验证方式 |
| --- | --- | --- | --- |
| V1 | 实际启动耗时、启动后 2–4s 长帧是否消失、最长单帧是否下降、平台达标线 8.5s | 需运行时计时与平台测量 | 用户构建测试包 + `perf-startup.md` §7 埋点 + 平台复测 |
| V2 | 首帧 Shader 变体编译、动态字体图集栅格化、纹理上传的实际耗时 | 引擎/GPU 运行时行为 | Development Build + Profiler / 埋点对照实验 |
| V3 | WASM 堆增长 / 自动 GC 与长帧的实际因果关系 | 需运行时内存与 GC 计数 | `GC.CollectionCount` + ProfilerRecorder（埋点 S6） |
| V4 | **物理手感**（加速/减速、跳跃弧线、磨杆容差、落地反馈、空中对齐） | 需物理模拟与输入 | PlayMode 手动试玩 20 关 + 真机触屏 |
| V5 | **预警机制**的实际时序、可见性、报警音与 `willRenderCanvases` 回调正确性 | 需渲染循环与音频 | PlayMode 逐机关触发 + 真机 |
| V6 | **碰撞判定**的实际触发/漏判/误判、触发器与 Effector 行为 | 需 2D 物理运行时 | PlayMode 逐机关遍历 + 真机 |
| V7 | **广告**真实填充、加载/展示/关闭回调、发奖、失败诊断（TapTap 宿主 `tap.*` 注入） | 离线无宿主环境 | TapTap App 内扫码测试包（源码 L15–21 注释说明浏览器/模拟器不支持） |
| V8 | **音频**实际解码、播放、混音、静音开关、跨场景 BGM 常驻 | 需音频运行时 | PlayMode + 真机 |
| V9 | **存档**在 WebGL 宿主 `tap.getStorageSync/setStorageSync` 下的持久化与跨会话读取 | 需宿主存储 API | TapTap 真机 + 重启验证 |
| V10 | **初始化顺序在引擎中的实际执行**（`Awake`/`Start`/`sceneLoaded`/协程调度） | 离线只能比代码文本 | PlayMode 日志 + 埋点 S0–S9 |
| V11 | `SetupStage` 的「no gameplay Start observes a partial scene」运行时保证（I1） | 需实际加载关卡 | PlayMode 进入 16–20 关（大 Prefab）验证无半初始化 |
| V12 | **像素级画面 / 构图 / 画质**（合批、图集、压缩、URP 渲染结果） | 离线只比序列化字段 | 真机截图逐关比对（Wave 2 前后同设备同分辨率） |
| V13 | 20 关**可通关性、难度曲线、金标/检查点/三星步可达性** | 需实际游玩 | Playtest 逐关签收（新玩家 + 熟练玩家各一轮） |
| V14 | `#if UNITY_WEBGL` 条件分支在真机的实际生效、`Application.platform` 判定 | 编辑器/离线不触发该分支 | 真机 WebGL 包 |
| V15 | DOTween 首次初始化、广告预加载、字体替换等改动的**实际开销与副作用** | 需运行时 | 埋点对照实验 |
| V16 | `RooftopCanvasGuard.Refresh` 在宿主多次上报分辨率时的实际触发次数 | 需宿主行为 | 真机日志 `[StreetSkate][UI]` 计数 |
| V17 | 埋点自身对帧率 / 启动数据的影响 | 需实测 | 埋点开/关两轮对照 |
| V18 | `webGLDataCaching: 0` / Brotli / `decompressionFallback: 0` 在宿主内的实际下载与解压行为 | 需平台宿主 | 平台侧报告（归 `release-ops-lead` T4） |

---

## 11. 需 Editor 侧确认 / 跨成员协同清单（交主理人中转）

| # | 事项 | 归属 |
| --- | --- | --- |
| E1 | 23 个未解析 GUID（尤其 `a97c1056…` ×5844）是内置/包内还是真断链 → `AssetDatabase.GUIDToAssetPath` | Editor MCP（`engineering-lead` 独占） |
| E2 | 与 `unity-check-before.json` 的 38 个 GUID 清单统一口径、建立 `builtinGuidAllowlist` | Editor MCP / 主理人 |
| E3 | `!u!1839735485` / `!u!483693784` / `!u!156049354` / `!u!68` / `!u!61` / `!u!60` / `!u!251` 的准确组件名映射 | Editor `ClassIDAssignment`（本文只用 class id + 字段，不做名称断言） |
| E4 | 20 关 Prefab 中重复序列化数据的真实可复用比例（P2-1 的前提） | `engineering-lead` T1 / `art-director` T2 |
| E5 | 纹理压缩格式、导入设置若变更，是否影响画质（需画质验收口径） | `art-director` T2 |
| E6 | WebGL 构建配置（初始堆、压缩、DataCaching）是否调整 | `release-ops-lead` T4（**本波禁止改动**） |
| E7 | 首页 `CanvasScaler` 序列化 `MatchWidthOrHeight` 与运行时 `Expand` 不一致是设计还是漂移 | Editor 查询（`perf-startup.md` E8） |
| E8 | 「启动后 2–4s」的时间零点定义、平台自动化测试是否进入关卡/点击列表 | **用户 / 主理人澄清**（`perf-startup.md` §4 / §6 的 `[待澄清]`） |
| E9 | 采集器重建与 before 重采的执行授权（**当前有效基线为 0 套，是 Wave 2 的前置阻塞**） | 主理人 → 用户审批 |

---

## 12. Wave 1 质量门结论

| 判定 | **CONCERNS（建议性 / advisory）** |
| --- | --- |
| 理由 1 | 现有回归基线**全部失效或过期**（F1/F2/F3），当前可用于 Wave 2 的有效 before 基线为 **0 套**；若不先重采，任何「没破坏玩法」的结论都无证据支撑 |
| 理由 2 | 已建立完整、可复现、字段经核实的离线指纹口径（§3–§7）与本波参考基线数值（§3.4），但**尚未由最终定版脚本采集**，属 INCOMPLETE |
| 理由 3 | §10 的 18 项运行时验证**全部未验证**，本波不进 PlayMode，不得声称已验证 |
| 阻塞项 | E9（重采 before 的授权）、E8（时间零点澄清）、E1/E2（GUID 白名单） |
| 下一步建议 | ① 主理人向用户申请「重建采集器 + 改动前重采 before」授权；② 澄清 E8；③ `engineering-lead` 在 Editor 侧处理 E1/E2/E3；④ 之后才允许 Wave 2 落改 |

---

*本文为 Wave 1 只读产出。所有 `[离线已采]` 数值均来自离线文本解析，未打开 Unity、未修改任何代码或资源；所有 `[未验证]` 项目不得假装已验证。质量门为建议性，最终放行由用户决定。*
