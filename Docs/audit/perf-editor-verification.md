# T1b · Editor 侧只读验证报告（Wave 1 收尾补充）

- 任务：T1b，由主理人 `team-lead` 派发；执行人 `engineering-lead`（程基岩）
- 工程：`E:/PrivateFile/UnityProject/Street_Skate`，Unity 2022.3.62f3c1 / URP / WebGL / 本地资源模式；Git HEAD `4176642`
- 手段：**Unity Editor 内 MCP HTTP 直连 `execute_code` 纯只读查询** + 离线 Python 只读解析（`.meta` / `.prefab` YAML / T1 产物 CSV）
- 环境实测：`EditorUserBuildSettings.activeBuildTarget = WebGL`、`BuildPipeline.GetBuildTargetGroup(...) = WebGL`、`EditorApplication.isPlayingOrWillChangePlaymode = False`
- **未切换 activeBuildTarget**（本来就是 WebGL）、未进 PlayMode、未构建 / 导出 / 上传 / 提交 Git、**未调用 `AssetDatabase.ImportAsset` / `SaveAndReimport` / `AssetDatabase.Refresh` / `SwitchActiveBuildTarget`**、未修改任何资源 / 导入设置 / Prefab / 生成器 / 运行时代码。仅新增本报告。
- 术语：**实测** = 本次 Editor 内 API 直接读取或离线文件精确统计；**推断** = 基于实测数据的逻辑外推，未经构建 / 真机验证；**无法确认** = 只读手段无法取得，明确留白，不猜测。
- 所有涉及优化收益的数字均为**估算**（口径 C = BuildReport `packedSize`，或口径 C′ = 压缩后首包），**未构建、未真机实测，不得当作优化结果**。

---

## 0. 裁决摘要（给主理人）

| 议题 | 结论 | 标记 |
| --- | --- | --- |
| Q1 枚举 47 | **47 = `ETC2_RGBA8`，不是 ASTC 4x4**。T2「24 个 Override 全是 ASTC」不成立，其中 2 张是 ETC2_RGBA8 | 实测 |
| Q2 `m_Format:3` | **3 = `TextureCompressionFormat.ASTC`**；`PlayerSettings.GetDefaultTextureCompressionFormat(WebGL) = ASTC` | 实测 |
| Q3 DXT5 定论 | 当前 WebGL 平台下，工程 87 个纹理在 Editor 侧观测格式**无一为 DXT5**；57 个 Automatic 中**27 个已是 ASTC**、仅 30 个为 RGBA32/RGB24。T2「57 个全部未压缩」需修正 | 实测 |
| Q5 Splash | 内置 `Splash Screen Unity Logo` **无法确认**（Editor 内无该对象，`GetBuiltinResource` 返回 null），**不推断为 DXT5** | 无法确认 |
| Q5 图集（额外） | 当前 Editor 内 `sactx-0-512x1024-ASTC 6x6-Facade Comics-d00a0c46` 实测为 **ASTC_RGB_6x6**，非 DXT5（顺带回答 T2-Q4） | 实测 |
| R1 方案 A 分组数 | 按「相同 cellSize + sortingLayer」分组，实测**最少仍需 1,267 组**（不是 400–600）；全局共 893 种 cellSize，每关不同取值 24–118 种 | 实测 |
| R2 Individual 范围 | **第 3–5 关**（03/04/05，164 个 TilemapRenderer），不是 T1/T2 写的「第 2–4 关」 | 实测 |
| P0-1 收益 | 回归显示 Tilemap 体积主体是**每格 32 B**，不是组件头；**我 T1 的 -5.0~-6.5 MB 与 art-director 的 2.6–3.7 mb 都偏高**，真收益量级约 **1.3–1.6 MB（估算，口径 C）** | 推断 |
| 口径 | T1（Editor 展开对象图）≠ T2（Prefab YAML 文本块）≠ BuildReport（全构建）；差异确由**嵌套 PrefabInstance 展开对象不计入 Prefab YAML 文本**导致；**且我 T1 报告页脚误用了 BuildReport 全构建数字，需更正** | 实测 |

---

## 1. Q1 / Q2　枚举映射确定表

### 1.1 `UnityEditor.TextureImporterFormat` 数值 → 名称 → 每像素字节（实测）

| 数值 | 枚举名 | 块 / 格式 | B/px | 备注 | 标记 |
| ---: | --- | --- | ---: | --- | --- |
| -1 | `AutomaticCompressed` | 自动 | — | 由 `DefaultTexturePlatform.textureCompression` + 全局默认压缩格式共同决定 | 实测 |
| 3 | `RGB24` | 24 bpp 未压缩 | 3.000 | | 实测 |
| 4 | `RGBA32` | 32 bpp 未压缩 | 4.000 | | 实测 |
| 10 | `DXT1` | BC1，4 bpp | 0.500 | | 实测 |
| 12 | `DXT5` | BC3，8 bpp | 1.000 | **不是本工程任何纹理的当前配置** | 实测 |
| **47** | **`ETC2_RGBA8`** | ETC2，8 bpp | 1.000 | **T2 推断为「ASTC 4x4 之前」错误** | 实测 |
| 48 | `ASTC_4x4` | 4×4，128 bit/16 px | 1.000 | | 实测 |
| 49 | `ASTC_5x5` | 5×5，128 bit/25 px | 0.640 | | 实测 |
| 50 | `ASTC_6x6` | 6×6，128 bit/36 px | 0.444 | | 实测 |
| 51 | `ASTC_8x8` | 8×8，128 bit/64 px | 0.250 | | 实测 |
| 52 | `ASTC_10x10` | 10×10 | 0.160 | | 实测 |
| 53 | `ASTC_12x12` | 12×12 | 0.111 | | 实测 |
| 54–59 | `ASTC_RGBA_4x4` … `ASTC_RGBA_12x12` | 同上块尺寸 | 同上 | RGBA 变体 | 实测 |

