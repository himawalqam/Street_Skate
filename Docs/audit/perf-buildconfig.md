# 《禁忌力学》WebGL 构建配置与运行时依赖排查（T4 · Wave 1 · 只读）

- 任务：T4「资源复用与启动性能专项优化」——构建配置 / 运行时依赖杂项排查（Wave 1：只读排查 + 出报告 + 出变更清单，**不落改**）
- 负责：`release-ops-lead`（路远行），向 `team-lead` 交付
- 工程：`E:/PrivateFile/UnityProject/Street_Skate`，Unity 2022.3.62f3c1 / URP 14.0.12 / TapTap Unity WebGL 小游戏 / **本地资源模式**
- 基线：Git HEAD `4176642`（「更改压缩格式为ASTC」）；排查开始时工作区干净（排查期间其他成员产出的未跟踪报告/Editor 脚本不属本波改动，本波**未提交 Git**）
- 平台实测（主理人提供）：game.zip 18.8 MB、压缩后首资源包 12.95 MB、WASM 5.26 MB、平均启动 14.18 s（首资源下载 8.83 s + WASM 下载 5.47 s + callMain 1.49 s）、达标线 8.5 s
- 证据来源：`ProjectSettings/*.asset`、`Assets/TapTapMiniGame/Editor/MiniGameConfig.asset`、`Packages/manifest.json` / `packages-lock.json`、`.asmdef` / `.dll.meta`（PluginImporter）、`Library/Bee/PlayerScriptAssemblies/`、`Library/LastBuild.buildreport`（14.5 MB）、`C:/Users/Test/AppData/Local/Unity/Editor/Editor.log`（4,064,418 B，5 份 Build Report）、`E:/PrivateFile/OutPutFile/Sreet_Skate/` 实际构建产物、C# 源码与 `.meta` GUID 引用扫描
- 本波硬约束：**未进 PlayMode、未构建、未导出 WebGL、未上传 TapTap、未提交 Git；未配置 CDN、未开 WASM 分包、未改 `CampaignStageDistribution.cs` 远程模式；未改变玩法/物理/预警/碰撞/画质/广告/音频/存档；未盲目移除任何 SDK、程序集、DLL 或 link.xml 保护项；未使用 Unity MCP Editor 查询权限（仅离线分析）**
- 分工边界：Other Assets / 20 关 Prefab / 贴图图集 / Mesh 的构成与复用分析见同批 `Docs/audit/perf-other-assets.md`（engineering-lead 等），本报告**不重复**其结论，只在根因链上交叉引用。

---

## 0. 结论速览与发布门控判定

| # | 结论 | 证据强度 |
|---|---|---|
| 1 | **NuGet / Roslyn 等编辑器依赖没有被错误打包进 WebGL 运行时**。`Assets/Plugins/NuGet` 45 个 DLL（约 17.77 MiB）全部通过 `defineConstraints` 或 `Any=0/Editor=1` 排除；`Library/Bee/PlayerScriptAssemblies` 31 个 WebGL 玩家程序集中零 NuGet 程序集；Editor.log 构建阶段零 NuGet 程序集名 | **实测**（四重独立证据交叉验证） |
| 2 | **link.xml 无滥用、无需删减**：项目侧为「类型级 preserve」，SDK 侧为 5 条 SDK 自带「整程序集 preserve」；其中 1 条指向 editor-only 程序集（对 Player 构建为 no-op）。**全部保留**，尤其 `Assembly-CSharp` 的 22 个 `StreetSkate.Rooftop* / *Hazard` 类型是未来远程 AssetBundle 模式的反射可达性保障 | **实测 + 源码验证** |
| 3 | **Resources 目录本身很干净**：36 个项目自有 Resources 资产全部有 `Resources.Load*` 或 GUID 强引用，无孤兒/无用资产；直接 Resources 资产的构建体积仅 **710.2 KB（0.694 MiB，含 2 个 URP DebugUI 内置 Resources prefab）** | **实测**（Editor.log 最新 Build Report） |
| 4 | **真正的强引用体积在「传递引用」**：20 个 `Campaign Stages/*.asset` 通过 `[SerializeField] GameObject stagePrefab` 把 20 关 Prefab（**21.802 MB**）全部拉进 `resources.assets`（35.88 MB）。这是本地资源模式的固有代价，**本波硬约束禁止改动** | **实测**（交叉引用 `perf-other-assets.md`） |
| 5 | **发现一项高优先级配置风险**：实际 WASM 初始堆为 **768 MB**（`framework.js` 中 `INITIAL_MEMORY=805306368`），由 TapTap `MiniGameConfig.ProjectConf.MemorySize: 768` 经 `-s TOTAL_MEMORY=768MB` 覆盖 Unity 的 `webGLInitialMemorySize: 32`；TapTap SDK 源码自警「UnityHeap 大于 500M 时 32 位 Android 与 iOS 普通模式较大概率启动失败」 | **实测**（产物反查 + SDK 源码） |
| 6 | 未发现重复字体图集 / 重复 Sprite Atlas / 重复 TMP Font Asset；发现 **3 个完全同内容的材质实例** 与 **≈0.2 MB URP Debug UI/Debug Shader 自动打包**（收益量级很小） | **实测** |
| 7 | **非 Development Build**（`DevelopBuild:0` / `ScriptDebugging:0` / `AutoProfile:0` / Editor.log「Development」0 次）；Unity 侧压缩为 **Disabled**，Brotli 由 TapTap 转换工具 `compressDataPackage:1` 完成；`webGLDebugSymbols:1` 产出 6.28 MiB `webgl.symbols.json`，**当前 game.zip 未携带**（`packOptions.ignore` 排除 `.symbols.unityweb`），但已存在的 `game_wasm_split.zip` 携带了 1.47 MB 压缩符号 | **实测**（zip 内容清单） |

### 发布门控判定（go / no-go）

> **NO-GO（当前构建不应上线）**，理由：平台实测平均启动 **14.18 s > 8.5 s 达标线**，属未清 Blocker。按发布门控规则「Blocker 未清不发布，除非用户明确豁免」。
>
> 本波为只读排查，**未产生任何可上线变更**；下列 P0/P1/P2 全部是 **Wave 2 候选建议**，须经用户审批、构建复测与真机验证后方可执行。上线 / 热修 / 回滚等高影响动作一律人工审批。
>
> 需主理人注意：本波为「杂项排查」，**最大收益项（20 关 Prefab 移出首包）被硬约束明确排除**；仅靠构建层杂项优化无法把 14.18 s 降到 8.5 s。若需达标，须由用户决定是否放宽「本地资源模式 / 远程 AB」约束（见 §7 越界项）。

---

## 1. 四口径定义（严禁混用）

| 口径 | 定义 | 本波取值 | 来源 |
|---|---|---|---|
| A | 原始磁盘 / Git 文件大小 | 2 个 Resources 目录共 **2,146,100 B（2.047 MiB）**；`Assets/Plugins` 47 个 DLL 共 **18,888,976 B（18.01 MiB）** | `os.path.getsize` |
| B | Unity 序列化大小（YAML 文本 / 导入设置） | 与 A 同量级（文本 YAML）； tracked mesh `.asset` 等见 `perf-other-assets.md` | 离线 |
| C | 构建资源大小（BuildReport `packedSize` / Editor.log 分类） | `Total User Assets` **46.0 MB**、`Complete build size` **49.0 MB**；`resources.assets` **35.88 MB**；Resources 目录直接资产 **710.2 KB** | `Library/LastBuild.buildreport` + 最新 Editor.log Build Report |
| C′ | 平台压缩后 / 实际交付包 | `webgl.data` 21,798,562 B → `.br` **13,583,356 B（12.954 MiB）**；`webgl.wasm` 22,907,080 B → `.br` **5,518,800 B（5.263 MiB）**；`game.zip` **19,744,269 B（18.830 MiB）** | 实际产物 |
| D | 运行时内存 | 初始 WASM 堆 **768 MiB**（实测常量）；UnityHeap 峰值 / 反序列化后占用 **未采集**，需 Wave 2 真机 Profiler | `framework.js` |

> 原始文件大小 ≠ Unity 序列化大小 ≠ 构建资源大小 ≠ 运行时内存。所有「收益」在 §7 中标明按哪个口径估算，**未构建 / 未真机实测者一律标注「估算」**，禁止把 A 口径的 MB 当成 C′ 口径的 MB 外推。

---

## 2. 十项逐项结论

