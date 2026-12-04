# 《禁忌力学》20 关 Prefab 重复序列化、动画、生成器与变更清单审计（Wave 1 · 只读）

- 配套报告：`Docs/audit/perf-other-assets.md`（Other Assets 22.427 MB 构成与四口径对照）
- 工程：Unity 2022.3.62f3c1 / URP / WebGL（TapTap 小游戏）/ **本地资源模式**；Git HEAD `4176642`
- 数据来源：`Library/LastBuild.buildreport`（`2026-12-03 06:45:10`，`result=Succeeded`）、Unity Editor 侧 MCP `execute_code` **只读查询**（`AssetDatabase` / `PrefabUtility.LoadPrefabContents` / `AnimationUtility` / `SerializedObject` / `Mesh`）、磁盘 `os.path.getsize`、离线读取 `Assets/StreetSkate/Editor/*.cs`
- **本波未进 PlayMode、未构建、未导出、未上传、未提交 Git、未修改任何现有资源/导入设置/Prefab/生成器/运行时代码**。所有生成器改动仅以「应改清单」形式列出，实际落改与 Bake 由主理人在 Wave 2 放行。
- 所有「预期收益」均为**估算**并注明度量口径；未构建、未真机实测，**不作为优化结果**。

---

## 1. 20 关逐关统计表（Unity Editor 内实测）

统计方式：`PrefabUtility.LoadPrefabContents` 逐关只读加载，`GetComponentsInChildren<Transform>(true)` 遍历含未激活对象，逐 `Component` 计数；完成后 `UnloadPrefabContents`，不落盘。

### 1.1 组件数量

| 关 | GO | Transform | RectTransform | MonoBehaviour | Grid | Tilemap | TilemapRenderer | SpriteRenderer | MeshFilter | MeshRenderer | Collider2D | Edge | Box | Polygon | LineRenderer | ParticleSystem | Canvas | CanvasRenderer |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 01_FIRSTPUSH | 455 | 248 | 207 | 256 | 32 | 32 | 32 | 127 | 4 | 4 | 35 | 30 | 3 | 0 | 0 | 0 | 2 | 202 |
| 02_RAILSCHOOL | 970 | 620 | 350 | 406 | 57 | 57 | 57 | 329 | 4 | 4 | 73 | 49 | 21 | 1 | 52 | 4 | 15 | 306 |
| 03_ROOFTOPSTEPS | 1061 | 678 | 383 | 437 | 53 | 53 | 53 | 380 | 4 | 4 | 70 | 44 | 23 | 1 | 64 | 0 | 18 | 330 |
| 04_MORNINGCIRCUIT | 1082 | 721 | 361 | 419 | 54 | 54 | 54 | 407 | 3 | 3 | 75 | 45 | 27 | 1 | 60 | 4 | 16 | 314 |
| 05_LOADINGDOCKS | 1061 | 700 | 361 | 415 | 57 | 57 | 57 | 385 | 3 | 3 | 71 | 41 | 27 | 1 | 62 | 6 | 16 | 314 |
| 06_CRANEYARD | 1126 | 765 | 361 | 416 | 55 | 55 | 55 | 441 | 3 | 3 | 75 | 43 | 29 | 1 | 63 | 0 | 16 | 314 |
| 07_SCAFFOLDLINE | 1594 | 1145 | 449 | 508 | 66 | 66 | 66 | 685 | 3 | 3 | 131 | 64 | 64 | 1 | 91 | 23 | 24 | 378 |
| 08_SHIFTCHANGE | 1414 | 998 | 416 | 492 | 57 | 57 | 57 | 601 | 3 | 3 | 109 | 65 | 41 | 1 | 76 | 14 | 21 | 354 |
| 09_WATERFRONT | 1620 | 1083 | 537 | 608 | 83 | 83 | 83 | 577 | 3 | 3 | 117 | 49 | 65 | 1 | 131 | 8 | 32 | 442 |
| 10_BREAKWATER | 1811 | 1296 | 515 | 582 | 88 | 88 | 88 | 739 | 3 | 3 | 126 | 63 | 60 | 1 | 124 | 23 | 30 | 426 |
| 11_CONTAINERROOFS | 1762 | 1280 | 482 | 550 | 79 | 79 | 79 | 769 | 3 | 3 | 126 | 74 | 49 | 1 | 108 | 8 | 27 | 402 |
| 12_HARBORCIRCUIT | 1903 | 1399 | 504 | 578 | 75 | 75 | 75 | 784 | 3 | 3 | 114 | 63 | 48 | 1 | 113 | 27 | 29 | 418 |
| 13_AMBERLINE | 1679 | 1219 | 460 | 524 | 61 | 61 | 61 | 733 | 3 | 3 | 137 | 76 | 58 | 1 | 101 | 15 | 25 | 386 |
| 14_SUNSETRELAY | 1858 | 1310 | 548 | 625 | 77 | 77 | 77 | 760 | 3 | 3 | 140 | 84 | 53 | 1 | 133 | 21 | 33 | 450 |
| 15_LONGSHADOWS | 2129 | 1515 | 614 | 680 | 93 | 93 | 93 | 885 | 3 | 3 | 134 | 72 | 59 | 1 | 161 | 18 | 39 | 498 |
| 16_LASTLIGHT | 3747 | 2913 | 834 | 950 | 161 | 161 | 161 | 1766 | 3 | 3 | 300 | 185 | 112 | 1 | 247 | 32 | 59 | 658 |
| 17_NEONENTRY | 3652 | 2862 | 790 | 908 | 162 | 162 | 162 | 1733 | 3 | 3 | 295 | 181 | 111 | 1 | 230 | 42 | 55 | 626 |
| 18_NIGHTFREIGHT | 3677 | 2854 | 823 | 940 | 162 | 162 | 162 | 1734 | 3 | 3 | 297 | 188 | 106 | 1 | 239 | 27 | 58 | 650 |
| 19_SKYLINERELAY | 3698 | 2897 | 801 | 917 | 166 | 166 | 166 | 1756 | 3 | 3 | 293 | 185 | 105 | 1 | 234 | 35 | 56 | 634 |
| 20_MIDNIGHTRUN | 3690 | 2867 | 823 | 936 | 162 | 162 | 162 | 1737 | 3 | 3 | 296 | 189 | 104 | 1 | 239 | 32 | 58 | 650 |
| **合计** | **40,542\*** | **29,371** | **11,171** | **12,855** | **1,800** | **1,800** | **1,800** | **17,329** | **63** | **63** | **2,590** | **1,790** | **1,165** | **19** | **2,528** | **339** | **632** | **9,175** |

\* GO 合计与 BuildReport 的 `GameObject 40,542` 完全一致；`Transform 29,371 + RectTransform 11,171 = 40,542`，**每个 GO 恰好 1 个 Transform，没有多余 Transform 组件**。
Grid / Tilemap / TilemapRenderer 三者严格 1:1:1，合计 **1,800 组**，与 BuildReport 的 `Tilemap 1,800` / `Grid 1,800` / `TilemapRenderer 1,800` 完全一致。

### 1.2 重复序列化数据、Prefab 实例与 Override

| 关 | 唯一 Sprite | Sprite 引用次数 | 复用倍数 | 唯一 Material | 同参 MonoBehaviour 组 | 同参冗余实例 | 嵌套 Prefab 根 | Prefab Override 数 | Animator Controller |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| 01_FIRSTPUSH | 18 | 124 | 6.9× | 4 | 20 | 138 | 2 | 14 | HarborSkater |
| 02_RAILSCHOOL | 22 | 326 | 14.8× | 4 | 31 | 262 | 15 | 28 | HarborSkater |
| 03_ROOFTOPSTEPS | 23 | 377 | 16.4× | 4 | 30 | 294 | 18 | 31 | HarborSkater |
| 04_MORNINGCIRCUIT | 26 | 404 | 15.5× | 3 | 32 | 275 | 16 | 29 | HarborSkater |
| 05_LOADINGDOCKS | 26 | 382 | 14.7× | 3 | 32 | 275 | 16 | 30 | HarborSkater |
| 06_CRANEYARD | 30 | 438 | 14.6× | 3 | 29 | 274 | 16 | 34 | HarborSkater |
| 07_SCAFFOLDLINE | 31 | 682 | 22.0× | 3 | 34 | 356 | 24 | 38 | HarborSkater |
| 08_SHIFTCHANGE | 31 | 598 | 19.3× | 3 | 38 | 333 | 21 | 35 | HarborSkater |
| 09_WATERFRONT | 31 | 574 | 18.5× | 3 | 35 | 432 | 32 | 47 | HarborSkater |
| 10_BREAKWATER | 35 | 736 | 21.0× | 3 | 36 | 417 | 30 | 46 | HarborSkater |
| 11_CONTAINERROOFS | 35 | 766 | 21.9× | 3 | 34 | 387 | 27 | 44 | HarborSkater |
| 12_HARBORCIRCUIT | 30 | 781 | 26.0× | 3 | 38 | 411 | 29 | 43 | HarborSkater |
| 13_AMBERLINE | 34 | 730 | 21.5× | 3 | 36 | 365 | 25 | 41 | HarborSkater |
| 14_SUNSETRELAY | 35 | 757 | 21.6× | 3 | 38 | 451 | 33 | 50 | HarborSkater |
| 15_LONGSHADOWS | 39 | 882 | 22.6× | 3 | 37 | 501 | 39 | 57 | HarborSkater |
| 16_LASTLIGHT | 45 | 1763 | 39.2× | 3 | 49 | 735 | 59 | 76 | HarborSkater |
| 17_NEONENTRY | 45 | 1730 | 38.4× | 3 | 55 | 696 | 55 | 72 | HarborSkater |
| 18_NIGHTFREIGHT | 45 | 1731 | 38.5× | 3 | 52 | 724 | 58 | 75 | HarborSkater |
| 19_SKYLINERELAY | 45 | 1753 | 39.0× | 3 | 49 | 699 | 56 | 72 | HarborSkater |
| 20_MIDNIGHTRUN | 45 | 1734 | 38.5× | 3 | 52 | 720 | 58 | 75 | HarborSkater |