其它实测枚举：
- `UnityEngine.TextureFormat`：`3 = RGB24`、`4 = RGBA32`（**T2 对 `textureFormat: 4` 的推断正确**）。
- `UnityEditor.TextureImporterCompression`：`0 = Uncompressed`、`1 = Compressed`、`2 = CompressedHQ`、`3 = CompressedLQ`（T2 正确）。
- `UnityEditor.TextureCompressionFormat`：`0 Unknown / 1 ETC / 2 ETC2 / **3 ASTC** / 4 PVRTC / 5 DXTC / 6 BPTC / 7 DXTC_RGTC`。
- `UnityEditor.WebGLCompressionFormat`：`0 Brotli / 1 Gzip / **2 Disabled**`。

### 1.2 Q2：`ProjectSettings.asset:509` 的 `m_Format: 3`

| 项 | 结果 | 标记 |
| --- | --- | --- |
| 原始 YAML（L509–511） | `m_BuildTargetDefaultTextureCompressionFormat:` → `- m_BuildTarget: WebGL` / `m_Format: 3` | 实测 |
| 枚举归属 | `UnityEditor.TextureCompressionFormat`，**3 = ASTC** | 实测 |
| Editor API 直接读取 | `PlayerSettings.GetDefaultTextureCompressionFormat(BuildTargetGroup.WebGL)` → **`ASTC`** | 实测 |
| 语义 | 这是**压缩族**（ASTC 系列），不是具体块尺寸；当 `textureCompression=Compressed` 且 `format=AutomaticCompressed` 时，Editor 实测落到 `ASTC_RGB_6x6`（见 §2.2） | 实测 |
| 结论 | T2 的推断「3 对应 ASTC 族」**成立**，且已由 API 确证，不再是推断 | 实测 |

### 1.3 顺带修正两处 T2 描述

| T2 表述 | 实测 | 影响 | 标记 |
| --- | --- | --- | --- |
| 「24 个 WebGL Override 全部 ASTC 系列」 | 24 个中 **2 个是 `ETC2_RGBA8`（值 47）**：`Stamp Bridge/Folding Panel.png`、`Workshop/Workshop Parts.png`；其余 22 个为 ASTC_4x4(1)/5x5(10)/6x6(7)/8x8(4) | 这 2 张的「ASTC 块尺寸」描述需改；ETC2_RGBA8 同为 8 bpp，WebGL2/GLES3 支持，**不是 DXT5** | 实测 |
| 「`webGLCompressionFormat: 2` 是 Brotli/Gzip 构建压缩」 | 枚举实测 `2 = Disabled`（Unity 侧不压缩；导出目录里的 `.br` 由 TapTap SDK 另行产生） | 不影响「与纹理格式无关」的结论，仅格式名笔误 | 实测 |

---

## 2. Q3　DXT5 定论关键：87 个 `TextureImporter` 的 WebGL 实际导入格式

**前提（实测）**：`activeBuildTarget = WebGL`，因此**不需要切换平台**即可读取 WebGL 平台设置与 Editor 侧导入对象格式；本次未切换。

### 2.1 全量分布（`Assets/` 下 87 个 `TextureImporter`，与 T2 口径一致）

| 分类 | 数量 | WebGL `overridden` | 配置 `format` | Editor 侧 `Texture2D.format`（实测） | 标记 |
| ---: | ---: | --- | --- | --- | --- |
| 显式 Override | **24** | True | ASTC_4x4(1) / ASTC_5x5(10) / ASTC_6x6(7) / ASTC_8x8(4) / **ETC2_RGBA8(2)** | 与配置一一对应：`ASTC_4x4` / `ASTC_RGB_5x5` / `ASTC_RGB_6x6` / `ASTC_8x8` / `ETC2_RGBA8` | 实测 |
| Automatic（`.meta` 有 WebGL 条目） | **57** | False | `AutomaticCompressed(-1)` | 见下表，**并非全部未压缩** | 实测 |
| 无 WebGL 平台条目 | **6** | False | `AutomaticCompressed(-1)` | 见 §2.3 | 实测 |
| 合计 | **87** | 24 / 63 | | | 实测 |

> 说明：`overridden=False` 共 63 个 = 57（有 WebGL 条目）+ 6（无 WebGL 条目）。T2 的「57 Automatic」与「6 无条目」划分与本次实测完全一致。

### 2.2 57 个 Automatic 的精确拆分（**对 T2 结论的关键修正**）

| `DefaultTexturePlatform.textureCompression` | 数量 | WebGL 配置 | Editor 侧 `Texture2D.format` | `graphicsFormat` | 标记 |
| --- | ---: | --- | --- | --- | --- |
| `Compressed`(1) | **26** | `overridden=0` / `AutomaticCompressed` | **`ASTC_RGB_6x6`** | `RGBA_ASTC6X6_SRGB` | 实测 |
| `CompressedHQ`(2) | **1** | 同上 | **`ASTC_4x4`** | — | 实测 |
| `Uncompressed`(0) | **21** | 同上 | `RGBA32` | `R8G8B8A8_SRGB` | 实测 |
| `Uncompressed`(0) | **9** | 同上 | `RGB24` | `R8G8B8_UNorm` | 实测 |
| **合计** | **57** | | **27 个已是 ASTC / 30 个未压缩** | | 实测 |

