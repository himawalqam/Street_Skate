# 《禁忌力学》Wave 1 · 建筑与美术复用规格（只读）

| 项 | 内容 |
|---|---|
| 工程 | `E:/PrivateFile/UnityProject/Street_Skate`（Unity 2022.3.62f3c1 / URP / TapTap Unity WebGL 小游戏，本地资源模式） |
| 基线 | HEAD `4176642`，工作区干净；本波为 **Wave 1 只读**，未修改任何 Prefab / 生成器 / 运行时代码 / 材质 / 图集 |
| 审计人 | 林绘澄（art-director），Task T2 |
| 目标 | 在**不改变现有美术构图、建筑布局、游戏画质、机关位置、玩家可通行路线**的前提下，削减序列化体积与重复组件数据 |
| 手段 | 离线解析 28 个 `.prefab`、63 个 `Track Geometry/*.asset`、8 个 `Harbor/*.asset` 的 YAML、`.meta` guid、`Editor.log` Build Report、C# 生成器源码 |
| 硬约束 | ① 不进 PlayMode / 不构建 / 不导出 / 不上传 / 不提交 Git；② 不配置 CDN、不开 WASM 分包、保持本地资源模式；③ **不得把全部建筑改成启动时同步生成**；④ 无 Unity MCP Editor 权限，需 Editor 确认项见 §10 |

> 配套报告：`Docs/audit/perf-textures-atlas.md`（纹理压缩 / DXT5 溯源）。两份报告共同构成 Wave 1 交付。

---

## 0. 体积口径（与纹理报告一致）

| 口径 | 定义 | 本波实测值 |
|---|---|---|
| ① 原始文件大小 | 磁盘 `.prefab` / `.asset` YAML 文本字节数 | 28 个 prefab 合计 **106,091.8 KB**；`Track Geometry/` 63 个 `.asset` 合计 **19,193.1 KB**；`Harbor/` 8 个 `.asset` 合计 **1,121.5 KB** |
| ② Unity 序列化大小（YAML 文本，按 `--- !u!` 分块统计） | 组件块文本字节 | **108,098,871 B = 103.1 MiB**（28 个 prefab 全部组件块） |
| ③ 构建资源大小 | Build Report「Used Assets ... uncompressed size」 | `Other Assets 22.4 mb`（第 2/3/4 份构建**均为 22.4 mb，从未下降**）、`Meshes 9.3 mb`、`File headers 3.5 mb`、`Total User Assets 46.0 mb`、`Complete build size 49.0 mb` |
| ④ 运行时内存 | — | 本轮**无**真机内存采样 |

> **②→③ 换算**：21 个 Stages prefab 的口径②约 107.5 MB YAML，对应口径③约 22 mb，数量级约 **4.6–4.8 : 1**。该系数是**粗略估算**，仅用于把 YAML 收益换算成构建资源量级；凡下文写「口径③估算」处均为**未构建实测的推算**，不得当作已达成结果。

---

## 1. 现状量化（全部为实测）

### 1.1 为什么「Other Assets 22.4 mb」三轮优化纹丝不动

Build Report 四份快照：`Textures 42.3 → 12.2 → 9.7 → 8.8 mb`，而 `Other Assets 26.8 → 22.4 → 22.4 → 22.4 mb`。前几轮优化全部作用在纹理 / Mesh 顶点 / 音频，**从未触碰 Prefab 与 ScriptableObject 的序列化数据**。第 4 份明细里 `Other Assets` 的主要构成就是 **21 个 Stages prefab + 63 个 Track Geometry Mesh `.asset`**：

| 资源 | 口径③ | 备注 |
|---|---|---|
| `Campaign/Stages/17_NEONENTRY.prefab` / `19_SKYLINERELAY.prefab` | 各 2.1 mb | 最大两个 |
| `20_MIDNIGHTRUN` / `16_LASTLIGHT` / `18_NIGHTFREIGHT` | 各 2.0 mb | — |
| `15_LONGSHADOWS` | 1.2 mb | — |
| `12_HARBORCIRCUIT` / `10_BREAKWATER` | 各 1.0 mb | — |
| 其余 14 个 Stages prefab | 0.28–1.02 mb | — |
| `Track Geometry/19_SKYLINERELAY.asset` 等 | 0.1–0.66 mb | 归入 `Meshes 9.3 mb` |

### 1.2 按 Unity 组件类的序列化体积（口径②，28 个 prefab 全量，实测）