> 「同参 MonoBehaviour 组/冗余实例」的计算方式：对每个 `MonoBehaviour` 用 `SerializedObject.GetIterator()` 展开全部**非 `ObjectReference`** 属性，按 `propertyPath=value` 拼接哈希，统计哈希相同的组与冗余实例数。**该口径忽略所有对象引用与 Transform 位置**，因此只表示「参数模板重复」，**不等于可删除对象**；它是「可提取共享配置 ScriptableObject」的候选集，需逐类确认（见第 12 节待验证项）。
> Prefab Override 数 = `GetObjectOverrides + GetAddedComponents + GetAddedGameObjects + GetRemovedComponents` 逐实例累加，逐关仅 14–76，**重复数据不是 Override 造成的**，而是 Prefab 内联生成的对象本身。

### 1.3 Tilemap 实测（真实格子数，`GetTilesBlock(cellBounds)`）

| 关 | Tilemap 数 | 包围盒格子数 | 非空格子 | 空格子 | 填充率 | 全空 Tilemap | 磁盘 YAML (MB) | 构建 packedSize (MB) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 01_FIRSTPUSH | 32 | 3,279 | 3,090 | 189 | 94.2% | 0 | 1.41 | 0.272 |
| 02_RAILSCHOOL | 57 | 4,835 | 4,456 | 379 | 92.2% | 0 | 2.50 | 0.531 |
| 03_ROOFTOPSTEPS | 53 | 5,917 | 5,501 | 416 | 93.0% | 0 | 2.88 | 0.565 |
| 04_MORNINGCIRCUIT | 54 | 5,664 | 5,115 | 549 | 90.3% | 0 | 2.86 | 0.587 |
| 05_LOADINGDOCKS | 57 | 5,446 | 5,032 | 414 | 92.4% | 0 | 2.78 | 0.591 |
| 06_CRANEYARD | 55 | 6,446 | 5,914 | 532 | 91.7% | 0 | 3.07 | 0.595 |
| 07_SCAFFOLDLINE | 66 | 8,414 | 8,141 | 273 | 96.8% | 0 | 4.36 | 0.971 |
| 08_SHIFTCHANGE | 57 | 4,429 | 4,267 | 162 | 96.3% | 0 | 3.11 | 0.723 |
| 09_WATERFRONT | 83 | 7,767 | 7,437 | 330 | 95.8% | 0 | 4.04 | 0.873 |
| 10_BREAKWATER | 88 | 6,834 | 6,572 | 262 | 96.2% | 0 | 4.20 | 1.003 |
| 11_CONTAINERROOFS | 79 | 6,502 | 6,150 | 352 | 94.6% | 0 | 4.10 | 0.865 |
| 12_HARBORCIRCUIT | 75 | 5,959 | 5,645 | 314 | 94.7% | 0 | 4.09 | 1.011 |
| 13_AMBERLINE | 61 | 4,753 | 4,497 | 256 | 94.6% | 0 | 3.58 | 0.827 |
| 14_SUNSETRELAY | 77 | 6,585 | 6,279 | 306 | 95.4% | 0 | 4.14 | 0.998 |
| 15_LONGSHADOWS | 93 | 9,438 | 8,901 | 537 | 94.3% | 0 | 5.19 | 1.156 |
| 16_LASTLIGHT | 161 | 15,370 | 14,247 | 1,123 | 92.7% | 0 | 9.60 | 1.992 |
| 17_NEONENTRY | 162 | 18,912 | 17,706 | 1,206 | 93.6% | 0 | 10.34 | 2.139 |
| 18_NIGHTFREIGHT | 162 | 16,179 | 15,088 | 1,091 | 93.3% | 0 | 9.75 | 1.960 |
| 19_SKYLINERELAY | 166 | 18,598 | 17,348 | 1,250 | 93.3% | 0 | 10.39 | 2.096 |
| 20_MIDNIGHTRUN | 162 | 17,708 | 16,584 | 1,124 | 93.7% | 0 | 10.11 | 2.047 |
| **合计** | **1,800** | **179,035** | **167,970** | **11,065** | **93.82%** | **0** | **102.50** | **21.802** |

> 口径提醒：`Tilemap.GetUsedTilesCount()` 返回的是**每个 Tilemap 引用的不同 Tile 资产数**，不是格子数（第 1 关 32 个 Tilemap 求和仅 149）。本报告所有「格子」以 `GetTilesBlock(m.cellBounds)` 实测为准。
> 磁盘 YAML 102.50 MB ≠ 构建 21.802 MB ≠ 压缩后首包，**严禁混用**（见 `perf-other-assets.md` 第 2 节四口径）。

---

## 2. 重复序列化数据的关键结论

| 结论 | 证据 |
| --- | --- |
| **贴图/材质/瓦片资源没有重复打包** | `Sprite` 仅 101 个 / 0.102 MB、`Material` 13 个 / 0.004 MB、`Texture2D` 78 个 / 8.788 MB，跨关为 GUID 引用，只打包一份；每关 Sprite 复用倍数 6.9×–39.2×。前几轮「美术复用」已生效。 |
| **重复的是「组件对象」，不是资源** | 每关内联 `GameObject` / `Transform` / `RectTransform` / `MonoBehaviour` / `Tilemap` / `SpriteRenderer` 等，各关一份，合计 134,349 条 `PackedAssetInfo` 归入 Other Assets。 |
| **1,800 个 Tilemap 是最大单点** | 5.970 MB（26.6%），每栋建筑 1 组 Grid+Tilemap+TilemapRenderer；后 5 关每关 161–166 组。 |
| **后 5 关是主要矛盾** | 16–20 关构建体积合计 10.234 MB（46.9%），GO 合计 18,464（45.5%），SpriteRenderer 合计 8,716（50.3%），非空格子合计 80,973（48.2%）。 |
| **Prefab 复用已部分存在** | 20 关共 629 个嵌套 Prefab 实例根；Override 仅 14–76/关。但 `ParticleSystem`(2.360 MB) / `LineRenderer`(1.071 MB) 在 BuildReport 中仍归因到 Stage Prefab，说明实例在构建中仍展开为独立对象。 |
| **没有多余的 Transform / 空 Tilemap** | `GO = Transform + RectTransform` 严格成立；`zeroTilemaps=0`；空格子仅 6.18%（包围盒内空洞），**清空格子不是有效优化方向**。 |
| **MonoBehaviour 参数模板重复** | 每关 20–55 组同参组、138–735 个冗余参数实例，可作为共享配置抽取候选，但**不能直接删除对象**（口径忽略对象引用与位置）。 |

---

## 3. 第一关 32 组 Grid / Tilemap / TilemapRenderer 成因与合并可行性

### 3.1 成因（实测 + 源码定位）

第 1 关 32 个 `Grid` 的父对象分组（Editor 侧实测）：

| 父层级 | 数量 | 生成位置 |
| --- | ---: | --- |
| `Masonry facades` | **29** | `CampaignCityArt.AddBuilding()`（`CampaignCityArt.cs:147–214`，Grid 在 **L163**、Tilemap **L165**、TilemapRenderer **L167**），由 `Build()`（L94–145）的 `while (left < right)` 循环按每栋建筑调用一次 |
| `Street line facades` | **3** | `CampaignCityArt.ExtendFacadeCoverage()`（`CampaignCityArt.cs:216–252`，**L234** 对每个 Street Line crossing 再调 `AddBuilding`） |
| **合计** | **32** | 与任务简报「第一关已有 32 组」完全吻合 |

关键源码事实：
- `AddBuilding` L164：`grid.cellSize = new Vector3(bay, Storey, 1f)`，**`bay = (right-left)/columns` 每栋建筑都不同**（L153–154）→ 这是「不能简单共用一个 Grid」的技术原因。
- L170：`Matrix4x4 scale = Matrix4x4.Scale(new Vector3(bay / window.sprite.bounds.size.x, Storey / window.sprite.bounds.size.y, 1f))`；L186 `map.SetTile(cell, tile)`；L194 `map.SetTransformMatrix(cell, cellScale)` —— **每格已写入独立变换矩阵**，为合并时的尺度烘焙提供了现成入口。
- L166 `map.color = tint`、L168 `renderer.mode = facadeMode`、L169 `renderer.sortingOrder = -3`。
- `ExtendWindowTiles()`（L254–276）在 Bake 末尾二次向下补窗格（`SetTile` + `SetTransformMatrix`），造成同一 Tilemap 被两轮写入。
- `facadeMode`（`Build()` L98）：第 2–4 关为 `TilemapRenderer.Mode.Individual`，其余为 `Chunk`；`ExtendFacadeCoverage` L229 同样按此规则。