**结论（实测）**：T2 §2.3(b)「57 个 Automatic 全部以 RGBA32/RGB24 未压缩进包、全局 ASTC 被绕过」**只对其中 30 个成立**。其余 27 个因默认 `textureCompression=Compressed/CompressedHQ` 且全局默认族为 ASTC，Editor 侧观测格式已是 `ASTC_RGB_6x6` / `ASTC_4x4`。即：**全局 ASTC 默认对「Compressed + Automatic」分支确实生效**，只有生成器写入 `Uncompressed` 的那 30 个（+ `GoldTag`）被绕过。T2 §2.6 的优先级模型正确，但把 57 个一概归到 Uncompressed 分支是过度推广。

### 2.3 6 个无 WebGL 平台条目（实测）

| 路径 | 默认 `textureCompression` | Editor 侧格式 | 尺寸 | 是否进运行时包 | 标记 |
| --- | --- | --- | --- | --- | --- |
| `Assets/StreetSkate/Art/GoldTag.png` | `Uncompressed` | **`RGBA32`** | 64×64 | **是**（Prefab 中 `Gold tags` 父层级下 8,501 个 SpriteRenderer，见 §6.3） | 实测 |
| `Assets/Plugins/Demigiant/DOTween/Editor/Imgs/DOTweenIcon.png` | `Uncompressed` | `RGBA32` | 93×18 | 否（编辑器图标） | 实测 |
| `.../Footer.png` | `Uncompressed` | `RGBA32` | 194×24 | 否 | 实测 |
| `.../Header.jpg` | `Uncompressed` | `RGB24` | 512×164 | 否 | 实测 |
| `.../DOTweenMiniIcon.png` | `Compressed` | `ASTC_RGB_6x6` | 8×8 | 否 | 实测 |
| `.../Footer_dark.png` | `Compressed` | `ASTC_RGB_6x6` | 256×32 | 否 | 实测 |

> T2 对 `GoldTag.png`「无 WebGL 条目 → RGBA32 未压缩」的判定**实测成立**；T2 未区分另外 5 个里也有 2 个已是 ASTC，但它们不进运行时包，不影响结论。

### 2.4 重点纹理逐项（实测）

| 路径 | WebGL `overridden` | 配置 `format` | 默认 `textureCompression` | Editor `Texture2D.format` | 尺寸 | 判定 |
| --- | --- | --- | --- | --- | --- | --- |
| `Art/GoldTag.png` | False（无条目） | `AutomaticCompressed` | `Uncompressed` | **`RGBA32`** | 64×64 | 未压缩；T2 正确 |
| `Art/Track Tiles/Detail_Hazard.png` | False | `AutomaticCompressed` | `Uncompressed` | **`RGBA32`** | 128×128 | 未压缩；T2 正确 |
| `Art/Track Tiles/Detail_ArrowRight.png` | False | `AutomaticCompressed` | `Uncompressed` | **`RGBA32`** | 128×128 | 未压缩；T2 正确 |
| `Art/City Rooftops/Brick infill.png` | False | `AutomaticCompressed` | `Uncompressed` | **`RGB24`**（`R8G8B8_UNorm`，线性） | 256×256 | 未压缩；T2 正确（`alphaSource=None` / `sRGB=0` 保持） |
| `Art/Track Tiles/Skatepark Steel.png` | True | `ASTC_5x5(49)` | `Uncompressed` | `ASTC_RGB_5x5` | 512×171 | 平台 Override 优先于默认 Uncompressed；**已 ASTC** |
| `Art/City Rooftops/Roof coping.png` | True | `ASTC_5x5(49)` | `Uncompressed` | `ASTC_RGB_5x5` | 1024×79 | 同上 |
| `Art/Urban Comic/Home Poster.png` | True | `ASTC_6x6(50)` | `Compressed` | `ASTC_RGB_6x6` | 1672×941 | 已 ASTC；与 T2 体积反推一致 |

> 关键机理实测：即使 `DefaultTexturePlatform.textureCompression=Uncompressed`，只要 WebGL `overridden=1`，平台格式仍优先 → `Skatepark Steel` / `Roof coping` 并未被生成器的 `Uncompressed` 覆盖回退。这与 T1 报告「全局 ASTC 已生效」一致。

### 2.5 DXT5 定论

| 判定 | 结论 | 标记 |
| --- | --- | --- |
| 87 个工程纹理 Editor 侧观测格式集合 | `ASTC_RGB_6x6`(35) / `RGBA32`(24) / `RGB24`(10) / `ASTC_RGB_5x5`(10) / `ASTC_8x8`(4) / `ASTC_4x4`(2) / `ETC2_RGBA8`(2) —— **DXT5 = 0** | 实测 |
| URP 两张（§3） | 均 `RGBA32`，**DXT5 = 0** | 实测 |
| 图集打包纹理（§3） | `ASTC_RGB_6x6`，**DXT5 = 0** | 实测 |
| 当前 WebGL 构建产物中是否仍有 DXT5 纹理 | **无法确认**：本波禁止构建与真机；Editor 侧 `Texture2D.format` 是「当前平台导入对象」的观测值，不严格等价于 `webgl.data` 内的最终格式 | 无法确认 |
| 真机 `WARNING: RGBA Compressed DXT5\|BC3 ... decompressing texture` 指向哪张纹理 | **无法确认**：需真机带纹理名日志 + 测试包与最后构建的哈希对应（T2-Q8）；不得推断为 Splash / Automatic 纹理 | 无法确认 |