| classID | 组件 | 块数 | 字节 | 占比 | 备注 |
|---|---|---|---|---|---|
| 1839735485 | **Tilemap** | **1800** | **48,562,342** | **44.9%** | 单项最大，平均每块 ≈ 27.0 KB |
| 212 | SpriteRenderer | 15630 | 22,007,642 | 20.4% | 平均每块 ≈ 1.41 KB |
| 4 | Transform | 24458 | 12,964,697 | 12.0% | 平均每块 ≈ 530 B |
| 1 | GameObject | 24168 | 10,609,265 | 9.8% | 平均每块 ≈ 439 B |
| 68 | EdgeCollider2D | 1790 | 4,484,333 | 4.1% | **碰撞，安全边界内不得动** |
| 1001 | PrefabInstance | 629 | 2,361,764 | 2.2% | 工程**已在使用** Prefab 变体机制 |
| 483693784 | TilemapRenderer | 1800 | 2,343,140 | 2.2% | 平均每块 ≈ 1.30 KB |
| 114 | MonoBehaviour | 2300 | 1,995,498 | 1.8% | 机关 / 触发逻辑，**不得删** |
| 61 | BoxCollider2D | 864 | 950,099 | 0.9% | **碰撞，不得动** |
| 156049354 | Grid | 1800 | 607,353 | 0.6% | 平均每块 ≈ 337 B |
| 198 / 251 / 224 / 50 / 23 / 222 / 120 / 20 / 60 / 33 / 223 / 199 / 81 / 58 / 225 | ParticleSystem / Effector / RectTransform / Rigidbody2D / MeshRenderer / CanvasRenderer / LineRenderer / Camera / PolygonCollider2D / MeshFilter / Canvas / ParticleSystemRenderer / AudioListener / CircleCollider2D / Animator 等 | — | 合计 ≈ 1,213,000 | ≈1.1% | — |
| **合计** | | | **108,098,871** | **100%** | 103.1 MiB |
| **Grid + Tilemap + TilemapRenderer** | **1800 组（1:1:1）** | **5400** | **51,512,835** | **47.7%** | **49.1 MiB** |

> **关键结论**：近一半 Prefab 序列化体积来自「每栋建筑一组 Grid / Tilemap / TilemapRenderer」。这三项块数严格 1:1:1（各 1800），说明是**按建筑逐个创建**的，而非按区域 / 渲染层组织。

### 1.3 Grid 组数按关卡分布（实测）

| 关卡 | Grid 组数 | 关卡 | Grid 组数 | 关卡 | Grid 组数 | 关卡 | Grid 组数 |
|---|---|---|---|---|---|---|---|
| 01_FIRSTPUSH | 32 | 06_CRANEYARD | 55 | 11_CONTAINERROOFS | 79 | 16_LASTLIGHT | 161 |
| 02_RAILSCHOOL | 57 | 07_SCAFFOLDLINE | 66 | 12_HARBORCIRCUIT | 75 | 17_NEONENTRY | 162 |
| 03_ROOFTOPSTEPS | 53 | 08_SHIFTCHANGE | 57 | 13_AMBERLINE | 61 | 18_NIGHTFREIGHT | 162 |
| 04_MORNINGCIRCUIT | 54 | 09_WATERFRONT | 83 | 14_SUNSETRELAY | 77 | 19_SKYLINERELAY | 166 |
| 05_LOADINGDOCKS | 57 | 10_BREAKWATER | 88 | 15_LONGSHADOWS | 93 | 20_MIDNIGHTRUN | 162 |
| | | | | | | **合计** | **1800** |

后期关卡（16–20）单关 161–166 组，与 2.0–2.1 mb 的口径③体积直接对应。

### 1.4 Sprite 引用分布（实测：按 guid 与引用关系，非按文件名）

`m_Sprite` 引用 **15320 次，仅 50 个不同 guid**：

| 引用次数 | 资源 | 用途 | 备注 |
|---|---|---|---|
| **8501** | `Assets/StreetSkate/Art/GoldTag.png` | 重复装饰 | 占全部引用 **55.5%**；该纹理**无 WebGL 平台条目**、RGBA32 未压缩（见纹理报告 §3.5） |
| **3115** | `Assets/StreetSkate/Art/Track Tiles/Detail_ArrowRight.png` | 加速箭头 decal | 20.3% |
| 682 | `Track Tiles/Detail_Hazard.png` | 危险 decal | — |
| 490 | `Rail Variants/Rail Cap.png` | 栏杆端帽 | — |
| 310 | `Rooftop Mechanics.png` | 机关 | — |
| 230 ×3 | `City Rooftops/Service bay.png` / `Brick bay.png` / `Capped bay.png` | 建筑立面 | — |
| 226 | `Urban Physics Chaos/Cable terminal.png` | 装饰 | — |
| 203 | `Resources/Rooftop District/Rooftop Props.png` | 道具图集 | — |
| 133 | `Rail Variants/Platform Panel.png` | 平台面板 | — |
| 113 | `Urban Physics Chaos/Steam manifold.png` | 装饰 | — |

> **美术复用事实**：15320 个 SpriteRenderer 只画 50 种图，其中 2 种占 75.8%。这是「高度重复装饰布局」可用轻量化数据存储的**直接依据**，也是本波最大机会点。

### 1.5 其它资产现状

| 类别 | 数量 | 口径① | 说明 |
|---|---|---|---|
| `Campaign/Stages/*.prefab` | 20 | — | 关卡主体，21 项进包（含 1 个共享 HUD 等） |
| `Campaign/Track Geometry/*.asset` | **63** 个 `Mesh:` | 19,193.1 KB | 每关 `<Stage>.asset` + `<Stage> Masonry.asset` + `<Stage> Street Line.asset` 三件套；**顶点精简已完成**（团队既有成果），本波不再动 |
| `Harbor/*.asset` | 8 个内嵌 `Texture2D:` / `Sprite:` | 1,121.5 KB | 角色部件，RGBA32 + `m_IsReadable: 1`，不经过导入管线（纹理报告 §2.3g） |
| `Campaign/Proportional Art/*.asset` | 4 个 `Sprite:` | 18.9 KB | Tile 用 Sprite |
| `*.anim` / `.controller` | 8 个 anim + 1 controller | ≈3.1 MB | `Animations 451.0 kb` 口径③ |
| 完全相同资产（MD5） | `.prefab` / `.asset` / `.mat` / `.anim` / `.png` **各 0 组** | — | **不存在可直接删除的整文件重复**；机会全在「序列化结构重复」与「同类资产近似」 |