| # | 排查项 | 结论 | 关键路径 / 判定依据 |
|---|---|---|---|
| 1 | Resources 不必要的强引用与自动打包 | 无孤兒资产；36 个自有资产均被 `Resources.Load*` 或 GUID 引用。真正问题是 20 个关卡定义传递拉入 20 关 Prefab（21.802 MB），**本波禁改** | `Assets/Resources/`、`Assets/StreetSkate/Resources/`；`RooftopStageLoader.cs:40`；`RooftopStageDefinition.cs:7`；详见 §3 |
| 2 | 重复字体 / 字体图集 / 重复 atlas | **无重复**。仅 1 个项目字体 `NotoSansSC-UI.ttf`、1 个 URP 调试字体、1 张 Sprite Atlas；无 TMP Font Asset、无 TMP 使用 | 详见 §2.2 |
| 3 | 无用 Shader Variant / 重复材质 / URP Debug 资源 | Shaders 仅 158.3 KB；发现 3 个同内容材质（收益可忽略）；**URP Debug UI ≈0.2 MB 确实进包**（包内 `Resources/` 自动打包），2 个 Debug Shader 由 `Renderer2D.asset.debugShaders` 引用 | 详见 §2.3 |
| 4 | 实际进 WebGL 的第三方 DLL / 编辑器依赖误打包 | **31 个玩家程序集，零 NuGet/Roslyn**；唯一 MCP 相关运行时程序集为 UPM 包 `MCPForUnity.Runtime.dll`（32 KB）。**编辑器依赖未被错误包含** | `Library/Bee/PlayerScriptAssemblies/`；详见 §4 |
| 5 | link.xml 全量保留 | 项目侧无整程序集全量保留；SDK 侧 5 条 `assembly preserve="all"` 为 SDK 自带，其中 1 条 no-op。**逐条判定：全部保留** | 2 个 link.xml；详见 §5 |
| 6 | Debug Symbols / Development Build / 压缩格式 / PlayerSettings.WebGL | 非 Development Build；`webGLDebugSymbols:1`（6.28 MiB 符号文件，当前 game.zip 未含）；Unity 压缩 Disabled，TapTap Brotli；`webGLDecompressionFallback:0` | 详见 §6 |
| 7 | Unity Splash Logo 优化空间 | `m_ShowUnitySplashScreen:1`，内置 `Splash Screen Unity Logo` 纹理 **2.7 MB（5.4%，全构建最大单张纹理）**；**Personal/Plus 许可禁止关闭**，仅 Pro/Enterprise 或书面授权可关闭。合法空间极有限 | 详见 §2.7 |
| 8 | TapTap 首包压缩 / 分包策略 | `assetLoadType:1`＝小游戏包内（本地，禁改）；`compressDataPackage:1`＝Brotli（SDK 自注 +200 ms 首启、仅推荐分包时用）；`brotliMT:1`；CDN 全空；`isWasmSplitSupport:false` | `MiniGameConfig.asset`、`game.json`；详见 §2.8 |
| 9 | 预分配堆 / 内存配置 | **实际初始堆 768 MiB**（`INITIAL_MEMORY=805306368`），非 ProjectSettings 里的 32 MB；`webGLMaximumMemorySize:2048`、几何增长（step 0.2 / cap 96 MB）。**配置偏高且与 Unity 侧设置冲突**，SDK 自警 >500 MB 风险 | `webgl.framework.js`、`TJExtDef.cs:271-283`；详见 §2.9 |
| 10 | 其他构建层机会 | `StripUnusedMeshComponents:0`、GraphicsSettings 四项 Stripping 全 0、`m_StripUnusedPostProcessingVariants:0`、`webGLDataCaching:0`、`images/background.png` 260 KB、`managedStrippingLevel:3`；详见 §2.10 与 §7 | — |

### 2.1 Resources 自动打包与强引用（对应 #1）

两个 `Resources` 目录：`Assets/Resources/`（1 文件）与 `Assets/StreetSkate/Resources/`（35 文件），合计 **36 文件 / 2,146,100 B（2.047 MiB）原始大小**。Unity 对任意层级 `Resources` 目录无条件自动打包。

- **孤兒资产扫描（GUID 全工程引用 + `Resources.Load*` 字符串双扫）**：36 个资产**全部**有运行时加载路径或 GUID 强引用，**未发现可安全删除的无用自动打包资源**。
- 3 个仅被 Editor 烘焙脚本引用的 PNG（`Rooftop Supports.png` / `Street Line Anchor.png` / `Hazard Stripe.png`）虽无运行时 `Resources.Load`，但分别被 **18 / 20 / 1** 个 Prefab 或材质以 GUID 引用，本来就会进包；移出 `Resources` **不产生体积收益**，只会改变归属 `.assets` 文件，故不建议动。
- **传递强引用链（本波禁改）**：
  `RooftopCampaign.asset`（20 关元数据）→ `RooftopStageLoader.cs:40` `Resources.LoadAsync("Campaign Stages/"+SceneName)` → 20 个 `RooftopStageDefinition` → `[SerializeField] GameObject stagePrefab` → 20 个 `Campaign/Stages/*.prefab`（**21.802 MB**，占 Other Assets 97.2%）。即使只玩第 1 关，19 关序列化数据仍在首包。
- **远程模式现状**：`RooftopStageDistribution.ResourceName = "Stage Distribution"`，但 `Assets/StreetSkate/Resources/Stage Distribution.asset` **不存在** → `Resources.Load` 返回 null → `RemoteEnabled` 恒 false，远程 AB 链路未激活。符合硬约束，**不得创建该资产**。
- 结论：**Resources 目录本身无优化空间；矛盾在传递引用，属于越界项**。

### 2.2 重复字体 / 字体图集 / 重复 atlas（对应 #2）

| 资产 | 路径 | 原始大小 | 构建大小（C） | 判定 |
|---|---|---:|---:|---|
| UI 字体 | `Assets/StreetSkate/Art/NotoSansSC-UI.ttf` | 235,112 B | 230.0 KB | 唯一项目字体，UI 使用，**必需** |
| URP 调试字体 | `Packages/com.unity.render-pipelines.core/Runtime/Debugging/Prefabs/Fonts/PerfectDOSVGA437.ttf` | — | 79.7 KB | 随 URP Debug UI 自动打包，**可裁但收益小** |
| Sprite Atlas | `Assets/StreetSkate/Art/Urban Comic/Facade Comics.spriteatlas` | 3,382 B | 图集纹理 `sactx-0-512x1024-ASTC 6x6-Facade Comics` 229.9 KB | 唯一 atlas，`bindAsDefault:1`、11 个 packable，**无重复** |
| 内置回退字体 | `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")` | — | 引擎内置，未单列 | `RooftopStageLoader.cs:176` 仅在 `font==null` 时回退；非数据重复 |

- 全工程 **无 `TMP_FontAsset` / `TMP Settings` / TextMesh Pro Essential Resources**，C# 中对 `TMPro` / `TextMeshPro` / `TMP_` 的引用为 **0**；但 `Unity.TextMeshPro.dll`（380,416 B）与 `Unity.VisualScripting.*`（约 1.06 MB）仍出现在玩家程序集清单中 → 属「未使用包运行时」候选（见 §4、§7）。
- TapTap 侧另有独立字体子集配置：`MiniGameConfig.asset` 的 `FontOptions` 启用 16 个 Unicode 区段（CJK 统一汉字、C0、CJK 符号标点、通用标点、带圈 CJK、竖排、CJK 兼容、杂项符号、CJK 兼容形式、半角全角、装饰符号、字母样符号、带圈字母数字、数字形式、货币符号、箭头、几何图形、数学运算符等），`SDKOptions.PreloadTJFont:0`，`game.zip` 内含 `unity-sdk/font/*`（split-sc.js 等）。**这是与 Unity 字体不同的另一套运行时字体数据**，缩减未使用区段属潜在机会，但需先确认实际用字（见 §7 P2-5）。

> Editor.log 末尾 `Failed to find Splash Screen Unity Logo` / `The resource ... could not be loaded from the resource file!` 是其他成员通过 MCP `execute_code` 在 **Editor 环境**调用 `Resources.GetBuiltinResource<Texture2D>()` 产生的告警（栈中可见 `MCPForUnity.Editor.Tools.ExecuteCode`），**不是构建失败**；该内置资源只在 Player 中存在，Build Report 已确认 2.7 MB 纹理进包。

### 2.3 Shader Variant / 重复材质 / URP Debug 资源（对应 #3）

| 项 | 现状 | 判定 |
|---|---|---|
| Shaders 分类 | 158.3 KB / 0.3% / 17 条 | 量级很小，非主战场 |
| `GraphicsSettings.m_AlwaysIncludedShaders` | 7 个内置 Shader（fileID 7 / 15104 / 15105 / 15106 / 10753 / 10770 / 10783） | 常驻包含；可评估但需逐项验证，风险高 |
| `GraphicsSettings` 剥离开关 | `m_LightmapStripping:0`、`m_FogStripping:0`、`m_InstancingStripping:0`、`m_BrgStripping:0`；`m_LightmapKeep*`/`m_FogKeep*` 全 1 | 未启用变体剥离，P2 机会 |
| `UniversalRenderPipelineGlobalSettings` | `m_StripDebugVariants:1`、`m_StripUnusedVariants:1`、**`m_StripUnusedPostProcessingVariants:0`**、`supportRuntimeDebugDisplay:0` | 前两项已开；后一项未开（P2） |
| `UniversalRP.asset` | `m_DebugLevel:0`、`m_PrefilterDebugKeywords:1`、`m_ShaderVariantLogLevel:0` | 已较保守 |
| `Renderer2D.asset` | `debugShaders.debugReplacementPS` → `DebugReplacement.shader`（4.3 KB）、`hdrDebugViewPS` → `HDRDebugView.shader`（11.3 KB）；`m_FallOffLookup` → `FalloffLookupTexture.png`（**1.0 MB**） | 2 个 Debug Shader 进包；FalloffLookup 因 20 关 Prefab 全部含 **Global 2D Light（`Light2D`）** 而必需，**不可删** |
| URP Debug UI | `Packages/com.unity.render-pipelines.core/Runtime/Debugging/Prefabs/**Resources**/` 下 `DebugUICanvas.prefab`(4.2 KB)、`DebugUIPersistentCanvas.prefab`(0.9 KB)、约 25 个 `DebugUI*.prefab` widget、若干 UI 纹理、`PerfectDOSVGA437.ttf`(79.7 KB) | **确实进包**（包内 `Resources` 目录无条件自动打包），合计 ≈**0.19–0.20 MB**；`supportRuntimeDebugDisplay:0` 也未能阻止 |
| 重复材质 | 10 个 `.mat` 中 **`Comic Scenery.mat` / `Hazard Line.mat` / `Sky Gradient.mat` 内容完全一致**（同 `Sprites/Default` 内置 Shader、无贴图、同属性，仅 `m_Name` 不同） | 属重复实例；但 Material 分类合计仅 **0.004 MB / 13 条**，合并的**体积收益可忽略**，可能仅对合批有微小好处 |

### 2.4 实际进入 WebGL 的第三方 DLL、编辑器依赖（对应 #4）

**判定：NuGet / Roslyn 等编辑器依赖没有被错误包含进运行时。** 四重独立证据：