> **给主理人的裁决依据**：Q3 已排除「工程内 87 张纹理当前配置/导入格式是 DXT5」这一可能；T2 的 ① 号嫌疑（Facade Comics 图集）在当前 Editor 内也已实测为 ASTC 6x6。剩余候选只剩「Unity 内置资源（无法确认）」「SDK 运行时动态纹理」「真机包与最后构建版本不一致」，**全部需要构建 / 真机验证，本波不下定论**。

---

## 3. Q5　内置资源与 URP 纹理

| 对象 | 查询方式 | 结果 | 标记 |
| --- | --- | --- | --- |
| `Built-in Texture2D: Splash Screen Unity Logo`（Build Report 2.7 mb，全包最大单项） | `Resources.FindObjectsOfTypeAll<Texture2D>()` 按名称过滤 + `Resources.GetBuiltinResource<Texture2D>("Splash Screen Unity Logo" / "UnityLogo" / "unity_logo")` | Editor 内**未加载到任何同名 Texture2D 对象**（0 个），三次 `GetBuiltinResource` 全部返回 `null` → **无法确认其格式**；**不推断为 DXT5** | **无法确认** |
| `Packages/com.unity.render-pipelines.core/.../Debugging/Prefabs/Textures/UICheckMark.png` | `AssetImporter.GetAtPath` + `LoadAssetAtPath<Texture2D>` | **`RGBA32` / `R8G8B8A8_SRGB`，11×11**；WebGL `overridden=False`、`format=AutomaticCompressed`；默认 `Uncompressed`、`maxTextureSize=32` → **不是 DXT5**（T2 标「格式未知」，现已实测） | 实测 |
| `Packages/com.unity.render-pipelines.universal/.../FalloffLookupTexture.png` | 同上 | **`RGBA32`，2048×128**；`DefaultTexturePlatform.format = RGBA32(4)`；WebGL `overridden=False`；1,048,576 B = 1.0 mb，与 Build Report 一致 → 不是 DXT5。**T2 写的「512×512」尺寸需更正为 2048×128**（体积相同） | 实测 |
| `Facade Comics` 图集打包纹理（额外回答 T2-Q4） | `Resources.FindObjectsOfTypeAll<Texture2D>()` 按 `sactx` / `Facade` 过滤 | **`sactx-0-512x1024-ASTC 6x6-Facade Comics-d00a0c46`**：`format=ASTC_RGB_6x6`、`graphicsFormat=RGBA_ASTC6X6_SRGB`、512×1024 → 当前 Editor 内**实测为 ASTC 6x6，非 DXT5** | 实测 |

> 注：图集对象当前在 Editor 内已加载，故格式可读；但 `.spriteatlas` 的 `platformSettings: []` 仍意味着**格式未固化**（T2 结论保持），Wave 2 仍应补 WebGL Override 以消除平台切换 / 缓存导致的历史 DXT5 复发风险（推断，需构建验证）。

---

## 4. R1 / R2　Tilemap 合并方案裁决数据

### 4.1 R1：`Grid.cellSize` 实测分布（20 关 × `LoadPrefabContents`）

| 指标 | 数值 | 标记 |
| --- | ---: | --- |
| `Grid` 总数 | **1,800** | 实测 |
| 全局不同 `cellSize` 取值数 | **893** | 实测 |
| 全局不同 `(cellSize + sortingLayer + order + mode)` 组合数 | **917** | 实测 |
| **逐关不同 `cellSize` 之和 = 按「相同 cellSize 分组」后最少 Grid 数** | **1,267** | 实测 |
| 逐关不同 `(cellSize+sorting)` 组合之和 | **1,267**（与上相同，原因见 §4.2） | 实测 |
| 每关不同 `cellSize` 取值数范围 | 24（01 关）～118（18 关） | 实测 |
| `cellSize.y` / `cellSize.z` | 全部 `1.85000` / `1.00000`；**只有 x（`bay`）随建筑宽度变化** | 实测 |

高频取值（Top 8，实测）：`2.48600×1.85×1`(63)、`2.55143`(60)、`2.67000`(58)、`2.55144`(51)、`2.67001`(49)、`2.55141`(45)、`2.55148`(43)、`2.57818`(34)。

**逐关表（实测）**

| 关 | Grid 数 | 不同 cellSize | 关 | Grid 数 | 不同 cellSize |
| --- | ---: | ---: | --- | ---: | ---: |
| 01_FIRSTPUSH | 32 | 24 | 11_CONTAINERROOFS | 79 | 60 |
| 02_RAILSCHOOL | 57 | 39 | 12_HARBORCIRCUIT | 75 | 64 |
| 03_ROOFTOPSTEPS | 53 | 39 | 13_AMBERLINE | 61 | 46 |
| 04_MORNINGCIRCUIT | 54 | 34 | 14_SUNSETRELAY | 77 | 62 |
| 05_LOADINGDOCKS | 57 | 38 | 15_LONGSHADOWS | 93 | 67 |
| 06_CRANEYARD | 55 | 37 | 16_LASTLIGHT | 161 | 106 |
| 07_SCAFFOLDLINE | 66 | 48 | 17_NEONENTRY | 162 | 105 |
| 08_SHIFTCHANGE | 57 | 41 | 18_NIGHTFREIGHT | 162 | 118 |
| 09_WATERFRONT | 83 | 51 | 19_SKYLINERELAY | 166 | 117 |
| 10_BREAKWATER | 88 | 61 | 20_MIDNIGHTRUN | 162 | 110 |

