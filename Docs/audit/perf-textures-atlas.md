# 《禁忌力学》Wave 1 · 纹理压缩与图集审计（只读）

| 项 | 内容 |
|---|---|
| 工程 | `E:/PrivateFile/UnityProject/Street_Skate` |
| 引擎 / 管线 | Unity 2022.3.62f3c1 / URP 14.0.12 / TapTap Unity WebGL 小游戏（本地资源模式） |
| Git 基线 | HEAD `4176642`「更改压缩格式为ASTC」，工作区干净 |
| 审计人 | 林绘澄（art-director），Task T2，优先级 P0 |
| 阶段 | **Wave 1：只读审计 + 报告 + 变更清单**，本波**未修改**任何 `.meta` / 导入设置 / SpriteAtlas / Material / Prefab / 生成器 / 运行时代码 |
| 手段 | 离线分析：`.meta` YAML、`.spriteatlas`、`.prefab`、`.asset`、`ProjectSettings/`、`Editor.log`、`Library/PackageCache/`、导出残留产物、C# 源码、二进制字符串扫描。**未进 PlayMode、未构建、未导出、未上传、未提交 Git、无 Unity MCP Editor 访问** |
| 平台测试基线（主理人提供） | 首资源包压缩后 12.95 MB、WASM 5.26 MB、平均启动 14.18 s（线 8.5 s）、首资源下载 8.83 s、WASM 下载 5.47 s、callMain 1.49 s、OPPO PCEM00 最长单帧 1143 ms；**五台 Android 设备全部出现 `WARNING: RGBA Compressed DXT5\|BC3 UNorm format is not supported, decompressing texture`** |

---

## 0. 四种体积口径（本报告全篇严格区分，禁止混用）

| 口径 | 定义 | 本报告数据来源 | 是否实测 |
|---|---|---|---|
| ① 原始文件大小 | 磁盘上 `.png` / `.asset` / `.prefab` 源文件字节数 | `os.path.getsize` | 实测 |
| ② Unity 序列化大小（YAML 文本） | `.prefab` / `.asset` 的 YAML 文本字节数（含缩进、字段名、十六进制 image data） | Python 按 `--- !u!` 分块统计 | 实测 |
| ③ 构建资源大小 | Build Report「Used Assets ... sorted by **uncompressed size**」中的值，即 `webgl.data` 内资源未压缩占用 | `Editor.log` 四份 Build Report | 实测（Editor 已构建） |
| ③′ 压缩后包大小 | `game.zip` / `*.unityweb.bin.br` 的磁盘字节数 | 导出目录 `ls -la` | 实测 |
| ④ 运行时内存 | 纹理被 GPU 上传 / 因格式不支持被软件解压后的内存 | **本轮无任何真机内存采样** | 无，仅作理论说明 |

> 口径②是文本、口径③是构建内序列化数据，二者**不是线性换算**；本报告凡涉及②→③的推算一律标注「**估算**」。凡未构建 / 未真机实测的优化收益一律标注「**估算**」，不作为结论数据。

**基准数据核对**：`OutPutFile/Sreet_Skate/minigame/data-package/05dbd40198ec4496.webgl.data.unityweb.bin.br` = 13,583,356 B ≈ 12.95 MiB，与主理人给的「首资源包 12.95 MB」一致 → **该导出目录就是本次平台测试对应的产物**，下述对其 `webgl/Build/webgl.data`（21,798,562 B）的二进制扫描具备直接证明力。

---

## 1. 结论速览

1. **全局 ASTC 只对 24 个有 WebGL 平台 Override 的纹理生效**。`ProjectSettings/ProjectSettings.asset:509` 的 `m_BuildTargetDefaultTextureCompressionFormat: [{m_BuildTarget: WebGL, m_Format: 3}]` 确实存在，但工程 87 个 `TextureImporter` 里：
   - **24 个** `overridden=1`（WebGL 显式格式，数值 47–51）；
   - **57 个** `overridden=0` 且 `textureFormat=-1`（Automatic，全部 `maxTextureSize=2048`）；
   - **6 个**连 WebGL 平台条目都没有（其中 **`Assets/StreetSkate/Art/GoldTag.png` 是唯一进包的游戏美术**，被 prefab 引用 **8501 次**）。
2. **生成器把大批纹理设成 `TextureImporterCompression.Uncompressed`，写进 `DefaultTexturePlatform` 条目；WebGL `overridden=0` 继承该设置 → 这些纹理以 RGBA32 / RGB24 未压缩进包，全局 ASTC 被绕过。** 已用 Build Report 体积×源图尺寸精确验证（`w*h*4` / `w*h*3` 吻合到小数点）。这就是「全局 ASTC 配置没有彻底解决实际构建中纹理格式」的**结构性根因**。
3. **Facade Comics 图集没有 WebGL 平台设置**（`platformSettings: []`、`isAtlasV2: 0`、`bindAsDefault: 1`），格式完全依赖全局默认，**是唯一在构建日志里被明确命名为 `DXT5|BC3` 的资源**（第 2、3 份 Build Report）。第 4 份（最新、对应导出包）已变为 `ASTC 6x6`，但**根因未固化**。
4. **图集确实重复打包**：11 个 packable 源 `.png` 与 512×1024 图集纹理**同时**出现在第 4 份 Build Report 明细中。
5. **图集空白率 49.22%**（源 sprite 像素 266,240 / 图集 524,288），`enableTightPacking: 0` + `enableRotation: 0` + `padding: 4` 是主因。
6. **TapTap SDK 导出不覆盖纹理设置**（明确否定，见 §2.4）。
7. **离线证据无法定位运行时 DXT5 警告具体指向哪张纹理**：第 4 份构建里工程内纹理、图集、URP 纹理均**不是** DXT5（ASTC / RGBA32 / RGB24）。最可能的来源排序见 §2.5，且**必须**由 Editor 读取实际导入后 `TextureFormat` + 真机运行时日志才能定论（§8）。

---

## 2. DXT5|BC3 残留溯源

### 2.1 四份 Build Report 快照（`Editor.log`，按出现顺序编号）

| # | Textures | Meshes | Sounds | Other Assets | 图集纹理条目 |
|---|---|---|---|---|---|
| 1 | 42.3 mb | 0.0 kb | 3.1 mb | 26.8 mb | （未列出） |
| 2 | 12.2 mb | 10.6 mb | 4.0 mb | 22.4 mb | `512.2 kb  Built-in Texture2D: sactx-0-512x1024-**DXT5\|BC3**-Facade Comics-28aa9dda` |
| 3 | 9.7 mb | 9.3 mb | 1.2 mb | 22.4 mb | `512.2 kb  Built-in Texture2D: sactx-0-512x1024-**DXT5\|BC3**-Facade Comics-28aa9dda` |
| 4 | **8.8 mb** | 9.3 mb | 1.2 mb | **22.4 mb** | `229.9 kb  Built-in Texture2D: sactx-0-512x1024-**ASTC 6x6**-Facade Comics-d00a0c46` |

> 注：主理人简报提到「三份快照 42.3→9.7 mb」，实际日志内含**第四份 8.8 mb**，且第 4 份的 `CopyFiles .../OutPutFile/Sreet_Skate/webgl/Build/webgl.data` 与导出目录时间戳一致。`Editor.log` 在审计期间被追加，故本文用「第 N 份」而非绝对行号。

### 2.2 体积自洽性校验（证明「ASTC 6x6 / DXT5」不是猜测）

- 512×1024 × 1 B/px（BC3/DXT5，8 bpp）= 524,288 B = **512.0 kb** ≈ 日志 512.2 kb ✔
- 512×1024 × 0.444 B/px（ASTC 6x6，128 bit/6×6 block）= 232,783 B = **227.3 kb** ≈ 日志 229.9 kb ✔