1. `Assets/Plugins/NuGet/*.dll.meta` 的 `PluginImporter.platformData`：**39 个** `Any.enabled=1` 但带 `defineConstraints: [UNITY_EDITOR || UNITY_MCP_RUNTIME]`；**6 个** `Any.enabled=0 / Editor.enabled=1`（Editor 独占）；`DOTweenEditor.dll` 位于 `Editor/` 且 `Any=0/Editor=1`。
2. `ProjectSettings.asset` 的 `scriptingDefineSymbols.WebGL = DOTWEEN;UNITY_MCP_READY;UNITY_MCP_DEPS_55` —— **无 `UNITY_MCP_RUNTIME`**，故 39 个 DLL 的约束在 WebGL 构建中不成立。
3. `Library/Bee/PlayerScriptAssemblies/`（实际 WebGL 玩家程序集）**31 个 DLL，零 NuGet/Roslyn 程序集**；Editor.log 构建阶段对 `McpPlugin / Microsoft.CodeAnalysis / SignalR / R3 / Rql.* / ReflectorNet / System.Text.Json` 的命中数为 **0**；Build Report `Included DLLs 0.0 kb`。
4. `Library/PackageCache/com.coplaydev.unity-mcp@.../Editor/MCPForUnity.Editor.asmdef` 为 `includePlatforms:["Editor"]`，其 `precompiledReferences` 正是 Roslyn / Newtonsoft / System.Collections.Immutable 等 —— 说明这些 DLL 是 **Editor 程序集的私有依赖**。

> `Library/LastBuild.buildreport` 中出现的 `McpPlugin`、`Microsoft.CodeAnalysis`、`minihost-plugin.*.editor` 等字符串属于 BuildReport 的 **stripping-info 程序集清单（含被排除项）**，不是「已打进 WASM」的证据（同一清单里还有 `DOTweenEditor`、`nunit.framework`、`Unity.Plastic.*`、`TextMateSharpPlastic` 等明显 Editor 程序集）。

### 2.5 link.xml 逐条评估（对应 #5）→ 见 §5

### 2.6 Debug Symbols / Development Build / 压缩（对应 #6）→ 见 §6

### 2.7 Splash Logo 许可边界（对应 #7）

| 项 | 值 |
|---|---|
| `ProjectSettings.asset` | `m_ShowUnitySplashScreen:1`、`m_SplashScreenLogos:[]`、`m_SplashScreenLogoStyle:1`、`m_SplashScreenAnimation:1`、`m_SplashScreenDrawMode:0`、`m_SplashScreenOverlayOpacity:1`、`blurSplashScreenBackground:1` |
| Build Report | `Built-in Texture2D: Splash Screen Unity Logo` **2.7 MB / 5.4%**，是**全构建最大单张纹理**（大于 `FalloffLookupTexture.png` 1.0 MB） |
| 其他 logo 素材 | `game.zip: images/unity_logo.png` 6,677 B；`TemplateData/unity-logo-dark.png` 3,042 B / `unity-logo-light.png` 3,077 B / `webgl-logo.png` 2,947 B —— 均为 **HTML 加载层素材**，与 2.7 MB 内置纹理不是同一资产，勿混算 |

**许可边界（如实说明，不建议违规去除）**：
- Unity **Personal / Plus** 许可：必须显示「Made with Unity」启动画面，**不允许**通过 `m_ShowUnitySplashScreen:0`、替换/隐藏/裁剪 Unity Logo 或缩短时长来规避；Player Settings 中该开关通常被锁定。以此作为「优化」属于违反许可条款，**本波明确不建议**。
- Unity **Pro / Enterprise** 或取得书面定制授权：可合法关闭 Splash；关闭后可移除该 2.7 MB 内置纹理（**估算**，C 口径约 2.7 MB，需重新构建测 C′）。**须先由用户确认当前许可证类型**（见 §8 待 Editor/人工确认项）。
- Personal 许可内的合法空间：仅可在允许范围内配置背景色、追加自定义 Logo、动画/缩放样式、加载页素材压缩（`images/background.png` 260,072 B 可优化，见 §7 P2-4）。这些**不减少 2.7 MB 内置纹理**，只影响观感与加载页体积。

### 2.8 TapTap 首资源压缩与分包策略（对应 #8）

| 配置 | 值 | 含义 / 判定 |
|---|---|---|
| `ProjectConf.assetLoadType` | **1** | SDK 源码 `formIntPopup("assetLoadType","首包资源加载方式", {"CDN","小游戏包内"},{0,1})` → **「小游戏包内」= 本地资源模式**，与硬约束一致，**禁改** |
| `ProjectConf.CDN` / `StreamCDN` / `AssetsUrl` | 空 | 未配置 CDN，**禁改** |
| `ProjectConf.compressDataPackage` | **1** | 首包资源 Brotli 压缩。SDK 自注：**「首次启动耗时可能会增加 200 ms，仅推荐使用小游戏分包加载时节省包体大小使用」** |
| `CompileOptions.brotliMT` | 1 | 转换期多线程 Brotli（不影响运行时下载体积） |
| `CompileOptions` | `DevelopBuild:0`、`ScriptDebugging:0`、`AutoProfile:0`、`profilingFuncs:0`、`Il2CppOptimizeSize:1`、`Webgl2:1`、`fbslim:0`、`CleanBuild:0`、`DeleteStreamingAssets:1`、`enableProfileStats:0`、`enableRenderAnalysis:0` | 均为发布态 |
| `ProjectConf.MemorySize` | **768** | 见 §2.9 |
| `ProjectConf.defaultReleaseSize` | 31,457,280 B（30 MB） | 转换工具默认发布分包阈值参考；首包 12.95 MB 已低于该值 |
| `bundlePathIdentifier` / `bundleExcludeExtensions` / `bundleHashLength` | `StreamingAssets;` / `json;` / `32` | 与远程 AB 分包相关，本波不动 |
| `project.config.json` | `packOptions.ignore` 含 `.symbols.unityweb`；`game.json.isWasmSplitSupport:false`；`subpackages = [wasmcode, data-package]`；`parallelPreloadSubpackages` 两者并行预加载 | **WASM 分包未开启**（`game_wasm_split.zip` 是历史产物，本波不使用、不启用） |

**实际 game.zip 构成（69 项，19,744,269 B）**：`data-package/*.data.unityweb.bin.br` 13,583,356 B（12.95 MiB）、`wasmcode/*.wasm.br` 5,518,800 B（5.26 MiB）、`webgl.wasm.framework.unityweb.js` 613,241 B、`cachedPlugin/UnityPlugin/index.js` 914,786 B、`images/background.png` 260,072 B、`images/unity_logo.png` 6,677 B、其余为 `unity-sdk/*`、`weapp-adapter.js`、worker 等 JS。

**压缩格式判定（产物反查，无歧义）**：`webgl/index.html` 直接引用未压缩的 `webgl.data` / `webgl.framework.js` / `webgl.wasm` / `webgl.symbols.json`；`Build/` 下也全是未压缩文件 → **Unity 侧 `webGLCompressionFormat: 2` 实际为 Disabled**（Unity 2022.3 枚举顺序 `Brotli=0 / Gzip=1 / Disabled=2`，与产物一致；数值映射仍建议 Editor 侧确认）。Brotli 由 TapTap 转换工具 `compressDataPackage:1` 施加，输出 `.bin.br` / `.wasm.br`。`webGLDecompressionFallback:0` 在 Disabled 下无影响；若未来改回 Unity Brotli，须同步配置服务端 `Content-Encoding: br` 或开启 fallback。

**建议（仅建议、不改）**：首资源下载 8.83 s 是启动最大头，关闭 `compressDataPackage` 会把首包从 12.95 MiB 放大到约 21.8 MiB（`webgl.data` 原大小），**几乎必然恶化下载耗时**，不建议关闭；但 SDK 提示的 +200 ms 解压开销应纳入 `callMain 1.49 s` 归因测量（A/B 需重新转换 + 真机，见 §7 P1-4）。

### 2.9 预分配堆 / 内存配置（对应 #9）

| 设置 | 值 | 实际生效 |
|---|---|---|
| `ProjectSettings.webGLInitialMemorySize` | 32 (MB) | **被覆盖，未生效** |
| `ProjectSettings.webGLMemorySize` | 32 (MB) | 遗留字段 |
| `webGLEmscriptenArgs` | `... -s TOTAL_MEMORY=768MB ...` | 由 TapTap `TJExtDef.cs:271-283` 依 `MiniGameConfig.ProjectConf.MemorySize:768` 写入 |
| `webgl.framework.js` | `INITIAL_MEMORY=Module["INITIAL_MEMORY"]||805306368` | **= 768 MiB 实际初始堆**（实测常量） |
| `webGLMaximumMemorySize` | 2048 (MB) | `2147483648` = 2 GiB 上限（framework.js 中亦可见） |
| `webGLMemoryGrowthMode` | 2（Geometric） | 几何增长，step 0.2 / linear step 16 MB / geometric cap 96 MB |
| `ProjectSettings/MemorySettings.asset` | 全为 `-1` / `m_PlatformMemorySettings: {}` | 未设置平台级内存覆盖 |

**结论**：Unity Player Settings 的 32 MB 与 TapTap 转换工具的 768 MB **两套配置并存且冲突，实际以 768 MiB 为准**。TapTap SDK 源码在 `MemorySize >= 500` 时主动 `Debug.LogWarning`：「UnityHeap 大于 500M 时，32 位 Android 与 iOS 普通模式较大概率启动失败，中轻度游戏建议小于该值」；`>=1024` 直接报错。当前 768 属 SDK 文档中的「重度游戏」预设，而本项目 `Total User Assets` 46.0 MB、压缩首包 12.95 MiB，是否真需要 768 MiB **没有真机 Profiler 证据**。

**优化口径**：降低初始堆不减少下载体积（C′ 不变），目标是降低启动期的内存分配/提交开销、降低低端机启动失败率，并减少 `callMain` 附近的堆扩容尖刺风险。**收益为估算，必须真机测峰值 UnityHeap 后定值**；过小反而触发自动扩容尖刺或 OOM。远程 AB 模式开启后运行时峰值可能变化，须一并复测。

### 2.10 其他构建层机会（对应 #10）