> **对 art-director 方案 A 的直接裁决（实测）**：「按相同 cellSize + sortingLayer 分组，1800 → 约 400–600 组」**不成立**。实测最少 **1,267 组**（仅减少 533 组 / 29.6%）。原因：`bay = (right-left)/columns` 逐建筑计算，浮点值几乎都不同（893 种），且 `sortingLayerName` 全为 `Default`、`sortingOrder` 全为 `-3`，加 sorting 维度**不增加也不减少分组数**。

### 4.2 R2：`TilemapRenderer` 分布与 `Individual` 确切范围（实测）

| 指标 | 数值 |
| --- | ---: |
| `mode = Chunk` | **1,636** |
| `mode = Individual` | **164** |
| `sortingLayerName = 'Default'` | **1,800（全部）** |
| `sortingOrder = -3` | **1,800（全部）** |

**`Individual` 的确切关卡范围**：

| 关 | Individual | Chunk |
| --- | ---: | ---: |
| **03_ROOFTOPSTEPS** | **53** | 0 |
| **04_MORNINGCIRCUIT** | **54** | 0 |
| **05_LOADINGDOCKS** | **57** | 0 |
| 其余 17 关 | 0 | 全部 Chunk |

> **更正**：我 T1 报告与 T2 报告均写「第 2–4 关 `Individual`」，**实测为第 3–5 关**。成因：`CampaignCityArt.Build()` / `ExtendFacadeCoverage()` 里的条件是 `stage >= 2 && stage <= 4`，而传入的 `stage` 是 **0 基 index**（`CampaignTrackBaker.BakeStagePrefab` → `cityArt.Build(..., index)`，index 0..19），故对应 1 基关卡 3/4/5。Wave 2 任何涉及 mode 的改动必须按此范围回归。

### 4.3 统一 `cellSize` 方案（我 T1 P0-1）的矩阵换算可行性初判

| 检查 | 结果 | 标记 |
| --- | --- | --- |
| 抽样非空格子的 `Tilemap.GetTransformMatrix`（每 Tilemap 最多 40 个，共 71,623 个样本） | **71,623 / 71,623 = 100% 为纯缩放矩阵**（非对角元与平移项均 < 1e-5），**0 个含旋转或平移** | 实测 |
| 不同纯缩放矩阵取值数 | 708（如 `1.5946×1.4453×1.0` 等） | 实测 |
| 源码佐证 | `CampaignCityArt.AddBuilding` L170 `Matrix4x4.Scale(...)`、L187–194 `cellScale` 仅缩放；`ExtendWindowTiles` L266 复用同一矩阵 | 实测（离线读码） |

**初判（推断）**：
- ✅ **缩放项可烘焙**：现有矩阵全部是纯对角缩放，把 `bay / Storey` 折算进 `SetTransformMatrix` 只是对 `m00/m11` 做一次乘法，无旋转/位移语义丢失，风险低。
- ⚠️ **真正的风险在「原点偏移」而非缩放**：每个 Grid 的 `transform.localPosition = (left, top - 0.74f)`（`CampaignCityArt.cs:163`）。合并到统一 Grid 后，1,800 个不同原点必须烘焙进格子坐标（`Vector3Int`）或矩阵平移项；由于 `bay` 是浮点（如 2.486），统一 `cellSize=(1,1,1)` 时世界坐标不能保证落在整数格上，需要引入平移矩阵（与当前「零平移」状态不同）或选取更小基准格。**这是 P0-1 的主要未验证点**，必须在单关原型上做逐格截图回归。
- ⚠️ 方案 A 同样需要解决原点偏移：即使按相同 cellSize 分组合并，同组内不同建筑的 `left` 也不同，仍须烘焙偏移。因此两方案的实现难度差距，比 art-director 描述的要大。
- 结论：**两方案都不是「改几行生成器」即可完成**，建议 Wave 2 先在 `16_LASTLIGHT` 单关做一次 Bake + 构建 + 截图回归，再决定采用哪套。

### 4.4 收益量化：用 BuildReport 数据回归 Tilemap 体积构成（**对我 T1 P0-1 的自我更正**）

从 T1 的 `perf_buildreport_pathtype.csv`（按 `sourceAssetPath × type` 聚合）取每关 `UnityEngine.Tilemaps.Tilemap` 的 `packedSize`，与每关 Grid 数、非空 tile 数做最小二乘拟合：

```
Tilemap packedSize ≈ 487 B × (Tilemap 组件数) + 32.05 B × (非空格子数)
```

| 量 | 数值 | 标记 |
| --- | ---: | --- |
| 每 Tilemap 组件固定开销 | **≈ 487 B（0.48 KB）** | 推断（拟合） |
| 每个非空格子数据 | **≈ 32.05 B** | 推断（拟合） |
| 合计 | 1,800 组件 / 167,970 非空格子 / 6,259,648 B = **5.970 MB** | 实测 |
| 模型回代残差 | **≈ 0.000 MB**（20 关逐关 bytes/tile 稳定在 36.0–38.7） | 推断 |

> 即 **Tilemap 5.970 MB 中约 5.38 MB 是「每格数据」，只有约 0.88 MB 是组件头**。合并组件数只能省下组件头，格子数据一个都不能少。

**减少 Tilemap 组件数的估算收益（口径 C，仅 Tilemap 类型本身）**

