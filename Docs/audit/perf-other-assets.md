# 《禁忌力学》Other Assets 构成审计（Wave 1 · 只读）

- 任务：T1「资源复用与启动性能专项优化」主审计，Wave 1
- 工程：`E:/PrivateFile/UnityProject/Street_Skate`，Unity 2022.3.62f3c1 / URP / WebGL（TapTap 小游戏） / **本地资源模式**
- 基线：Git HEAD `4176642`，工作区干净
- 分析对象：`Library/LastBuild.buildreport`（13.86 MB，`buildStartedAt 2026-12-03 06:45:10`，`result=Succeeded`，`platform=WebGL`）、`C:/Users/Test/AppData/Local/Unity/Editor/Editor.log`、磁盘文件、Unity Editor 侧只读查询（MCP `execute_code`）
- 本波约束：**未构建、未进 PlayMode、未导出、未上传、未提交 Git、未修改任何现有资源/导入设置/Prefab/生成器/运行时代码**。所有「收益」均为**估算**，未构建与真机实测。

---

## 1. 结论摘要

1. **Other Assets 22.4 MB 不是纹理、不是动画、不是字体，而是 20 关 Prefab 的「内联序列化对象」。**
   最新 BuildReport 精确聚合为 **22.427 MB / 134,349 条 PackedAssetInfo**，其中 **20 关 Stage Prefab 合计 21.802 MB，占 Other Assets 的 97.2%**、占 `Total User Assets 46.0 MB` 的 47.4%。
2. **最大单项是 Tilemap：5.970 MB / 1,800 个组件（26.6%）**，其次 SpriteRenderer 3.239 MB / 17,329 个、ParticleSystem 2.360 MB / 339 个、Transform 2.248 MB、GameObject 2.229 MB、MonoBehaviour 1.967 MB。
3. **根因链**：`Assets/StreetSkate/Resources/Campaign Stages/*.asset`（20 个 `RooftopStageDefinition`）位于 `Resources` 下且含 `[SerializeField] GameObject stagePrefab`（`RooftopStageDefinition.cs:10`），运行时由 `RooftopStageLoader.cs:40` 用 `Resources.LoadAsync` 加载 → 20 关 Prefab 全部被强引用打进 `resources.assets`（首包）。即使玩家只玩第 1 关，另外 19 关的序列化数据也在首包内。
4. **纹理优化已完成且不可重复计入**：Textures 从 42.3 MB → 8.8 MB；目前 `Skatepark Steel.png`、`Roof coping.png` 的 WebGL 平台覆盖已是 `ASTC_5x5`，`Home Poster.png` 为 `ASTC_6x6`。Meshes 9.298 MB 也已完成顶点精简与 Read/Write 关闭（`CampaignRenderMesh.CompactTrack` / `DisableRuntimeReads`）。**本轮主战场唯一就是 22.427 MB 的 Other Assets。**
5. 动画不是矛盾点：Animations 仅 0.444 MB（1.0%），12 个滑板动作全部被 `HarborSkater.controller` 引用，**禁止删除任何动作**。
6. 后 5 关（16–20）单关 Prefab 构建体积 1.96–2.14 MB，合计 **10.23 MB**，占 20 关 Prefab 的 46.9%，是合并优化的首要对象。

---

## 2. 口径定义（四口径，**严禁混用**）