| 机会 | 现状 | 量级 / 口径 | 备注 |
|---|---|---|---|
| `ProjectSettings.StripUnusedMeshComponents: 0` | 未开启 | Meshes 分类 **9.298 MB**（C 口径，20.2%）为潜在对象；收益**估算**，需构建实测 | 需确认 63 个 Track Geometry Mesh 的 UV2/法线/切线/顶点色是否被 Shader 使用；有画质/碰撞视觉回归风险 |
| `GraphicsSettings` 四项 Stripping 全 0 | 未开启 | Shaders 仅 158.3 KB，量级小 | 需逐项验证变体用途 |
| `m_StripUnusedPostProcessingVariants: 0` | 未开启 | 小 | `UniversalRP.asset.m_DebugLevel:0`，需确认是否使用 Post Processing |
| `webGLDataCaching: 0` | 未开启 | 二次启动下载耗时（不影响 C′ 首包） | TapTap 侧已有 `needCacheTextures:1` / `maxStorage:200`，两者是否重复/冲突需平台侧确认 |
| `managedStrippingLevel.WebGL: 3` | Medium | WASM 体积（C′） | 提到 High 有剥离反射可达类型的风险；**远程 AB 模式下必须重新审计 link.xml** |
| `images/background.png` 260,072 B | 未优化 | `game.zip` 260,072 B（PNG 已压缩，zip 几乎不再压缩） | TapTap 加载页背景，合法可优化（尺寸/格式/WebP），**不涉及 Unity Splash 许可** |
| 未使用包运行时（TMP / VisualScripting / TestRunner） | 仍在 31 个玩家程序集中 | `Unity.TextMeshPro.dll` 380,416 B + `Unity.VisualScripting.*` 约 1,059,328 B + `UnityEngine.TestRunner.dll` 134,656 B（**编译输入大小，非 WASM 增量**） | 移除建议必须附引用扫描证据 + 远程 AB 影响，见 §7 P2-6 |
| `Assets/Plugins/NuGet` 18.64 MiB 源码树 | 编辑器依赖 | **0 收益**（本就不进运行时） | 不应作为「删 DLL 省包体」的立项依据 |
| `game_wasm_split.zip` 已存在（21.21 MiB） | 历史产物 | 含 1.47 MB 压缩符号文件 | 本波不启用 WASM 分包；若未来启用须先关 Debug Symbols |

---

## 3. Resources 自动打包资源全清单（36 个自有资产 + 2 个包内 Resources）

原始大小合计 **2,146,100 B（2.047 MiB）**；最新 Build Report 中 Resources 目录条目 **38 条 / 710.2 KB（0.6936 MiB，C 口径 uncompressed packedSize）**，其中项目自有 36 条 ≈705.1 KB，URP 包内 2 条 5.1 KB。

| # | 路径 | 原始大小 | 构建大小(C) | 被谁引用（GUID 引用数 / 运行时加载） | 是否可移出 Resources | 判定 |
|---|---|---:|---:|---|---|---|
| 1 | `Assets/Resources/DOTweenSettings.asset` | 1,330 B | 0.2 KB | DOTween.dll 内部 `Resources.Load`（固定路径）；GUID 0 | **否** | DOTween 约定路径，必需；不可动 |
| 2–21 | `Assets/StreetSkate/Resources/Campaign Stages/01…20_*.asset` | 各 518–529 B（合计 10,454 B） | 各 0.1 KB（合计 2.0 KB） | `RooftopStageLoader.cs:40` `Resources.LoadAsync("Campaign Stages/"+SceneName)`；GUID 0 | **否（硬约束禁改）** | 20 关关卡定义，本地模式；**传递拉入 20 关 Prefab 21.802 MB** |
| 22 | `…/Highlight Voice/Praise Lettering.png` | 596,232 B | 232.6 KB | `RooftopHud.cs:162` `Resources.LoadAll<Sprite>("Highlight Voice/Praise Lettering")`；GUID 0 | 否 | 动态加载，必需 |
| 23 | `…/Rooftop District/IceSpark.png` | 948,604 B | 111.6 KB | `RooftopSurfaceFeedback.cs:37` + Editor `CampaignTrackCourse.Routes.cs:585`；GUID 1（`06_CRANEYARD.prefab`） | 否 | 运行时 + 编辑器烘焙双用，必需 |
| 24 | `…/Rooftop District/Rooftop Props.png` | 354,226 B | 173.6 KB | `RooftopRun.cs:720` `Resources.LoadAll<Sprite>(ArtFolder+"Rooftop Props")`；GUID 17（关 Prefab） | 否 | 必需，且被 17 关复用 |
| 25 | `…/Rooftop District/Rooftop Supports.png` | 51,356 B | 12.6 KB | Editor `CampaignCityArt.cs:63` `AssetDatabase.LoadAllAssetsAtPath`；GUID 18（关 Prefab / Tile.asset） | 技术上可移（GUID 不变），**但无体积收益** | Editor 烘焙输入误放 Resources；已被 18 处引用，本就会进包 |
| 26 | `…/Rooftop District/Street Line Anchor.png` | 178,364 B | 89.3 KB | Editor `CampaignStreetLineSections.cs:15` `AssetDatabase`；GUID 20（全部关 Prefab） | 同上，**无体积收益** | Editor 烘焙锚图；已被 20 关引用 |
| 27 | `…/Skate Workshop.asset` | 3,051 B | 0.8 KB | `RooftopWorkshopCatalog.cs:83` `Resources.Load("Skate Workshop")`；GUID 0 | 否 | 工坊目录，必需 |
| 28–31 | `…/Urban Comic/Control {Jump,Left,Manual,Right}.png` | 197/127/191/134 B | 各 9.7/9.7/9.7/9.6 KB | `RooftopHoldButton.cs:73` `Resources.Load<Sprite>("Urban Comic/Control "+control)`；各 GUID 1（Campaign HUD.prefab） | 否 | 动态拼接路径加载，必需 |
| 32 | `…/Urban Comic/Cut Plate.png` | 199 B | 28.6 KB | `RooftopComicUi.cs:27`；GUID 2（Home 场景 / Campaign HUD） | 否 | 必需 |
| 33 | `…/Urban Comic/Hazard Stripe.png` | 187 B | 7.3 KB | GUID 1 → `Warning Stripe.mat._MainTex`；Editor `RooftopComicMigration.cs:63` | 否 | 经材质被运行时加载，必需 |
| 34 | `…/Urban Comic/Motion Shard.png` | 116 B | 2.9 KB | `RooftopSurfaceFeedback.cs:38`；GUID 0 | 否 | 必需 |
| 35 | `…/Urban Comic/Star.png` | 157 B | 4.6 KB | `RooftopComicUi.cs:59`；GUID 1（Campaign HUD） | 否 | 必需 |
| 36 | `…/Urban Comic/Warning Stripe.mat` | 1,173 B | 0.3 KB | `HazardWarning.cs:48` `Resources.Load<Material>("Urban Comic/Warning Stripe")`；GUID 0 | 否 | 必需（引用 #33） |
| 包内 | `Packages/.../Debugging/Prefabs/Resources/DebugUICanvas.prefab` | — | 4.2 KB | URP Debug UI | 否（包内资产） | 见 §2.3，P2 裁剪对象 |
| 包内 | `Packages/.../Debugging/Prefabs/Resources/DebugUIPersistentCanvas.prefab` | — | 0.9 KB | URP Debug UI | 否（包内资产） | 同上 |

> **结论**：`Assets/Resources/` 与 `Assets/StreetSkate/Resources/` 内**没有可安全删除的孤兒资产**；「Resources 强引用体积」应分三层报：① 直接 Resources 资产 **710.2 KB**（C 口径）；② 传递拉入的 20 关 Prefab **21.802 MB**（C 口径，占首包主因）；③ `resources.assets` 合计 **35.88 MB**（C 口径，含上述及共享资源）。三者不可相加重复计算。

---

## 4. 第三方 DLL 与编辑器依赖清单

### 4.1 `Assets/Plugins`（47 个 DLL，18,888,976 B / 18.01 MiB 原始大小）

| 分组 | 数量 | 原始大小 | PluginImporter 设置 | WebGL 运行时是否必需 | 用途 |
|---|---:|---:|---|---|---|
| `DOTween.dll` | 1 | 178,176 B | `Any=1 / Editor=0` | **是** | 补间动画，游戏运行时使用；Build Report 中 0.2 KB 条目 |
| `DOTweenEditor.dll`（`Editor/` 目录） | 1 | 68,608 B | `Any=0 / Editor=1` | 否（正确排除） | DOTween 编辑器面板 |
| `Assets/Plugins/NuGet/*`（受 defineConstraints 约束） | **39** | 4,430,056 B | `Any=1 / Editor=1` + `defineConstraints: UNITY_EDITOR \|\| UNITY_MCP_RUNTIME` | **否**（WebGL 未定义 `UNITY_MCP_RUNTIME`） | Unity MCP 桥接：McpPlugin / SignalR / AspNetCore / Extensions / R3 / ReflectorNet / Rql / System.Text.Json 等 |
| `Assets/Plugins/NuGet/*`（Editor 独占） | **6** | 14,212,136 B | `Any=0 / Editor=1` | 否（正确排除） | Roslyn `Microsoft.CodeAnalysis.CSharp.dll` 8,005,280 B + `Microsoft.CodeAnalysis.dll` 4,706,480 B + `System.Text.Encoding.CodePages.dll` 760,976 B + `System.Reflection.Metadata.dll` 466,560 B + `System.Collections.Immutable.dll` 198,776 B + `Microsoft.Bcl.Memory.dll` 74,064 B |
| **合计** | **47** | **18,888,976 B** | — | **仅 DOTween.dll 进运行时** | — |

<details>
<summary>45 个 NuGet DLL 逐项（名称 / 原始大小 / Any / Editor / defineConstraints / 运行时必需）</summary>