### 3.2 「按区域 / 渲染层合并」可行性（**仅方案，本波不实施**）

**方案 A（推荐）：一关 1 个 Grid + 按渲染层分 2–4 个 Tilemap**

1. 统一 `Grid.cellSize` 为固定常量（例如 `(1,1,1)` 或项目约定的基准格），所有建筑共用一个 Grid。
2. 把原 `bay / Storey` 缩放与 `grid.transform.localPosition`（L163 的 `(left, top-0.74f)`）**烘焙进每格 `SetTransformMatrix`**：现有 L194 已逐格写矩阵，只需把矩阵改为 `Translation × Scale`，并换算格子坐标 `Vector3Int`，保证每个 tile 的世界位置、尺寸、tile 类型、tint 与现在逐格一致。
3. 按 `sortingOrder` / 前后景 / `Mode` 拆成 2–4 个 Tilemap（例如 `Masonry facades` 主层、`Street line facades` 层、`Individual` 专用层），避免把 `Chunk` 与 `Individual` 混进同一 Renderer。
4. 把 `AddBuilding` 的 `SetTile` / `SetTransformMatrix` 与 `ExtendWindowTiles` 的补格合并为**一次生成**，去掉二次写入。
5. 保留 5 种公共 Tile 资产（`Assets/StreetSkate/Art/City Rooftops/{Window bay, Brick bay, End bay, Service bay, Capped bay}.asset`）与 `map.color`；**不改建筑布局、窗格图案、tint、sortingOrder**。

**方案 B（保守）：按 `cellSize` 分桶共用 Grid** —— 把 `bay` 相同的建筑归到同一个 Grid，多个 Tilemap 挂同一 Grid。收益小于方案 A，但改动更小、风险更低；可作为 Wave 2 的先行试验。

**方案 C（不推荐 / 禁止）：运行时同步生成全部建筑** —— 硬约束明确禁止；且会把启动期构造成本推到 `callMain`，恶化 1143 ms 瞬时长帧。**本方案是编辑器 Bake 期合并，运行时仍是已序列化的静态 Tilemap 数据，不新增启动期生成逻辑。**

**收益（估算，度量口径 C = BuildReport `packedSize`）**：1,800 个 Tilemap 组件降到约 40–80 个（每关 2–4 个），Tilemap 5.970 MB → 约 0.5–1.5 MB；连带 `Grid` 0.082 MB、`TilemapRenderer` 0.309 MB、约 1,800 个 GO + 1,800 个 Transform 的对象开销与文件头。合计 Other Assets **估算 -5.0 ~ -6.5 MB**。压缩后首包（C′）按 12.95/21.802 粗比例线性外推 **估算 -2.5 ~ -3.5 MB**（非线性，仅量级参考，必须重新构建 + 真机实测）。启动耗时收益**未实测**。

**风险**：① 各建筑 `cellSize` 不同，矩阵换算错误会改变窗格尺寸/位置（改变构图）；② 第 2–4 关 `Mode.Individual` 合并后渲染批次与排序变化可能影响画质；③ `ExtendWindowTiles` 合并后补格行数必须与现状一致；④ 必须逐关截图 + `GetTilesBlock` 对比。
**需同步修改的生成器**：`CampaignCityArt.cs`（`Build` L94–145、`AddBuilding` L147–214、`ExtendFacadeCoverage` L216–252、`ExtendWindowTiles` L254–276）；核对 `CampaignTrackBaker.BakeStagePrefab`（L310–393）与 `SaveBackingMesh`（`CampaignCityArt.cs:332–344`）调用顺序不变。
**必须重新 Bake 20 关 Prefab** ✅。

---

## 4. Tilemap 无效格子 / 空 `m_Tiles` / 多余组件

| 检查项 | 结果 | 判定 |
| --- | --- | --- |
| 全空 Tilemap（`m_Tiles` 为空） | **0 / 1,800** | 无「空 Tilemap 组件」可删 |
| 包围盒内空格子 | 11,065 / 179,035 = **6.18%** | 占比小，清空格收益可忽略（估算 < 0.1 MB，口径 C） |
| 多余 Transform 组件 | `GO = Transform + RectTransform` 严格成立 | 无冗余 Transform |
| 多余 Grid / TilemapRenderer | 与 Tilemap 严格 1:1:1（各 1,800） | 无孤立组件，但**1,800 组本身就是冗余**（见第 3 节） |
| `TilemapRenderer.Mode` | 第 2–4 关 `Individual`，其余 `Chunk` | `Individual` 每格独立批次，运行时开销高；切换需美术确认（P2） |
| 二次写入 | `ExtendWindowTiles` 在 `AddBuilding` 之后再次 `SetTile` | 合并为一次生成，减少 Bake 时间与数据碎片 |

> **结论：Tilemap 的优化点不是「删空格」，而是「删组件数量」**——1,800 个 Tilemap 组件各自携带 `m_Tiles` / `m_TileAssetArray` / `m_TileSpriteArray` / `m_TileMatrixArray` / `m_TileColorArray` 等序列化结构，即使只装 100 个格子也要付出固定的组件头开销，这就是 5.970 MB 的来源。

---

## 5. 公共 Prefab：引用还是内联

### 5.1 已是「引用」的嵌套 Prefab 实例（20 关累计 629 个根）

| Prefab | 实例数 | 说明 |
| --- | ---: | --- |
| `Campaign/Hazards/Skateboard Hazard.prefab` | 173 | 由 `CampaignHazardWaves.MakeAttack()`（`CampaignHazardWaves.cs:314–377`，L321 `LoadAssetAtPath`、L323 `InstantiatePrefab`） |
| `Campaign/Hazards/Falling Object Hazard.prefab` | 131 | 同上 |
| `Campaign/Hazards/Steam Hazard.prefab` | 113 | 同上 |
| `Campaign/Hazards/Electric Arc Hazard.prefab` | 113 | 同上 |
| `Campaign/Hazards/Crane Hazard.prefab` | 59 | 同上 |
| `Campaign/Shared/Player.prefab` | 20 | 每关 1 个 |
| `Campaign/Shared/Campaign HUD.prefab` | 20 | 每关 1 个 |

预警系统（`HazardWarning` / `HazardTrigger` / `HazardBase`）作为 Hazard Prefab 与 Wave 根对象的一部分，**不单独成 Prefab**，随 Hazard 实例引用。

### 5.2 仍是「内联」的公共根层级（每关重复序列化一份）

`PrefabUtility.LoadPrefabContents` 逐关根对象名统计（×20 表示 20 关都有）：

| 根对象名 | 出现关数 | 组件（第 17 关抽样） | 状态 |
| --- | ---: | --- | --- |
| `Main Camera` | 20 | Camera / Cinemachine 等 | 内联，每关参数不同（需 Override） |
| `Global 2D Light` | 20 | Light2D | 内联 |
| `01  District backdrop` | 20 | Transform（子级含 SpriteRenderer 背景） | 内联 |
| `Player` | 20 | 嵌套 Prefab 实例根 | **已是引用** |
| `08  Campaign HUD` | 20 | 嵌套 Prefab 实例根 | **已是引用** |
| `Event System` | 20 | EventSystem / InputSystemUIInputModule | 内联 |
| `09  Run director` | 20 | `RooftopRun`（含 spawn/finish/checkpoints/tags 引用） | 内联，每关绑定不同 |
| `02  Skatepark course` | 20 | 路线根（MeshFilter/MeshRenderer + 全部玩法对象） | 内联，关卡主体 |
| `Camera framing bounds` | 19 | PolygonCollider2D | 内联 |
| `Campaign VCam` | 18 | CinemachineVirtualCamera | 内联 |
| `Rail School VCam` | 1 | CinemachineVirtualCamera | 仅第 2 关 |
| `Comic - Background` | 20 | `RectTransform + Canvas`，`activeSelf=True` | 内联，**仍启用**（漫画背景 Canvas） |
| `Background music toggle` | 20 | `RectTransform + CanvasRenderer + Image + Button + RooftopAudioToggle`，`activeSelf=True` | 内联，**仍启用**（音频开关功能，禁止改动音频功能） |

> `Comic - Background` / `Background music toggle` 属于「旧美术层级」名称，但实测 **仍激活且承载 UI / 音频开关功能**，硬约束禁止改画质与音频功能，**不建议清理**。
> 真正「已禁用且不再使用」的只有 3 个 `Sky gradient`（见第 9 节）。

---

## 6. Animation 审计（`Assets/StreetSkate/Harbor`，Editor 侧实测曲线比对）

### 6.1 逐 Clip 实测（`AnimationUtility.GetCurveBindings` / `GetEditorCurve` / `GetAnimationEvents`）