### 1.6 工程已有的数据驱动雏形（重要：复用不是从零开始）

| 位置 | 已有机制 | 可复用为 |
|---|---|---|
| `CampaignCityArt.cs` | `Districts = {Terrace, Terrace, Terrace, Sundown, Night}`；`SkyTints[]` / `SkylineTints[]` / `LightTints[]` / `WallTint` / `MasonryTint`；`PlantRooms[]` | **公共模块 + 颜色 tint** 的现成范式 |
| `RooftopComicMigration.cs` | `Districts[5]` / `Backgrounds[3]` / `ModuleNames[6]` / `Colors[][]` 配色表 | 配色表驱动、模块表驱动 |
| `CampaignNativeArtwork.cs:43 AddSkyGradient` | 用 `Mesh` + 顶点色生成天空渐变，不做逐 Sprite GameObject | **静态装饰合并到共享 Mesh 的现成技术路径** |
| `CampaignRenderMesh.cs:92-95` | `m_IsReadable = false` | Mesh 序列化优化范例 |
| PrefabInstance (classID 1001) | 629 个已存在 | 共享 Prefab 变体机制已在用 |

---

## 2. 公共模块划分

按「视觉语义 + 引用频次 + 是否参与碰撞/机关」划分，每组给出可共享载体与变体维度。**所有变体只允许通过 color / scale / sorting 微调，不允许改变 sprite 像素内容与世界构图**。

| 模块组 | 成员资源（路径） | 共享载体 | 允许的变体维度 | 禁止变更 |
|---|---|---|---|---|
| **M1 建筑立面（Comic）** | `Urban Comic/` 的 `Wide bay / Double bay / Dock grille / Blank bay / Capped bay / End bay`（6）+ `Terrace/Foundry/Harbor/Sundown/Night Mark`（5） | 单一 `Facade Comics` 图集 + 11 个 Sprite 引用；`Facade *.asset`(6 个 Tile) | 颜色 tint（复用 `Colors[][]`）、X 缩放、sortingOrder | 图集 UV、padding、sprite 边界 |
| **M2 建筑立面（City Rooftops）** | `City Rooftops/` 的 `Brick/Capped/End/Service/Window bay`（5）+ 对应 5 个 Tile `.asset` | 共享 Tile 资产 + 颜色 tint（`WallTint` / `MasonryTint`） | 颜色、尺寸、Tilemap 坐标 | 与 M1 **不要合并**：两组 bay 内容不同（MD5 不同、进包 9.9 kb vs 0.5 kb），合并会改变画质 |
| **M3 屋顶 / 墙体 / 天空** | `Brick infill.png`（平铺遮罩）、`Roof coping.png`、`Long roof puddle.png`、`Roof ice patch.png`、`Sun disc.png`、`* sky.png` / `* skyline.png` | 共享材质 `Masonry.mat` / `Roof coping.mat`；天空用 `AddSkyGradient` 式 Mesh + 顶点色 | `SkyTints` / `SkylineTints` / `LightTints` | `Brick infill` 的 Repeat / linear / 无 alpha 设置 |
| **M4 轨道 / 栏杆 / 机关** | `Track Tiles/`（`Skatepark Steel` + `Detail_*`）、`Rail Variants/`（4）、`Stamp Bridge/`（3）、`Rooftop Mechanics.png`、`Kinetic Rollers.png`、`Charge Treadle.png` | 共享 Prefab 变体 + 共享材质 `Steel Track Tiles.mat` | 位置、镜像、颜色 | **机关位置、碰撞体、触发脚本一律不变** |
| **M5 重复装饰（最大机会）** | `GoldTag.png`（8501）、`Detail_ArrowRight.png`（3115）、`Detail_Hazard.png`（682）、`Rail Cap.png`（490）、`Urban Physics Chaos/` 装饰 12 种 | 数据表 + 共享渲染批次（见 §5） | 数据表字段值 | 世界坐标、sprite、color、sortingLayer/order |
| **M6 背景 / 远景** | `Night/Sundown/Terrace Static Background.png`、`Terrace Scrolling Skyline.png`、`Night/Sundown/Terrace sky/skyline` | 3 种配色表驱动（现有 `Backgrounds[3]`） | tint + 滚动速度 | 贴图分辨率 / 平铺 UV |
| **M7 角色部件** | `Harbor/` 8 个内嵌 `.asset` | 保持独立（本波不动） | — | `m_IsReadable`、像素数据 |

---

## 3. Grid / Tilemap / TilemapRenderer 按区域或渲染层组织

### 3.1 可行性论证