| 方案 | 目标组数 | 估算省下 | 占 Tilemap | 标记 |
| --- | ---: | ---: | ---: | --- |
| art-director A（乐观 400 组） | 400 | -0.650 MB | 10.9% | 估算 |
| art-director A（乐观 600 组） | 600 | -0.557 MB | 9.3% | 估算 |
| **A 实测下限** | **1,267** | **-0.248 MB** | **4.1%** | 估算 |
| P0-1（每关 2 层 = 40 组） | 40 | -0.817 MB | 13.7% | 估算 |
| P0-1（每关 4 层 = 80 组） | 80 | -0.799 MB | 13.4% | 估算 |
| P0-1（每关 1 组 = 20 组） | 20 | -0.827 MB | 13.8% | 估算 |

加上被一并删除的 `Grid`(0.082 MB) / `TilemapRenderer`(0.309 MB) / 约 1,800 个 `GameObject`+`Transform` 对象及其文件头，**总量级估算约 1.3–1.6 MB（口径 C）**，而非我 T1 报告的 **-5.0~-6.5 MB**，也低于 art-director 的 **2.6–3.7 mb**。

### 4.4b 与 art-director 口径②→③折算的交叉核对

`Docs/audit/perf-art-reuse-spec.md` §3 方案 A 写「Tilemap 1800 块 / **48.56 MB（口径② Prefab YAML 文本）**，合并省 25–35% ≈ 12–17 MB 口径② → **≈ 2.6–3.7 mb 口径③**」。

| 检查 | 结果 | 标记 |
| --- | --- | --- |
| 本次离线精确统计 Tilemap YAML 文本块 | **48,574,942 B（46.32 MiB）**，与其 48,562,342 B 仅差 12,600 B（0.03%）→ **其口径②测量准确** | 实测 |
| Tilemap **专属** YAML→BuildReport 比率 | **6,259,648 / 48,574,942 = 0.1289** | 实测 |
| 其报告实际采用的比率 | ≈ **0.2127**（20 关 Prefab 总 YAML 102.50 MB → BuildReport 21.802 MB 的**整体**比率） | 实测 |
| 折算偏差 | 用整体比率折算 Tilemap 会**高估 0.2127 / 0.1289 ≈ 1.65×** | 推断 |
| 即便「25–35% YAML 可删」成立，口径 C 的理论上限 | 25% → **1.49 MB**；30% → **1.79 MB**；35% → **2.09 MB**。其中 >0.88 MB 的部分必须来自删除真实格子数据（会改变构图） | 推断 |

> 结论（推断）：art-director 的 **2.6–3.7 mb** 受两重高估 —— ① 组数 400–600 已被实测否定（真实下限 1,267）；② 用整体 YAML→BuildReport 比率折算 Tilemap（实际只有 0.1289）。口径 C 的合理上限 **≤ 2.1 MB**，而 §4.4 回归给出的 **1.3–1.6 MB 全量**是更可信区间。

> **自我更正声明**：T1 `perf-prefab-duplication.md` 中 P0-1 的「-5.0~-6.5 MB」把 Tilemap 的 5.970 MB 整体当成了「组件冗余」，属**高估**，主理人裁决时请以本节回归结果为准。art-director 的「2.6–3.7 mb」同样偏高。两者均为**估算、未构建实测**；真值必须 Wave 2 Bake 后重新构建比对 Build Report。
> 拟合的两个自变量在 20 关间高度相关，系数本身为估算，保留 ±20% 不确定性。

### 4.5 给主理人的裁决建议（推断）

1. **方案 A（按相同 cellSize 分组）实测只能到 1,267 组**，收益最小（估算 ~0.6–0.7 MB 全量），却仍要解决原点偏移，性价比最低。
2. **P0-1（统一 cellSize + 矩阵烘焙）收益上限更高（估算 ~1.3–1.6 MB 全量）**，但需验证原点偏移与第 3–5 关 `Individual` 分层；实现风险明显高于 T1 描述。
3. 两方案都**必须重新 Bake 20 关 + 同步改 `CampaignCityArt.cs`**（`Build` L94 / `AddBuilding` L147–214 / `ExtendFacadeCoverage` L216–252 / `ExtendWindowTiles` L254–276），本波未动。
4. 建议：**先在 16_LASTLIGHT 单关做原型 Bake + 构建 + 逐格截图回归**，用真实 BuildReport 数字替换本节估算后再决定；若原型收益 < 1 MB，应把 P0 优先级让给 P0-2（装饰公共 Prefab 化）。

---

## 5. 组件计数口径核对（**避免最终报告混用两套数字**）

### 5.1 三套数字的定义与实测值

| 指标 | ① T1 / T1b Editor **展开对象图**（`LoadPrefabContents` + `GetComponentsInChildren(true)`，逐关求和） | ② BuildReport **全构建**（`PackedAssetInfo.type`，含 20 关外资源） | ③ T2 离线 **Prefab YAML 文本块**（含 stripped） | ④ 本次离线 YAML **非 stripped 块** = Editor「自有对象」 |
| --- | ---: | ---: | ---: | ---: |
| GameObject | **39,989** | 40,542 | 23,843 | **23,843** |
| Transform | **29,370** | 29,371 | 24,392 | **23,783** |
| RectTransform | **10,619** | 11,171 | 80 | **60** |
| MonoBehaviour | **12,147** | 12,855 | 2,006 | **1,377** |
| SpriteRenderer | **17,328** | 17,329 | 15,601 | **15,601** |
| Grid / Tilemap / TilemapRenderer | 1,800 / 1,800 / 1,800 | 1,800 / 1,800 / 1,800 | 1,800（自定义 classID） | 1,800 |
| LineRenderer | **2,528** | 2,528 | 0 | 0 |
| ParticleSystem | **339** | 339 | 0 | 0 |
| Collider2D | 3,014 | 3,014（Edge 1,790 + Box 1,165 + Polygon 19 + Circle 40） | 2,669 | 2,669 |
| Canvas / CanvasRenderer | 629 / 8,752 | 632 / 9,175 | 20 / 40 | 20 / 40 |