即第 2/3 份的图集确为 DXT5|BC3、第 4 份确为 ASTC 6x6，是**资源名内嵌格式串**的硬证据，不依赖枚举数值推断。

### 2.3 按资源类别逐项结论（含路径与判定依据）

| # | 资源类别 | 具体路径 | 判定依据 | 结论 |
|---|---|---|---|---|
| a | **SpriteAtlas 打包纹理** | `Assets/StreetSkate/Art/Urban Comic/Facade Comics.spriteatlas` → `Built-in Texture2D: sactx-0-512x1024-*` | `.spriteatlas` 中 `platformSettings: []`、`textureSettings.textureCompression: 0`、`isAtlasV2: 0`、`bindAsDefault: 1`、`cachedData: {fileID: 0}`；Editor.log 第 2/3 份明确 `DXT5\|BC3`、第 4 份 `ASTC 6x6` | **格式未固化**：无 WebGL Override，随全局默认 / 平台切换 / 缓存变化而变；历史上确为 DXT5\|BC3 |
| b | **57 个 Automatic 工程纹理** | 见 §3.4 完整分组（`City Rooftops/` 15、`Urban Comic/` 12、`Urban Physics Chaos/` 12、`Resources/Urban Comic/` 8、`Rail Variants/` 4、`Track Tiles/` 2、`Home/` 1、`Icons/` 1、SDK background 2） | `.meta` WebGL 段 `overridden: 0` + `textureFormat: -1`；`DefaultTexturePlatform.textureCompression: 0`（生成器写入）。Build Report 体积×源尺寸吻合 `w*h*4` / `w*h*3` | **以 RGBA32 / RGB24 未压缩进包**（不是 DXT5，但**绕过了全局 ASTC**，是体积与运行时内存的浪费源） |
| c | **6 个无 WebGL 平台条目的纹理** | `Assets/StreetSkate/Art/GoldTag.png`（**被引用 8501 次**）；`Assets/Plugins/Demigiant/DOTween/Editor/Imgs/` 的 `DOTweenIcon.png`、`DOTweenMiniIcon.png`、`Footer.png`、`Footer_dark.png`、`Header.jpg`（编辑器图标，不进运行时包） | `GoldTag.png.meta` 的 `platformSettings` 仅 Default/Standalone/iPhone/Android 四项，**无 WebGL**；`DefaultTexturePlatform.textureCompression: 0`；Build Report 16.6 kb ≈ 64×64×4 = 16.0 kb | **GoldTag 以 RGBA32 未压缩进包，且完全不受 WebGL 设置约束**（WebGL 回退到 Default 平台设置）。DOTween 5 个为编辑器图标，忽略 |
| d | **24 个 WebGL 显式 Override** | 见 §3.3 | `.meta` WebGL 段 `overridden: 1` + `textureFormat: 47/48/49/50/51` + `compressionQuality: 100`（4 个静态背景为 50）；Build Report 体积与 ASTC 4x4/6x6/8x8 理论字节精确吻合 | **已是 ASTC 系列，不是 DXT5**；数值↔名称映射属推断，待 Editor 验证（§8） |
| e | **Unity 内置资源** | `Built-in Texture2D: Splash Screen Unity Logo`（第 4 份 Build Report **2.7 mb，全包最大单项**） | Build Report 明细；`webgl.data` 中无该资源名字符串（编辑器侧显示名）；**不受工程 `.meta` / 全局默认压缩格式控制** | **格式未知，高风险**：Unity Personal 强制 Splash，若为 DXT5\|BC3，Android WebGL 不支持 S3TC 扩展即触发解压；可解释「仅 Android 报、PC 不报」。**待 Editor / 真机验证** |
| f | **URP 包内纹理** | `Packages/com.unity.render-pipelines.universal/Runtime/2D/Data/Textures/FalloffLookupTexture.png`（**1.0 mb**）；`Packages/com.unity.render-pipelines.core/Runtime/Debugging/Prefabs/Textures/UICheckMark.png`（1.1 kb） | `.meta` 序列化版本 11，`platformSettings` 仅 Default / Standalone / Windows Store Apps 三项，**无 WebGL、无 Android**；全项 `textureFormat: 4`；1.0 mb ≈ 512×512×4 → **RGBA32 未压缩** | FalloffLookupTexture **不是 DXT5**（RGBA32），且属 URP 2D 光照 LUT，**列入「不要改」**。`UICheckMark.png` 格式未知（待验证）。**BlueNoise / 其它 Debug UI 贴图未进包**（第 4 份明细只有这 2 个 Packages 条目） |
| g | **内嵌 Texture2D / Sprite（`.asset` 内嵌）** | `Assets/StreetSkate/Harbor/` 8 个：`Canvas shirt.asset`、`Cap and profile.asset`、`Deck.asset`、`Denim shin.asset`、`Denim thigh.asset`、`Forearm.asset`、`Sleeve.asset`、`Sneaker.asset` | YAML 首对象 `Texture2D:` / `Sprite:`；全部 `m_TextureFormat: 4`、`m_ForcedFallbackFormat: 4`、`m_IsReadable: 1`、`m_MipCount: 1`；`m_CompleteImageSize` 与 `w*h*4` **逐项精确吻合**（如 `Deck` 297×66×4=78,408 ✔） | **RGBA32 未压缩、可读、无 mip**，合计 `m_CompleteImageSize` = 550,980 B（≈538 KB），`.asset` 文本合计 1,121.5 KB（YAML 十六进制膨胀 ≈2×）。**不经过 TextureImporter → 全局 ASTC / WebGL Override 完全无效**；不是 DXT5，但属「不可被压缩设置覆盖」的一类，且 `m_IsReadable: 1` 会保留 CPU 副本 |
| h | **运行时创建的临时 Texture2D** | `CampaignNativeArtwork.cs:50`、`RooftopComicMigration.cs:552/564/608`（`new Texture2D(..., TextureFormat.RGBA32/RGB24, false)`） | 源码；用于 `GetPixels` / `ReadPixels` / `EncodeToPNG` 后 `DestroyImmediate` | **不落盘、不进包**，与 DXT5 警告无关；**「不要改」** |
| i | **SDK 背景图** | `Assets/TJ-WASM-SDK-V2/Runtime/minigame-default/images/background.jpg`、`Assets/TapTapMiniGame/Runtime/minigame-default/images/background.png`；导出 `minigame/images/background.png`(260,072 B)、`unity_logo.png`(6,677 B) | `.meta` WebGL `overridden: 0 / -1`；导出目录文件 | TapTap 小游戏**加载页**图片，位于 `minigame/` 层而非 `webgl.data` 内，**不参与 Unity 纹理导入管线**，与 DXT5 警告无关 |

### 2.4 TapTap SDK 是否在导出时覆盖纹理设置 —— **明确否定**

| 检查点 | 结果 |
|---|---|
| `Library/PackageCache/com.taptap.minigame@e491afd445/Editor/Scripts/TapTapConvertCore.cs`（69 行，全文已读） | `DoExport` 仅 `TJConvertCore.RegisterPostProcessHandler` → `TJConvertCore.DoExport(config)` → 卸载；`PostProcess` 只改 `game.json` 的 `convertToolVersion` / `isWasmSplitSupport`，然后 `ZipGame` 打包。**全文无任何 `TextureImporter` / `AssetDatabase.ImportAsset` / `SetPlatformTextureSettings` / `SwitchActiveBuildTarget` / `Reimport` 调用** |
| `OutPutFile/Sreet_Skate/minigame/texture-config.js` | `GameGlobal.USED_TEXTURE_COMPRESSION=!1`（**false**）；`TEXTURE_PARALLEL_BUNDLE=!1`；`TEXTURE_BUNDLES=""` → SDK 的运行时压缩纹理下载管线**未启用** |
| `minigame/unity-sdk/texture.js` | `UseDXT5="$UseDXT5$"` 是构建期占位符，`getSupportedExtensions` 里 `WEBGL_compressed_texture_s3tc` → `"dds"` 的路径只服务于 `TJDownloadTexture` 动态/远程纹理；`USED_TEXTURE_COMPRESSION=false` 时不触发。非 Unity data 包内纹理 |
| `minigame/game.json` | `isWasmSplitSupport: false`，`subpackages: [wasmcode, data-package]`，`convertToolVersion: 2.0.21`；无纹理格式字段 |
| 导出残留产物 | `game.zip` 19,744,269 B、`game_wasm_split.zip` 21,213,525 B、`webgl/Build/webgl.data` 21,798,562 B、`data-package/*.bin.br` 13,583,356 B、`wasmcode/*.wasm.br`、`webgl.wasm.symbols.unityweb` 6,587,398 B |