| Clip | 时长(s) | 帧率 | 曲线数 | 关键帧 | 常量曲线 | 相邻重复关键帧 | 旋转曲线 | 位置曲线 | 缩放曲线 | 其他 | 最大/最小 keys | 事件 | 整片签名 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| Backflip | 2.171 | 35.0 | 41 | 1,271 | 2 | 0 | 15 | 26 | 0 | 0 | 31/31 | 0 | `3E437FDA221F` |
| Brake | 0.220 | 30.0 | 78 | 624 | 41 | 0 | 39 | 39 | 0 | 0 | 8/8 | 0 | `54E0A3A264A6` |
| Coast | 0.880 | 30.0 | 78 | 2,184 | 48 | 0 | 39 | 39 | 0 | 0 | 28/28 | 0 | `BC6FB445734E` |
| Crouch | 0.180 | 30.0 | 78 | 546 | 48 | 0 | 39 | 39 | 0 | 0 | 7/7 | 0 | `ABD76E5FE9B3` |
| Fall | 0.480 | 30.0 | 78 | 1,248 | 41 | 0 | 39 | 39 | 0 | 0 | 16/16 | 0 | `361C71BD4B9E` |
| Frontflip | 3.040 | 25.0 | 41 | 1,271 | 2 | 0 | 15 | 26 | 0 | 0 | 31/31 | 0 | `4C60C124AA1C` |
| Grind | 0.600 | 30.0 | 78 | 1,482 | 41 | 0 | 39 | 39 | 0 | 0 | 19/19 | 0 | `79956D89088E` |
| Kickflip | 3.040 | 25.0 | 41 | 1,271 | 1 | 0 | 15 | 26 | 0 | 0 | 31/31 | 0 | `943F26B7952B` |
| Land | 0.220 | 72.0 | 41 | 697 | 3 | 0 | 15 | 26 | 0 | 0 | 17/17 | 0 | `F3AA504BB16F` |
| Ollie 360 | 3.040 | 25.0 | 41 | 1,271 | 1 | 0 | 15 | 26 | 0 | 0 | 31/31 | 0 | `EF98FF984AFF` |
| Ollie | 3.040 | 25.0 | 41 | 1,271 | 2 | 0 | 15 | 26 | 0 | 0 | 31/31 | 0 | `55D67F34DFDD` |
| Push | 0.560 | 30.0 | 78 | 1,404 | 45 | 0 | 39 | 39 | 0 | 0 | 18/18 | 0 | `0FDFBDEEB946` |

### 6.2 关键判定（**严禁仅凭文件大小判定重复**）

- 磁盘上 `Ollie.anim` / `Kickflip.anim` / `Ollie 360.anim` / `Frontflip.anim` / `Backflip.anim` 均为 599–607 KB，看起来「几乎一样」，但**按曲线实际数据逐 key 比对（time/value/inTangent/outTangent/inWeight/outWeight + binding 路径+属性+类型）后，12 个 Clip 整片签名两两不同，完全相同动画 = 0 组**。因此**不得判定为重复、不得删除**。
- **重复曲线只有 2 组**（714 条曲线实例中）：
  - `Rig/Deck.localEulerAnglesRaw.x` 被 `Frontflip` / `Ollie 360` / `Ollie` 共享（×3）
  - `Rig/Deck.localEulerAnglesRaw.y` 被 `Frontflip` / `Kickflip` / `Ollie` 共享（×3）
- **常量曲线大量存在**：78 曲线的 Clip 有 41–48 条常量曲线，集中在 `Rig/*` 的 `localEulerAnglesRaw.x/y`（值恒为 0）与 `m_LocalPosition.z`（值恒为 0）；41 曲线的 Clip 有 1–3 条。合计 275 条「常量或密集」明细中绝大多数是常量曲线。这些是 2D 滑板动画里的冗余三维分量（**收益主要在运行时 Animation 内存，不在包体**）。
- **过密采样：未发现**。每条曲线 7–31 个关键帧，帧率 25–72，长度 0.18–3.04 s，并非逐帧烘焙；`dupAdjacentKeys = 0`（无重复关键帧）；`AnimationEvent = 0`；`ObjectReferenceCurve = 0`。
- **未引用 / 无法触发动画：0 个**。`HarborSkater.controller`：1 层 / 12 个 state / 0 个 BlendTree / 2 个参数，12 个 state 分别引用上述 12 个 Clip，**全部在用**。
- **Player.prefab**：1 个 `Animator`（`HarborSkater`，`avatar=null`，`applyRootMotion=false`，`cullingMode=AlwaysAnimate`），**0 个 legacy `Animation` 组件**，无重复 Animator Controller。
- **20 关统一引用公共角色动画**：逐关统计 `Animator.runtimeAnimatorController` 全部为 `HarborSkater` ✅，无逐关内联动画副本。
- 构建中 `Animations` 仅 **0.444 MB（451 KB）**，占 `Total User Assets` 1.0%，**不是本轮主战场**。

> **硬约束结论：禁止删除任何实际使用的滑板动作；动画优化仅可做「删除值恒定且等于默认值的三维分量曲线」，且需逐条验证默认值一致、不改动 12 个动作的表现。** 该动作预计 `Animations` 由 0.444 MB 降至约 0.25–0.30 MB（**估算，口径 C**，对首包几乎无影响），主要收益在运行时内存，列为 P1。

---

## 7. 生成器审查（逐文件 + 方法 + 行号；**本波只列不改**）

### 7.1 产生「每栋建筑独立 Grid / Tilemap / TilemapRenderer」的位置

| 文件 | 方法（定义行） | 关键行 | 问题 |
| --- | --- | --- | --- |
| `CampaignCityArt.cs` | `Build()` L94 | L130–137 | `while (left < right)` 按每栋建筑循环调用 `AddBuilding` |
| `CampaignCityArt.cs` | `AddBuilding()` **L147** | **L163** `AddComponent<Grid>`、**L165** `AddComponent<Tilemap>`、**L167** `AddComponent<TilemapRenderer>`、L164 `cellSize=(bay,Storey,1)`、L186 `SetTile`、L194 `SetTransformMatrix` | **1,800 组组件 / 5.970 MB 的直接来源** |
| `CampaignCityArt.cs` | `ExtendFacadeCoverage()` **L216** | **L234** 对每个 Street Line crossing 再调 `AddBuilding` | 第 1 关额外 3 组；后段关卡显著增量 |
| `CampaignCityArt.cs` | `ExtendWindowTiles()` **L254** | L271 `SetTile`、L272 `SetTransformMatrix` | Bake 末尾二次写入同一批 Tilemap |
| `CampaignCityArt.cs` | `Build()` L94 | **L98** `facadeMode = stage 2..4 ? Individual : Chunk` | 渲染模式分叉，合并时须保留 |
| `CampaignCityArt.cs` | `ExtendFacadeCoverage()` L216 | **L229** 同样的 mode 分叉 | 同上 |

### 7.2 设置 `TextureImporterCompression.Uncompressed` 的位置（Bake 会 `SaveAndReimport` 写回 `.meta`）

| 文件 | 方法（定义行） | 行号 | 目标贴图 |
| --- | --- | --- | --- |
| `CampaignTrackBaker.cs` | `TrackMaterial()` L196 | L206（判断）/ **L213**（赋值） | `Art/Track Tiles/Skatepark Steel.png` |
| `CampaignTrackBaker.cs` | `TrackDecal()` L237 | **L255** | `Art/Track Tiles/Detail_Hazard.png` / `Detail_ArrowRight.png` |
| `CampaignTrackBaker.cs` | `RoofMaterial()` L268 | L277（判断）/ **L284**（赋值） | `Art/City Rooftops/Roof coping.png` |
| `CampaignCityArt.cs` | 构造函数 L55 | L79（判断）/ **L85**（赋值） | `Art/City Rooftops/Brick infill.png` |
| `CampaignCityArt.cs` | `LoadSprite()` L428 | **L449** | `Art/City Rooftops/*.png`（城市精灵） |
| `RooftopComicMigration.cs` | `ConfigureImage()` L627 | **L646** | 除 Home Poster / Static Background 外全部设 Uncompressed |
| `RooftopComicMigration.cs` | `ConfigureSkylineTexture()` L653 | **L664** | 天际线贴图 |

**当前实际导入设置（Editor 侧只读实测）**：

| 贴图 | 默认 `textureCompression` | WebGL 平台覆盖 | 判定 |
| --- | --- | --- | --- |
| `Skatepark Steel.png` | Uncompressed | `overridden=True, ASTC_5x5, 512` | 全局 ASTC **已生效** |
| `Roof coping.png` | Uncompressed | `overridden=True, ASTC_5x5, 1024` | 全局 ASTC **已生效** |
| `Home Poster.png` | Compressed | `ASTC_6x6, 2048` | 已生效 |
| `IceSpark.png` / `Praise Lettering.png` / `Rooftop Props.png` | Compressed / CompressedHQ | `ASTC_5x5` / `ASTC_6x6` / `ASTC_6x6` | 已生效 |
| `Detail_Hazard.png` / `Detail_ArrowRight.png` / `Brick infill.png` | **Uncompressed** | `overridden=False, AutomaticCompressed, 2048` | **需复核**：WebGL 实际格式由 Player Settings 决定，须重新构建确认；且每次 Bake 都会把默认设置写回 Uncompressed |
| `Window bay.png` / `Brick bay.png` | Compressed | `AutomaticCompressed, 2048` | 正常 |

> 结论：ASTC 平台覆盖对主要大图已生效，但生成器仍在每次 Bake 时把多张贴图的**默认**压缩设回 `Uncompressed` 并触发重导入，属于「设置回退风险 + 无谓重导入」。Wave 2 应改为「显式设置 WebGL 平台覆盖为 ASTC 后不再改默认 compression」，且**必须经美术确认画质不变**（`art-director` 协作）。本波不改。