**支持合并的证据**
- 三类组件块数严格 1:1:1（各 1800），且逐关数量与建筑数一致 → 确属「每栋建筑一套」。
- Tilemap 单块平均 27.0 KB，1800 块合计 48.56 MB；其中大量是**每块重复的** `m_TileAssetArray` / `m_TileSpriteArray` / `m_Tiles` 数组头与相同 tile 引用。
- `Grid` 组件本身仅 607 KB（0.6%），合并 Grid 的直接收益小，**真正收益在 Tilemap 去重**。
- 工程已有 629 个 `PrefabInstance`，共享引用机制成熟；`CampaignNativeArtwork.AddSkyGradient` 证明「合并渲染批次」在本工程可行。
- 多数 Grid 的 `m_CellGap = 0`、`m_CellLayout = 0`（Rectangle）、`m_CellSwizzle = 0`，布局参数高度一致。

**阻碍合并的证据（必须正视）**
- 样本 Grid：`m_CellSize: {x: 2.5514264, y: 1.85, z: 1}` —— **`m_CellSize.x` 随建筑宽度变化**。不同建筑 Grid 的 cellSize 不同，直接合并到同一 Grid 会改变 tile 世界尺寸 → **破坏构图**。
- `TilemapRenderer` 承载 `sortingLayer` / `sortingOrder` / 材质，不同建筑可能在不同渲染层。
- `EdgeCollider2D`(1790) / `BoxCollider2D`(864) 与建筑对应，合并 Grid 时若改动坐标基准会**改变碰撞**，进而改变玩家可通行路线。

**结论**：合并**可行，但必须以「cellSize 相同」或「坐标平移补偿」为前提，且合并后每个 tile 的世界矩形必须逐像素等价**。不可简单「把 1800 个 Grid 塞进 1 个 Grid」。

### 3.2 安全边界（写死，Wave 2 不得越界）

| # | 边界 |
|---|---|
| B1 | 任何 GameObject 的**世界坐标、世界旋转、世界缩放**集合必须与改动前完全一致 |
| B2 | 每个 sprite 的 `guid`、`color`、`sortingLayerID`、`sortingOrder`、`material` 必须一致且渲染顺序不变 |
| B3 | `EdgeCollider2D`(1790) / `BoxCollider2D`(864) / `PolygonCollider2D`(19) / `CircleCollider2D`(2) 的**世界空间形状与 points 顺序**必须一致 |
| B4 | 机关 / 触发器 `MonoBehaviour`(2300) 的挂载对象、字段值、事件绑定必须一致；机关位置不变 |
| B5 | `Track Geometry/*.asset` 的 Mesh 顶点 / 索引 / 切线不变 → 玩家可通行路线不变 |
| B6 | **不得把全部建筑改成启动时同步生成**：合并须在**编辑器烘焙期**完成并序列化结果，或运行时按摄像机可见区域**分帧增量**；禁止 `Awake/Start` 里一次性 `new GameObject` 重建全关 |
| B7 | 不改变 `spritePixelsPerUnit`、`spritePivot`、`pixelsPerUnitMultiplier`、`Grid.cellGap` 等采样参数 |

### 3.3 分级方案（Wave 2 择一或组合，本波不改）

| 方案 | 做法 | 目标组数（估算） | 口径②收益（估算） | 口径③收益（估算） | 风险 | 适用 |
|---|---|---|---|---|---|---|
| **A 保守（推荐先行）** | 按 `sortingLayer` + **相同 `m_CellSize`** 分组，把同组建筑的 tile 平移到共享 Grid 局部坐标；只合并**无碰撞、无机关、纯装饰**的 Grid；机关/碰撞 Grid 保持独立 | 1800 → 约 400–600（估算） | Tilemap 省 25–35% ≈ **12–17 MB** | **≈ 2.6–3.7 mb** | **低** | 不改变 cellSize，最易满足 B1–B7 |
| **B 中等** | 按区域（同一街区 / 同一视差层）组织，统一 `m_CellSize` 为固定值，把宽度差移到 tile 的 `Transform` 矩阵 / sprite scale | 1800 → 约 120–200（估算，每关 6–10 组） | Tilemap 省 40–55% ≈ **19–27 MB** | **≈ 4.1–5.8 mb** | **中**（需逐关视觉回归，cellSize 变化风险） | 需先做 A 验证坐标补偿 |
| **C 激进（不推荐本轮）** | 全部并入每关 1 个 Grid + 多 Tilemap（按渲染层） | 1800 → 20–60 | 上限 ≈ 30 MB | ≈ 6.5 mb | **高** | 触碰 B1/B3 概率大，且易诱发启动时同步生成 |

**附加收益（各方案共有，估算）**：`Grid`(607,353 B) + `TilemapRenderer`(2,343,140 B) 合计 2.95 MB 口径②，按组数削减比例同步下降，约 **0.4–0.6 mb** 口径③。

> 以上全部为**估算**，基于「口径② 103.1 MiB ↔ 口径③ 22 mb」的粗略系数，未构建实测。真实收益须 Wave 2 落改后由 `engineering-lead` 重新构建比对 Build Report 的 `Other Assets`。

### 3.4 建议实施顺序（Wave 2）

1. 先在 `01_FIRSTPUSH.prefab`（32 组 Grid，最小）做方案 A 原型；
2. 用 §9 验收判据做逐像素 A/B 与碰撞哈希比对；
3. 通过后再推广到 02–15，最后处理 16–20（161–166 组，收益最大但风险最高）；
4. **每一关单独验收，不做全量一次性替换**。

---

## 4. 静态对象合并候选