| # | 口径 | 定义 | 本轮数值 | 来源 |
| --- | --- | --- | --- | --- |
| A | 原始磁盘 / Git 文件大小 | `os.path.getsize` 的 `.prefab` / `.asset` / `.anim` YAML 文本字节 | 20 关 Prefab YAML **102.50 MB**；Track Geometry 63 个 Mesh `.asset` **18.74 MB**；Harbor 21 个文件 **5.32 MB** | 离线 `os.path.getsize` |
| B | Unity 序列化大小（Prefab YAML） | 即 A 中的 Prefab YAML，含大量字段名、缩进、GUID/fileID 文本冗余 | 同上 **102.50 MB**（单关 1.41–10.39 MB） | 离线 `os.path.getsize` |
| C | 构建资源大小（BuildReport `packedSize`） | Unity 二进制序列化后进入 `.assets` 的对象大小，按 `PackedAssetInfo` 聚合 | 20 关 Prefab **21.802 MB**；Other Assets **22.427 MB**；Meshes **9.298 MB**；Textures **8.788 MB**；`Total User Assets` **46.0 MB**；`Complete build size` **49.0 MB**（`summary.totalSize=51,374,951 B`） | `Library/LastBuild.buildreport` + Editor.log |
| C′ | 平台压缩后首资源包 | TapTap 转换工具压缩后的首包 | **12.95 MB**（game.zip 18.8 MB；WASM 5.26 MB） | 平台测试（主理人提供） |
| D | 运行时内存 | 运行时反序列化后托管/ native 占用 | **未实测**（本波未采集，需真机 Profiler） | — |

> **不要把 Git 大小当包体大小**：A/B 是文本 YAML（102.50 MB），C 是二进制序列化（21.802 MB），C′ 是压缩后（12.95 MB 首包），三者相差约 4.7× / 1.7×。压缩率随内容变化，**不能线性外推**，任何「减小 X MB YAML ⇒ 减小 Y MB 首包」的结论都只能作为量级参考，必须重新构建 + 真机测量。

---

## 3. BuildReport 全景（实测）

### 3.1 六个 PackedAssets 文件

| 文件 | 对象条目数 | `packedSize` 合计 | `overhead` |
| --- | ---: | ---: | ---: |
| `globalgamemanagers.assets` | 1,762 | 4,211,845 B (4.02 MB) | 45,339 B |
| `resources.assets` | **133,617** | **37,627,644 B (35.88 MB)** | **3,593,148 B (3.43 MB)** |
| `sharedassets0.assets` | 891 | 1,484,398 B (1.42 MB) | 24,658 B |
| `sharedassets1.assets` | 1 | 25 B | 192 B |
| `resources.resource` | 1 | 9,690 B | 0 |
| `sharedassets0.resource` | 14 | 1,250,968 B (1.19 MB) | 0 |
| **合计** | **136,286** | **44,584,570 B (42.52 MB)** | **3,663,337 B (3.49 MB)** |

`overhead` 合计 ≈ 3.49 MB，与 Editor.log 的 `File headers 3.5 mb / 7.6%` 吻合。**减少对象条目数可同时降低 `packedSize` 与文件头开销**——这是合并 Tilemap / 合并装饰 GO 的额外收益来源（估算，未实测）。

### 3.2 分类核对：Editor 侧聚合 vs Editor.log（完全一致）

对 136,286 条 `PackedAssetInfo` 按 `type` 归类后，与官方分类逐项吻合，说明归因口径可靠：

| 分类 | 本轮聚合 | Editor.log（最新一份） | 条目数 |
| --- | ---: | ---: | ---: |
| Textures | 8.788 MB | 8.8 mb / 19.1% | 78 |
| Meshes | 9.298 MB | 9.3 mb / 20.2% | 63 |
| Animations | 0.444 MB | 451.0 kb / 1.0% | 13 |
| Sounds | 1.204 MB | 1.2 mb / 2.6% | 30 |
| Shaders | 0.155 MB | 158.3 kb / 0.3% | 17 |
| **Other Assets** | **22.427 MB** | **22.4 mb / 48.7%** | **134,349** |
| Levels | — | 0.0 kb | — |
| Scripts | 0.203 MB | 208.1 kb / 0.4% | 1,736 |
| File headers | 3.49 MB（overhead） | 3.5 mb / 7.6% | — |
| **Total User Assets** | — | **46.0 mb** | — |