### 5.2 差异归因（实测）

| 差 | 数值 | 原因 |
| --- | ---: | --- |
| ① − ④（嵌套 Prefab 展开贡献） | GO **16,146**、Transform **5,587**、RectTransform **10,559**、MonoBehaviour **10,770**、SpriteRenderer **1,727**、ParticleSystem **339**、LineRenderer **2,528** | 20 关共 **629 个嵌套 Prefab 实例根**（5 类 Hazard 589 + Player 20 + Campaign HUD 20）；`LoadPrefabContents` 会把这些实例的子对象完整展开，而 Stage Prefab 的 YAML **不序列化这些子对象** |
| ③ − ④（stripped 块） | `!u!114` **629** + `!u!4` **609** + `!u!224` **20** = **1,258** | 每个嵌套 Prefab 实例在 Stage Prefab YAML 里只留一个 `--- !u!1001 PrefabInstance` + 对应的 stripped Transform / MonoBehaviour 占位块，共 629 个 `PrefabInstance` |
| ② − ①（20 关外资源） | GO 553、RT 552、MB 708、SR 1、CanvasRenderer 423、Canvas 3 | `Campaign HUD.prefab`、`Player.prefab`、URP Debug UI Prefabs、`globalgamemanagers` / `sharedassets0` 等**也在构建里**，BuildReport 是全构建口径 |
| T2 值 vs ③ | GO 24,168 vs 23,843；Tr 24,458 vs 24,392；SR 15,630 vs 15,601；MB 2,300 vs 2,006 | T2 数字与「YAML 文本块（含 stripped）」同量级，偏差 0.1%–15%，属其离线统计实现细节差异（未能复现其精确脚本），**不改变口径判断** |

### 5.3 明确口径结论（一句话）

> **确由「嵌套 PrefabInstance 展开对象不计入 Prefab YAML 文本」导致**：T1 的 Editor 实测是**运行时展开对象图**（含 629 个嵌套 Prefab 实例的全部子对象），T2 的离线统计是 **20 个 Stage Prefab 文件的 YAML 文本块**（含 1,258 个 stripped 占位块，但不含展开子对象），BuildReport 是**整个构建**（还含 20 关外的 HUD / Player / URP 资源）。三者是不同口径，**不可混用、不可互相替代，也不可把其中一套当作另一套的「误差」**。最终报告建议统一采用 **① Editor 逐关展开口径**，并在引用 BuildReport 时明确标注「全构建口径」。

### 5.4 对我 T1 报告页脚的更正（必须记录）

`perf-prefab-duplication.md` §1.1 表格页脚写的「合计 GO 40,542 / Transform 29,371 / RectTransform 11,171 / MonoBehaviour 12,855 / SpriteRenderer 17,329 / Collider2D 2,590 / Canvas 632 / CanvasRenderer 9,175」是把 **② BuildReport 全构建数字**误当成 **① 逐关表求和**，其中 `Collider2D 2,590` 还是算术错误。

**正确的逐关表合计（实测）**：

| GO | Transform | RectTransform | MonoBehaviour | SpriteRenderer | Grid/Tilemap/TMR | MeshFilter/MeshRenderer | Collider2D | Edge | Box | Polygon | LineRenderer | ParticleSystem | Canvas | CanvasRenderer |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 39,989 | 29,370 | 10,619 | 12,147 | 17,328 | 1,800 / 1,800 / 1,800 | 63 / 63 | 3,014 | 1,790 | 1,165 | 19 | 2,528 | 339 | 629 | 8,752 |

> 注：T1 §1.1 页脚同时写了「GO 合计与 BuildReport 的 GameObject 40,542 完全一致」——该句**不成立**，应删除。其余章节中直接引用 BuildReport 分类数字（如 Tilemap 5.970 MB / 1,800）仍有效，因为它们本就标注为 BuildReport 口径。

---

## 6. 有余力项：P0-2 前置归属（实测）

### 6.1 `ParticleSystem` 2.360 MB / 339 个 —— **100% 来自嵌套 Hazard Prefab**

| 归属 | 数量 |
| --- | ---: |
| `Campaign/Hazards/Steam Hazard.prefab` | 226 |
| `Campaign/Hazards/Electric Arc Hazard.prefab` | 113 |
| Stage Prefab 自有 | **0** |
| **合计** | **339** |

### 6.2 `LineRenderer` 1.071 MB / 2,528 个 —— **100% 来自嵌套 Hazard Prefab**

| 归属 | 数量 |
| --- | ---: |
| `Skateboard Hazard.prefab` | 692 |
| `Electric Arc Hazard.prefab` | 565 |
| `Falling Object Hazard.prefab` | 524 |
| `Steam Hazard.prefab` | 452 |
| `Crane Hazard.prefab` | 295 |
| **合计** | **2,528** |