**结论**：SDK 转换层不改写纹理导入设置，DXT5 残留与 SDK 导出无关。`$UseDXT5$` 仅是运行时动态纹理的分支开关，需列入 §8 待验证项（运行时是否真的走到 dds 分支）。

### 2.5 最可能的 DXT5|BC3 来源（按证据强度排序）

| 排序 | 来源 | 证据 | 证据强度 | 备注 |
|---|---|---|---|---|
| **①** | **Facade Comics SpriteAtlas 打包纹理**（第 2/3 份构建为 `DXT5\|BC3`，512.2 kb） | 唯一在构建日志里被**明确命名**为 `DXT5\|BC3` 的资源；`platformSettings: []` 使格式完全依赖全局默认，未固化；第 4 份虽变 `ASTC 6x6`，但配置本身未加 WebGL Override | **强（历史确凿）/ 中（当前是否仍残留）** | 若真机包取自早期构建或平台切换/导入缓存未刷新，即为直接来源 |
| **②** | **Unity 内置 `Splash Screen Unity Logo`（2.7 mb）等 Built-in Texture2D** | 第 4 份 Build Report 全包最大单项；不受工程 `.meta` / 全局默认压缩格式控制；Personal 版 Splash 不可关；**Android WebView 普遍不支持 `WEBGL_compressed_texture_s3tc` 而 PC 浏览器支持**，与「五台 Android 全报、PC 不报」现象吻合 | **中（机理强，格式未验证）** | 需 Editor / 真机日志确认其 `TextureFormat` |
| **③** | **57 个 `overridden=0` Automatic + 6 个无 WebGL 条目纹理（含 GoldTag）** | 完全依赖 `m_Format: 3` 全局默认；一旦该设置未生效（导出时平台切换、导入缓存、SDK 二次打包），Automatic 在 WebGL 上会回退到默认 DXT5\|BC3。第 4 份实测它们是 RGBA32/RGB24（因生成器写了 Uncompressed），但**这是 Uncompressed 覆盖的结果，不是全局 ASTC 生效的结果** | **中（结构性风险）** | 是「全局 ASTC 没彻底解决」的根因，但不是第 4 份构建里实际的 DXT5 |

> **诚实声明**：第 4 份构建（= 12.95 MB 真机包）中，工程内 87 个纹理、图集、URP FalloffLookupTexture **经体积反推均非 DXT5**；`webgl.data` 二进制扫描里 `DXT5|BC3` 字面串出现 **0 次**，5 次 `DXT5` / 3 次 `BC3` 全部落在 `RGBA_DXT5_UNorm`、`RGBA_DXT5_SRGB`、`DXT5Crunched`、`UNITY_NO_DXT5nm` 等**引擎 GraphicsFormat 枚举名 / 弃用提示字符串**（上下文含 `Enum member GraphicsFormat.RGB_DXT1_UNorm has been deprecated...`），并非资源名。同时 `webgl.data` 含 `...-ASTC 6x6-Facade ...` 字符串、`ASTC` 共 80 处。
> 因此：**离线数据无法把运行时警告定位到某一张具体纹理**。可能性包括：真机包与最后构建版本不一致、Unity 内置资源格式、SDK 运行时动态纹理分支。**必须由 engineering-lead 在 Editor 读取实际导入后 `TextureFormat`，并配合真机运行时带纹理名的日志确认（§8）**。本节不编造结论。

### 2.6 全局设置与平台 Override 的优先级关系（结论）

```
TextureImporter .platformSettings["WebGL"].overridden == 1
    → 用该条目的 textureFormat（显式，优先级最高）
否则
    → 回退到 DefaultTexturePlatform 条目：
         textureCompression = Uncompressed(0) → RGBA32/RGB24（全局默认压缩格式被忽略）
         textureCompression = Compressed(1) 且 textureFormat = Automatic(-1)
             → 由 PlayerSettings.m_BuildTargetDefaultTextureCompressionFormat[WebGL] 决定压缩族
```

证据：`GoldTag.png` 无 WebGL 条目 → 走 `DefaultTexturePlatform.textureCompression: 0` → Build Report 16.6 kb = 64×64×4 ✔；`Home Poster.png` WebGL `overridden=1, fmt=50` → 685.0 kb = 1672×941×0.444 ✔；`Night Static Background.png` `fmt=51` → 128.1 kb = 960×540×0.25 ✔。**即：全局 ASTC 只在「Compressed + Automatic」分支生效，生成器写入的 Uncompressed 会把它整个绕过。**

---

## 3. TextureImporter 平台 Override 现状表

### 3.1 全局设置（`ProjectSettings/ProjectSettings.asset`）

| 行 | 键 | 值 | 判定 |
|---|---|---|---|
| 509–511 | `m_BuildTargetDefaultTextureCompressionFormat:` → `- m_BuildTarget: WebGL` / `m_Format: 3` | 3 | 已设置；`3` 对应枚举名**待 Editor 验证**（推断为 ASTC 族，依据提交信息「更改压缩格式为ASTC」与第 4 份图集变 ASTC 6x6） |
| 759 | `webGLCompressionFormat: 2` | 2 | 这是 **Brotli/Gzip 构建压缩**，与纹理格式无关，勿混淆 |
| `PresetManager.asset` | `m_DefaultPresets: {}` | 空 | 无 TextureImporter 默认 Preset，故 87 个纹理各自 `.meta` 即最终配置 |
| `EditorSettings.asset` | `m_EtcTextureFastCompressor: 1` | — | 与 WebGL 无关 |

### 3.2 分布总表（87 个 `TextureImporter`）

| 分类 | 数量 | WebGL `overridden` | WebGL `textureFormat` | WebGL `maxTextureSize` | 实际构建格式（体积反推） |
|---|---|---|---|---|---|
| 显式平台 Override | **24** | 1 | 47(2) / 48(1) / 49(10) / 50(7) / 51(4) | 256 / 512 / 1024 / 2048 / 4096 | ASTC 系列（4x4 / 5x5 / 6x6 / 8x8 等，**名称待验证**） |
| Automatic | **57** | 0 | -1 | 全部 2048 | **RGBA32 / RGB24 未压缩**（生成器写入 Uncompressed） |
| 无 WebGL 条目 | **6** | — | — | — | GoldTag → RGBA32；其余 5 个为 DOTween 编辑器图标 |
| 合计 | **87** | | | | |

其它导入开关（87 个全量）：`isReadable: 0` **全部**、`enableMipMap: 0` **全部**（无 Read/Write 与 Mip 浪费）。`textureType`：`8`(Sprite) 80、`0`(Default) 3、`2` 3、`-1` 1。`compressionQuality`：24 个 Override 中 20 个为 100、4 个静态背景为 50。

### 3.3 24 个显式 WebGL Override 明细（`overridden=1`）