| 候选 | 判定条件（需 Editor 确认） | 合并载体 | 口径②收益（估算） | 口径③收益（估算） | 风险 |
|---|---|---|---|---|---|
| **C1 纯静态装饰 SpriteRenderer**（预计 8501+ 个 GoldTag 及箭头 decal 中的大部分） | 无 Collider、无 MonoBehaviour、无 Animator、无 Rigidbody2D、不参与运行时脚本查询 | 共享 `Mesh` + 顶点色（参考 `CampaignNativeArtwork.AddSkyGradient`）或共享 Tilemap | 每个对象省 `GameObject`(439 B) + `Transform`(530 B) + `SpriteRenderer`(1.41 KB) ≈ **2.38 KB**；8501 个 ≈ **20.2 MB** | **≈ 4.3 mb** | **中**（需保证 sorting 顺序、透明混合、color 顶点色精度） |
| **C2 重复 SpriteRenderer 改为 Prefab 变体实例** | 引用同一 guid、字段值完全相同 | `PrefabInstance`（classID 1001，工程已有 629 个） | 约 1.5–2.0 KB/对象，按可转换比例 50% 估算 ≈ **10–15 MB** | **≈ 2.2–3.2 mb** | **低–中**（PrefabInstance 序列化仍需 override，但远小于完整组件） |
| **C3 同区域静态 GameObject 层级扁平化** | 父 Transform 仅作分组、无逻辑 | 去掉空分组节点 | `Transform`+`GameObject` 各约 1 KB/节点，估算 **1–3 MB** | **≈ 0.2–0.6 mb** | **中**（会改变层级路径，可能被 `transform.Find` 类脚本依赖，需全量 Grep 引用） |
| **C4 材质字段去重** | 15320 个 SpriteRenderer 的 `m_Materials` 重复引用 `a97c1056…`(Sprites/Default) | 共享材质引用 / 渲染批次 | 估算 **0.5–1 MB** | **≈ 0.1–0.2 mb** | **低** |
| **不做** | `EdgeCollider2D` / `BoxCollider2D` / `MonoBehaviour` / `Track Geometry` Mesh / 机关 / 触发器 / `Harbor` 角色部件 | — | — | — | 触碰 B3/B4/B5/B7 |

> C1 与 §3 的 Tilemap 合并**可能作用于同一批对象**，两项收益**不可简单相加**，实际以「先做哪一层」为准，避免重复计账。

---

## 5. 装饰布局轻量化存储方案

### 5.1 数据结构（建议，Wave 2 实现参考）

```
ScriptableObject: DecorationLayout（每关 1 份或按区域分块）
  SpriteTable : Sprite[]            // 50 个 guid 的索引表，共享
  Entries[]   : struct {
      uint8   spriteIndex;          // 0..49
      float   x, y;                 // 世界坐标
      float   scaleX, scaleY;
      uint32  color;                // RGBA32，含 tint
      int16   sortingOrder;
      uint8   sortingLayer;
      uint8   flags;                // 翻转 / 镜像等
  }                                  // ≈ 32 B/条（估算，未对齐优化）
```

- 15320 条 × 32 B ≈ **490 KB**（口径②），替代当前 15320 个对象的 `GameObject+Transform+SpriteRenderer` ≈ **36.4 MB**（口径②）。
- 但**必须有渲染载体**：直接删对象会改变构图，违反 B1/B2。合法载体三选一：
  1. **共享 Mesh + 顶点色**（参考 `AddSkyGradient`）：一次性生成静态批次，编辑器期烘焙成 `.asset`，运行时直接加载 → **不触发启动时同步生成**（符合 B6）。
  2. **共享 Tilemap**：把装饰作为 tile 写入按渲染层组织的 Tilemap（与 §3 方案 A/B 协同）。
  3. **运行时分块增量实例化**：按摄像机可见区域分帧创建，且**不得全量同步**。

### 5.2 分级落地（严格区分「纯装饰」与「机关」）

| 级别 | 对象 | 处理方式 | 风险 |
|---|---|---|---|
| L1 | 纯装饰 GoldTag / 箭头 / 危险 decal 中**无碰撞、无脚本、无动画**者 | 数据表 + 共享批次 | 低–中 |
| L2 | 与机关同位置但仅作视觉提示的装饰 | 保留原 GameObject，只抽离数据表用于查重 | 低 |
| L3 | 机关本体、触发器、可交互物、碰撞体 | **一律不动** | — |

### 5.3 收益（估算）

| 项 | 口径② | 口径③（估算） | 说明 |
|---|---|---|---|
| 装饰数据表替代完整组件 | 节省约 **20–36 MB** | **≈ 4.3–7.8 mb** | 与 §3/§4 收益**重叠，不可累加** |
| 50 个 guid 的 SpriteTable 共享 | 可忽略 | 可忽略 | — |

> **B6 红线**：本方案**禁止**实现为「启动时遍历 Entries[] 一次性 `new GameObject` 生成 15320 个对象」。若采用运行时方案，必须分块 + 分帧 + 仅可见区域，且用 `callMain` / 最长单帧基线（OPPO PCEM00 1143 ms）做劣化验收。**推荐载体 1（编辑器期烘焙成静态批次 `.asset`）**，既省序列化体积又不增加启动期 CPU。

---

## 6. 重复 Transform / SpriteRenderer / MonoBehaviour / 材质数据的削减