### 3.3 Editor.log 的四份快照复核（任务简报写「三份」，实际为**四份**）

| 行号 | Textures | Meshes | Animations | Sounds | Other Assets | Total User Assets | Complete build size |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 3724 | 42.3 mb (58.2%) | 0.0 kb | 0.0 kb | — | 26.8 mb (36.9%) | 72.6 mb | — |
| 13545 | 12.2 mb (22.7%) | 10.6 mb | 451.0 kb | — | 22.4 mb (41.9%) | 53.5 mb | — |
| 23660 | 9.7 mb (20.7%) | 9.3 mb | 451.0 kb | 1.2 mb | 22.4 mb (47.8%) | 46.9 mb | 49.3 mb |
| **37523（最新）** | **8.8 mb (19.1%)** | **9.3 mb** | **451.0 kb** | **1.2 mb** | **22.4 mb (48.7%)** | **46.0 mb** | **49.0 mb** |

> **Other Assets 四份快照始终为 22.4 MB（首份 26.8 MB 之后一直未动）**，纹理下降后其占比从 36.9% 被动升到 48.7%。这证明前几轮优化（ASTC、删冗余资源、删 Loopster、Mesh 精简）**完全没有触及 Other Assets**，本轮是首次针对该分类。
> 注意：第一份快照 Meshes/Animations 为 0.0 kb，是当时尚未生成 Track Geometry / 动画资产的历史状态，口径与后续不同，不用于跨轮比较。

---

## 4. Other Assets 22.427 MB 的具体构成

### 4.1 按 Unity 类型（实测 `PackedAssetInfo.type` 聚合）

| 类型 | 大小 | 条目数 | 占 Other Assets | 性质 |
| --- | ---: | ---: | ---: | --- |
| `UnityEngine.Tilemaps.Tilemap` | **5.970 MB** | 1,800 | 26.6% | 20 关 Prefab 内联，每栋建筑 1 个 |
| `UnityEngine.SpriteRenderer` | 3.239 MB | 17,329 | 14.4% | 20 关 Prefab 内联（装饰/金标/机关美术） |
| `UnityEngine.ParticleSystem` | 2.360 MB | 339 | 10.5% | 归因到 17 个 Stage Prefab（机关 Prefab 实例展开） |
| `UnityEngine.Transform` | 2.248 MB | 29,371 | 10.0% | 每个 GO 恰好 1 个，**无冗余 Transform 组件** |
| `UnityEngine.GameObject` | 2.229 MB | 40,542 | 9.9% | 20 关 Prefab 内联 |
| `UnityEngine.MonoBehaviour` | 1.967 MB | 12,855 | 8.8% | 玩法脚本序列化参数 |
| `UnityEngine.RectTransform` | 1.271 MB | 11,171 | 5.7% | HUD / Comic 背景 UI 层级 |
| `UnityEngine.LineRenderer` | 1.071 MB | 2,528 | 4.8% | 归因到 19 个 Stage Prefab |
| `UnityEngine.EdgeCollider2D` | 0.797 MB | 1,790 | 3.6% | 可通行路线轮廓（**禁止改动碰撞判定**） |
| `UnityEngine.Tilemaps.TilemapRenderer` | 0.309 MB | 1,800 | 1.4% | 与 Tilemap 1:1 |
| `UnityEngine.Font` | 0.302 MB | 2 | 1.3% | `NotoSansSC-UI.ttf` 0.224 MB + URP `PerfectDOSVGA437.ttf` 0.078 MB |
| `UnityEngine.BoxCollider2D` | 0.156 MB | 1,165 | 0.7% | 机关触发/碰撞（禁止改动） |
| `UnityEngine.CanvasRenderer` | 0.114 MB | 9,175 | 0.5% | HUD / Comic 背景 UI |
| `UnityEngine.Sprite` | 0.102 MB | 101 | 0.5% | **GUID 引用，跨关共享，只打包一份** |
| `UnityEngine.ParticleSystemRenderer` | 0.096 MB | 339 | 0.4% | 与 ParticleSystem 1:1 |
| `UnityEngine.Grid` | 0.082 MB | 1,800 | 0.4% | 与 Tilemap 1:1 |
| `Canvas` / `CanvasGroup` / `PlatformEffector2D` / `MeshRenderer` / `Rigidbody2D` / `Material` / `Camera` / 其他 | ≈ 0.14 MB | — | 0.6% | — |
| **合计** | **22.427 MB** | **134,349** | **100%** | — |