### 7.3 产生大量内联 GO / 组件（重复序列化）的位置

| 文件 | 方法（定义行） | 关键行 | 产物 |
| --- | --- | --- | --- |
| `CampaignCityArt.cs` | `PutSprite()` L464 | L467 `AddComponent<SpriteRenderer>`、L494 `Child()` 新建 GO | 每栋建筑装饰、屋檐、设备、日月 |
| `CampaignCityArt.cs` | `Child()` L492 | L494 | 所有层级 GO 的统一创建口（可加批量合并） |
| `CampaignTrackBaker.cs` | `CreateTags()` L455 | **L464** 每个金标 1 GO + 1 SpriteRenderer、L474 `Marker()` | 20 关合计 3,018 个金标（`Docs/audit` 历史统计）→ 大量 GO/Transform/SpriteRenderer |
| `CampaignTrackBaker.cs` | `Marker()` L474 | L476 | 起点/终点/检查点容器 |
| `CampaignTrackBaker.cs` | `BakeStagePrefab()` L310 | L324 路线根、L354 `MeshFilter`、L355 `MeshRenderer`、L364 `CreateTags` | 关卡主体 |
| `CampaignRouteArt.cs` | `Place()` L40 / `CreateChild()` L49 | L44 / L51 | 每个分岔路标 1 GO + 1 SpriteRenderer |
| `CampaignHazardWaves.cs` | `Bind()` L89 / `MakeWave()` **L267** / `MakeAttack()` **L314** / `AddArt()` **L386** | L94 / L271 / L321–323 `InstantiatePrefab` / L388 | 每波 1 GO；每个机关 1 Prefab 实例；Cable/Crane/Steam 额外 2–3 个装饰 SpriteRenderer |
| `CampaignStreetLineSections.cs` | `BakeArt()` **L169** / `CreateAnchor()` L301 / `CreateMarker()` L344 | L195 `SaveMesh(… Street Line)`、L198 `MeshFilter`、L305 `SpriteRenderer`、L309 `RooftopStreetLineCrossing` | 每关 1 个 Street Line Mesh + 若干锚点 GO |
| `CampaignTrackCourse.cs` | `SteelLoop()` L609 / `AddWallTrack()` L719 / `LoopEdge()` L737 / `MovingPlatform()` L803 / `FitArtwork()` L835 / `RailSchoolSprite()` L862 / `Decal()` L903 / `Child()` L981 | L650 / L724 / L739 / L822 / L837 / L869 / L905 / L983 | 玩法机关 + 每个机关的独立美术 GO + SpriteRenderer |
| `CampaignTrackCourse.*.cs` 分部（`Early/Advanced/Mechanics/Kinetic/Counterweight/StreetLine/Routes/Chaos/FinalDistrict`） | 各 `AddComponent<Rooftop*>` | `Early.cs:130`、`Mechanics.cs:75/80/103/127/164/242/250/270/286/298/354/369`、`Kinetic.cs:141/149`、`Counterweight.cs:46`、`Advanced.cs:859` | 每关内联 `MonoBehaviour` 12,855 个 |
| `CampaignStampBridges.cs` | `AddToCourse()` 附近 / `AddArt()` | L42 / L48 / L73 / L85 / L130 | 仅第 2 关，影响小 |
| `RooftopComicMigration.cs` | `ConfigureBackdrop()` **L301** / `AddStreetFlash()` L449 | L322 `Canvas`、L336 `Sky` Image、L350 `City skyline`、L455/457 | 每关内联 `Comic - Background` Canvas 层级（20×，见第 5 节） |

### 7.4 可改为公共模块 / 共享资产的入口

| 目标 | 建议抽取位置 | 说明 |
| --- | --- | --- |
| 统一 Grid/Tilemap 构建器 | 新增 `CampaignCityArt.BuildFacadeTilemaps()`，替换 `AddBuilding` L163–194 与 `ExtendWindowTiles` L254–276 | 一处实现、两处调用，避免二次写入 |
| 统一装饰创建器 | `CampaignCityArt.Child()` L492 / `PutSprite()` L464 与 `CampaignRouteArt.CreateChild()` L49 / `CampaignHazardWaves.AddArt()` L386 / `CampaignTrackBaker.Marker()` L474 抽公共 `Editor` 工具 | 支持「批量合并到共享 Mesh / 公共 Prefab 实例」而不改各自调用参数 |
| 公共根层级 Prefab | 由 `CampaignStageAssets.Open()` L20 / `Save()` L27 统一挂载共享根 Prefab | `Main Camera` / `Global 2D Light` / `Event System` / `09 Run director` / `01 District backdrop` / `Comic - Background` / `Background music toggle` |
| 金标 / 路标 / 机关装饰公共 Prefab | `CampaignTrackBaker.CreateTags()` L455、`CampaignRouteArt.Place()` L40、`CampaignHazardWaves.AddArt()` L386、`CampaignTrackCourse.FitArtwork()/Decal()` | 由「每实例一个 GO+SpriteRenderer」改为 Prefab 实例 + 最小 Override |
| 贴图导入设置统一 | `CampaignTrackBaker` L196/237/268、`CampaignCityArt` L55/428、`RooftopComicMigration` L627/653 | 统一走一个 `EnsureWebGLAstc()` 工具，避免各生成器各自写 Uncompressed |

---

## 8. 赛道 Mesh 审计（`Assets/StreetSkate/Campaign/Track Geometry`，63 个 Mesh 资产）

| 类别 | 文件数 | 顶点数合计 | 三角形数合计 | 磁盘 YAML | 构建 `Meshes` 分类 |
| --- | ---: | ---: | ---: | ---: | --- |
| Track(main)（`NN_*.asset`） | 20 | 257,509 | 320,128 | ≈ 11.2 MB | 9.298 MB（含下列全部） |
| Masonry（`NN_* Masonry.asset`） | 20 | 153,334 | 149,734 | ≈ 6.5 MB | 同上 |
| Street Line（`NN_* Street Line.asset`） | 20 | 9,048 | 5,426 | ≈ 0.54 MB | 同上 |
| Sky（`01/02/03_* Sky.asset`） | 3 | 150 | 144 | 0.016 MB | 同上 |
| **合计** | **63** | **420,041** | **475,432** | **18.74 MB** | **9.298 MB** |

- **顶点属性（实测 `Mesh.GetVertexAttributes()`）**：60 个 Mesh 为 `Position:Float32x3 + Color:UNorm8x4 + TexCoord0:Float32x2`，3 个 Sky 为 `Position + Color`（无 UV）。**没有 Normal / Tangent / UV1 / UV2 / Color32 之外的冗余属性**，`CampaignRenderMesh.CompactTrack()`（`CampaignRenderMesh.cs:17–87`）的顶点合并与 `DisableRuntimeReads()`（L89–97）已完成，**本轮不建议重复优化顶点属性**。
- **引用关系（逐关 `MeshFilter.sharedMesh` 实测）**：**63 个 Mesh 资产全部被引用，未引用资产 = 0**。因此不能按「孤儿 Mesh」批量删除。
- **Masonry / Street Line / Sky 是否有无用几何**：Masonry 由 `CampaignCityArt.SaveBackingMesh()`（L332–344）与 `ExtendFacadeCoverage` L238–250 生成并挂到 `Walls fitted to the roof contours`；Street Line 由 `CampaignStreetLineSections.BakeArt()` L169–207 生成并挂到 `Street line crossings`；二者都挂 `MeshRenderer`（`enabled=True`），**均在使用**。Sky 仅前 3 关生成，且 `MeshRenderer.enabled=False`（见下）。
- **可共享网格**：20 份 Masonry / Street Line Mesh 的几何由各关路线轮廓决定，**内容不同，不能共享**；仅 `Sky` 的 3 份几何完全一致（各 50 顶点 / 48 三角形），可合并为 1 份（收益极小，估算 < 0.01 MB，口径 C）。
- **已禁用且不再使用的旧背景 Mesh（确认依赖后建议清理）**：
  | 关 | GO | 状态 | 持有 Mesh |
  | --- | --- | --- | --- |
  | 01_FIRSTPUSH | `Sky gradient` | `MeshRenderer.enabled=False`、`activeSelf=True` | `01_FIRSTPUSH Sky` |
  | 02_RAILSCHOOL | `Sky gradient` | 同上 | `02_RAILSCHOOL Sky` |
  | 03_ROOFTOPSTEPS | `Sky gradient` | 同上 | `03_ROOFTOPSTEPS Sky` |
  生成位置：`CampaignNativeArtwork.AddSkyGradient()`（`CampaignNativeArtwork.cs:43–95`，L87 建 GO、L89 存 Mesh、L90 加 Renderer），由 `CampaignCityArt.LayoutBackdrop()` L362–368 在 `nativeArtwork = stage < 3` 时调用。Bake 备份列表 `CampaignTrackBaker.cs:164` 也含 `Sky.asset`。**已确认依赖链，可清理**（P2，需重新 Bake 01–03 关或整体 20 关）。