| 数据 | 现状（实测） | 削减手法 | 口径②收益（估算） | 风险 |
|---|---|---|---|---|
| `Transform` 24458 块 / 12.96 MB | 大量 `m_LocalRotation: {0,0,0,1}`、`m_LocalEulerAnglesHint: {0,0,0}` 等默认值重复 | ① PrefabInstance 化（只序列化 override）；② 共享数据表（§5） | 3–8 MB | 中（层级路径可能被脚本依赖） |
| `GameObject` 24168 块 / 10.61 MB | 大量 `m_TagString: Untagged`、`m_IsActive: 1` 等默认字段 | 同上 | 2–6 MB | 中 |
| `SpriteRenderer` 15630 块 / 22.01 MB | 每个块重复 `m_Materials: {guid: a97c…}`、`m_CastShadows: 0` 等 30+ 默认字段 | 共享 Prefab 变体 / 共享 Mesh 批次 | 8–15 MB | 中 |
| `MonoBehaviour` 2300 块 / 2.00 MB | 机关参数；**不得删**，但可检查是否大量同值 | 若同值 → 抽 `ScriptableObject` 共享配置，实例只留引用 | ≤0.5 MB | **高**（触碰机关行为，需逐个确认） |
| 材质数据 | 0 组相同 `.mat`；但 `m_Materials` 引用重复 | 共享材质资产引用 | ≤1 MB | 低 |
| `Tilemap` 1800 块 / 48.56 MB | 见 §3 | 按区域 / 渲染层组织 | 12–27 MB | 中 |

> 各项收益**互相重叠**（同一个对象同时含 Transform/GameObject/SpriteRenderer），**严禁简单相加**；总体上限以「口径③ Other Assets 从 22.4 mb 下降的幅度」为唯一验收指标，且必须构建实测。

---

## 7. 同类建筑：公共模块 + 颜色 + 尺寸变化复用

### 7.1 现状与机会

- `City Rooftops/Capped bay.png`(3469 B / 进包 9.9 kb) 与 `Urban Comic/Capped bay.png`(836 B / 0.5 kb) **同名但内容不同**；`End bay.png` 同理。两组并存不是「可删的重复」，而是**两套分辨率的同语义模块**。
- `CampaignCityArt` 已有 `Districts[5]` + `SkyTints/SkylineTints/LightTints` + `WallTint/MasonryTint`；`RooftopComicMigration` 已有 `ModuleNames[6]` + `Colors[][]`。说明工程**已经**用「公共模块 + tint」生成多样外观，但**每个实例仍序列化为完整 GameObject 层级**。
- `Brick/Window/Service/Capped/End bay` 在 prefab 中被引用各约 230 次（合计 ~1150 次），`GoldTag` 8501 次。

### 7.2 建议（Wave 2）

| 步骤 | 做法 | 保持项 | 风险 |
|---|---|---|---|
| 1 | 把 M1 / M2 的每类 bay 抽成**单一共享 Prefab 变体**（含 Sprite + 默认 color + 默认 scale），实例只保存 `position / tint / scale / sortingOrder` 四项 override | sprite guid、构图、画质 | 低 |
| 2 | 颜色变化继续走现有 `Colors[][]` / `*Tints[]`，**不新增配色逻辑** | 现有关卡观感 | 低 |
| 3 | 尺寸变化用 `Transform.localScale`（现有机制），**不新增 mesh / sprite** | 屋顶轮廓、机关对齐 | 中 |
| 4 | 两组同名 bay（City Rooftops / Urban Comic）**保持分离**，除非视觉 A/B 证明可统一 | 画质 | **高**，本波不建议 |

**口径②收益（估算）**：若 1150 个 bay 实例中有 60% 可转 PrefabInstance，节省约 1150×0.6×2.0 KB ≈ **1.4 MB**（≈0.3 mb 口径③）；主要价值在**可维护性**与为后续合并铺路，而非本轮体积。

---

## 8. 生成器需同步改动的位置（文件 + 方法，Wave 2 必改清单）

> 任何复用改动若不同步生成器，下次「Bake Campaign Routes」或迁移脚本重跑会把结构恢复原状（且 `LoadSprite` 只在 `sprite == null` 分支写导入设置，既有 `.meta` 不会自愈）。