| 路径 | WebGL fmt | maxSize | quality | 用途归类 | 建议（见 §5） |
|---|---|---|---|---|---|
| `Assets/StreetSkate/Art/Campaign Route Art.png` | 50 | 1024 | 100 | 关卡路线图 / UI | 保持或 6x6 |
| `Assets/StreetSkate/Art/Charge Treadle.png` | 49 | 2048 | 100 | 机关 | 保持 5x5，maxSize 可下调 |
| `Assets/StreetSkate/Art/City Rooftops/Roof coping.png` | 49 | 1024 | 100 | 建筑（平铺材质） | 保持（Point/Repeat 需求） |
| `Assets/StreetSkate/Art/Kinetic Rollers.png` | 49 | 2048 | 100 | 机关 | 保持 5x5，maxSize 可下调 |
| `Assets/StreetSkate/Art/RailSchoolHazards.png` | 50 | **4096** | 100 | 预警标志 | 保持 6x6，**maxSize 过大**（源 648×440） |
| `Assets/StreetSkate/Art/Rooftop Mechanics.png` | 50 | 2048 | 100 | 机关 | 保持 6x6 |
| `Assets/StreetSkate/Art/Scaffold Hoist Motor.png` | 49 | 1024 | 100 | 机关 | 保持 5x5 |
| `Assets/StreetSkate/Art/Stamp Bridge/Folding Panel.png` | 47 | **4096** | 100 | 机关 | **maxSize 过大**（源 1024×68） |
| `Assets/StreetSkate/Art/Stamp Bridge/Stamp Station.png` | 49 | **4096** | 100 | 机关 | **maxSize 过大**（源 472×512） |
| `Assets/StreetSkate/Art/Stamp Bridge/Stamp Target.png` | 49 | **4096** | 100 | 机关 | **maxSize 过大**（源 509×512） |
| `Assets/StreetSkate/Art/Track Tiles/Skatepark Steel.png` | 49 | 512 | 100 | 赛道（Point/Repeat） | 保持（像素对齐需求） |
| `Assets/StreetSkate/Art/Urban Comic/Home Logo.png` | 48 | 1024 | 100 | **LOGO** | 保持 4x4 |
| `Assets/StreetSkate/Art/Urban Comic/Home Poster.png` | 50 | 2048 | 100 | 主视觉海报 | 保持 6x6 |
| `Assets/StreetSkate/Art/Urban Comic/Night Static Background.png` | 51 | 2048 | 50 | 远景静态背景 | 保持 8x8 |
| `Assets/StreetSkate/Art/Urban Comic/Sundown Static Background.png` | 51 | 2048 | 50 | 远景静态背景 | 保持 8x8 |
| `Assets/StreetSkate/Art/Urban Comic/Terrace Static Background.png` | 51 | 2048 | 50 | 远景静态背景 | 保持 8x8 |
| `Assets/StreetSkate/Art/Urban Comic/Terrace Scrolling Skyline.png` | 50 | 2048 | 100 | 滚动天际线（RepeatU） | 保持 6x6 |
| `Assets/StreetSkate/Art/Urban Physics Chaos/Bucket.png` | 49 | 256 | 100 | 装饰 | 保持 |
| `Assets/StreetSkate/Art/Workshop/Workshop Parts.png` | 47 | 512 | 100 | 工坊部件 | 保持 |
| `Assets/StreetSkate/Resources/Highlight Voice/Praise Lettering.png` | 50 | 1024 | 100 | UI 文字装饰 | 保持 6x6 |
| `Assets/StreetSkate/Resources/Rooftop District/IceSpark.png` | 49 | 512 | 100 | VFX | 保持 |
| `Assets/StreetSkate/Resources/Rooftop District/Rooftop Props.png` | 50 | 2048 | 100 | 建筑/道具 | 保持 6x6 |
| `Assets/StreetSkate/Resources/Rooftop District/Rooftop Supports.png` | 51 | 2048 | 100 | 远景支撑 | 保持 8x8 |
| `Assets/StreetSkate/Resources/Rooftop District/Street Line Anchor.png` | 49 | **4096** | 100 | 装饰锚点 | **maxSize 过大**（源 384×356） |

> 数值 47/48/49/50/51 与 `TextureImporterFormat` 枚举名的对应关系**属推断**：依据是 48→`Home Logo` 166.9 kb ≈ 613×272×1 B（8bpp，即 4x4）、50→`Home Poster` 685.0 kb ≈ 1672×941×0.444 B（6x6）、51→静态背景 128.1 kb ≈ 960×540×0.25 B（8x8），三者完全自洽；47 落在 4x4 之前。**正式映射待 Editor 验证（§8-Q1）**，本报告不把它当作已确认事实。

### 3.4 57 个 Automatic 纹理完整分组（全部 `overridden=0 / fmt=-1 / WebGL max=2048`）

| 目录 | 数量 | 文件 |
|---|---|---|
| `Assets/StreetSkate/Art/City Rooftops/` | 15 | Brick bay.png, Brick infill.png, Capped bay.png, End bay.png, Long roof puddle.png, Night sky.png, Night skyline.png, Roof ice patch.png, Service bay.png, Sun disc.png, Sundown sky.png, Sundown skyline.png, Terrace sky.png, Terrace skyline.png, Window bay.png |
| `Assets/StreetSkate/Art/Urban Comic/` | 12 | Blank bay.png, Capped bay.png, Dock grille.png, Double bay.png, End bay.png, Foundry Mark.png, Harbor Mark.png, Home Skater.png, Night Mark.png, Sundown Mark.png, Terrace Mark.png, Wide bay.png |
| `Assets/StreetSkate/Art/Urban Physics Chaos/` | 12 | Air Conditioner.png, Border Dash.png, Cable terminal.png, Container.png, Crane boom.png, Crane tower.png, Incoming Skateboard.png, Particle Soft.png, Steam Core.png, Steam manifold.png, Steel Beams.png, Zone.png |
| `Assets/StreetSkate/Resources/Urban Comic/` | 8 | Control Jump/Left/Manual/Right.png, Cut Plate.png, Hazard Stripe.png, Motion Shard.png, Star.png |
| `Assets/StreetSkate/Art/Rail Variants/` | 4 | Gate Shutter.png, Platform Panel.png, Rail Beam.png, Rail Cap.png |
| `Assets/StreetSkate/Art/Track Tiles/` | 2 | Detail_ArrowRight.png, Detail_Hazard.png |
| `Assets/StreetSkate/Art/Home/` | 1 | Skate ink.png |
| `Assets/StreetSkate/Art/Icons/` | 1 | Rooftop Board.png |
| `Assets/TJ-WASM-SDK-V2/Runtime/minigame-default/images/` | 1 | background.jpg |
| `Assets/TapTapMiniGame/Runtime/minigame-default/images/` | 1 | background.png |

### 3.5 6 个无 WebGL 平台条目

| 路径 | 是否进运行时包 | 备注 |
|---|---|---|
| `Assets/StreetSkate/Art/GoldTag.png` | **是（16.6 kb，被引用 8501 次）** | `platformSettings` 仅 Default/Standalone/iPhone/Android；Default `textureCompression: 0` → **RGBA32**。**本波最关键单点** |
| `Assets/Plugins/Demigiant/DOTween/Editor/Imgs/DOTweenIcon.png` | 否（Editor 图标） | 忽略 |
| 同上 `DOTweenMiniIcon.png` / `Footer.png` / `Footer_dark.png` / `Header.jpg` | 否 | 忽略 |

---

## 4. Sprite Atlas 与重复打包

### 4.1 `Facade Comics.spriteatlas` 逐字段（已读全文 88 行）