- **旧美术层级**：`CampaignTrackBaker.IsOldRouteRoot()`（L416–420）在 Bake 时删除 `02  Roof Tilemap` / `03  Rails and ramps` / `04  Route props` / `05  Gold tags` / `06  Route markers`；实测 20 关根层级**未命中这些名字**，说明旧路线层级已清理干净。`Comic - Background` / `Background music toggle` 虽名称含「Background」，但实测 `activeSelf=True` 且承载 UI / 音频开关功能，**不建议清理**（硬约束：不改画质、不改音频功能）。
- 口径提醒：`Docs/audit/per-stage-table.md` 的历史「Mesh 顶点 合计 106,218」是**离线审计脚本的另一口径**（很可能是路线逻辑顶点或某个子集），与本节 BuildReport 的 420,041 顶点不一致；**未核对该口径前不得用于包体估算**。

---

## 9. Resources 强引用与自动打包资源清单

### 9.1 强引用链（Other Assets 全进首包的根因）

```
RooftopCampaign.asset → level.SceneName
  → RooftopStageLoader.cs:40  Resources.LoadAsync<RooftopStageDefinition>("Campaign Stages/" + SceneName)
  → Assets/StreetSkate/Resources/Campaign Stages/NN_*.asset  ×20  （Resources 下资源无条件自动打包）
  → RooftopStageDefinition.cs:10  [SerializeField] GameObject stagePrefab
  → Assets/StreetSkate/Campaign/Stages/NN_*.prefab  ×20  → 21.802 MB 进 resources.assets（首包）
```

`Docs/TapTap-Stage-Distribution.md` 已记录 `Use Remote Stages`（把 19 个定义移出 `Resources` + AssetBundle 按需加载）的设计；`CampaignStageDistribution.cs`、`RooftopStageDistribution.cs`、`RooftopStageBundles`、`RooftopStageLoader.LoadRemote()` 属于该链路。**本波硬约束禁止配置 CDN、禁止开 WASM 分包、禁止改远程模式、保持本地资源模式，因此本节只做记录，不列为可执行变更项。** 若主理人后续放宽约束，这是唯一能把约 19 关序列化数据移出首包的方案（**估算，未构建实测**）。

### 9.2 `Resources` 目录自动打包清单（Editor 侧实测 36 个资源文件；磁盘合计 2.05 MB，构建约 0.688 MB）

| 类别 | 路径 | 数量 | 运行时加载点 |
| --- | --- | ---: | --- |
| 关卡定义 | `Assets/StreetSkate/Resources/Campaign Stages/*.asset`（`RooftopStageDefinition`） | 20 | `RooftopStageLoader.cs:40` |
| 目录配置 | `Assets/StreetSkate/Resources/Skate Workshop.asset`（`RooftopWorkshopCatalog`） | 1 | `RooftopWorkshopCatalog.cs:83` |
| 贴花/粒子 | `Assets/StreetSkate/Resources/Highlight Voice/Praise Lettering.png` | 1 | `RooftopHud.cs:162` `Resources.LoadAll` |
| 贴花/粒子 | `Assets/StreetSkate/Resources/Rooftop District/{IceSpark, Rooftop Props, Rooftop Supports, Street Line Anchor}.png` | 4 | `RooftopSurfaceFeedback.cs:37`、`RooftopRun.cs:720`、`CampaignStreetLineSections.cs:15/98`（Editor）、`CampaignTrackCourse.Routes.cs:585`（Editor） |
| UI 贴花 | `Assets/StreetSkate/Resources/Urban Comic/{Cut Plate, Star, Motion Shard, Control Jump, Control Left, Control Manual, Control Right, Hazard Stripe}.png` | 8 | `RooftopComicUi.cs:27/59`、`RooftopSurfaceFeedback.cs:38`、`RooftopHoldButton.cs:73` |
| 材质 | `Assets/StreetSkate/Resources/Urban Comic/Warning Stripe.mat` | 1 | `Hazards/HazardWarning.cs:48` |
| 第三方配置 | `Assets/Resources/DOTweenSettings.asset` | 1 | DOTween 自动加载 |

> `Resources` 下资源**无论是否被引用都会打包**。上述条目经运行时 `Resources.Load*` / `LoadAll` 与 Editor `AssetDatabase` 双向核对，**均有使用点**，不建议删除。唯一可优化的是「20 个关卡定义对 20 关 Prefab 的强引用」，但受硬约束限制本波不动。

---

## 10. 建议变更清单（P0 / P1 / P2）

**通用约束（每一项都适用）**：不改变美术构图、建筑布局、画质、机关位置、玩家可通行路线、物理手感、预警机制、碰撞判定、广告/音频/存档功能；不把全部建筑改成启动时同步生成；保持本地资源模式；所有涉及关卡生成的改动**必须同步修改生成器**并**重新 Bake 20 关 Prefab**；所有收益均为**估算**，未构建、未真机实测。

### P0-1　合并 1,800 组 Grid / Tilemap / TilemapRenderer（最高收益）

| 项 | 内容 |
| --- | --- |
| 目标文件 | `Assets/StreetSkate/Editor/CampaignCityArt.cs`（`Build` L94–145、`AddBuilding` L147–214、`ExtendFacadeCoverage` L216–252、`ExtendWindowTiles` L254–276）；核对 `CampaignTrackBaker.cs` `BakeStagePrefab` L310–393 |
| 具体改法 | 一关 1 个统一 `Grid.cellSize`，按渲染层分 2–4 个 Tilemap；把原 `bay/Storey` 缩放与 Grid 偏移烘焙进每格 `SetTransformMatrix`；合并 `AddBuilding` 与 `ExtendWindowTiles` 为一次生成；保留 tile 类型、tint、`sortingOrder=-3` 与 `Mode` 分叉（第 2–4 关 `Individual` 单独一层） |
| 预期收益（估算） | 口径 C（BuildReport `packedSize`）：Other Assets **-5.0 ~ -6.5 MB**（Tilemap 5.970 → 0.5–1.5 MB，另含 Grid 0.082 / TilemapRenderer 0.309 / ~1,800 GO+Transform / 文件头）。口径 C′ 压缩后首包：按 12.95/21.802 线性粗外推 **-2.5 ~ -3.5 MB**（非线性，仅量级，需构建实测）。启动耗时收益**未实测** |
| 风险 | 各建筑 `cellSize` 不同，矩阵换算错误会改变窗格构图；`Individual`/`Chunk` 混用影响排序；补格行数必须一致 |
| 需同步修改的生成器 | `CampaignCityArt.cs`（4 个方法）；`CampaignTrackBaker.cs` 仅核对调用顺序 |
| 回归验证 | 逐关截图对比窗格位置/数量/色调；`GetTilesBlock(cellBounds)` 逐关非空格子数与填充率不变；Tilemap/Grid/TilemapRenderer 组件数；重新构建比对 BuildReport Other Assets；真机最长单帧与启动耗时 |
| **重新 Bake 20 关** | **✅ 必须** |

### P0-2　装饰 SpriteRenderer / 金标 / 机关美术的公共 Prefab 化或批量合并

| 项 | 内容 |
| --- | --- |
| 目标文件 | `CampaignTrackBaker.cs` `CreateTags()` L455–472、`Marker()` L474；`CampaignRouteArt.cs` `Place()` L40、`CreateChild()` L49；`CampaignHazardWaves.cs` `AddArt()` L386–397、`MakeAttack()` L314–377；`CampaignTrackCourse.cs` `FitArtwork()` L835、`RailSchoolSprite()` L862、`Decal()` L903、`Child()` L981；`CampaignCityArt.cs` `PutSprite()` L464、`Child()` L492；`CampaignStreetLineSections.cs` `CreateAnchor()` L301 |
| 具体改法 | 把「每个装饰/金标/终端/吊臂一个 GO + 一个 SpriteRenderer」改为：① 同类装饰抽公共 Prefab 实例（保留位置/缩放 Override）；或 ② 编辑器 Bake 期把同层静态装饰合并进共享 Mesh / 少量 SpriteRenderer。统一走一个 `Editor` 装饰工具，避免各生成器各写一份创建逻辑。**不改变任何 sprite、位置、缩放、sortingOrder、颜色** |
| 预期收益（估算） | 口径 C：17,329 个 SpriteRenderer（3.239 MB）与对应 GO/Transform 若减少 40–60%，估算 **-1.0 ~ -2.0 MB**；文件头同步下降。C′ 粗估 -0.6 ~ -1.2 MB（需实测） |
| 风险 | 合并 Mesh 会改变渲染批次与排序，可能影响画质；机关美术与预警/碰撞无关但需确认不牵连机关位置；Public Prefab 化会新增 Override，需核对 Override 数不反噬 |
| 需同步修改的生成器 | 上表全部文件（分批改，逐个 Bake 验证） |
| 回归验证 | 逐关截图、SpriteRenderer 数量与 sprite 引用次数、机关位置与预警时序、`HazardFairnessAudit` 静态扫描、真机最长单帧 |
| **重新 Bake 20 关** | **✅ 必须** |

### P0-3（流程项）　Wave 2 放行前的回归基线固化

| 项 | 内容 |
| --- | --- |
| 目标文件 | `Docs/audit/`（新增基线快照，不改任何工程资源） |
| 具体改法 | 固化本次实测数据：BuildReport 分类、20 关组件表、Tilemap 填充率、动画曲线签名、Mesh 属性、公共 Prefab 实例数；Wave 2 每次 Bake 后重跑 `PerfAssetAudit` 只读审计并对比 |
| 预期收益 | 无可量化包体收益；用于防止优化破坏玩法/画质，且让收益可度量 |
| 风险 | 无 |
| 需同步修改的生成器 | 无 |
| 回归验证 | 审计输出与基线逐项 diff |
| **重新 Bake 20 关** | ❌ 不需要 |