### 4.2 按资源路径（实测 `sourceAssetPath` 聚合）

| 资源 / 目录 | 构建大小 | 说明 |
| --- | ---: | --- |
| `Assets/StreetSkate/Campaign/Stages/*.prefab`（20 个） | **21.802 MB** | Other Assets 的 97.2%；逐关见下表 |
| `Assets/StreetSkate/Art/NotoSansSC-UI.ttf` | 0.224 MB | UI 字体（Other Assets 分类） |
| `Packages/.../Debug/Prefabs/Fonts/PerfectDOSVGA437.ttf` | 0.078 MB | URP 调试字体 |
| `Assets/StreetSkate/Campaign/Shared/Campaign HUD.prefab` | 0.076 MB | 已是嵌套 Prefab 引用（20×） |
| `Packages/com.unity.render-pipelines.core/.../Debug/Prefabs/**` | ≈ 0.10 MB | URP Debug UI 控件 Prefab |
| 其余（Art 下少量 Sprite/Material、Resources 资源等） | ≈ 0.15 MB | — |

#### 20 关 Stage Prefab 的构建体积（C 口径，实测）

| 关 | 构建大小 | 关 | 构建大小 |
| --- | ---: | --- | ---: |
| 01_FIRSTPUSH | 0.272 MB | 11_CONTAINERROOFS | 0.865 MB |
| 02_RAILSCHOOL | 0.531 MB | 12_HARBORCIRCUIT | 1.011 MB |
| 03_ROOFTOPSTEPS | 0.565 MB | 13_AMBERLINE | 0.827 MB |
| 04_MORNINGCIRCUIT | 0.587 MB | 14_SUNSETRELAY | 0.998 MB |
| 05_LOADINGDOCKS | 0.591 MB | 15_LONGSHADOWS | 1.156 MB |
| 06_CRANEYARD | 0.595 MB | **16_LASTLIGHT** | **1.992 MB** |
| 07_SCAFFOLDLINE | 0.971 MB | **17_NEONENTRY** | **2.139 MB** |
| 08_SHIFTCHANGE | 0.723 MB | **18_NIGHTFREIGHT** | **1.960 MB** |
| 09_WATERFRONT | 0.873 MB | **19_SKYLINERELAY** | **2.096 MB** |
| 10_BREAKWATER | 1.003 MB | **20_MIDNIGHTRUN** | **2.047 MB** |
| | | **合计** | **21.802 MB** |

后 5 关合计 10.234 MB（46.9%）；前 5 关合计 2.546 MB（11.7%）。**关卡越靠后，建筑/窗格 Tilemap 越多，序列化体积近似线性增长**（详见 `perf-prefab-duplication.md`）。

### 4.3 按引用关系分类（决定「能不能靠复用减小」）