| DLL | 字节 | Any | Editor | defineConstraints | 运行时必需 |
|---|---:|---:|---:|---|---|
| McpPlugin.Common.dll | 67,584 | 1 | 1 | UNITY_EDITOR \|\| UNITY_MCP_RUNTIME | 否 |
| McpPlugin.dll | 446,464 | 1 | 1 | 同上 | 否 |
| Microsoft.AspNetCore.Connections.Abstractions.dll | 40,744 | 1 | 1 | 同上 | 否 |
| Microsoft.AspNetCore.Http.Connections.Client.dll | 121,128 | 1 | 1 | 同上 | 否 |
| Microsoft.AspNetCore.Http.Connections.Common.dll | 31,016 | 1 | 1 | 同上 | 否 |
| Microsoft.AspNetCore.SignalR.Client.Core.dll | 201,000 | 1 | 1 | 同上 | 否 |
| Microsoft.AspNetCore.SignalR.Client.dll | 23,848 | 1 | 1 | 同上 | 否 |
| Microsoft.AspNetCore.SignalR.Common.dll | 44,368 | 1 | 1 | 同上 | 否 |
| Microsoft.AspNetCore.SignalR.Protocols.Json.dll | 39,208 | 1 | 1 | 同上 | 否 |
| Microsoft.Bcl.AsyncInterfaces.dll | 19,104 | 1 | 1 | 同上 | 否 |
| Microsoft.Bcl.TimeProvider.dll | 32,432 | 1 | 1 | 同上 | 否 |
| Microsoft.Extensions.Caching.Abstractions.dll | 34,576 | 1 | 1 | 同上 | 否 |
| Microsoft.Extensions.Configuration.Abstractions.dll | 30,992 | 1 | 1 | 同上 | 否 |
| Microsoft.Extensions.DependencyInjection.Abstractions.dll | 63,648 | 1 | 1 | 同上 | 否 |
| Microsoft.Extensions.DependencyInjection.dll | 96,040 | 1 | 1 | 同上 | 否 |
| Microsoft.Extensions.Diagnostics.Abstractions.dll | 34,600 | 1 | 1 | 同上 | 否 |
| Microsoft.Extensions.Features.dll | 29,480 | 1 | 1 | 同上 | 否 |
| Microsoft.Extensions.FileProviders.Abstractions.dll | 25,864 | 1 | 1 | 同上 | 否 |
| Microsoft.Extensions.Hosting.Abstractions.dll | 54,568 | 1 | 1 | 同上 | 否 |
| Microsoft.Extensions.Logging.Abstractions.dll | 67,864 | 1 | 1 | 同上 | 否 |
| Microsoft.Extensions.Logging.dll | 52,896 | 1 | 1 | 同上 | 否 |
| Microsoft.Extensions.Options.dll | 68,880 | 1 | 1 | 同上 | 否 |
| Microsoft.Extensions.Primitives.dll | 49,936 | 1 | 1 | 同上 | 否 |
| R3.dll | 601,600 | 1 | 1 | 同上 | 否 |
| ReflectorNet.dll | 252,928 | 1 | 1 | 同上 | 否 |
| Rql.Contracts.dll | 42,496 | 1 | 1 | 同上 | 否 |
| Rql.Execution.dll | 337,408 | 1 | 1 | 同上 | 否 |
| Rql.Parser.dll | 33,280 | 1 | 1 | 同上 | 否 |
| System.Buffers.dll | 21,376 | 1 | 0 | 同上 | 否 |
| System.ComponentModel.Annotations.dll | 89,992 | 1 | 1 | 同上 | 否 |
| System.Diagnostics.DiagnosticSource.dll | 175,280 | 1 | 1 | 同上 | 否 |
| System.IO.Pipelines.dll | 84,128 | 1 | 1 | 同上 | 否 |
| System.Memory.dll | 142,752 | 1 | 0 | 同上 | 否 |
| System.Numerics.Vectors.dll | 163,712 | 1 | 0 | 同上 | 否 |
| System.Runtime.CompilerServices.Unsafe.dll | 19,256 | 1 | 1 | 同上 | 否 |
| System.Text.Encodings.Web.dll | 79,120 | 1 | 1 | 同上 | 否 |
| System.Text.Json.dll | 608,552 | 1 | 1 | 同上 | 否 |
| System.Threading.Channels.dll | 75,952 | 1 | 1 | 同上 | 否 |
| System.Threading.Tasks.Extensions.dll | 25,984 | 1 | 0 | 同上 | 否 |
| Microsoft.Bcl.Memory.dll | 74,064 | 0 | 1 | — | 否 |
| Microsoft.CodeAnalysis.CSharp.dll | 8,005,280 | 0 | 1 | — | 否 |
| Microsoft.CodeAnalysis.dll | 4,706,480 | 0 | 1 | — | 否 |
| System.Collections.Immutable.dll | 198,776 | 0 | 1 | — | 否 |
| System.Reflection.Metadata.dll | 466,560 | 0 | 1 | — | 否 |
| System.Text.Encoding.CodePages.dll | 760,976 | 0 | 1 | — | 否 |

</details>

### 4.2 `Library/Bee/PlayerScriptAssemblies/` —— 实际 WebGL 玩家程序集（31 个，编译输入大小）

> 注意：以下为 **IL2CPP 编译输入程序集大小（A/B 口径）**，**不是 WASM 增量**；UnityLinker 会剥离未引用程序集/类型。是否最终进 WASM 需以构建产物 `webgl.wasm` 实测为准（本波未构建）。

| 程序集 | 字节 | 来源 | 用途 | 运行时必需判定 |
|---|---:|---|---|---|
| `Assembly-CSharp.dll` / `-firstpass.dll` | 254,464 / 45,568 | `Assets/StreetSkate/Scripts` | 游戏逻辑 | **是** |
| `Cinemachine.dll` | 305,152 | `com.unity.cinemachine 2.10.7` | 镜头 | **是**（link.xml 保护 5 个类型） |
| `MCPForUnity.Runtime.dll` | 32,768 | `com.coplaydev.unity-mcp` UPM 包（`Runtime/MCPForUnity.Runtime.asmdef`：`includePlatforms:[]`、`autoReferenced:true`、无约束） | MCP 桥接运行时 | **存疑**：项目 C# 中引用数 **0**；但 Editor asmdef 依赖它，**不建议直接移除**（见 §7 P2-6） |
| `taptap.runtime.dll` / `TapExtWrapper.dll` / `TapMiniGameTools.Debug.dll` | 64,000 / 31,232 / 12,800 | `com.taptap.minigame` | TapTap 小游戏 SDK | **是** |
| `Unity.RenderPipelines.*`（Core/Universal/2D/Shaders 等 7 个） | 合计 ≈1,901,568 | URP 14.0.12 | 渲染管线 | **是** |
| `UnityEngine.UI.dll` | 265,216 | `com.unity.ugui` | uGUI | **是** |
| `Unity.2D.*`（Animation/Common/IK/PixelPerfect/SpriteShape/Tilemap.Extras，6 个） | 合计 ≈286,720 | `com.unity.feature.2d` | 2D 扩展 | 待验证（20 关含 Tilemap / Light2D；逐包引用需 Editor 查） |
| `Unity.Burst.dll` / `Unity.Collections.dll` / `Unity.Mathematics.dll` | 317,952 / 364,544 / 741,376 | 2D Animation / Burst 依赖 | 数学与 Job 支持 | 待验证 |
| `Unity.TextMeshPro.dll` | 380,416 | `com.unity.textmeshpro 3.0.7` | TMP | **存疑**：项目 0 处 `TMPro` 引用、无 TMP 资产；`autoReferenced:true` 导致入列（P2-6） |
| `Unity.VisualScripting.Core/Flow/State.dll` | 625,664 / 401,408 / 32,256 | `com.unity.visualscripting 1.9.4` | 可视化脚本 | **存疑**：项目 0 处引用；`autoReferenced`（P2-6） |
| `UnityEngine.TestRunner.dll` | 134,656 | `com.unity.test-framework 1.1.33`（MCP / ugui 的传递依赖，非 manifest 直接项） | 测试框架 | **存疑**：`asmdef` 为 `autoReferenced:false`、无约束，但仍出现在 PlayerScriptAssemblies；需 Editor 确认是否被 UnityLinker 剥离（P2-6） |
| `Unity.InternalAPIEngineBridge.001.dll` | 6,144 | TapTap SDK 桥接 | SDK 内部 API | **是**（SDK） |

### 4.3 TapTap SDK Runtime/Plugins DLL（包内，均 `Any=1` 除 2 个 editor 版）

| DLL | 字节 | Any / Editor | 运行时必需 |
|---|---:|---|---|
| `LitJson.dll` | 62,464 | 1 / 1 | 是（SDK JSON，link.xml 保护） |
| `TapExtManagerHandler.dll` | 35,840 | 1 / 0 | 是（link.xml 保护） |
| `Unity.FontABTool.dll` | 20,992 | 1 / 1 | 是（SDK 字体 AB 工具） |
| `minihost-plugin.taptap.runtime.dll` | 276,992 | 1 / 0 | 是（link.xml 保护） |
| `minihost-plugin.wxadaptor.runtime.dll` | 275,968 | 1 / 0 | 是（link.xml 保护） |
| `minihost-plugin.taptap.editor.dll` | 284,672 | **0 / 1** | 否（Editor 独占） |
| `minihost-plugin.wxadaptor.editor.dll` | 283,648 | **0 / 1** | 否（Editor 独占） |

---

## 5. link.xml 逐条评估

**总判定：两个 link.xml 均保留，不删任何条目。** 项目侧不存在 `<assembly fullname="Assembly-CSharp" preserve="all"/>` 这类全量保留滥用；SDK 侧的整程序集保留是 SDK 自带、用于反射/原生互操作可达性，**且未来远程 AssetBundle 模式仍依赖同一 SDK 通道与同一批 `StreetSkate.*` 类型**。

### 5.1 `Assets/StreetSkate/Campaign/link.xml`（项目自带，类型级 preserve）

| 条目 | 类型数 | 源码存在性验证 | 判定 | 理由 / 远程 AB 影响 |
|---|---:|---|---|---|
| `<assembly fullname="Cinemachine">` 5 个类型 `preserve="all"`（Brain / Confiner2D / FramingTransposer / Pipeline / VirtualCamera） | 5 | `CinemachinePipeline.cs` 在 2.10.7 中存在；其余为常用类型 | **保留** | 相机组件经 Prefab 序列化与可能的反射创建；删减可能在高剥离级别下丢失类型 |
| `<assembly fullname="Assembly-CSharp">` 22 个 `StreetSkate.*`（CraneHazard / ElectricArcHazard / FallingObjectHazard / HazardTrigger / HazardWarning / RooftopBrakeBridge / BreakawayDeck / Camera / CounterweightRamp / CrouchDuct / GrindInterlock / KineticStrip / Lift / LoopTrack / MaintenanceTrolley / SpringPlate / StampBridge / StuntBeacon / Updraft / WallTrack / SkateboardHazard / SteamHazard） | 22 | **逐个 `class X` 扫描全部命中（各 1 处）** | **必须保留** | 这些是 20 关 Prefab 上的机关 MonoBehaviour。**远程 AB 模式**下 19 个关卡定义与其 Prefab 从远程 Bundle 运行时反序列化，IL2CPP 若无静态引用会剥离这些类型 → 关卡加载失败。本文件正是「反射可达性保护」，**删任何一条都会在启用远程分包时造成回归** |
| `Unity.RenderPipelines.Universal.Runtime` → `UniversalAdditionalCameraData` | 1 | 引擎类型 | **保留** | Prefab/相机附加数据序列化 |
| `UnityEngine.Physics2DModule` → `PolygonCollider2D` | 1 | 引擎类型 | **保留** | 碰撞判定相关，**硬约束禁止改动碰撞** |
| `UnityEngine.CoreModule` → `LineRenderer` | 1 | 引擎类型 | **保留** | 20 关 Prefab 含 2,528 个 LineRenderer（见 `perf-other-assets.md`） |
| `UnityEngine.ParticleSystemModule` → `ParticleSystem` / `ParticleSystemRenderer` | 2 | 引擎类型 | **保留** | 20 关 Prefab 含 339 个粒子系统 |