| 文件 | 方法 / 行 | 与复用的关系 | 需同步改动 |
|---|---|---|---|
| `Assets/StreetSkate/Editor/CampaignCityArt.cs` | 构造函数 `:56-62`（`LoadTile`×5 / `ReferenceSprites` / `Masonry.mat`） | 创建 M1/M2/M3 模块引用 | 改为加载共享 Prefab / 共享 Tile 资产 |
| 同 | `EnsureInfill`（`:74-88`） | `Brick infill.png` 导入设置 + `Masonry.mat` | 与纹理报告 §5.4 #1 同步；保持 Repeat/linear/无 alpha |
| 同 | `LoadSprite`（`:428-455`）、`LoadTile`（`:413-425`） | 逐建筑创建 Sprite / Tile，含 `Uncompressed` | 去 `Uncompressed`；返回共享资产而非新建 |
| 同 | `Build`（`:92` 起）、`:361` sky / `:376` skyline / `:400` Sun disc / `PutSprite` | **按建筑创建 Grid / Tilemap / GameObject** 的主循环 | **§3 方案的核心改动点**：改为按 sortingLayer + cellSize 分组写入共享 Grid |
| 同 | `StreetLineFacades` / `WallMeshObject` 常量 | 命名分组节点 | 层级扁平化（§4 C3）时同步 |
| `Assets/StreetSkate/Editor/CampaignTrackBaker.cs` | `Bake` / `BakeStage`（`:35` 起）、`BeginBakeSession` | 烘焙 20 关 prefab 与 Track Geometry | **§3/§5 的主入口**；快照目录需记录新结构 |
| 同 | `TrackMaterial`（`:196-228`）、`TrackDecal`（`:237-267`）、`RoofMaterial`（`:272-…`） | 导入设置 + 材质 / decal | 与纹理报告 §5.4 #3/#4/#5 同步 |
| 同 | `BackupFolder = Library/StreetSkateBeforeCampaignRedesign` | 回退快照 | 结构改动前必须保证快照可用（**回退是硬要求**） |
| `Assets/StreetSkate/Editor/RooftopComicMigration.cs` | `:52/:53/:58/:112`（`ConfigureImage` / `ConfigureSkylineTexture` 调用） | 全部 comic PNG 导入设置 | 与纹理报告 §5.4 #6/#7 同步 |
| 同 | `MakeHomeArt`（`:549`）、`Capture`（`:601`）、`ConfigureImage`（`:627`）、`ConfigureSkylineTexture`（`:653`） | 生成 Logo / 背景 / 图集源 | 若 M6 背景合并，需同步生成逻辑 |
| 同 | `ModuleNames[6]` / `Districts[5]` / `Backgrounds[3]` / `Colors[][]` | 现有配色 / 模块表 | **保留并作为 §7 公共模块的数据源** |
| `Assets/StreetSkate/Editor/CampaignNativeArtwork.cs` | `AddSkyGradient`（`:43`） | **共享 Mesh + 顶点色范例** | 作为 §5 载体 1 的实现参考，不必改 |
| `Assets/StreetSkate/Editor/CampaignRenderMesh.cs` | `:92-95`（`m_IsReadable=false`） | Mesh 序列化优化 | 参考，不改 |
| `Assets/StreetSkate/Editor/CampaignStageAssets.cs` | `Paths()`（被 `RooftopComicMigration.StagePaths()` 调用） | 20 关 prefab 路径清单 | 若 prefab 结构变化需确认路径不变 |
| `Assets/StreetSkate/Editor/CampaignStampBridges.cs` | `LoadSprite`（`:121`）、`:65-67` | 机关 Sprite 加载 | 机关位置 / 碰撞不得变 |
| `Assets/StreetSkate/Editor/CampaignRouteArt.cs` | `:17`（读取 `Facade Comics` 图集 Sprite） | 图集引用 | 图集结构变化时同步 |
| `Assets/StreetSkate/Scripts/RooftopStageLoader.cs`、`RooftopStageBundles.cs`、`RooftopStageDefinition.cs` | 运行时关卡加载 | **B6 红线相关** | 若采用运行时分块实例化，必须在此实现「分帧 + 可见区域」，**禁止全量同步生成** |

> 另有 `CampaignTrackCourse*.cs`（12 个分部类）、`CampaignHazardWaves.cs`、`CampaignStageTuning.cs` 等定义关卡内容与机关位置——**本波一律不改**，它们是 B1/B4/B5 的基准。

---

## 9. 「构图 / 画质 / 碰撞 / 路线不变」验收判据（Wave 2 强制）

| 维度 | 判据 | 采集方式（建议由 engineering-lead 在 Editor 内完成） | 通过标准 |
|---|---|---|---|
| **构图** | 所有 GameObject 的世界矩阵集合一致 | 改动前后导出 `(name, worldPosition, worldRotation, worldScale)` 列表做哈希比对；逐关同分辨率 / 同摄像机 / 同进度截图 A/B | 集合**完全一致**；截图逐像素 diff = 0（容许 ≤1/255 的浮点取整差异） |
| **画质** | sprite guid、color、sortingLayerID、sortingOrder、material guid 及其**渲染顺序**一致 | 导出 `SpriteRenderer` 有序列表比对 | 逐项一致，无遗漏 / 无重排 |
| **画质（图集）** | `Facade Comics` 图集 UV、padding、sprite 边界不变 | 图集纹理导出比对 | 完全一致 |
| **碰撞** | `EdgeCollider2D`(1790) / `BoxCollider2D`(864) / `PolygonCollider2D`(19) / `CircleCollider2D`(2) 的世界空间形状、points 顺序、`isTrigger` 一致 | 导出碰撞体世界坐标点集哈希 | 完全一致 |
| **机关** | 2300 个 `MonoBehaviour` 的挂载对象、字段值、事件绑定、机关世界坐标一致 | 组件序列化快照 diff | 完全一致 |
| **路线** | `Track Geometry/*.asset` 的 Mesh 顶点 / 索引 / 切线不变；玩家可通行路径一致 | Mesh 数组哈希 + 20 关自动跑通回归 | 哈希一致 + 全关卡通关无卡死 / 无掉落 / 无穿模 |
| **启动性能（B6 红线）** | 不得以「启动时同步全量生成」换取体积 | 记录 `callMain`、首帧、最长单帧；对照基线 callMain 1.49 s / OPPO PCEM00 最长单帧 1143 ms | **不得劣化**；若采用运行时实例化，须证明分块分帧且峰值帧时间不升 |
| **包体** | `Other Assets` 下降且 `Total User Assets` / `Complete build size` 不升 | 重新构建取第 5 份 Build Report 与第 4 份（8.8 / 9.3 / 22.4 / 46.0 / 49.0 mb）对比 | `Other Assets` **实测下降**方可认定收益 |
| **可回退** | 烘焙前快照可用 | `Library/StreetSkateBeforeCampaignRedesign/bake-<stamp>/` | 每次改动前生成新快照 |