| 关系 | 资源类型 | 是否跨关重复打包 | 结论 |
| --- | --- | --- | --- |
| **GUID 引用（共享资产）** | `Texture2D`(8.788 MB/78)、`Sprite`(0.102 MB/101)、`Mesh`(9.298 MB/63)、`Material`(0.004 MB/13)、`Tile`(5 个 `.asset`)、`AnimationClip`(0.440 MB/12)、`AudioClip`(1.204 MB/15)、`Font` | **否，只打包一次** | 前几轮美术复用已生效；这些**不是** Other Assets 的矛盾点 |
| **Stage Prefab 内联序列化** | `GameObject` / `Transform` / `RectTransform` / `MonoBehaviour` / `Tilemap` / `TilemapRenderer` / `Grid` / `SpriteRenderer` / `EdgeCollider2D` / `LineRenderer` / `ParticleSystem` 等 | **是，每关一份** | 这是 21.802 MB 的全部来源，也是本轮唯一可优化对象 |
| **嵌套 Prefab 实例（引用 + Override）** | `Player.prefab`(20×)、`Campaign HUD.prefab`(20×)、5 类 Hazard Prefab(589×) | 实例在构建中仍展开为独立对象（ParticleSystem / LineRenderer 归因到 Stage Prefab），但 Override 数很小（逐关 14–76） | 已部分复用；进一步收益需验证实例展开成本 |

> 关键判断：`Sprite` 只有 101 个、`Material` 只有 13 个 —— **贴图/材质/瓦片资源本身没有重复打包**。重复的是「承载这些引用的组件对象」。因此优化方向必须是**减少内联组件与 GameObject 数量**，而不是再删贴图。

---

## 5. 根因链：为什么 20 关 Prefab 全在首包

```
RooftopCampaign.asset（20 关元数据）
        │ level.SceneName
        ▼
RooftopStageLoader.cs:40  Resources.LoadAsync<RooftopStageDefinition>("Campaign Stages/" + SceneName)
        ▼
Assets/StreetSkate/Resources/Campaign Stages/*.asset  ×20   ← Resources 目录下的资源无条件自动打包
        │ [SerializeField] GameObject stagePrefab（RooftopStageDefinition.cs:10）
        ▼
Assets/StreetSkate/Campaign/Stages/*.prefab  ×20            ← 21.802 MB 全部进 resources.assets（首包）
        ▼
12.95 MB 压缩后首资源包 / 首资源下载 8.83 s / 启动 14.18 s（达标线 8.5 s）
```

`Docs/TapTap-Stage-Distribution.md` 已记录 `Use Remote Stages`（把 19 个定义移出 `Resources` + AssetBundle 按需加载）的设计，但**本波硬约束明确禁止配置 CDN / 开 WASM 分包 / 改动 `CampaignStageDistribution.cs` 远程模式 / 改变本地资源模式**。因此本报告不把远程分包列为可执行变更项，仅作为根因说明与「需主理人决策的越界项」记录：若后续放宽约束，这是唯一能把约 19 关序列化数据移出首包的方案，收益远大于本波任何压缩手段（**估算，未构建实测**）。

在本波约束内，唯一可执行路径是：**让每个 Stage Prefab 自己变小**（合并组件、抽取共享结构），且必须同步修改生成器并重新 Bake 20 关。

---

## 6. 四口径对照表（汇总）

| 对象 | A/B 磁盘 YAML | C 构建 packedSize | C′ 压缩后 | D 运行时内存 |
| --- | ---: | ---: | ---: | ---: |
| 20 关 Stage Prefab | **102.50 MB** | **21.802 MB** | 未单独测量（含在 12.95 MB 首包内） | 未实测 |
| Track Geometry 63 个 Mesh | 18.74 MB | 9.298 MB（Meshes 分类） | 同上 | 未实测 |
| Harbor 12 个 `.anim` + 9 个 `.asset` + controller | 5.32 MB | 0.444 MB（Animations）+ 少量 Sprite | 同上 | 未实测 |
| Other Assets 分类 | — | **22.427 MB** | — | 未实测 |
| `Total User Assets` | — | 46.0 MB | — | — |
| `Complete build size` | — | 49.0 MB | game.zip 18.8 MB | — |
| 压缩后首资源包 | — | — | **12.95 MB** | — |
| WASM | — | — | 5.26 MB | — |