### 5.2 `Assets/TJ-WASM-SDK-V2/Runtime/Plugins/link.xml`（SDK 自带，整程序集 preserve）

| # | 条目 | 目标程序集平台设置 | 是否进入 Player | 判定 | 理由 / 远程 AB 影响 |
|---|---|---|---|---|---|
| 1 | `<assembly fullname="LitJson" preserve="all"/>` | `Any=1` 运行时 | 是 | **保留** | SDK JSON 序列化/反射；未来远程 AB 的清单/配置解析仍走此库 |
| 2 | `<assembly fullname="minihost-plugin.taptap.runtime" preserve="all"/>` | `Any=1` 运行时 | 是 | **保留** | 小游戏宿主互操作；远程 AB 下载/缓存依赖 SDK 通道 |
| 3 | `<assembly fullname="minihost-plugin.taptap.editor" preserve="all"/>` | **`Any=0 / Editor=1`（Editor 独占）** | **否** | **保留（no-op，不删）** | 对 Player 构建**零影响**，删它**零收益**；且属 SDK 自带配置，按硬约束「不盲目移除 SDK 保护项」保留；如需清理须由 SDK 升级统一处理 |
| 4 | `<assembly fullname="minihost-plugin.wxadaptor.runtime" preserve="all"/>` | `Any=1` 运行时 | 是 | **保留** | 小游戏适配层运行时 |
| 5 | `<assembly fullname="TapExtManagerHandler" preserve="all"/>` | `Any=1 / Editor=0` | 是 | **保留** | TapTap 扩展管理句柄，反射创建 |

> **关于「全量保留」**：SDK 侧这 5 条确为 `<assembly preserve="all"/>`，会阻止对 SDK 程序集内部未用类型的 IL2CPP 裁剪，理论上对 WASM 有成本；但 (a) 无 SDK 源码级引用扫描证据支持安全收窄，(b) 远程 AB 模式仍依赖其反射可达性，(c) 硬约束明确禁止盲目移除。**结论：不改，仅登记为待 SDK 升级时复核项。**

---

## 6. 构建配置现状与建议表

| 配置项 | 文件:行 | 当前值 | 判定 | 建议（本波不改） |
|---|---|---|---|---|
| `webGLCompressionFormat` | ProjectSettings.asset:759 | `2` | **Disabled**（产物反查：index.html 引用未压缩 `.data`/`.wasm`；枚举 `Brotli=0/Gzip=1/Disabled=2`） | 保持；压缩交由 TapTap `compressDataPackage:1`。若改 Unity Brotli 须同步 `webGLDecompressionFallback` 与服务端 `Content-Encoding` |
| `webGLDecompressionFallback` | :763 | `0` | 与 Disabled 配套 | 保持 |
| `webGLDebugSymbols` | :752 | `1` | 产出 `webgl.symbols.json` 6,587,398 B（6.28 MiB）；**game.zip 未含**，但 `game_wasm_split.zip` 含 1,469,122 B 压缩符号 | 发布态建议关（P1-3）；保留开发态符号用于崩溃符号化 |
| Development Build | `MiniGameConfig.asset` `CompileOptions` / Editor.log | `DevelopBuild:0`、`ScriptDebugging:0`、`AutoProfile:0`、`profilingFuncs:0`；Editor.log「Development」0 次 | **非 Development Build** | 保持 |
| `webGLExceptionSupport` | :748 | `1` | 仅显式抛出的异常（按 Unity 常规枚举推断，需 Editor 确认） | 保持 |
| `webGLNameFilesAsHashes` | :749 | `0` | 无体积影响 | 保持 |
| `webGLShowDiagnostics` / `webGLAnalyzeBuildSize` / `webGLUseEmbeddedResources` | :750/:757/:758 | `0/0/0` | 发布态 | 保持 |
| `webGLDataCaching` | :751 | `0` | 未启用 Unity 侧 IndexedDB 数据缓存 | P2-3 评估（与 TapTap 自有缓存是否冲突需平台确认） |
| `webGLWasmArithmeticExceptions` / `webGLLinkerTarget` / `webGLThreadsSupport` / `webGLPowerPreference` | :760/:761/:762/:770 | `0 / 1(Wasm) / 0 / 2` | 发布态 | 保持 |
| `webGLEmscriptenArgs` | :753-754 | `EXPORTED_FUNCTIONS=_sbrk,...` + `ERROR_ON_UNDEFINED_SYMBOLS=0` + **`TOTAL_MEMORY=768MB`** + `EXPORTED_RUNTIME_METHODS=[... "stackTrace" 重复 2 次, writeStackCookie/checkStackCookie, lengthBytesUTF8, stringToUTF8]` | 由 TapTap 工具写入；`stackTrace` 重复为无害冗余 | **P0-1**：随 MemorySize 一并核查；不单独手工删（会被转换器回写） |
| `webGLInitialMemorySize` / `webGLMemorySize` | :764 / :747 | `32` / `32` | **被 768 MB 覆盖，未生效** | P0-1 一并处理 |
| `webGLMaximumMemorySize` / `webGLMemoryGrowthMode` / step / cap | :765-769 | `2048` / `2`(Geometric) / `0.2` / `96` | 上限 2 GiB、几何增长 | 保持，随 P0-1 真机复测 |
| `managedStrippingLevel.WebGL` | :807 | `3` | Medium（按 Unity 枚举推断，需 Editor 确认） | P2-6：提到 High 前必须重审 link.xml 与远程 AB 可达性 |
| `il2cppCodeGeneration.WebGL` | :796 | `1` | OptimizeForSize（与 `Il2CppOptimizeSize:1` 一致） | 保持 |
| `scriptingDefineSymbols.WebGL` | :785 | `DOTWEEN;UNITY_MCP_READY;UNITY_MCP_DEPS_55` | **无 `UNITY_MCP_RUNTIME`** → NuGet DLL 被正确排除 | 保持（**切勿添加** `UNITY_MCP_RUNTIME`，否则 4.23 MiB 编辑器依赖可能入运行时） |
| `stripEngineCode` | :178 | `1` | 已开 | 保持 |
| `StripUnusedMeshComponents` | :186 | **`0`** | 未开 | **P1-1**：评估开启（需 Shader 通道验证 + 逐关截图回归） |
| `apiCompatibilityLevel` | :896 | `6` | .NET Standard 2.0（推断） | 保持 |
| `m_ActiveColorSpace` / `gpuSkinning` / `runInBackground` | :50/:100/:83 | `1`(Linear) / `0` / `0` | 与 2D 游戏相符 | 保持 |
| `m_BuildTargetDefaultTextureCompressionFormat` | :510-511 | `WebGL / m_Format:3` | **ASTC**（HEAD `4176642` 提交内容） | 保持（已完成项，严禁重复） |
| `m_ShowUnitySplashScreen` / `m_SplashScreenLogos` | :20/:42 | `1` / `[]` | 显示 Unity Splash；2.7 MB 内置纹理进包 | **受许可约束，不建议违规去除**；仅 Pro/Enterprise 可评估（P2-7） |
| GraphicsSettings 四项 Stripping | GraphicsSettings.asset | 全 `0` | 未开 | P2-2 |
| `m_AlwaysIncludedShaders` | GraphicsSettings.asset:29 | 7 个内置 Shader | 常驻包含 | 保持（改动风险高） |
| `m_StripDebugVariants` / `m_StripUnusedVariants` / `m_StripUnusedPostProcessingVariants` | `Assets/UniversalRenderPipelineGlobalSettings.asset` | `1 / 1 / 0` | 前两已开 | P2-2 |
| `Renderer2D.asset.debugShaders` / `m_FallOffLookup` | `Assets/Settings/Renderer2D.asset` | 2 个 Debug Shader + 1.0 MB FalloffLookup | 20 关均有 Global 2D Light | **FalloffLookup 不可删**；Debug Shader 可评估（P2-2） |
| `assetLoadType` / `compressDataPackage` / `MemorySize` | `MiniGameConfig.asset` | `1 / 1 / 768` | 本地 / Brotli / 768 MB | 前两保持；MemorySize 见 P0-1 |
| `brotliMT` / `defaultReleaseSize` / `maxStorage` / `needCacheTextures` | 同上 | `1 / 31457280 / 200 / 1` | 转换工具设置 | 保持 |
| `game.json.isWasmSplitSupport` | `game.zip` | `false` | **WASM 分包未开启** | 保持（硬约束） |
| `project.config.json.packOptions.ignore` | `game.zip` | 含 `.symbols.unityweb` | 当前包排除符号 | 保持；若未来启用 WASM 分包须复核 |

---

## 7. 变更清单（P0 / P1 / P2）—— 全部为 Wave 2 候选，本波不执行

> 每项均含：目标文件、具体改法、预期收益估算口径、风险、远程 AB 模式影响、回归验证方式。**所有收益均为估算，未构建 / 未真机实测**；上线、热修、回滚须人工审批。

### P0（发布门控相关，须先真机验证 + 用户审批）