| 字段 | 值 | 影响 |
|---|---|---|
| `m_EditorData.textureSettings.textureCompression` | `0` | 图集纹理压缩模式（数值语义待 Editor 验证） |
| `m_EditorData.textureSettings.generateMipMaps / readable / sRGB` | `0 / 0 / 1` | 无 mip、不可读、sRGB，合理 |
| **`m_EditorData.platformSettings`** | **`[]`（空）** | **无 WebGL / Android 任何平台 Override → 格式完全随全局默认漂移** |
| `packingSettings.padding / enableRotation / enableTightPacking / enableAlphaDilation` | `4 / 0 / 0 / 0` | 见 §4.3 空白率 |
| `bindAsDefault` | `1` | 期望打包后替代源 sprite |
| `isAtlasV2` | `0`（V1 Atlas） | V1 对源纹理剔除不如 V2 彻底 |
| `cachedData` | `{fileID: 0}` | 无缓存图集纹理 |
| `packables` / `m_PackedSprites` | 11 个（`type: 3`，`fileID: 21300000`） | 全部指向 `Assets/StreetSkate/Art/Urban Comic/*.png` |
| `m_PackedSpriteNamesToIndex` | Harbor Mark / Capped bay / End bay / Terrace Mark / Foundry Mark / Wide bay / Sundown Mark / Blank bay / Night Mark / Dock grille / Double bay | — |
| `m_RenderDataMap` | `{}` | 空 |

**11 个 packable guid → 文件（已逐条反查 `.meta`）**：`Wide bay.png`、`Double bay.png`、`Dock grille.png`、`Blank bay.png`、`Capped bay.png`、`End bay.png`、`Terrace Mark.png`、`Foundry Mark.png`、`Harbor Mark.png`、`Sundown Mark.png`、`Night Mark.png`（均在 `Assets/StreetSkate/Art/Urban Comic/`）。

### 4.2 重复打包判定 —— **确认存在**

第 4 份 Build Report 明细（同一份报告里同时出现）：

| 条目 | 大小 | 说明 |
|---|---|---|
| `Built-in Texture2D: sactx-0-512x1024-ASTC 6x6-Facade Comics-d00a0c46` | **229.9 kb** | 打包后的图集纹理 |
| `Assets/StreetSkate/Art/Urban Comic/Facade Comics.spriteatlas` | 1.5 kb | 图集资产本身 |
| `Terrace Mark.png` / `Sundown Mark.png` / `Night Mark.png` | 各 0.7 kb | packable 源纹理 |
| `Harbor Mark.png` / `Foundry Mark.png` | 各 0.6 kb | packable 源纹理 |
| `Double bay.png` / `Dock grille.png` / `Capped bay.png` / `Blank bay.png` / `Wide bay.png` / `End bay.png` | 各 0.5 kb | packable 源纹理 |

即：**11 个源纹理合计 ≈ 6.2 kb 与 229.9 kb 图集纹理同时进包**。`bindAsDefault: 1` 未把源纹理完全剔除（V1 Atlas + `cachedData: 0` 的典型行为），且 `Facade *.asset`（Tile，`MonoBehaviour`）直接引用源 Sprite。体积量级不大，但会多出资源引用 / 潜在额外材质与 draw call，属**确定性可清理项**。

同时：`Assets/StreetSkate/Art/City Rooftops/` 下另有 `Brick bay.png / Capped bay.png / End bay.png / Service bay.png / Window bay.png`（各 9.9 kb 进包）与 `Urban Comic/` 的同名 `Capped bay.png / End bay.png`（各 0.5 kb）——**两组同名但内容不同的 bay 纹理并存**，见 §7。

### 4.3 图集空白率（估算）

| sprite | 源尺寸 | 像素 |
|---|---|---|
| Wide bay / Double bay / Dock grille / Blank bay / Capped bay / End bay | 各 160×128 | 6 × 20,480 = 122,880 |
| Terrace / Foundry / Harbor / Sundown / Night Mark | 各 256×112 | 5 × 28,672 = 143,360 |
| **合计 sprite 像素** | | **266,240** |
| **图集 512×1024** | | **524,288** |
| **填充率 / 空白率（估算）** | | **50.78% / 49.22%** |

ASTC 6x6 图集 229.9 kb 中约一半像素为空白。**口径③估算**：若能收紧到 ~384×768 或开启 tight packing/rotation，理论可省约 100–115 kb 构建资源；但未构建实测，且必须保持 `padding: 4` 与 sprite 边界不变，故标「估算」。

---

## 5. 按用途分类的 ASTC 建议表（Wave 2 方案，本波不改）

### 5.1 分类原则（对齐主理人给的分级）

| 用途 | 目标块尺寸 | 理由 |
|---|---|---|
| 玩家 / LOGO / UI / 预警标志 | **ASTC 4x4 或 5x5** | 高频注视、锐利边缘、文字与小图标，块伪影最易察觉 |
| 建筑 / 机关 / 赛道纹理 | **ASTC 6x6** | 中距离观看，6x6 是画质/体积平衡点 |
| 普通背景 / 远景装饰 | **ASTC 6x6 或 8x8** | 大面积低频内容，8x8 可接受 |
| 需无损 / 像素读取 / 特殊采样 | **不要改**（见 §5.3） | — |

### 5.2 逐类建议表

| 类别 | 代表路径（完整清单见 §3.3 / §3.4） | 现状（第 4 份实测/反推） | 建议 | 优先级 | 风险 |
|---|---|---|---|---|---|
| **LOGO / 主视觉** | `Urban Comic/Home Logo.png`(fmt48)、`Home Poster.png`(fmt50)、`Home/Skate ink.png`(Auto) | 已 ASTC 4x4 / 6x6；Skate ink 为 Automatic→未压缩 | 保持；`Skate ink.png` 补 WebGL Override **ASTC 4x4/5x5** | P1 | 低 |
| **UI / 预警标志 / 文字** | `Resources/Urban Comic/*`(8, Auto)、`Highlight Voice/Praise Lettering.png`(fmt50)、`RailSchoolHazards.png`(fmt50)、`Track Tiles/Detail_*`(Auto) | 多为 Automatic→RGBA32 未压缩 | 补 WebGL Override **ASTC 4x4**（`Detail_ArrowRight` 被引用 3115 次，收益放大） | **P0** | 低 |
| **玩家 / 角色** | `Urban Comic/Home Skater.png`(Auto)、`Harbor/*.asset`(内嵌 RGBA32) | Home Skater 未压缩；Harbor 内嵌不可被导入设置覆盖 | Home Skater → **ASTC 4x4**；Harbor 见 §5.3「不要改」+ §9 单独方案 | P1 | 中 |
| **建筑立面 / 窗户 / 屋顶 / 墙体** | `City Rooftops/*`(15, Auto)、`Urban Comic/* bay.png`(Auto)、`Rail Variants/*`(4, Auto) | Automatic→未压缩 | 补 WebGL Override **ASTC 6x6**；平铺材质类见 §5.3 | **P0** | 低 |
| **机关 / 赛道纹理** | `Rooftop Mechanics.png`、`Charge Treadle.png`、`Kinetic Rollers.png`、`Stamp Bridge/*`、`Skatepark Steel.png`、`Roof coping.png` | 已 ASTC 5x5/6x6 | 保持；`Skatepark Steel` / `Roof coping` 因 Point+Repeat 采样保留 | P2 | 低 |
| **普通背景 / 远景** | `Night/Sundown/Terrace Static Background.png`(fmt51)、`* sky.png` / `* skyline.png`(Auto)、`Terrace Scrolling Skyline.png`(fmt50)、`Urban Physics Chaos/*`(12, Auto) | 静态背景已 8x8；sky/skyline/装饰为 Automatic→未压缩 | sky/skyline/远景装饰 → **ASTC 8x8**；滚动天际线保持 6x6 | **P0** | 低 |
| **LOGO/图标（SDK / 编辑器）** | `Icons/Rooftop Board.png`、`DOTween/Editor/Imgs/*` | Auto / 不进包 | 图标 → ASTC 4x4；DOTween 编辑器图标忽略 | P2 | 低 |
| **`GoldTag.png`** | `Assets/StreetSkate/Art/GoldTag.png` | **无 WebGL 条目 → RGBA32 16.6 kb，引用 8501 次** | **补 WebGL 平台条目并设 ASTC 4x4**（或 6x6），口径③估算 16.6 kb → ~1.8–7.2 kb | **P0** | 低 |