### P1-1　公共根层级抽取共享 Prefab

| 项 | 内容 |
| --- | --- |
| 目标文件 | `CampaignStageAssets.cs` `Open()` L20 / `Save()` L27；20 关 Prefab 根层级（`Main Camera`、`Global 2D Light`、`Event System`、`09  Run director`、`01  District backdrop`、`Comic - Background`、`Background music toggle`、`Camera framing bounds`、`Campaign VCam`） |
| 具体改法 | 把结构相同、仅参数不同的根对象抽成共享 Prefab 实例 + 最小 Override；保留每关相机参数、`RooftopRun` 的 spawn/finish/checkpoints/tags 绑定、音频开关功能 |
| 预期收益（估算） | 口径 C：约 **-0.3 ~ -0.6 MB**（20 关 × 若干公共 GO/Transform/RectTransform/CanvasRenderer/MonoBehaviour）。收益小、风险中 |
| 风险 | `RooftopRun` 引用绑定每关不同，抽 Prefab 后 Override 可能反而增大；`Comic - Background`/音频开关属功能对象，禁止改动功能 |
| 需同步修改的生成器 | `CampaignTrackBaker.BakeStagePrefab` L310–393（挂载顺序）、`CampaignStageAssets.cs` |
| 回归验证 | 逐关相机取景、HUD、音频开关、检查点/金标绑定；Override 数对比；构建大小 |
| **重新 Bake 20 关** | **✅ 必须**（若实施） |

### P1-2　ParticleSystem / LineRenderer 重复配置核查与合并（先验证再改）

| 项 | 内容 |
| --- | --- |
| 目标文件 | `CampaignHazardWaves.cs` `MakeAttack()` L314–377 / `MakeWave()` L267–301；5 类 Hazard Prefab；`CampaignTrackCourse.*.cs` 机关分部 |
| 具体改法 | **先做第 12 节待验证项 2**：定位 339 个 ParticleSystem（2.360 MB）与 2,528 个 LineRenderer（1.071 MB）的逐 GO 归属；若确认为同一配置的多次实例展开，改为共享配置资产 / 合并同类渲染器，**不改动机关位置、预警时间、碰撞体** |
| 预期收益（估算） | 口径 C：**-0.5 ~ -1.5 MB**（高度依赖归属结果，未验证前不可承诺） |
| 风险 | 高：粒子/线渲染常承担预警可视化，改动可能破坏预警机制（硬约束禁止）；必须先逐项验证 |
| 需同步修改的生成器 | `CampaignHazardWaves.cs`、相关 `CampaignTrackCourse.*.cs`、Hazard Prefab |
| 回归验证 | 预警时序与可见性、`HazardFairnessAudit`、真机截图 |
| **重新 Bake 20 关** | **✅ 必须**（若实施） |

### P1-3　删除值恒定的三维分量曲线（动画）

| 项 | 内容 |
| --- | --- |
| 目标文件 | `Assets/StreetSkate/Harbor/*.anim`（12 个）；`HarborSkater.controller` 不动；`Player.prefab` 不动 |
| 具体改法 | 仅删除「所有关键帧值恒定且等于该属性默认值」的曲线（主要为 `Rig/*` 的 `localEulerAnglesRaw.x/y` 与 `m_LocalPosition.z`）；**逐条核对默认值**；保留 12 个 Clip、12 个 state、全部动作表现；**禁止仅凭文件大小判定重复、禁止删除任何滑板动作** |
| 预期收益（估算） | 口径 C：`Animations` 0.444 MB → 约 0.25–0.30 MB（**-0.15 MB**，对首包几乎无影响）；主要收益在运行时 Animation 内存（未实测） |
| 风险 | 若默认值与常量值不一致，会改变角色姿态；必须逐 clip 回归 |
| 需同步修改的生成器 | 无（.anim 为美术资产，需 `art-director` 确认） |
| 回归验证 | 12 个动作逐帧截图、`AnimationUtility` 曲线签名复核、`HarborSkater.controller` 12 个 state 全部仍可触发 |
| **重新 Bake 20 关** | ❌ 不需要 |

### P1-4　生成器 `Uncompressed` 回退整改

| 项 | 内容 |
| --- | --- |
| 目标文件 | `CampaignTrackBaker.cs` L196/213/255/277/284、`CampaignCityArt.cs` L79/85/449、`RooftopComicMigration.cs` L646/664 |
| 具体改法 | 抽统一 `EnsureWebGLAstc()` 工具，改为「显式设置 WebGL 平台覆盖为 ASTC」而不再把默认 `textureCompression` 设为 `Uncompressed`；消除每次 Bake 的无谓 `SaveAndReimport` 与设置回退 |
| 预期收益（估算） | 口径 C：对已覆盖 ASTC 的贴图 **0 MB**；对 `Detail_Hazard` / `Detail_ArrowRight` / `Brick infill` 等未覆盖贴图，若确认当前实际格式非 ASTC，可能有 **-0.1 ~ -0.5 MB**（**需重新构建确认实际格式，未验证前不承诺**）。另可减少 Bake 重导入时间 |
| 风险 | 改变默认压缩可能影响画质；必须 `art-director` 确认；硬约束禁止改变游戏画质 |
| 需同步修改的生成器 | 上表 3 个文件的 7 处 |
| 回归验证 | 逐贴图导入设置、真机画质截图、BuildReport Textures 分类 |
| **重新 Bake 20 关** | ❌ 不需要（但下次 Bake 会应用新设置） |

### P1-5　后 5 关（16–20）优先验证

| 项 | 内容 |
| --- | --- |
| 目标文件 | 16–20 关 Prefab + 对应生成器（同 P0-1 / P0-2） |
| 具体改法 | Wave 2 先在 `16_LASTLIGHT` 单关用 `BakeStage(16)` 做合并试验，确认构图与构建大小后再推 20 关 |
| 预期收益（估算） | 口径 C：后 5 关合计 10.234 MB，占 46.9%；单关验证可把风险降到最低，收益按 P0-1 比例折算 |
| 风险 | 低（可控灰度） |
| 需同步修改的生成器 | 同 P0-1 |
| 回归验证 | 单关截图 + 单关构建大小 + 真机 |
| **重新 Bake 20 关** | 试验阶段仅 1 关；推广阶段 ✅ |

### P2-1　清理已禁用的 Sky gradient 与 3 个 Sky.asset

| 项 | 内容 |
| --- | --- |
| 目标文件 | `Assets/StreetSkate/Editor/CampaignNativeArtwork.cs` `AddSkyGradient()` L43–95；`CampaignCityArt.cs` `LayoutBackdrop()` L346–411（L362–368）；`CampaignTrackBaker.cs` L164（Sky 备份项）；01–03 关 Prefab；3 个 `Track Geometry/* Sky.asset` |
| 具体改法 | 已确认 `MeshRenderer.enabled=False` 且依赖链仅上述 3 处；删除 3 个 `Sky gradient` GO、3 个 Sky Mesh 资产，并让生成器不再生成（或从 `nativeArtwork` 分支移除） |
| 预期收益（估算） | 口径 C：**< 0.02 MB**（3 个 Mesh 共 150 顶点 + 3 GO/Transform/MeshFilter/MeshRenderer），收益极小 |
| 风险 | 低；但需确认前 3 关天空渐变确由 `01  District backdrop` 的 SpriteRenderer 承担（实测 `nativeArtwork` 分支会 `sky.enabled=false`，即已不用 Sky gradient） |
| 需同步修改的生成器 | 上表 3 个文件 |
| 回归验证 | 01–03 关天空渐变截图、构建中 `Meshes` 分类、无 missing mesh 报错 |
| **重新 Bake 20 关** | ✅ 至少 01–03 关（建议整体 20 关保持一致） |

### P2-2　第 2–4 关 `TilemapRenderer.Mode.Individual` → `Chunk`

| 项 | 内容 |
| --- | --- |
| 目标文件 | `CampaignCityArt.cs` `Build()` L98、`ExtendFacadeCoverage()` L229 |
| 具体改法 | 在 P0-1 合并完成后，把 `stage>=2 && stage<=4` 的 `Individual` 改为 `Chunk`，减少每格独立渲染批次 |
| 预期收益（估算） | 主要改善运行时渲染开销（**未实测**），对包体口径 C 影响 ≈ 0 |
| 风险 | 中：可能改变渲染排序/画质，需 `art-director` 确认 + 真机截图 |
| 需同步修改的生成器 | `CampaignCityArt.cs` |
| 回归验证 | 02–04 关截图、真机最长单帧 |
| **重新 Bake 20 关** | ✅ |

### P2-3　MonoBehaviour 参数模板抽取共享配置