| ID | 目标文件 | 具体改法 | 预期收益（口径） | 风险 | 远程 AB 模式影响 | 回归验证方式 |
|---|---|---|---|---|---|---|
| **P0-1** | `Assets/TapTapMiniGame/Editor/MiniGameConfig.asset` → `ProjectConf.MemorySize`；联动 `ProjectSettings/ProjectSettings.asset` → `webGLEmscriptenArgs`（由转换器回写，勿手改） | ① 真机 Profiler 采集峰值 UnityHeap（冷启动 + 连续进 5 关 + 回主页）；② 按「峰值 + 20~30% 余量」定值，SDK 建议中轻度 <500 MB；候选 256（超休闲）/ 496（中轻度），**不得直接填 32**；③ 通过 TapTap 构建窗口改 `MemorySize` 让其统一回写 `TOTAL_MEMORY` 与 `webGLInitialMemorySize`，消除两套配置冲突；④ 复核 `framework.js` 中 `INITIAL_MEMORY` 常量是否等于新值 | **D 口径（运行时内存/启动分配开销）**：降低初始堆提交与低端机启动失败概率；**C′ 口径零收益**（下载体积不变）。收益量级**估算**，需真机 A/B | 过小 → 启动期自动扩容尖刺或 OOM；`TOTAL_MEMORY` 与 `INITIAL_MEMORY` 双参数在 Emscripten 下优先级需确认；TapTap 转换器可能覆盖手改值 | 远程 AB 开启后运行时峰值会变化（Bundle 解压/反序列化），**必须重新测峰值并重新定值**；本波不启用远程模式，但定值需预留余量 | 冷启动耗时、callMain 时长、内存曲线、连续进关/断网重试、低端 32 位 Android 与 iOS 普通模式启动成功率；重新转换 game.zip 后核对 `framework.js` 常量与 `game.json` |

**发布门控备注（非变更项）**：当前启动 14.18 s > 8.5 s 达标线，属未清 Blocker → **NO-GO**。P0-1 不承诺把启动降到达标线；若需达标，须由用户决策下面的「越界项」。

**越界项（需主理人提交用户决策，本波不列可执行变更）**：`Docs/TapTap-Stage-Distribution.md` 的 `Use Remote Stages`（19 个关卡定义移出 Resources + AssetBundle 按需加载）是唯一能把约 19 关序列化数据（≈19 MB，C 口径）移出首包的方案；但硬约束明确禁止「配置 CDN / 开 WASM 分包 / 改 `CampaignStageDistribution.cs` 远程模式 / 改变本地资源模式」。启用前必须复核 §5 的 link.xml 反射可达性保护、共享 Bundle 依赖与断网重试。

### P1（次优先，需构建复测）

| ID | 目标文件 | 具体改法 | 预期收益（口径） | 风险 | 远程 AB 模式影响 | 回归验证方式 |
|---|---|---|---|---|---|---|
| **P1-1** | `ProjectSettings/ProjectSettings.asset` → `StripUnusedMeshComponents: 0→1` | 开启后重新构建，对比 BuildReport `Meshes` 分类（当前 9.298 MB）与 `Complete build size` | **C 口径估算**：剥离未用 UV2/法线/切线/顶点色通道，理论可减少部分 Mesh 数据；**C′ 收益需压缩后实测，禁止线性外推** | 若 Shader 依赖被剥离的通道会导致渲染异常；63 个 Track Geometry Mesh 需逐个确认；Mesh 顶点精简已完成，勿重复计入 | 远程 AB 若把 Track Geometry 拆进共享 Bundle，剥离设置须对 Player 与 Bundle **一致**，否则 Bundle 与 Player 资源不兼容 | 构建后 20 关逐关截图对比（含赛道、机关、粒子、LineRenderer）、WebGL 真机启动 + 首关试玩、BuildReport Meshes 分类对比 |
| **P1-2** | `Assets/TapTapMiniGame/Editor/MiniGameConfig.asset` → `CompileOptions` / `ProjectSettings.asset:752` | 发布态把 `webGLDebugSymbols: 1→0`（或保持 Unity 侧开启但确保打包 `ignore` 规则覆盖全部符号产物）；开发态保留符号用于符号化 | **C′ 口径**：当前 `game.zip` **零收益**（已排除）；对 `game_wasm_split.zip` 路径可省 **1,469,122 B（约 1.40 MiB）** 压缩符号；同时减少符号泄露面 | 关闭后线上崩溃栈无法符号化，需保留本地符号归档流程 | 远程 AB 模式不影响；但若未来启用 WASM 分包，符号会被打进包（已实测），**必须先关** | 重新转换后核对 `game.zip` 条目列表无 `*.symbols.unityweb` / `*.symbols.json`；保留一份本地符号归档并验证符号化流程可用 |
| **P1-3** | `Docs/audit/…`（测量项，非配置改动） | 对 `compressDataPackage:1` 做 A/B 真机测量：分别转换开启/关闭，记录「首资源下载 8.83 s」「callMain 1.49 s」「Brotli 解压耗时 ~200 ms（SDK 自注）」三段归因 | 确认 200 ms 解压开销落在哪一段；**不改配置也能产出结论**，为后续取舍提供依据 | 关闭 A/B 组的包体增大到约 21.8 MiB，不能上线 | 远程 AB 开启后首包变小，压缩收益/成本比例变化，需重测 | 两组 game.zip 大小、真机分段耗时、内存峰值；A/B 结果归档后再决定是否调整 |
| **P1-4** | `ProjectSettings/ProjectSettings.asset` → `webGLDataCaching: 0→1`（评估后再定） | 启用 Unity 侧 IndexedDB 数据缓存，观察二次启动下载耗时 | **二次启动耗时**（不影响 C′ 首包、不影响首次启动） | TapTap 小游戏环境是否使用浏览器 IndexedDB 未验证；与 `needCacheTextures:1` / `maxStorage:200` 可能重复缓存或冲突 | 远程 AB 有独立磁盘缓存（`Docs/TapTap-Stage-Distribution.md`），两套缓存策略需统一评估 | 二次冷启动/热启动耗时、缓存命中率、存储占用、清缓存后行为 |

### P2（低风险 / 低收益 / 需前置验证）

| ID | 目标文件 | 具体改法 | 预期收益（口径） | 风险 | 远程 AB 模式影响 | 回归验证方式 |
|---|---|---|---|---|---|---|
| **P2-1** | `Packages/com.unity.render-pipelines.core`（包内 `Runtime/Debugging/Prefabs/Resources/`）；`Assets/Settings/Renderer2D.asset` → `debugShaders` | 通过 URP 官方提供的构建期剥离/条件编译手段（或升级 URP 版本后由官方修复）排除 Debug UI prefab/widget/字体与 2 个 Debug Shader；**不直接修改 PackageCache 文件**（升级会覆盖） | **C 口径估算 ≈0.19–0.20 MB**（含 79.7 KB 字体、≈0.10 MB DebugUI prefab、15.6 KB Debug Shader）；C′ 收益更小，需实测 | 修改包内资产或 Renderer2D 资源可能被 URP 升级覆盖；`m_StripDebugVariants:1` 已开仍未能阻止，需先查 URP 14.0.12 官方机制 | 远程 AB 不受影响（这些是 Player 内资源） | 构建后 Build Report 中 `DebugUI*`/`PerfectDOSVGA437`/`HDRDebugView`/`DebugReplacement` 条目消失；渲染与 UI 无异常 |
| **P2-2** | `ProjectSettings/GraphicsSettings.asset`；`Assets/UniversalRenderPipelineGlobalSettings.asset` | 逐项评估 `m_LightmapStripping` / `m_FogStripping` / `m_InstancingStripping` / `m_BrgStripping` 与 `m_StripUnusedPostProcessingVariants: 0→1` | **C 口径小**（Shaders 仅 158.3 KB） | 误剥离会丢变体导致渲染异常；需先确认项目是否使用光照贴图/雾/实例化/后处理 | 远程 AB 中若 Bundle 含相关材质/Shader，需 Player 与 Bundle 构建设置一致 | 20 关逐关渲染回归、ShaderVariantLog 对比 |
| **P2-3** | `Assets/TapTapMiniGame/Runtime/minigame-default/images/background.png` | 在保持视觉前提下压缩/降分辨率/换 WebP（并确认 TapTap 转换工具支持） | **C′ 口径 ≈260,072 B**（PNG 在 zip 内几乎不再压缩，压缩后 259,722 B）；优化后预计可省 100–200 KB（**估算**） | 加载页观感变化需美术确认；与 Unity Splash Logo 无关、**不触碰许可** | 无影响 | 对比 game.zip 中该文件大小与加载页真机截图 |
| **P2-4** | `Assets/TapTapMiniGame/Editor/MiniGameConfig.asset` → `FontOptions` | 先统计游戏内实际用字（UI 文案 + 关卡名 +  praise VO 字幕），再关闭未使用的 Unicode 区段 | **C′ 口径估算**（TapTap 字体子集数据），需实测 | 关闭区段过多会导致缺字/豆腐块；`split-sc.js` 等字体逻辑需一并验证 | 远程 AB 的中文文案仍在 Player 侧，影响相同 | 全 UI 文案逐屏截图、中文/标点/数字/符号显示校验 |
| **P2-5** | `Packages/manifest.json`（`com.unity.textmeshpro` / `com.unity.visualscripting` / `com.unity.test-framework`）；`com.coplaydev.unity-mcp` Runtime asmdef | **仅评估、不建议本轮移除**：先用 Editor 侧 `AssemblyDependency` 查询确认零引用，再考虑移除包或为 `MCPForUnity.Runtime` 加 WebGL 平台排除 | **A/B 口径**：编译输入约 380,416 + 1,059,328 + 134,656 + 32,768 B；**WASM 增量未知（估算，须构建实测）** | **高**：`com.unity.test-framework` 是 MCP/ugui 的传递依赖；`MCPForUnity.Editor.asmdef` 显式引用 `MCPForUnity.Runtime`；移除会破坏编辑器 AI 工具链。按硬约束「不盲目移除程序集」 | **关键**：远程 AB 模式仍需 SDK 与反序列化链路，任何程序集裁剪后必须重新跑 `Use Remote Stages` + 19 关加载回归；`managedStrippingLevel` 提升亦同 | Editor 侧依赖扫描 → 移除前后 `Library/Bee/PlayerScriptAssemblies` 对比 → 重新构建 WASM 大小 → 20 关 + 远程关加载 + 广告/存档/音频回归 |
| **P2-6** | `ProjectSettings/ProjectSettings.asset` → `managedStrippingLevel.WebGL: 3→4` | 提到 High 后重跑构建 | **C′ 口径估算**（WASM 体积），未实测 | 高剥离可能移除 link.xml 未覆盖的反射可达类型 | **远程 AB 模式下风险显著放大**：远程 Bundle 里的 MonoBehaviour 类型若不在 link.xml 中会加载失败 → 启用远程前必须重新审计 §5 全部条目 | 全量回归（20 关 + 机关 + 预警 + 存档 + 广告 + 音频）；若启用远程模式，另加 19 个远程关加载 |
| **P2-7** | `ProjectSettings/ProjectSettings.asset:20` `m_ShowUnitySplashScreen` | **仅在确认许可证为 Unity Pro/Enterprise 或取得书面授权后**，才评估设为 `0` | **C 口径估算 2.7 MB**（内置 Splash 纹理）；C′ 需实测 | **许可合规风险最高**：Personal/Plus 下关闭属违规，**本波不建议**；需用户书面确认许可证类型 | 无影响 | 合规确认 → 构建 → Build Report 中 `Splash Screen Unity Logo` 条目消失 → 启动画面/加载页真机截图 |
| **P2-8** | `Assets/StreetSkate/Art/Urban Comic/Comic Scenery.mat`、`…/Urban Physics Chaos/Hazard Line.mat`、`…/Campaign/Proportional Art/Sky Gradient.mat` | 3 个同内容材质合并为 1 个共享材质（保持 GUID 引用一并更新） | **C 口径 ≈0.001 MB**（Material 分类合计仅 0.004 MB），体积收益可忽略；合批收益需运行时实测 | 改引用可能破坏 Prefab 序列化；画质/合批需美术与真机确认 | 无影响 | 20 关逐关渲染回归 + 真机帧率对比 |