> 判定（推断）：这两类组件**不是 Stage Prefab 内联数据**，而是 629 个 Hazard Prefab 实例展开后的对象，且在 BuildReport 中归因到 Stage Prefab 路径。因此 T1 P1-2「直接合并 Particle/LineRenderer」的收益前提是**改 Hazard Prefab 本身**，而不是改 20 关生成器；且它们承载机关预警可视化（硬约束禁止改预警机制），**维持 P1 且需逐项验证**，不建议在 Wave 2 首批执行。

### 6.3 `SpriteRenderer` 按父层级分组（Top 20，实测）

| 父层级 | 数量 | 父层级 | 数量 |
| --- | ---: | --- | ---: |
| `Gold tags` | **8,501** | `Hoist carriage` | 236 |
| `02  Skatepark course` | 2,813 | `Electric Arc Hazard` | 226 |
| `Roof service bay` | 920 | `Skateboard Hazard` | 173 |
| `Route after street line 1` | 757 | `Route art` | 140 |
| `Steam Hazard` | 452 | `Crane Hazard` | 118 |
| `Route after street line 2` | 411 | `01  District backdrop` | 80 |
| `Airflow arrow` | 306 | `Drop panel artwork` | 73 |
| `Window bays and cornices` | 305 | `Lift motor` | 69 |
| `Falling Object Hazard` | 262 | `Rideable deck - Spring plate` | 65 |
| `Rig` | 260 | `Low yellow hurdle` | 60 |

> 与 T2 §7 的 `GoldTag.png` 被引用 **8,501 次** 完全吻合（实测交叉验证）。`Gold tags` 是 P0-2 最大单点（8,501 个 GO + SpriteRenderer + Transform），由 `CampaignTrackBaker.CreateTags()` L455–472 逐金标创建；把它改为公共 Prefab 实例 / 合并渲染是 P0-2 的首要对象。

---

## 7. T1 第 12 节「待 Editor 验证项」状态更新

| T1 项 | 本次状态 | 结论 |
| --- | --- | --- |
| 1. 公共根层级逐字段 diff | **未做**（本波范围外） | 仍需 Wave 2 前置 |
| 2. Particle/LineRenderer 逐 GO 归属 | ✅ **已解决**（§6.1/6.2） | 100% 来自 Hazard Prefab，需改 Prefab 本身 |
| 3. SpriteRenderer 按父层级分组 | ✅ **已解决**（§6.3） | `Gold tags` 8,501 为最大单点 |
| 4. `Uncompressed` 贴图实际格式 | ✅ **已解决**（§2） | 30/57 未压缩、27/57 已 ASTC；构建产物仍无法确认 |
| 5. Individual → Chunk 画质影响 | 部分：范围已实测为**第 3–5 关**，画质影响需真机 | 范围更正 |
| 6. 统一 cellSize 矩阵换算 | ✅ **初判完成**（§4.3） | 缩放可行，原点偏移为主要风险 |
| 7. 运行时内存 / 1143 ms 长帧归因 | **未做**（需真机 Profiler） | 保持未采集 |
| 8. MonoBehaviour 同参组逐类明细 | **未做** | 保持 |
| 9. MCP / 引擎版本差异 | 保持（简报 3.4.12 vs 项目文档 1.15.0/9.6.4），本波 HTTP 直连正常 | 不影响数据 |

新增未决项（本次产生）：

| 新项 | 状态 |
| --- | --- |
| 内置 `Splash Screen Unity Logo` 格式 | **无法确认**，需构建产物或真机日志 |
| 真机 DXT5 警告具体纹理名 / 包版本哈希 | **无法确认**（T2-Q8） |
| `webgl.data` 内纹理最终格式（Editor 侧观测值 ≠ 构建产物） | **无法确认**（本波禁止构建） |
| Tilemap 合并原型（单关 Bake + 构建 + 逐格截图） | 待 Wave 2 放行 |
| 拟合系数 487 B / 32.05 B 的真实构建验证 | 待构建 |

---

## 8. 合规声明

- ✅ 未进 PlayMode、未调用 `BuildPipeline` / 构建 / 导出 WebGL / 上传 / 提交 Git。
- ✅ **未切换 `activeBuildTarget`**（进入时已是 WebGL）；未调用 `AssetDatabase.ImportAsset` / `SaveAndReimport` / `AssetDatabase.Refresh` / `SwitchActiveBuildTarget`。
- ✅ 未修改任何资源、`.meta`、导入设置、Prefab、生成器、运行时代码；未写 `Assets/` 下任何文件（本波唯一新增产物为本报告）。
- ✅ 所有 Editor 查询均为只读：`AssetImporter.GetAtPath` / `GetPlatformTextureSettings` / `GetDefaultPlatformTextureSettings` / `AssetDatabase.LoadAssetAtPath` / `Texture2D.format` / `PrefabUtility.LoadPrefabContents`+`UnloadPrefabContents` / `Enum.GetName` / `PlayerSettings.GetDefaultTextureCompressionFormat` / `Resources.FindObjectsOfTypeAll` / `File.ReadAllText(.meta)`。
- ✅ 未配置 CDN / 未开 WASM 分包 / 未改 `CampaignStageDistribution.cs` / 保持本地资源模式。
- ✅ 未改变任何美术构图、画质、机关、路线、物理手感、预警机制、碰撞判定、音频 / 存档功能。
- ✅ 每条结论标注「实测 / 推断 / 无法确认」；未构建、未真机的数据一律标注「估算 / 无法确认」，**未编造优化结果**；内置 Splash 明确写「无法确认」，未推断成 DXT5。
- ✅ 未与其他成员直连，全部结论经 `team-lead` 中转。Wave 2 落改与 Bake 仍待主理人放行。