> 所有收益均为**估算**（口径③），未经构建 / 真机实测。真正收益需 Wave 2 落改后由 engineering-lead 重新构建比对 Build Report。

### 5.3 「不要改」清单（明确列出 + 理由）

| 路径 / 对象 | 不要改的内容 | 理由 |
|---|---|---|
| `Packages/com.unity.render-pipelines.universal/Runtime/2D/Data/Textures/FalloffLookupTexture.png` | 勿改压缩格式 / 勿删除 | URP 2D 光源 **falloff 查找表（LUT）**，线性精确采样；512×512 RGBA32 未压缩是 URP 既定要求，压缩会引入 banding 与光照错误。且属 PackageCache 只读包，工程侧改 `.meta` 无效 |
| `Assets/StreetSkate/Art/City Rooftops/Brick infill.png` | 勿改 `sRGBTexture=0` / `alphaSource=None` / `wrapMode=Repeat` / `npotScale` | 作为 `Masonry.mat` 的 `mainTexture` 平铺遮罩，线性数据纹理、无 alpha、Repeat 采样；`CampaignCityArt.EnsureInfill` 显式依赖这些设置。**是否可把 `Uncompressed` 换成 ASTC 6x6 属于「可评估」而非「直接改」**，须先验证平铺接缝（§8-Q6） |
| `Assets/StreetSkate/Art/Track Tiles/Skatepark Steel.png`、`City Rooftops/Roof coping.png` | 勿改 `FilterMode.Point` / `wrapModeU=Repeat` / `maxTextureSize` / `npotScale=None` | 像素对齐的赛道与屋檐平铺材质，Point 采样下块压缩易出接缝；这四项是正确性约束 |
| `Assets/StreetSkate/Resources/Rooftop District/Rooftop Props.png`、`Rooftop Supports.png`、`Street Line Anchor.png` 的多 Sprite 切片 | 勿改 `spriteAlignment=Custom` / `spritePivot` / `spritePixelsPerUnit=128` | 由 `CampaignTrackBaker.TrackDecal` 与 `CampaignCityArt.ReferenceSprites` 按精确 pivot 取子图，改动会错位 |
| `Assets/StreetSkate/Harbor/*.asset`（8 个内嵌 Texture2D/Sprite） | **勿尝试用 TextureImporter / WebGL Override 改格式** | 这些是 `.asset` 内**序列化**的 Unity 对象（`Texture2D:` / `Sprite:`），不经过导入管线，设置无效；且 `m_IsReadable: 1` 与角色部件动画的像素级绘制相关。**若需压缩须另立方案（§9），且必须 Editor 内重建资产** |
| `CampaignNativeArtwork.cs:50`、`RooftopComicMigration.cs:552/564/608` 的 `new Texture2D(...)` | 勿改 | 编辑器期临时像素缓冲，用于 `GetPixels`/`ReadPixels`/`EncodeToPNG` 后销毁，不落盘不进包，且**必须保留未压缩以支持像素读取** |
| `CampaignRenderMesh.cs:92-95` 的 `m_IsReadable = false` | 勿改 | 已是 Mesh 侧正确优化（团队已完成项） |
| 任何 `ProjectSettings.asset` 的 `webGLCompressionFormat: 2` | 勿当作纹理设置改动 | 它是构建 Brotli 压缩，与本议题无关 |

### 5.4 生成器 `TextureImporterCompression.Uncompressed` 逐处判定（7 处，只给方案不改代码）

| # | 文件:行 / 方法 | 作用纹理 | 是否合理 | 修复方案（Wave 2） |
|---|---|---|---|---|
| 1 | `CampaignCityArt.cs:85` `EnsureInfill`（构造函数调用） | `City Rooftops/Brick infill.png` | **部分合理**：Repeat + linear + 无 alpha 是必需的；但 `Uncompressed` 非必需 | 保留其余设置；把 `textureCompression` 由 `Uncompressed` 改为 `Compressed` 并加 **WebGL Override ASTC 6x6**；**须先验证平铺接缝**（§8-Q6）。风险中 |
| 2 | `CampaignCityArt.cs:449` `LoadSprite`（`LoadTile` 534 → 5 个 bay；`Build` 361/376/400 → sky / skyline / Sun disc） | `City Rooftops/` 的 `Window/Brick/End/Service/Capped bay.png`、`* sky.png`、`* skyline.png`、`Sun disc.png` 等 | **不合理**：全是 Sprite（FullRect），无像素读取 / 特殊采样 | 去掉 `Uncompressed`，改 `Compressed` + 按用途补 WebGL Override（建筑 6x6、天空/远景 8x8）。**同时注意 `LoadSprite` 仅在 `sprite == null` 分支写入，重跑生成器不会纠正既有 `.meta`** → 需一次性批量重写 57 个 Automatic 的 WebGL 条目 |
| 3 | `CampaignTrackBaker.cs:213` `TrackMaterial` | `Track Tiles/Skatepark Steel.png` | **部分合理**：Point + Repeat + max 512 需保留；`Uncompressed` 可评估 | 保留 Point/Repeat/512/npotScale；`Uncompressed`→`Compressed` + ASTC 6x6，须验证 Point 采样下的块伪影。风险中 |
| 4 | `CampaignTrackBaker.cs:255` `TrackDecal` | `Track Tiles/Detail_Hazard.png`、`Detail_ArrowRight.png` | **不合理**：纯 decal Sprite，128×128，无像素读取；且 `Detail_ArrowRight` 被引用 3115 次 | 去 `Uncompressed` → `Compressed` + **ASTC 4x4**；保留 `spriteAlignment=Custom` / `spritePivot` / `spritePixelsPerUnit=128`。风险低、收益放大 |
| 5 | `CampaignTrackBaker.cs:284` `RoofMaterial` | `City Rooftops/Roof coping.png` | 同 #3 | 同 #3 |
| 6 | `RooftopComicMigration.cs:645-646` `ConfigureImage` | `Urban Comic/` 全部 PNG + `Resources/Urban Comic/` 全部 PNG；**仅** `Home Poster.png` 与 `*Static Background.png` 用 `Compressed` | **部分不合理**：11 个 facade / 5 个 Mark / Home Logo / Home Skater / 8 个控制图标都用 `Uncompressed` | 把条件改为「除确需无损者外一律 `Compressed`」，并补 WebGL Override（facade 与 Mark 已进图集，可用 6x6；UI 图标 4x4）；保留 `Compressed` 的三张背景与 `Home Poster`。注意 `ConfigureImage` 由 `RooftopComicMigration.cs:52/53/58/112` 调用，改动需同步（见复用报告 §8） |
| 7 | `RooftopComicMigration.cs:664` `ConfigureSkylineTexture` | `Urban Comic/Terrace Scrolling Skyline.png`（`SharedSkyline`，另 `:52` 对 `* Scrolling Skyline`） | **不合理**：滚动背景 `textureType=Default` + `wrapModeU=Repeat`，无像素读取 | 去 `Uncompressed` → `Compressed` + ASTC 6x6；须验证水平 Repeat 无缝。风险中 |