平台启动数据（主理人提供，实测）：平均启动 **14.18 s** = 首资源下载 8.83 s + WASM 下载 5.47 s + callMain 1.49 s；OPPO PCEM00 最长单帧 **1143 ms**；异常率 0%；性能问题数 1。
**本波未构建、未真机实测，因此不给出「优化后启动 X 秒」的任何结论。**

---

## 7. 数据可信度与知识缺口

| 项 | 状态 |
| --- | --- |
| BuildReport / Editor.log 分类数字 | **实测**（只读解析 + Editor 侧 `PackedAssetInfo` 聚合，两者互相校验一致） |
| 20 关 Prefab 组件数、Tilemap 填充率、动画曲线、Mesh 属性 | **实测**（Unity Editor 内 `execute_code` 只读查询，未进 PlayMode、未构建） |
| 磁盘文件大小 | **实测**（`os.path.getsize`） |
| 平台启动 / 下载 / 帧率 | **实测**（主理人提供，非本波采集） |
| 所有优化收益 | **估算**，注明度量口径，未构建、未真机 |
| 运行时内存 / 瞬时长帧归因 | **未采集**，需 Wave 2 真机 Profiler |
| MCP 版本 | 任务简报写 MCP for Unity **3.4.12**；项目 `Docs/Unity-MCP-Offline.md` 写 **IvanMurzak Unity MCP 1.15.0 + 本地服务器 9.6.4**。二者不一致，但本波 HTTP 直连 `http://127.0.0.1:8080/mcp` 握手成功、`tools/list` 返回 49 个工具、`execute_code` 均正常，**不影响本波数据**；版本差异标记为知识缺口 |
| Editor.log 快照数 | 任务简报写 3 份，实际 **4 份**（见 3.3） |
| `Tilemap.GetUsedTilesCount()` 语义 | 实测其返回值**不是格子数**（第 1 关 32 个 Tilemap 求和仅 149，而 `GetTilesBlock(cellBounds)` 实测 3,090 个非空格子）；报告中的格子统计一律以 `GetTilesBlock` 为准 |
| 贴图实际构建格式 | 只读查到导入设置（见 `perf-prefab-duplication.md` 生成器章节），**实际打进包的格式需重新构建确认**；本波未构建 |

---

## 8. 需要 Editor 侧进一步验证的查询项（交给主理人排期）

1. 20 关之间公共根层级（`Main Camera` / `Global 2D Light` / `Event System` / `09  Run director` / `01  District backdrop` / `Comic - Background` / `Background music toggle`）的逐字段序列化差异，判定哪些能安全抽成共享 Prefab 而不破坏每关的相机/路线绑定。
2. `ParticleSystem` 2.360 MB / `LineRenderer` 1.071 MB 的逐 GO 归属：是否全部来自 5 类 Hazard Prefab 实例展开，以及是否存在可合并的重复配置。
3. `SpriteRenderer` 17,329 个按父层级分组，定位可合并的装饰簇（金标、Cable terminal、Crane boom、Route sign 等）。
4. 5 张默认 `Uncompressed` 且 WebGL 未覆盖的贴图在构建中的真实格式；确认 `Bake` 反复写回 `textureCompression=Uncompressed` 是否影响 ASTC 覆盖。
5. `TilemapRenderer.Mode.Individual`（第 2–4 关）切 `Chunk` 后的画质/排序影响（需美术确认 + 真机截图）。
6. 合并 Tilemap 后统一 `Grid.cellSize` 的矩阵换算能否保持逐格视觉一致（需 Bake 后逐关截图回归）。
7. 启动后瞬时长帧（OPPO PCEM00 1143 ms）与 callMain 1.49 s 的运行时归因，需 Wave 2 真机 Profiler。

> 变更清单（P0/P1/P2）、20 关逐关统计、Animation 曲线实测、生成器逐文件审查、赛道 Mesh 与 Resources 强引用清单，见 **`Docs/audit/perf-prefab-duplication.md`**。