---

## 8. 待 Editor 验证 / 需人工确认的查询项清单

> 本团队仅 `engineering-lead` 独占 Unity MCP Editor 权限；以下项请 `team-lead` 中转排期。**本波未做 Editor 查询，相关结论均标注为「推断 / 未验证」。**

| # | 查询项 | 需要的 Editor 能力 | 目的 / 影响 |
|---|---|---|---|
| E1 | `PlayerSettings.WebGL.compressionFormat` 的真实枚举名、`webGLExceptionSupport:1`、`managedStrippingLevel:3`、`il2CppCodeGeneration:1`、`apiCompatibilityLevel:6` 的枚举名 | `PlayerSettings` 只读查询 | 确认 §6 中按枚举顺序的推断是否正确 |
| E2 | `PlayerSettings.WebGL.initialMemorySize` / `memorySize` 与 `emscriptenArgs` 中 `TOTAL_MEMORY` 的优先级；Emscripten 实际采用值 | Editor 只读 + 构建产物 `framework.js` 复核（离线已见 805306368） | 支撑 P0-1；确认是否存在双参数冲突告警 |
| E3 | 真机 Profiler：峰值 UnityHeap、冷启动分段耗时（首资源下载 / WASM 下载 / callMain / Brotli 解压）、内存曲线 | 真机 / TapTap 开发者工具（非 Editor） | P0-1 定值、P1-3 A/B 归因；当前 D 口径完全空缺 |
| E4 | `StripUnusedMeshComponents` 在 63 个 Track Geometry Mesh 上的可剥离通道清单（UV2 / Normal / Tangent / Color） | `Mesh` 通道只读查询 | P1-1 前置验证，避免剥离后渲染异常 |
| E5 | URP 14.0.12 在 `supportRuntimeDebugDisplay:0` 下仍打包 DebugUI 的官方剥离机制 / 是否有 `IPreprocessBuild` 钩子 | Editor + 包源码查询 | P2-1 落地方式（避免直接改 PackageCache） |
| E6 | `Unity.TextMeshPro` / `Unity.VisualScripting.*` / `UnityEngine.TestRunner` / `MCPForUnity.Runtime` 的**实际引用图**（谁引用了它们、UnityLinker 后是否保留在 WASM） | `AssemblyDependency` / `BuildReport stripping info` 只读查询 | P2-5 是否能安全收窄；避免把「编译输入」误当「WASM 增量」 |
| E7 | `m_AlwaysIncludedShaders` 7 个内置 Shader 的具体名称与是否被引用 | `GraphicsSettings` 只读查询 | 判断是否可减；当前保持 |
| E8 | 当前 Unity **许可证类型**（Personal / Plus / Pro / Enterprise / 定制授权） | **人工 / 法务确认**（非技术查询） | P2-7 前置；**许可未确认前不得关闭 Splash** |
| E9 | `LiteJson` / `minihost-plugin.*` 各程序集内的类型级引用扫描，评估 SDK link.xml 能否从 `preserve="all"` 收窄 | IL2CPP / 反射引用扫描（需 SDK 侧配合） | §5 长期复核项；本波不改 |
| E10 | `Stage Distribution.asset` 缺失是否符合预期（远程模式关闭）；`CampaignStageDistribution.ValidateLayout()` 当前返回值 | Editor 菜单只读执行 | 确认远程 AB 链路未被误激活；**不得执行 `Use Remote Stages`** |
| E11 | `webGLDataCaching` 与 TapTap `needCacheTextures/maxStorage` 在真机上的缓存行为是否冲突 | 真机验证 | P1-4 前置 |
| E12 | `MiniGameConfig.FontOptions` 16 个 Unicode 区段的实际用字覆盖统计 | 文案/字体扫描（可用离线 + Editor 辅助） | P2-4 前置，避免缺字 |
| E13 | `Cinemachine.CinemachineBrain/Confiner2D/FramingTransposer/VirtualCamera` 在 Cinemachine 2.10.7 中的确切类型全名 | 包源码 / 反射查询 | §5 链路完整性复核（当前仅验证了 `CinemachinePipeline`） |

---

## 9. 证据索引与知识缺口

| 证据 | 路径 |
|---|---|
| Git 基线 | `git log --oneline -5` → `4176642`；`git show HEAD` 显示 ASTC 改动为 `m_BuildTargetDefaultTextureCompressionFormat: WebGL / m_Format:3` |
| Build Report（最新，5 份中的第 5 份） | `C:/Users/Test/AppData/Local/Unity/Editor/Editor.log` 约 37455–39507 行；分类：Textures 8.8 MB / Meshes 9.3 MB / Other Assets 22.4 MB / Total User Assets 46.0 MB / Complete build size 49.0 MB；Resources 条目 38 条 710.2 KB |
| 实际构建产物 | `E:/PrivateFile/OutPutFile/Sreet_Skate/webgl/Build/`（data / wasm / framework.js / symbols.json）；根目录 `*.br`；`game.zip` / `game_wasm_split.zip` |
| 初始堆常量 | `webgl.framework.js`: `INITIAL_MEMORY=Module["INITIAL_MEMORY"]||805306368`（768 MiB）；`2147483648`（2 GiB 上限） |
| 玩家程序集 | `Library/Bee/PlayerScriptAssemblies/*.dll`（31 个） |
| 插件平台设置 | `Assets/Plugins/**/*.dll.meta`（47 个，逐项解析 `PluginImporter.platformData` 与 `defineConstraints`） |
| 包内 asmdef | `Library/PackageCache/com.coplaydev.unity-mcp@81542a7e86/{Editor,Runtime}/*.asmdef`、`com.unity.test-framework@1.1.33/UnityEngine.TestRunner/UnityEngine.TestRunner.asmdef` 等 |
| TapTap 配置语义 | `Library/PackageCache/com.taptap.minigame@e491afd445/Editor/Scripts/BuildProfile/TapTapMiniGameSettingsEditor.cs:87-91`（assetLoadType / compressDataPackage / MemorySize 文案）、`Editor/Scripts/TJExtDef.cs:271-283`（TOTAL_MEMORY 写入与 >500 MB 警告） |
| 远程 AB 设计 | `Docs/TapTap-Stage-Distribution.md`；`Assets/StreetSkate/Editor/CampaignStageDistribution.cs`；`Assets/StreetSkate/Scripts/RooftopStageLoader.cs` |
| 同批交叉引用 | `Docs/audit/perf-other-assets.md`（Other Assets 22.427 MB / 20 关 Prefab 21.802 MB / `resources.assets` 35.88 MB / 四口径表） |

**知识缺口（如实标注）**：
1. 运行时内存（D 口径）**完全未采集**，所有「内存收益」均为估算，需 Wave 2 真机 Profiler。
2. `Library/Bee/PlayerScriptAssemblies` 是 IL2CPP **编译输入**，不等于最终 WASM 内容；UnityLinker 剥离结果未离线验证，故 §4.2 中「运行时必需」为**判定**而非实测。
3. `webGLCompressionFormat:2` / `webGLExceptionSupport:1` / `managedStrippingLevel:3` / `apiCompatibilityLevel:6` 的枚举名按 Unity 2022.3 常规顺序推断，压缩一项已由产物反查验证，其余待 E1 确认。
4. `LastBuild.buildreport` 为二进制序列化文件，本波仅做字符串提取与 Editor.log 交叉验证；其 stripping-info 程序集清单包含被排除项，不能当作「已入包」证据。
5. `Library/LastBuild.buildreport` 的 `buildStartedAt` / `result` 等字段未从二进制中解析出（同批 `perf-other-assets.md` 通过 Editor 侧查询得到 `result=Succeeded`，本报告采信该结果）。
6. Editor.log 中「Build Report」共 **5 份**（同批报告记 4 份），本报告取第 5 份（最新）作为口径基准；前 4 份用于交叉印证，未用于结论。
7. `game_wasm_split.zip` 为已存在的历史 WASM 分包产物；本波未验证其生成条件，**不启用、不修改**。
8. 排查期间其他成员在 `Docs/audit/` 下新增了报告与 `Assets/StreetSkate/Editor/PerfAssetAudit.cs`（未跟踪文件）；本波仅新增本报告，**未提交 Git、未修改任何现有配置/资源/代码**。

---

*报告结束 · Wave 1 只读排查 · 所有变更建议待用户审批后于 Wave 2 执行；发布门控判定为 NO-GO（启动 14.18 s > 8.5 s Blocker 未清）。*