| 项 | 内容 |
| --- | --- |
| 目标文件 | `CampaignTrackCourse.*.cs` 各 `AddComponent<Rooftop*>` 处（`Early.cs:130`、`Mechanics.cs:75/80/103/127/164/250/286/354/369`、`Kinetic.cs:149`、`Counterweight.cs:46`、`Advanced.cs:859` 等） |
| 具体改法 | 把逐关同参组（每关 20–55 组、138–735 冗余参数实例）抽成共享 `ScriptableObject` 默认配置，实例只保留差异字段。**必须先完成第 12 节待验证项 8**（当前哈希忽略 `ObjectReference`，不能直接判定可删） |
| 预期收益（估算） | 口径 C：**-0.2 ~ -0.6 MB**（`MonoBehaviour` 1.967 MB 的一部分），收益小、风险中 |
| 风险 | 机关参数与玩法/物理手感直接相关（硬约束禁止改动），逐类验证成本高 |
| 需同步修改的生成器 | 上表全部分部 + 运行时 `Rooftop*` 脚本（**需主理人批准是否允许改运行时代码**） |
| 回归验证 | 机关行为、物理手感、`HazardFairnessAudit`、真机 |
| **重新 Bake 20 关** | ✅ |

### P2-4　URP Debug UI Prefab / `PerfectDOSVGA437.ttf` 排查

| 项 | 内容 |
| --- | --- |
| 目标文件 | `Packages/com.unity.render-pipelines.core/Runtime/Debugging/Prefabs/**`（只读，属包资源） |
| 具体改法 | 确认 URP Debug UI 控件与字体（0.078 MB）是否被 Release 构建需要；若由 URP 调试功能自动引入，评估通过 shader/功能剥离移除（**需引擎侧确认，不改包文件**） |
| 预期收益（估算） | 口径 C：**≤ 0.18 MB**（字体 0.078 + Debug Prefabs ≈ 0.10） |
| 风险 | 低，但依赖 URP 版本行为，超出本波知识范围，标记知识缺口 |
| 需同步修改的生成器 | 无 |
| 回归验证 | 构建报告 Font/Other Assets 分类、URP Debug 面板功能 |
| **重新 Bake 20 关** | ❌ |

### P2-5　`EdgeCollider2D` 点数抽稀（**谨慎，硬约束边界**）

| 项 | 内容 |
| --- | --- |
| 目标文件 | `CampaignTrackCourse.cs` / `CampaignStreetLineSections.cs` 中生成 `EdgeCollider2D.points` 的位置 |
| 具体改法 | 仅在「不改变任何碰撞轮廓与可通行路线」前提下做共线点抽稀；1,790 个 `EdgeCollider2D` / 0.797 MB |
| 预期收益（估算） | 口径 C：**-0.1 ~ -0.3 MB**（需先统计点数分布，未实测） |
| 风险 | **高**：硬约束禁止改变碰撞判定与玩家实际可通行路线；任何抽稀都可能改变物理轮廓，**建议本轮不实施** |
| 需同步修改的生成器 | `CampaignTrackCourse.cs`、`CampaignStreetLineSections.cs` |
| 回归验证 | 逐关碰撞轮廓逐点对比、物理手感、`HazardFairnessAudit`、真机 |
| **重新 Bake 20 关** | ✅（若实施） |

### 变更清单总览

| 优先级 | 编号 | 估算收益（口径 C） | 是否需重新 Bake 20 关 | 风险 |
| --- | --- | ---: | --- | --- |
| P0 | P0-1 Tilemap 合并 | **-5.0 ~ -6.5 MB** | ✅ | 中 |
| P0 | P0-2 装饰公共 Prefab 化 / 合并 | -1.0 ~ -2.0 MB | ✅ | 中 |
| P0 | P0-3 回归基线固化 | 0（流程） | ❌ | 无 |
| P1 | P1-1 公共根层级共享 Prefab | -0.3 ~ -0.6 MB | ✅ | 中 |
| P1 | P1-2 Particle/LineRenderer 合并 | -0.5 ~ -1.5 MB（待验证） | ✅ | 高 |
| P1 | P1-3 常量动画曲线清理 | -0.15 MB | ❌ | 低 |
| P1 | P1-4 `Uncompressed` 回退整改 | 0 ~ -0.5 MB（待验证） | ❌ | 中 |
| P1 | P1-5 后 5 关优先灰度 | 按 P0-1 折算 | 试验 1 关 | 低 |
| P2 | P2-1 禁用 Sky 清理 | < 0.02 MB | ✅ | 低 |
| P2 | P2-2 Individual → Chunk | ≈ 0（运行时收益） | ✅ | 中 |
| P2 | P2-3 参数模板抽 SO | -0.2 ~ -0.6 MB | ✅ | 中 |
| P2 | P2-4 URP Debug UI 排查 | ≤ 0.18 MB | ❌ | 低 |
| P2 | P2-5 EdgeCollider 抽稀 | -0.1 ~ -0.3 MB | ✅ | **高（不建议）** |

> **所有数字均为估算，未构建、未真机实测；禁止把估算当作优化结果上报。** P0 两项合计估算 -6.0 ~ -8.5 MB（口径 C），若成立，`Total User Assets 46.0 MB` 可降到约 37.5–40 MB，但压缩后首包与启动耗时的实际变化必须重新构建 + 真机测量。

---

## 11. 越界但需主理人知悉的根因项（本波**不实施**）

| 项 | 说明 | 约束 |
| --- | --- | --- |
| `Use Remote Stages` / AssetBundle 按需加载 | `Docs/TapTap-Stage-Distribution.md` 记录：可把 19 个 `RooftopStageDefinition` 移出 `Resources`，仅保留第 1 关本地，其余走版本化 HTTPS Bundle。这是把约 19 关 Prefab（估算约 20 MB，口径 C）移出首包的**唯一彻底方案**，收益远大于任何序列化压缩 | 硬约束禁止配置 CDN / 开 WASM 分包 / 改 `CampaignStageDistribution.cs` 远程模式 / 改变本地资源模式 |
| WASM 5.26 MB / 5.47 s 下载 | 属第二大启动瓶颈，但本波禁止 WASM 分包 | 同上 |
| 运行时长帧 1143 ms | 需真机 Profiler 归因（可能是首帧反序列化 136k 对象），本波未采集 | 需 Wave 2 真机 |

---

## 12. 需要 Editor 侧进一步验证的查询项（Handoff）

1. **20 关公共根层级逐字段差异**：对 `Main Camera` / `Global 2D Light` / `Event System` / `09  Run director` / `01  District backdrop` / `Comic - Background` / `Background music toggle` 做 `SerializedObject` 逐属性 diff，判定哪些能安全抽共享 Prefab（P1-1 前置）。
2. **ParticleSystem 2.360 MB / LineRenderer 1.071 MB 的逐 GO 归属**：是否全部来自 5 类 Hazard Prefab 实例展开，是否存在同配置可合并项（P1-2 前置）。
3. **SpriteRenderer 17,329 个按父层级分组**：定位可合并的装饰簇与金标簇，给出精确可减数量（P0-2 前置）。
4. **5 张默认 `Uncompressed` 且 WebGL 未覆盖贴图的实际构建格式**：需重新构建或读取导入缓存确认；并验证 `Bake` 写回 `.meta` 的行为链（P1-4 前置）。
5. **`TilemapRenderer.Mode.Individual`（02–04 关）切 `Chunk` 的画质/排序影响**：需 `art-director` 确认 + 真机截图（P2-2 前置）。
6. **合并 Tilemap 后统一 `Grid.cellSize` 的矩阵换算**：Bake 后逐关截图 + `GetTilesBlock` 逐格对比（P0-1 回归）。
7. **运行时内存与 1143 ms 瞬时长帧归因**：需 Wave 2 真机 Profiler（本波未采集）。
8. **MonoBehaviour 同参组的逐类明细**：当前哈希忽略 `ObjectReference`，需按脚本类型分组并重算含引用类型的签名，确认哪些可抽 `ScriptableObject`（P2-3 前置）。
9. **MCP / 引擎版本差异**：任务简报写 MCP for Unity 3.4.12，项目文档写 IvanMurzak Unity MCP 1.15.0 + 服务器 9.6.4；本波 HTTP 直连功能正常，但版本口径需主理人确认是否补引擎参考文档。

---

## 13. 附录：本波执行合规声明

- ✅ 未进 PlayMode、未调用 `BuildPipeline`、未构建、未导出 WebGL、未上传 TapTap、未提交 Git。
- ✅ 未配置 CDN、未开 WASM 分包、未改 `CampaignStageDistribution.cs`、保持本地资源模式。
- ✅ 未修改任何现有资源、导入设置、Prefab、生成器或运行时代码；唯一新增产物为本报告、`perf-other-assets.md` 与（可选）只读 Editor 审计脚本 `Assets/StreetSkate/Editor/PerfAssetAudit.cs`。
- ✅ 未改变任何美术构图、布局、画质、机关位置、通行路线、物理手感、预警机制、碰撞判定、广告/音频/存档功能。
- ✅ 所有涉及关卡生成的优化均列出「需同步修改的生成器 + 具体改法 + 行号」，本波**未实际修改生成器**。
- ✅ 明确区分四口径（磁盘 YAML / Prefab YAML / BuildReport / 运行时内存），未把 Git 大小当包体。
- ✅ 动画重复判定基于 `AnimationUtility` 曲线实测，未凭文件大小；12 个滑板动作全部在用，未建议删除。
- ✅ 所有未构建/未真机数据标注「估算」并注明度量口径，未编造优化结果。