> 补充：`CampaignStampBridges.cs:121 LoadSprite`、`CampaignRouteArt.cs:17` 只读图集 Sprite，**不写导入设置**，无需改动。`CampaignNativeArtwork.cs` 是运行时生成 Mesh/顶点色，不写纹理导入器。

---

## 6. Max Size / Alpha / ReadWrite / Mip / 图集空白 问题清单

| 问题 | 具体项 | 证据 | 建议 | 风险 |
|---|---|---|---|---|
| **WebGL Max Size 过大（5 个 4096）** | `RailSchoolHazards.png`(源 648×440)、`Stamp Bridge/Folding Panel.png`(1024×68)、`Stamp Station.png`(472×512)、`Stamp Target.png`(509×512)、`Resources/Rooftop District/Street Line Anchor.png`(384×356) | `.meta` WebGL `maxTextureSize: 4096` vs PNG header 实测尺寸 | 下调到最接近的 2 的幂（512 / 1024），**不改变实际像素**（源图均小于目标值） | 低 |
| **57 个 Automatic 的 Max Size 全为 2048，远大于源图** | 如 `Detail_ArrowRight.png` 128×128、`GoldTag.png` 64×64、`Gate Shutter.png` 128×128 | `.meta` vs PNG header | 随补 WebGL Override 一并下调到 256/512；属配置卫生，**不直接减小当前构建体积** | 低 |
| **`GoldTag.png` 无 WebGL 平台条目 + Default 平台 `textureCompression: 0`** | 见 §3.5 | `.meta` 全文 | **P0 补条目**；这是「全局 ASTC 未覆盖」的最典型单点 | 低 |
| **透明通道 / alpha** | 多个 Sprite `.meta` 为 `alphaIsTransparency: 1`（如 `GoldTag.png`、`Home Logo.png`），生成器 `LoadSprite`/`TrackDecal` 显式置 `true`；`Brick infill.png` 为 `alphaSource: None`（正确） | `.meta` / 源码 | 无需批量改动；仅对**确为全不透明**的建筑/背景纹理考虑 `alphaSource: None` 以省通道（须逐张目视确认，**未验证不做**） | 中 |
| **Read/Write Enabled** | 87 个导入纹理全部 `isReadable: 0` ✔；但 **Harbor 8 个内嵌 `.asset` 全部 `m_IsReadable: 1`** | `.meta` / `.asset` YAML | 导入纹理侧无问题；Harbor 内嵌纹理需 Editor 内确认是否可关闭（见 §9） | 中 |
| **Mip Maps** | 87 个导入纹理全部 `enableMipMap: 0` ✔；图集 `generateMipMaps: 0` ✔；Harbor `m_MipCount: 1` ✔ | `.meta` / `.spriteatlas` / `.asset` | 无问题，保持 | — |
| **sRGB / 线性** | 绝大多数 `sRGBTexture: 1`；`Brick infill.png` 为 `0`（线性数据纹理，正确）；图集 `sRGB: 1` | `.meta` | 保持；勿把 `Brick infill` 改回 sRGB | 低 |
| **图集空白 49.22%（估算）** | 512×1024，源 sprite 仅 266,240 px | 尺寸计算 | Wave 2 评估 `enableTightPacking` / `enableRotation` 或收紧图集尺寸；**必须保持 `padding: 4` 与 sprite 边界** | 中 |
| **图集重复打包** | 11 个源 `.png` + 229.9 kb 图集纹理同时进包 | 第 4 份 Build Report 明细 | 排查 `Facade *.asset`(Tile) 对源 Sprite 的强引用，改为引用图集 Sprite / 或升级 V2 Atlas（**需 Editor 验证渲染一致性**） | 中 |
| **压缩质量 100** | 24 个 Override 中 20 个 `compressionQuality: 100` | `.meta` | 对 6x6/8x8 背景可评估降至 50（与三张静态背景一致），收益与画质需实测 | 中 |

---

## 7. 重复纹理 / Sprite / Material / Mesh 清单

> **判定方法**：按内容 MD5 + 引用关系 + Build Report 实际参与构建情况，**不按文件名或大小猜测**。

| 类型 | 结论 | 明细 |
|---|---|---|
| **完全相同的纹理** | **0 组** | 87 个图片源文件 MD5 全不相同；`.asset` / `.mat` / `.prefab` / `.anim` 亦各 0 组完全相同 |
| **近似 / 同名重复（重点）** | **2 组**，需人工比对 | ① `City Rooftops/Capped bay.png`(3469 B, 进包 9.9 kb) vs `Urban Comic/Capped bay.png`(836 B, 进包 0.5 kb)；② `City Rooftops/End bay.png`(1358 B, 9.9 kb) vs `Urban Comic/End bay.png`(815 B, 0.5 kb)。**内容不同（MD5 不同）**，属「同类建筑两套分辨率资产并存」，是 §5 / 复用报告的合并候选，但**不得按文件名判为重复删除** |
| **三张静态背景** | **不是重复**，但高度近似 | `Night / Sundown / Terrace Static Background.png` 源尺寸均 960×540、构建内均 **128.1 kb**、源 MD5 不同（`db1a129b` / `2b1c8f60` / `e839dba2`）→ 三种配色变体。可考虑「共用一张灰度/基图 + 运行时 tint」以省 2×128.1 kb，**但会改变色调实现，须先做视觉 A/B**（估算口径③ ~256 kb，未实测） |
| **重复 Material** | 0 组相同 `.mat` 文件；但 **15320 个 SpriteRenderer 的 `m_Materials` 大量引用同一内置材质 guid `a97c105638bdf8b4a8650670310a4cd3`（Sprites/Default）** | 属重复**序列化字段**而非重复资产，见复用报告 §6 |
| **重复 Sprite 引用** | **15320 个 `m_Sprite` 引用，仅 50 个不同 guid**：`GoldTag.png` **8501** 次、`Detail_ArrowRight.png` **3115** 次、`Detail_Hazard.png` 682、`Rail Cap.png` 490、`Rooftop Mechanics.png` 310、`Service/Brick/Capped bay.png` 各 230、`Cable terminal.png` 226、`Rooftop Props.png` 203 等 | 美术高度重复 → 复用报告 §5 的数据表驱动方案依据 |
| **重复 Mesh** | 0 组完全相同 `.asset`；`Campaign/Track Geometry/` 63 个 Mesh `.asset`（口径① 19,193.1 KB / 口径③ Meshes 9.3 mb）结构为 20 `<Stage>.asset` + 20 `<Stage> Masonry.asset` + 20 `<Stage> Street Line.asset` 左右 | 顶点精简已完成（团队既有成果），本波不再动；是否存在**同拓扑不同颜色**的近似 Mesh 需 Editor 比对顶点/索引数组（§8-Q9） |
| **重复 Sprite（内嵌）** | `Harbor/` 8 个 `.asset` 内嵌 `Sprite:` / `Texture2D:`，MD5 各不相同 | 角色部件，各不同，非重复；但格式统一为 RGBA32 + `m_IsReadable: 1`，见 §2.3(g) |
| **重复图集** | 全工程仅 **1 个** `.spriteatlas`（`Facade Comics.spriteatlas`） | 无重复图集；但存在「图集 + 源纹理」双重打包，见 §4.2 |

---

## 8. 待 Editor 验证的查询项清单（**交主理人中转 engineering-lead**）

> 本团队仅 `engineering-lead` 独占 Unity MCP Editor 权限。以下项**离线无法确认，本报告未作猜测**，请逐项回读后回填。