---

## 10. 收益汇总（**全部为估算，未构建实测**）与风险等级

| # | 方案 | 口径②收益（估算） | 口径③收益（估算） | 风险 | 是否与其它项重叠 | 建议 |
|---|---|---|---|---|---|---|
| 1 | §3-A Grid/Tilemap 按同 cellSize + 渲染层合并（保守） | 12–17 MB | **2.6–3.7 mb** | **低** | 与 #2/#3 部分重叠 | **Wave 2 首选，先在 01 关试点** |
| 2 | §3-B 按区域 + 统一 cellSize 合并 | 19–27 MB | 4.1–5.8 mb | 中 | 含 #1 | #1 通过后再评估 |
| 3 | §5 装饰数据表 + 编辑器期静态批次 | 20–36 MB | 4.3–7.8 mb | 中 | **与 #1/#2 高度重叠** | 与 #1 二选一或分层实施，勿重复计账 |
| 4 | §4-C2 重复 SpriteRenderer → Prefab 变体 | 10–15 MB | 2.2–3.2 mb | 低–中 | 与 #3 重叠 | 可作为 #1 的配套 |
| 5 | §4-C4 材质字段去重 | 0.5–1 MB | 0.1–0.2 mb | 低 | 独立 | 顺带做 |
| 6 | §6 默认值 Transform/GameObject 削减 | 3–8 MB | 0.6–1.7 mb | 中 | 与 #3/#4 重叠 | 需先 Grep `transform.Find` 依赖 |
| 7 | §7 公共模块 + tint + scale | ≈1.4 MB | ≈0.3 mb | 低 | 与 #4 重叠 | 主要为可维护性 |
| 8 | §3-C / §4-C1 全量合并 / 共享 Mesh 批次 | 上限 ≈30 MB | ≈6.5 mb | **高** | — | **本轮不推荐** |
| — | **合计可主张区间** | — | **≈ 2.6–7.8 mb（口径③，估算，且各项重叠不可简单相加）** | — | — | 唯一验收标准是重新构建后 `Other Assets` 实测下降 |

> 参照：第 4 份 Build Report `Other Assets = 22.4 mb`。上述估算若成立，`Other Assets` 有下降空间；但**必须实测**，本报告不声称任何优化已达成。

---

## 11. 待 Editor 验证项（交主理人中转 `engineering-lead`）

| ID | 查询项 | 为何需 Editor |
|---|---|---|
| R1 | 1800 个 `Grid` 的 `m_CellSize` 实际分布（有多少种不同值 / 是否可按值分组） | 决定 §3 方案 A 可行的分组粒度，离线只看到 1 个样本 |
| R2 | 1800 个 `TilemapRenderer` 的 `sortingLayer` / `sortingOrder` 分布 | 决定「按渲染层组织」的真实组数 |
| R3 | 15630 个 `SpriteRenderer` 中**无 Collider / 无 MonoBehaviour / 无 Animator / 不被脚本 `transform.Find` 引用**的准确数量 | §4-C1 / §5 的 L1 分级依据，离线无法可靠判定脚本引用 |
| R4 | `MonoBehaviour`(2300) 的字段值是否有大量完全同值（可否抽共享配置） | 触碰机关行为，风险高，须逐类确认 |
| R5 | `Track Geometry/*.asset` 63 个 Mesh 是否存在同拓扑 / 同顶点不同颜色（可否共享） | 离线 MD5 全不同，无法判断几何近似 |
| R6 | 层级中哪些父 Transform 是「纯分组、无逻辑、无 `Find` 依赖」 | §4-C3 扁平化的前置 |
| R7 | 烘焙快照 `Library/StreetSkateBeforeCampaignRedesign/` 当前是否完整可用 | 回退是硬要求 |
| R8 | 采用共享 Mesh / Tilemap 批次后，透明混合、sorting 顺序、顶点色精度是否与逐个 SpriteRenderer **逐像素等价** | B2 / 画质验收 |
| — | 纹理侧 Q1–Q10 见 `perf-textures-atlas.md` §8 | — |

---

## 12. 声明

- 本波**只写报告**，未修改任何 Prefab / 生成器 / 运行时代码 / `.meta` / 导入设置 / 材质 / 图集 / SpriteAtlas；仅新增本文档与 `perf-textures-atlas.md`。
- 所有收益均为**估算**（口径②→③ 粗换算），未经构建 / 真机实测；不得作为已达成结果上报。
- 「不改变构图、画质、机关位置、玩家可通行路线」「不得把全部建筑改成启动时同步生成」为不可协商边界，§9 提供可执行的验收判据。
- 与渲染能力相关项（共享 Mesh 批次的透明排序、Tilemap 合并后的 sorting）建议经主理人与 `engineering-lead` 核对后放行 Wave 2。