| ID | 查询项 | 建议 Editor 侧操作 | 为何必须由 Editor 确认 |
|---|---|---|---|
| **Q1** | `TextureImporterFormat` 数值 **47 / 48 / 49 / 50 / 51** 对应的枚举名；`textureCompression` 0/1 与 `TextureImporterCompression` 的对应；`textureFormat: 4` 是否 `RGBA32` | `[Enum]` 反射 `UnityEditor.TextureImporterFormat`，或用 `AssetImporter.GetPlatformTextureSettings("WebGL")` 打印 `format` 名称 | 本机 PowerShell 程序集反射被安全策略拦截；离线只能靠体积自洽推断 |
| **Q2** | `ProjectSettings.asset:509` `m_BuildTargetDefaultTextureCompressionFormat[WebGL].m_Format = 3` 对应的枚举名（是否 ASTC） | `PlayerSettings.GetDefaultTextureCompressionFormat(BuildTargetGroup.WebGL)` 或 Editor 源码反射 | 决定 57 个 Automatic 纹理的兜底行为 |
| **Q3** | **87 个纹理在 WebGL 平台下实际导入后的 `TextureFormat`**（重点：57 个 `overridden=0`、6 个无 WebGL 条目、`GoldTag.png`） | 切 `BuildTarget.WebGL` 后对每个 `Texture2D` 读 `texture.format`，或用 `TextureImporter.GetPlatformTextureSettings` + `EditorUtility` 导出清单 | 本报告的体积反推只是**推断**；DXT5 警告定论依赖此项 |
| **Q4** | `Facade Comics` 图集纹理在**当前 WebGL 平台下重新打包后**的实际格式；以及切换平台 / 清 Library 缓存后是否稳定为 ASTC 6x6 | `SpriteAtlas` 打包预览 / `AssetDatabase.ImportAsset(..., ForceUpdate)` 后读 `sactx` 纹理格式 | `platformSettings: []` 意味着格式未固化，是 ① 号嫌疑的根因 |
| **Q5** | `Built-in Texture2D: Splash Screen Unity Logo`（2.7 mb）与 URP `UICheckMark.png` 在 WebGL 构建里的 `TextureFormat` | Build Report 资源检查 / 运行时 `Texture2D.format` 打印 | ② 号嫌疑；若为 `RGBA_DXT5_UNorm` 则直接解释 Android 端解压警告 |
| **Q6** | `Brick infill.png` / `Skatepark Steel.png` / `Roof coping.png` / `Terrace Scrolling Skyline.png` 改 `Compressed + ASTC` 后**平铺接缝、Point 采样、alpha 边缘**是否可接受 | 逐张 WebGL Override 试设 + 截图对比 | §5.3 标为「可评估」的四处，不能凭推断直接放行 |
| **Q7** | `Harbor/*.asset` 内嵌 Texture2D 的 `m_IsReadable: 1` 是否可关闭；是否有可行的压缩重建路径 | Editor 内检视资产 + 重建测试 | 内嵌对象不经过导入管线，离线只能描述现状 |
| **Q8** | 真机运行时 DXT5 警告**具体纹理名**（需带资源名的日志 / `Texture2D.name` 打印），以及测试包与最后一次构建的哈希对应关系 | 真机日志 + 包版本核对 | **离线数据无法定位警告指向哪张纹理**（§2.5 诚实声明） |
| **Q9** | `unity-sdk/texture.js` 的 `UseDXT5="$UseDXT5$"` 在实际导出包里被替换成什么；运行时是否真的进入 `dds` 分支 | 检查导出产物里 `texture.js` 的替换结果 / 运行时断点 | SDK 动态纹理路径，`USED_TEXTURE_COMPRESSION=false` 下推测不触发，但未实证 |
| **Q10** | 63 个 `Track Geometry/*.asset` 是否存在同拓扑 / 同顶点不同颜色的近似 Mesh | Editor 内比对 `Mesh.vertices` / `triangles` / `colors` 数组 | 离线 MD5 全不同，无法判断几何近似 |

---

## 9. Wave 2 变更清单（**本波只给方案，未落改**）

| 优先级 | 变更 | 涉及文件 | 预期收益 | 口径 | 风险 | 前置 |
|---|---|---|---|---|---|---|
| P0 | 给 `Facade Comics.spriteatlas` 补 **WebGL 平台 Override：ASTC 6x6**（`/ 按用途选块`），把格式从「随全局默认漂移」固化 | `Facade Comics.spriteatlas` | 消除 ① 号 DXT5 嫌疑复发；图集 229.9 kb 基本不变 | ③ | 低 | Q1/Q4 |
| P0 | 为 **57 个 Automatic 纹理 + `GoldTag.png`** 批量补 WebGL `overridden=1` + 按 §5 分类的 ASTC 块尺寸 + 合理 `maxTextureSize` | 58 个 `.png.meta` | 估算③：未压缩→ASTC 后，仅明细中可量化的 ~20 张合计约 **2.0 mb → 0.5–0.8 mb**（**估算，未实测**） | ③ | 低–中 | Q1/Q3/Q6 |
| P0 | 修改生成器 7 处 `Uncompressed`（§5.4），**并同步一次性重写既有 `.meta`**（`LoadSprite` 只在 `sprite==null` 分支写设置，重跑生成器不会自愈） | `CampaignCityArt.cs`、`CampaignTrackBaker.cs`、`RooftopComicMigration.cs` | 防止下次烘焙把 WebGL Override 冲掉 | — | 中 | Q6 |
| P1 | 清理 11 个 packable 源纹理与图集纹理的双重打包（排查 `Facade *.asset` Tile 引用 / 评估 V2 Atlas） | `Facade *.asset`(6)、`.spriteatlas` | 估算③ ~6 kb + 潜在 draw call | ③ | **中**（渲染一致性需验证） | Q4 |
| P1 | 下调 5 个 4096 与 57 个 2048 的 `maxTextureSize` 到实际尺寸 | 62 个 `.meta` | 配置卫生，不改变当前像素 | — | 低 | — |
| P1 | 图集打包参数收紧（`enableTightPacking` / `enableRotation` / 图集尺寸），保持 `padding: 4` | `.spriteatlas` | 估算③ 100–115 kb（空白率 49.22%） | ③ | 中 | Q4 |
| P2 | 评估三张 Static Background 共用基图 + tint | 3 个 PNG + 相关材质 | 估算③ ~256 kb | ③ | **高**（改变配色实现，需视觉 A/B） | — |
| P2 | Harbor 8 个内嵌 `.asset` 压缩重建 / 关闭 `m_IsReadable` | `Harbor/*.asset` | 估算③ ~0.4–0.5 mb（538 KB RGBA32 → ASTC） | ③ | **高**（角色部件像素级绘制 + 需 Editor 重建） | Q7 |
| — | **明确不做** | — | Splash Screen 相关内容（Personal 授权限制）、URP 包内 `FalloffLookupTexture`、WASM 分包 / CDN / 本地资源模式切换 | — | — | 硬约束 |

---

## 10. 风险与口径声明

- 本报告**全部结论基于离线文本 / 二进制扫描**，`Editor.log` 四份 Build Report 是 Editor 已产生的实测记录；但**本报告自身未执行任何构建、导出或真机测试**。
- 凡标「估算」者（图集空白收益、ASTC 收益、内嵌纹理压缩收益）均**未经构建 / 真机实测**，不得当作已达成优化结果。
- `Editor.log` 在审计期间被追加，四份报告用顺序编号而非绝对行号引用。
- §2.5 关于 DXT5 警告来源的排序是**基于证据强度的推断**，其中「当前真机包里是否仍存在 DXT5 纹理」**未定论**，以 §8-Q3/Q5/Q8 为准。
- 本波**未修改**任何 `.meta` / 导入设置 / SpriteAtlas / Material / Prefab / 生成器 / 运行时代码；仅新增本报告与 `perf-art-reuse-spec.md` 两份文档。
- 与引擎渲染能力相关项（ASTC 在 WebGL2 / Android WebView 的支持范围、图集 V2 行为）建议经主理人与 `engineering-lead` 核对后再落 Wave 2。
