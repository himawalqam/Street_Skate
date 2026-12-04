# 《禁忌力学》启动链路静态审计与长帧归因（Wave 1 · 只读）

> 文档控制
> - 产出方：`quality-lead`（严守真 · 质量保障与测试）｜Task T3 · P1 · Wave 1
> - 工程根：`E:/PrivateFile/UnityProject/Street_Skate`｜Unity 2022.3.62f3c1 · URP · TapTap Unity WebGL 小游戏 · 本地资源模式
> - Git HEAD `4176642`（工作区干净）｜构建列表启用场景 2 个，index 0 = `ForbiddenMechanicsHome.unity`
> - **本波性质：纯静态审计 + 方案设计。不进 PlayMode、不构建、不导出、不上传、不提交 Git、不配置 CDN、不开 WASM 分包、不改任何代码或资源。**
> - 本波**无 Unity MCP Editor 访问权限**，全部结论来自离线源码 / 序列化文本 / `Editor.log` / 既有 `Docs/` 报告。
> - **证据等级约定（全文适用）**：
>   - `[平台实测]` = 用户提供的 TapTap 平台侧数据，本波**未复测**，仅作背景引用；
>   - `[静态推断]` = 由源码、序列化资产、ProjectSettings 推断，**未经实测**；
>   - `[未实测]` = 本波无法验证，留待用户后续运行时采集；
>   - `[待澄清]` = 口径存在歧义，需主理人/用户确认。
> - **全文不提供任何毫秒级耗时结论或收益数字**（硬约束：禁止编造耗时数据）。所有耗时相关判断一律为「静态推断，未经实测」；涉及收益处只给**估算口径与验证公式**，数值留白由用户实测填充。

---

## 1. 结论摘要与质量门判定

| 项 | 结论 |
| --- | --- |
| 平台基线 `[平台实测]` | 平均启动 14.18s（达标线 8.5s）、异常率 0%、性能问题数 1、首资源下载 8.83s、WASM 下载 5.47s、callMain 1.49s、OPPO PCEM00 最长单帧 1143ms |
| 本波质量门判定 | **CONCERNS（建议性门控 / advisory）** —— 静态证据已定位多处可归因的同步长任务与工具链失效项，但**无法实测**，不得据此判定「已优化」或「已达标」；最终放行由用户决定 |
| 长帧 Top3 候选归因 `[静态推断]` | ① 首帧渲染侧：无 Shader 预热 + 动态中文字体图集首次栅格化 + 首页大图上传（并叠加 WebGL 32MB 初始堆增长）；② 首页 `Awake`/`Start` 同帧集中：42 个 Text 换字体 + 强制 Canvas 更新 + 全量布局 + DOTween 首次初始化；③ 广告 SDK 启动后第 1 帧同步预加载（`Tap.*` JS 互操作 + 宿主素材回调） |
| 最严重工程风险 | **回归工具链已失效**：`Docs/audit/audit_levels.py` 采集目标为 `Stages/*.unity`，但当前关卡实体是 20 个 `.prefab`（`*.unity` = 0 个）；且 `levels-before.json` 的 20/20 关分数全部与当前 `Rooftop Campaign.asset` 漂移 → **旧基线不可复用**，详见 `perf-regression-plan.md` |
| 红线 | `TJWASMSDK.TJReportGameStart()` 启动完成上报链路的**位置、条件、时机一律不得改动**；埋点不得隐藏画面、不得降低测试帧率、不得伪造启动完成事件 |

**一句话结论**：启动首帧确实存在「多个首次使用事件（字体图集 / Shader 变体 / DOTween / 宿主 SDK / Canvas 重建）在同一两帧内叠加」的结构性条件 `[静态推断]`；但 1143ms 是否由它们造成、各占多少，**必须靠用户后续埋点实测证伪**，本波不给出任何数值断言。

---

## 2. 证据来源与基线口径

| 来源 | 用途 | 状态 |
| --- | --- | --- |
| `Assets/StreetSkate/Scripts/**/*.cs`（约 80 个） | 初始化顺序、同步操作、每帧开销 | 已离线通读关键文件 |
| `Assets/Scenes/ForbiddenMechanicsHome.unity`（8968 行） / `ForbiddenMechanicsStage.unity`（129 行） | 启动场景结构、序列化引用 | 已解析 |
| `Assets/StreetSkate/Campaign/Stages/*.prefab`（20 个） | 关卡 Prefab 指纹基线 | 已离线统计 |
| `Assets/Plugins/StreetSkateMiniGame.jslib` | WebGL 存档 / 启动完成上报桥接 | 已读 |
| `ProjectSettings/{GraphicsSettings,ProjectSettings,EditorBuildSettings}.asset` | 渲染 / WebGL 内存 / 构建列表 | 已读 |
| `C:/Users/Test/AppData/Local/Unity/Editor/Editor.log` | 引擎启动、Shader 编译、构建事件 | 已检索；**注意：其中 `ProcessInitializeOnLoadMethodAttributes (4620ms)` 等为 Editor 进程自身启动耗时，不是游戏运行时耗时，不得挪用** |
| `Docs/audit/{levels-before.md,levels-before.json,unity-check-before.json,audit_levels.py}` | 既有基线 | 已核对，**结论：过期 / 失配 / 待确认**（见第 9 节与回归计划） |

---

## 3. 启动链路逐文件审计表（文件 + 方法 + 行号）

### 3.1 首页启动阶段（WASM `callMain` 之后首个场景）

| # | 文件 / 方法 / 行号 | 触发时机 | 静态结论 `[静态推断，未经实测]` | 同步/每帧/重复 |
| --- | --- | --- | --- | --- |
| 1 | `RooftopCanvasGuard.cs` `Bootstrap()` L23–31 | `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`，早于任何场景 | 创建常驻 GameObject + `DontDestroyOnLoad` + `AddComponent`；`OnEnable` L33 订阅 `sceneLoaded` | 同步，仅 1 次 |
| 2 | `RooftopCanvasGuard.cs` `OnSceneLoaded` L37 → `Refresh()` L47–95 | 首页场景加载完成事件 | 遍历 `SceneManager.sceneCount` 全部场景 → `GetRootGameObjects` → 每个 root `GetComponentsInChildren(true, scalers)` **全量扫描**；对每个 `CanvasScaler` 调 `ConfigureScaler()`；L84 / L94 输出 2 条 `Debug.Log` | 同步，每次场景加载 1 次；`LateUpdate` L39–45 在分辨率/朝向/安全区变化时**可重复触发** |
| 3 | `RooftopScreenLayout.cs` `ConfigureScaler()` L112–123 | 被上一步调用 | 首页场景序列化为 `m_ScreenMatchMode: 1`（MatchWidthOrHeight，`Home.unity` L3683），而目标为 `Expand` → **判定不一致并写入三个字段**，会弄脏 `CanvasScaler` 并触发 Canvas 重建 `[静态推断]` | 同步，首次 1 次 |
| 4 | `EditorBuildSettings.asset` L8–13 / `ForbiddenMechanicsHome.unity` | 场景反序列化 | 首页 **102 个 GameObject / 125 个 MonoBehaviour / 42 个 `Text` / 48 个 `Image` / 16 个 `Button` / 90 个 `CanvasRenderer`**；反序列化时解析 `Rooftop Campaign.asset`（20 关定义，`RooftopHome` L3573 引用 guid `d5cb24e3…`）、`NotoSansSC-UI.ttf`（L3601，235112 B）、`Home Poster.png`（2556502 B，maxTextureSize 2048）、`Funk Game Loop.mp3`（L3635） | 同步，1 次 |
| 5 | `RooftopHome.cs` `Awake()` L82–111 | 首页所有 `Awake` | L84 已有 `ProfilerMarker("StreetSkate.Home.Initialize")`；L85 `ApplyWebFont(gameObject,false)`；L87–92 缓存 `designFrame`/`canvasFrame`/`designSize`；L94–103 `Find("Harbor key art")` + `screenBackdrop.SetParent(...,false)` + `SetAsFirstSibling()`（**改变层级**）；L105–108 `PrepareOverlay()` ×4 | 同步，1 次 |
| 6 | `RooftopHome.cs` `ApplyWebFont()` L113–119 → `RooftopScreenLayout.SetWebFont()` L99–105 | 上一步 | WebGL 下 `GetComponentsInChildren<Text>` **遍历全部 42 个 Text**，逐个改 `font` 且把 `Bold→Normal`、`BoldAndItalic→Italic`。改字体 / 字重会令 Text 重新生成几何，并在首次渲染时触发**动态字体图集栅格化与 `Font.textureRebuilt`** `[静态推断]` | 同步，1 次（每次打开新面板还会再调，见 #13） |
| 7 | `RooftopHome.cs` `PrepareOverlay()` L121–131 | `Awake` 内 ×4 | `SetParent` + `Stretch`（写 4 个锚点/偏移）+ 取 `GetChild(0)` + 改 `pivot` → 每个遮罩 1 次 RectTransform 脏标记 | 同步 ×4 |
| 8 | `RewardedVideoManager.cs` `Awake()` L90–101 | 首页 `Awake` | 单例 + `DontDestroyOnLoad` + `Log("Awake")`；首页场景确有 `TapTapAds` 对象（Home.unity L292）。**注意：真正的 SDK 调用不在此处，在 #16** | 同步，1 次 |
| 9 | `RooftopHome.cs` `Start()` L133–143 | 首页首帧 `Start` | L135 条件 `Canvas.ForceUpdateCanvases()`；**L136 手动调用 `LateUpdate()`**（与引擎本帧 `LateUpdate` 形成同帧潜在双次布局计算）；L137 `audioFeedback.Bind(false)`；L138 `Focus(startButton)` → `EventSystem.SetSelectedGameObject`；L139 `AnimateHome()`；L141 `StartCoroutine(ReportHomeReady())` | 同步，1 次 |
| 10 | `RooftopHome.cs` `LateUpdate()` L154–164 → `ApplyLayout()` L166–198 | 每帧（+ 被 #9 手动调用 1 次） | 比较 `canvasSize`/`safeArea`，变化才执行；`ApplyLayout` 内含 `CoverArtwork` ×2、`FitForegroundBase()`、`FitCard` ×4~5、`designFrame.localScale/sizeDelta/anchoredPosition` 写入、`screenMotion?.Kill()`。**有脏标记短路，稳态每帧开销低** `[静态推断]` | 每帧（条件执行） |
| 11 | `RooftopScreenLayout.cs` `UseLargerControls` L24–40 | `#10` 首次访问 | 首次访问 `Input.touchSupported` / `SystemInfo.deviceType`（平台查询），结果静态缓存 `cachedLargerControls` → **仅首次有开销** | 首次 1 次 |
| 12 | `RooftopHome.cs` `AnimateHome()` L536–544 → `RooftopUiMotion.SlideIn()` L23–39 | `#9` 内 | `DOTween.Sequence()` / `DOAnchorPos` / `DOFade` **首次调用** → 触发 DOTween 静态初始化：`Assets/Resources/DOTweenSettings.asset` 加载、Tweener/Sequence 容量分配、`DOTweenComponent` 创建 `[静态推断]`。`RooftopUiMotion.GetGroup()` L41–45 缺 `CanvasGroup` 时 `AddComponent` | 同步，首次 1 次 |
| 13 | `RooftopAudio.cs` `Bind(false)` L73–89 | `#9` L137 | `active = this`；`gameplay=false` **不创建** effects/wheels/grind/voice 四个 AudioSource；L87 `ApplyMusicState()`（L96–103 因 `musicSource == null` 直接 return）；**L88 条件 `platform != WebGLPlayer \|\| musicSource != null` → WebGL 首页首次不执行 `StartMusic()`** | 同步，1 次 |
| 14 | `RooftopPreferences.cs` `GetInt()` L64–75 → `ReadHost()` L23–30 → jslib L2–19 | `#13` 的 `MusicEnabled` / `EffectsEnabled` 读取 | WebGL 下每个新 key 首次读取走 `DllImport("__Internal")` → `tap.getStorageSync` + `_malloc` + `stringToUTF8`，**同步 JS 互操作**；`HostEntries` 字典缓存同 key 后续读取 | 同步，按 key 各 1 次 |
| 15 | `RooftopHome.cs` `ReportHomeReady()` L145–152 → jslib L33–42 | `Start` 后协程 `yield return null`（**第 2 帧**） | `reportedHomeReady = true` → `StreetSkateReportHomeReady()` → `window.TJWASMSDK.TJReportGameStart()`。**这是平台统计「启动完成」的事件**，不得提前/删除/伪造 | 第 2 帧，1 次 |
| 16 | `RewardedVideoManager.cs` `Start()` L103–110 → `PreloadAfterFirstFrame()` L219–223 → `Preload()` L225–245 → `CreateAd()` L247–297 | **第 2 帧**（`yield return null` 后） | `ReadHostEnvironment()` L299–314（`Tap.CanIUse("getAccountInfoSync")` + `Tap.GetAccountInfoSync()`）、`Tap.CanIUse("createRewardedVideoAd")` L254、`Tap.CreateRewardedVideoAd(...)` L278–282、注册 `OnLoad`/`OnError` L293–294 —— **一串同步宿主 JS 互操作 + 宿主侧素材加载**；`Log()` L177–190 每次 `Debug.Log` 且 WebGL 下入 `diagnosticLog` 队列 | 同步，第 2 帧 1 次；`OnAdLoaded`/`OnAdError` 为**异步回调**，可能落在启动后 2–4s 窗口 |
| 17 | `RooftopHome.cs` `Update()` L214–232 | 每帧 | 仅 `Input.GetKeyDown(KeyCode.Escape)` 判定 + 早退；稳态开销可忽略 `[静态推断]` | 每帧 |
| 18 | `RooftopCanvasGuard.cs` `LateUpdate()` L39–45 | 每帧 | 比较 `Screen.width/height/orientation/safeArea`；WebGL 宿主若在启动期多次上报尺寸/安全区变化，会**重复触发 `Refresh()` 全量扫描** `[静态推断]` | 每帧（条件执行） |
| 19 | 首帧 Canvas 渲染 | 首帧渲染阶段 | `m_PreloadedShaders: []`（`GraphicsSettings.asset` L37）、`m_PreloadShadersBatchTimeLimit: -1` L38 → **无 ShaderVariantCollection 预热**；42 个中文 Text 首次生成 → 动态字体图集栅格化；48 个 Image + 2048² 首页大图上传；URP 首次渲染管线初始化。`Editor.log` 显示项目曾编译 `TextMeshPro/*`、`AVProVideo/*`、`Skybox/Procedural` 等大量 Shader（**构建期日志，非运行时**） | 同步（WebGL 单线程），1 次 |
| 20 | `RooftopHome.cs` `ShowLevels()` L234–254 / `PrepareLevelGrid()` L415–437 / `PopulateLevels()` L367–398 | **仅用户点击「关卡」后** | 首次 `ApplyWebFont(levels)` + `SkinOverlay` ×2（`RooftopComicUi.SkinOverlay` L47–55 全量 `GetComponentsInChildren<Button>(true)` + `Resources.Load<Sprite>("Urban Comic/Cut Plate")` L27）+ `PrepareLevelGrid()` 运行时建 `GridLayoutGroup`/`ContentSizeFitter` + **L249 无条件 `Canvas.ForceUpdateCanvases()`** + 启动 `PopulateLevels` 协程（`Instantiate(levelTemplate)` L403，分帧预算 `LevelRowBudgetSeconds=0.004` L17、每帧 4 行 L385） | 交互触发；若平台自动化在 2–4s 内点了关卡列表，则**此帧是新的长帧源** `[待澄清]` |

### 3.2 进入关卡阶段（非首页，但属「同一帧集中加载大量资源」的重点）

| # | 文件 / 方法 / 行号 | 静态结论 `[静态推断，未经实测]` |
| --- | --- | --- |
| 21 | `RooftopHome.OpenLevel()` L499–506 → `RooftopStageLoader.TryLoad()` L22–33 | 运行时新建 `Canvas`+`CanvasScaler`+`GraphicRaycaster` 加载页，`DontDestroyOnLoad`，`CreateView()` L155–182 |
| 22 | `RooftopStageLoader.Load()` L35–90 | L40 `Resources.LoadAsync<RooftopStageDefinition>("Campaign Stages/"+id)`（20 个 definition 各 ~520 B，**仅小 asset**）；L51 `RooftopStageDistribution.Load()` → `Resources.Load`（**仅在本地加载失败的远程分支**，本地模式不触发）；L76 `SceneManager.LoadSceneAsync(SceneName)`；L85 `yield return SetupStage(pendingStage.StagePrefab)` |
| 23 | **`RooftopStageLoader.SetupStage()` L109–146，尤其 L112 `GameObject stage = Instantiate(prefab);`** | **源码 L111 明确注释「Unity 2022 clones the prefab synchronously」** → 这是全工程最明确的「同一帧集中加载大量资源」位置。20 关 Prefab 实测（离线统计）：GameObject **235 → 2394**、SpriteRenderer **114 → 1616**、序列化文本 **1.48 MB → 10.89 MB**；16–20 关均约 2400 GO / 1600 SpriteRenderer / ~10 MB。L115–137 的搬运**已按 `SetupFrameBudget=0.004` 分帧**，但 L112 的 `Instantiate` 本身未分帧 |
| 24 | `RooftopStageLoader.SetupStage()` L140–145 | 注释 **「Activate in the same frame and order so no gameplay Start observes a partial scene」**：所有 root 必须在**同一帧、按原顺序**激活。这是玩法正确性不变量，**任何「分帧激活」改写都会破坏它**（见第 8 节风险、回归计划第 6 节） |
| 25 | `RooftopRun.Start()` L85–129 | 单帧内集中：`InitializeStage.Auto()` L87、`RooftopSurfaceFeedback.Initialize()` L92–93、`InitializeParallax()` L101、`FindHighlightCrossings()` L102、`InitializeRelay()` L103、`BindStampBridges()` L104、`InitializeStreetLines()` L105、`InitializeRouteGuide()` L106、`InitializeHazards()` L107、`hud.GetComponentsInChildren<Button>(true)` L115、`audioFeedback.Bind()` L114、`hud.Bind()` L121、`Restart()` L128 —— **10+ 个初始化集中在同一 `Start`** |
| 26 | `RooftopRun.cs` L720 `Resources.LoadAll<Sprite>(...+"Rooftop Props")` | 一次性加载整张图集（`Assets/StreetSkate/Resources/Rooftop District/Rooftop Props.png` 354226 B）；同类：`RooftopHud.cs` L162 `Resources.LoadAll<Sprite>("Highlight Voice/Praise Lettering")`（596232 B）、`RooftopSurfaceFeedback.cs` L37–38 两次 `Resources.Load<Sprite>`、`HazardWarning.cs` L48 `Resources.Load<Material>`、`RooftopHoldButton.cs` L73 `Resources.Load<Sprite>` |
| 27 | `RooftopHud.Awake()` L74–81 | WebGL 下 `GetComponentsInChildren<Text>(true)` 全量换字体（同 #6，局内 HUD 另一次） |
| 28 | `RooftopHud.GameplayLayout.cs` `BindGameplayLayout()` L38–54 | L52 `Canvas.ForceUpdateCanvases()` + L53 `RefreshGameplayLayout()`；`RooftopHud.ApplySafeArea()` L156 在 `safeFrame.rect.size` 变化时每帧调用 `RefreshGameplayLayout()` L80–97 |

### 3.3 点名检查项的直接结论

| 检查项 | 结论 `[静态推断]` |
| --- | --- |
| 首次字体加载 | **无 TextMesh Pro 使用**（全项目仅 `DOTween.meta` 提及 TMP 模块；`Editor.log` 的 `TextMeshPro/*` 为构建期 Shader 编译）。用 uGUI `Text` + 动态字体 `NotoSansSC-UI.ttf`（235112 B，`RooftopHome` L3601 / `RooftopHud` L12 序列化引用）。`RooftopHome.Awake` L85 一次性给 42 个 Text 换字体并改字重；首次渲染才真正栅格化字形。**无预生成字符集、无静态字体图集、无 `Font.RequestCharactersInTexture` 预热调用** |
| 首次 Shader / Variant 预热 | **完全没有**。`GraphicsSettings.asset` L37 `m_PreloadedShaders: []`、L38 `m_PreloadShadersBatchTimeLimit: -1`；全项目 Grep `WarmupAllShaders\|ShaderVariantCollection\|WarmUp\|IPreprocessShaders` **0 命中**。L29–36 仅 7 项内置 Always-Included Shader |
| UI Layout Rebuild | 无 `LayoutRebuilder.ForceRebuildLayoutImmediate`（Grep 0 命中）；有 **4 处 `Canvas.ForceUpdateCanvases()`**：`RooftopHome.cs` L135（条件）、L249（无条件）、`RooftopHud.GameplayLayout.cs` L52、`RooftopControlLayoutEditor.cs` L319；另有 Editor-only 的 `RooftopComicMigration.cs` L612。`GridLayoutGroup` + `ContentSizeFitter` 在 `ShowLevels` 时运行时创建 |
| `Resources.Load` / `LoadAll` | 共 17 处（见第 5 节表）。**没有一次性 `Resources.LoadAll` 加载 `Rooftop Campaign.asset`**：20 关定义是 `RooftopHome.campaign` 的**场景序列化引用**（Home.unity L3573 → guid `d5cb24e3…`），在场景反序列化时整体载入；asset 仅 116 行纯文本（20 组 `sceneName/title/district/twoStars/threeStars` + `unlockAllLevels: 1`），**本体不是启动瓶颈** `[静态推断]`。真正的大资源是 20 个关卡 Prefab（经 `RooftopStageDefinition.stagePrefab` 按需引用） |
| GC Alloc / 回收触发点 | **无显式 `GC.Collect` / `UnloadUnusedAssets`**（Grep 0 命中）。潜在自动 GC 压力源：场景反序列化、`GetComponentsInChildren(true)` 全量扫描、`Instantiate` 克隆（最大 2394 GO）、`$"..."` 字符串插值、`Debug.Log`、`SetProgress()` L201 每帧字符串、DOTween 首次容量分配。WebGL 单线程 + `webGLInitialMemorySize: 32`（MB，`ProjectSettings.asset` L764）→ **堆增长（L766 `GrowthMode: 2` 几何、L768 step 0.2、L769 cap 96）期间的 `memory.grow` / GC 可能造成停主线程长帧** `[静态推断，未经实测]` |
| DOTween 首次初始化 | 无显式 `DOTween.Init` / `SetTweensCapacity`（Grep 0 命中），依赖**首次使用自动初始化**：`RooftopHome.Start` L139 → `AnimateHome()` L541 `DOTween.Sequence()` 是启动期首个 DOTween 调用；`Assets/Resources/DOTweenSettings.asset` 存在（1330 B）。WebGL 宏含 `DOTWEEN`（L785） |
| 广告 SDK 初始化 | `preloadOnStart = true`（L39）。`Awake` 仅建单例；**`Start` L108 起协程，第 2 帧 `Preload()` → `CreateAd()`** 才调用 `Tap.CanIUse` / `Tap.GetAccountInfoSync` / `Tap.CreateRewardedVideoAd`（同步宿主互操作）。`OnAdLoaded` L316 / `OnAdError` L330 为异步回调 |
| URP 渲染初始化 | `m_CustomRenderPipeline` L40 指向 URP 资产，`m_SRPDefaultSettings` L65 指向 URP GlobalSettings；`Renderer2D` 相关设置在 `Assets/Settings/`。首次渲染由引擎驱动，项目侧**无任何预初始化或预热代码** `[静态推断]` |
| WebGL 相关配置（供参考，不属本波改动） | `webGLCompressionFormat: 2`（Brotli）L759、`webGLDecompressionFallback: 0` L763、`webGLDataCaching: 0` L751、`webGLExceptionSupport: 1` L748、`webGLLinkerTarget: 1` L761、`webGLThreadsSupport: 0` L762、`webGLMemorySize/Initial: 32` L747/L764、`Maximum: 2048` L765、`webGLTemplate: Builtin:Default` L756、`runInBackground: 0` L83、`WebGL` 宏 `DOTWEEN;UNITY_MCP_READY;UNITY_MCP_DEPS_55` L785 |

---

## 4. 初始化顺序时间线（静态推断，未经实测）

> **口径歧义 `[待澄清]`**：「启动后 2–4 秒」未定义起算点。若以 `TJReportGameStart`（平台启动完成）为 0，则窗口落在首页显示后的交互/异步回调期；若以进程/点击为 0，则 14.18s 中前 8.83s 是首资源下载、5.47s 是 WASM 下载（两者有重叠）、callMain 1.49s，2–4s 可能仍在下载/反序列化阶段。**两种窗口的归因完全不同，必须由用户确认平台埋点的 t0 定义后才能收敛。**

| 序 | 阶段 | 主要事件（文件:行） | 性质 |
| --- | --- | --- | --- |
| T0 | `callMain` `[平台实测 1.49s]` | 引擎 / Mono / WebGL 平台模块初始化（`Editor.log` L141–207 为 **Editor 进程**日志，非运行时） | 引擎侧 |
| T1 | `BeforeSceneLoad` | `RooftopCanvasGuard.Bootstrap()` L23–31；订阅 `sceneLoaded` L33 | 同步 |
| T2 | 场景反序列化 | Home.unity 102 GO / 125 MB / 42 Text；载入 Campaign.asset、NotoSansSC-UI.ttf、Home Poster.png(2.5MB)、BGM 引用（`preloadAudioData: 0`，**音频数据不预载**） | 同步 + I/O |
| T3 | 全部 `Awake` | `RooftopHome.Awake` L82–111（`InitializeHome` marker、`ApplyWebFont` 42 个、4× `PrepareOverlay`、层级改写）；`RewardedVideoManager.Awake` L90–101 | 同步 |
| T4 | `sceneLoaded` 回调 | `RooftopCanvasGuard.Refresh()` L47–95：全场景 `GetComponentsInChildren(true)` 扫描 + `ConfigureScaler` 写入（与序列化值不一致）+ 2× `Debug.Log` | 同步 |
| T5 | 首帧 `Start` | `RooftopHome.Start` L133–143（条件 ForceUpdateCanvases、**手动 `LateUpdate()`**、Bind(false)、Focus、`AnimateHome`→DOTween 首次、起 `ReportHomeReady` 协程）；`RewardedVideoManager.Start` L103–110（起 `PreloadAfterFirstFrame`） | 同步 |
| T6 | 首帧 `LateUpdate` / 渲染 | `RooftopHome.LateUpdate` L154–164（+ `ApplyLayout`）、`RooftopCanvasGuard.LateUpdate` L39–45；**首帧渲染：动态字体图集栅格化、URP/Shader 变体首次使用、纹理上传**、可能的堆增长 / GC | 同步（WebGL 单线程） |
| T7 | 第 2 帧 | `ReportHomeReady` L145–152 → **`TJReportGameStart`（平台启动完成）**；`PreloadAfterFirstFrame` L219–223 → `Preload` → `CreateAd` L247–297（同步 `Tap.*` 互操作） | 同步 |
| T8 | T7 之后异步 | `OnAdLoaded` L316 / `OnAdError` L330 宿主回调；`RooftopCanvasGuard.Refresh` 因宿主重复上报尺寸而再次触发 | 异步 / 条件 |
| T9 | 用户交互后 | `PlayClick()` L516–520 → `StartMusic()` L122–135（**BGM 首次解码播放**）；`ShowLevels()` L234–254（SkinOverlay / PrepareLevelGrid / ForceUpdateCanvases / PopulateLevels 分帧）；`ShowWorkshop()` L262 `Resources.Load`；`OpenLevel()` L499–506 | 交互触发 |
| T10 | 进入关卡 | `RooftopStageLoader.Load` L35–90 → **`SetupStage` L112 `Instantiate(prefab)`（同步克隆，最大 2394 GO）** → 同帧按序激活 L140–145 → `RooftopRun.Start` L85–129（10+ 初始化） | 同步为主 |

---

## 5. 同步长任务清单（按「单帧不可拆分」程度排序）

| 等级 | 位置 | 单帧工作内容 | 是否已有分帧 | 可否延迟/懒加载 `[静态推断]` |
| --- | --- | --- | --- | --- |
| **A** | `RooftopStageLoader.cs` L112 `Instantiate(prefab)` | 同步克隆整关 Prefab（16–20 关约 2400 GO / 1600 SpriteRenderer / ~10 MB 文本） | **否**（L115–137 分的是「搬运/改 scaler」，不是克隆本身） | 可：拆子 Prefab 分帧实例化，但**必须与 L140–145「同帧按序激活」不变量协同设计** |
| **A** | `RooftopRun.cs` L85–129 `Start()` | 10+ 个 `Initialize*` + HUD Bind + Restart 集中在单帧 | 否 | 可：按依赖顺序分帧（需逐项确认依赖），风险高 |
| **B** | 首帧渲染（引擎侧） | 字体图集栅格化 + Shader 变体首次使用 + 纹理上传 + URP 初始化 | 无 | 可：静态字符集预生成 / ShaderVariantCollection 分帧 WarmUp（**WebGL 上 WarmUp 是否仍同步需实测**） |
| **B** | `RooftopHome.cs` L82–111 + L133–143 | 42 Text 换字体、4× PrepareOverlay、ForceUpdateCanvases、全量 ApplyLayout、DOTween 首次 | 无 | 可：字体按可见性懒换、布局延后到自然 LateUpdate、DOTween 预热或首个动画延后 |
| **B** | `RooftopCanvasGuard.cs` L47–95 `Refresh()` | 全场景根对象 `GetComponentsInChildren(true)` + 写 scaler + 2× Log | 无 | 可：去抖合并、缓存结果、日志降级为诊断开关 |
| **B** | `RewardedVideoManager.cs` L219–297 | 一串同步 `Tap.*` 宿主互操作 + 宿主侧素材加载 | 已延后 1 帧（`yield return null`） | 可：再延后到首次广告请求前；**风险：TapTap 官方建议「及早初始化」以保证填充率，需产品/用户审批** |
| **C** | `RooftopRun.cs` L720 / `RooftopHud.cs` L162 `Resources.LoadAll<Sprite>` | 整张图集一次性解码（354 KB / 596 KB PNG） | 否 | 可：拆单 Sprite / 按需加载 / 懒加载（均为**局内首次触发**，非首页启动） |
| **C** | `RooftopHome.cs` L241–253 `ShowLevels` | 首次 SkinOverlay + PrepareLevelGrid + 无条件 ForceUpdateCanvases + PopulateLevels | `PopulateLevels` 已分帧（L367–398，预算 0.004s / 每帧 4 行） | 可：Grid 预建到场景、ForceUpdateCanvases 条件化 |
| **C** | `RooftopPreferences.cs` L23–30 + jslib L2–19 | 每个新 key 首次 `tap.getStorageSync` 同步互操作 | 已有字典缓存 | 可：启动期批量预读或延后到实际需要 |
| D | `Rooftop Campaign.asset` 反序列化 | 116 行纯文本，20 关定义 | — | **不必优化**：本体极小，非瓶颈 `[静态推断]` |

---

## 6. 「启动后 2–4 秒 1143ms 长帧」候选归因排序（静态推断，未经实测）

> 排序依据 = 「在 2–4s 窗口内是否可能落到主线程同步执行」×「代码/配置证据强度」×「与 WebGL 单线程 / 小初始堆的耦合度」。**所有条目均为待证伪假设，不是结论。**每条给出可证伪验证方法（用户后续用第 7 节埋点采集）。

| 排名 | 候选归因 | 静态证据 | 可能性 `[静态推断]` | 可证伪验证方法（埋点填充） | 若不成立的判据 |
| --- | --- | --- | --- | --- | --- |
| **1** | **首帧渲染侧叠加：动态中文字体图集首次栅格化 + 无 Shader 预热导致变体首次编译 + 首页 2048² 大图上传**，并叠加 WebGL 初始堆 32MB 几何增长 | `m_PreloadedShaders: []`（L37）；42 个 Text 在 `Awake` 统一换为动态中文字体（L85/L113–119）；`Home Poster.png` 2.5MB / maxTextureSize 2048；`webGLInitialMemorySize: 32` + `GrowthMode: 2` + step 0.2 + cap 96 | **高** | 埋点 `S5 FirstFrameRender` 区间 + `Font.textureRebuilt` 事件计数/时刻 + `S6` 帧耗时直方图；对照实验：预生成静态字符集 / 加 ShaderVariantCollection 后长帧是否消失 | 若长帧完全落在脚本区间（S2–S4）而非渲染区间，或 `textureRebuilt` 次数为 0，则降级 |
| **2** | **首页 `Awake`/`Start` 同帧集中初始化**：42 Text 换字体 + `Canvas.ForceUpdateCanvases` + 手动 `LateUpdate()` 全量 `ApplyLayout` + 4× `PrepareOverlay` + DOTween 首次初始化 + `RooftopCanvasGuard.Refresh` 全场景扫描 | `RooftopHome.cs` L84–111 / L133–143；`RooftopCanvasGuard.cs` L47–95；`ConfigureScaler` 与序列化值不一致（L3683 vs L112–123）；无 `DOTween.Init` 显式预热 | **高** | 埋点 `S2 AwakeAll` / `S3 SceneLoadedHook` / `S4 FirstStart` 分段计时；现有 `ProfilerMarker("StreetSkate.Home.Initialize")` 可复用；记录 `Refresh()` 调用次数 | 若 S2–S4 三段各自均 < 阈值且长帧在 S5 之后，则归因不成立 |
| **3** | **广告 SDK 第 2 帧同步预加载 + 宿主素材异步回调落在窗口内** | `RewardedVideoManager.cs` L108 / L219–297：`Tap.GetAccountInfoSync` / `Tap.CanIUse` / `Tap.CreateRewardedVideoAd` 同步 JS 互操作；`OnAdLoaded` L316 / `OnAdError` L330 异步回调无时间上限；`preloadOnStart=true` L39 | **中高** | 埋点 `S8 AdPreload`：记录 `CreateAd` 起止、`OnAdLoaded`/`OnAdError` 时间戳与 `LastStage`；对照：临时关 `preloadOnStart`（**需用户单独批准，属产品行为改动**）后长帧是否消失 | 若 `CreateAd` 同步段 < 阈值且长帧与 `OnAdLoaded` 时刻不重合，则排除 |
| 4 | **若测试流程在 2–4s 内进入关卡：`SetupStage` L112 同步 `Instantiate` 大 Prefab**（+ `RooftopRun.Start` 集中初始化） | 16–20 关 Prefab 约 2400 GO / ~10 MB；源码 L111 注释明确「clones synchronously」；`ForbiddenMechanicsStage.unity` 为空壳场景（129 行 / 0 GO），全部内容由 Prefab 填充 | **中（条件性，取决于平台测试是否自动进入关卡）** `[待澄清]` | 埋点 `S9 StageLoad`：`LoadAsync` / `Instantiate` / `SetupStage` / `RooftopRun.Start` 前后；并确认平台自动化脚本在启动后是否点击关卡 | 若长帧发生在未进关卡的纯首页停留，则排除 |
| 5 | **自动 GC / WASM 堆增长停主线程** | 无显式 `GC.Collect`；但反序列化 + 全量 `GetComponentsInChildren(true)` + 大 `Instantiate` + 字符串插值带来分配；WebGL 单线程 + 32MB 初始堆几何增长 | **中** | 埋点 `S6` 时同步记录 `GC.CollectionCount(0..2)` 与 `ProfilerRecorder("GC Allocated In Frame")`；观察长帧帧号与 GC 计数跃变是否重合 | 若长帧帧无 GC 计数跃变、且已用大对象预分配消除堆增长后仍存在，则排除 |
| 6 | **`RooftopCanvasGuard.Refresh()` 被宿主重复触发**（启动期多次上报 Screen 尺寸/安全区/朝向） | L39–45 每帧比较，变化即全场景扫描 + 2× `Debug.Log`；`UseLargerControls` L32–35 首次平台查询 | **中低** | 埋点 `S3` 记录 `Refresh()` 调用次数与每次耗时；检查 `Editor.log`/真机日志中 `[StreetSkate][UI]` 输出条数 | 若 `Refresh()` 仅 1 次且耗时可忽略，排除 |
| 7 | **BGM 首次解码播放** | `Funk Game Loop.mp3` 2263379 B；但 `preloadAudioData: 0`、`loadType: 1`，且 `Bind(false)` L88 在 WebGL 首页**不会** `StartMusic()`；只有用户 `PlayClick()` L516–520 才触发 | **低（首页启动阶段基本可排除；交互后仍可能）** | 埋点 `StartMusic()` 起止；确认长帧时刻是否有首次点击 | 若长帧时刻无点击且 `StartMusic` 未调用，排除 |
| 8 | **`ShowLevels` 首次打开关卡列表**（SkinOverlay / PrepareLevelGrid / 无条件 ForceUpdateCanvases / 20 行 Instantiate） | `RooftopHome.cs` L241–253、L415–437；`PopulateLevels` 已按 0.004s 预算分帧（L367–398） | **低–中（条件性）** | 埋点 `ShowLevels` 首帧；确认平台自动化是否触发 | 若未打开列表，排除 |

**归因优先级使用说明**：1–3 为「纯首页停留」情形下的主嫌疑；4 与 8 需先确认平台测试的交互脚本；5–6 为叠加放大因素；7 基本可排除但保留证伪路径。**禁止把任一假设写成结论、禁止填报任何毫秒数。**

---

## 7. 启动后前 5 秒埋点方案（本波只设计，不落代码）

### 7.1 设计原则与硬红线

| 红线 | 具体约束 |
| --- | --- |
| **不得伪造启动完成事件** | `RooftopHome.ReportHomeReady()` L145–152、`reportedHomeReady` 静态标志、`StreetSkateReportHomeReady` 的 `DllImport`、`StreetSkateMiniGame.jslib` L33–42 的 `TJWASMSDK.TJReportGameStart()` —— **位置、条件、`yield return null` 帧数、调用顺序全部冻结**。禁止把上报提前到 `Awake`/`Start`、禁止删 `yield return null`、禁止为「改善平台启动数据」而上报假完成。优化若导致首页可交互时刻变化，**必须如实上报，不得补偿性提前** |
| **不得隐藏画面** | 不改任何 `Canvas.enabled` / `CanvasGroup.alpha` / `SetActive(false)` / 相机 culling / 渲染层；不改 `Home Poster` 等可见资源 |
| **不得降低测试帧率规避测试** | 不设置 `Application.targetFrameRate`、不改 `Time.timeScale`、不改 `vSyncCount`、不注入人为 `WaitForSeconds`/`Thread.Sleep` 拉长帧以稀释长帧统计 |
| **不得改变玩法与初始化顺序** | 埋点为**只读观测**：只加时间戳采集与汇总输出，不改动任何现有逻辑分支、不改 `SetupStage` L140–145 的「同帧按序激活」、不改机关/物理/预警/广告/音频/存档 |
| **埋点自身不得制造长帧** | 禁止每帧 `Debug.Log` / 字符串拼接 / LINQ / 装箱；使用固定容量 `struct` 环形缓冲，**5 秒窗口结束后一次性输出 1 条汇总日志** |
| **不得污染平台测试信号** | 埋点默认由编译宏或运行时开关控制；正式提测包与埋点包的口径需分开记录，避免把「埋点开销」计入达标判断 |

### 7.2 复用现有 `ProfilerMarker`（不重造轮子）

| 现有 Marker | 位置 | 本方案处理 |
| --- | --- | --- |
| `StreetSkate.Home.Initialize` | `RooftopHome.cs` L18，L84 `Awake` 内 `Auto()` | 直接复用，作为 S2 子区间 |
| `StreetSkate.Home.BuildLevelRows` | `RooftopHome.cs` L19，L382 `PopulateLevels` 内 | 直接复用 |
| `StreetSkate.Stage.Initialize` | `RooftopRun.cs` L12，L87 `Start` 内 | 直接复用，作为 S9 子区间 |
| `StreetSkate.Stage.SampleRoute` | `RooftopRun.cs` L13 | 保留 |
| `StreetSkate.Stage.WarmSurfaceFeedback` | `RooftopSurfaceFeedback.cs` L9 | 保留 |

> `ProfilerMarker.Auto()` 在 **非 Development Build** 下由条件编译裁剪，单次开销近零；Development Build 下每次 Begin/End 有微秒级开销并产生 Profiler 数据 `[静态推断，未经实测]`。WebGL 上以**轻量时间戳 + 聚合日志**为主通道，`ProfilerMarker` 作为 Profiler 连接时的补充通道。

### 7.3 采样区间划分（t0 = 首次 `RuntimeInitializeOnLoadMethod` 或 `Awake`，**由用户确定后冻结**）

| 区间 ID | 名称 | 起止 | 插入点（文件 + 方法 + 行号） | 采集内容 |
| --- | --- | --- | --- | --- |
| S0 | `Bootstrap` | `BeforeSceneLoad` → 场景加载开始 | `RooftopCanvasGuard.Bootstrap()` L24 起 / L31 止 | 时间戳、调用次数 |
| S1 | `SceneDeserialize` | 场景反序列化 | **引擎侧，无法插入 C# 埋点** → 用 `S0` 末 → `S2` 首的间隙间接估计 | 区间长度（间接，标注「含引擎反序列化，不可细分」） |
| S2 | `AwakeAll` | 首个 `Awake` → 末个 `Awake` | `RooftopHome.Awake()` L82/111（内部 L84 已有 Marker）；`RewardedVideoManager.Awake()` L90/101 | 起止、`ApplyWebFont` 遍历 Text 数、`PrepareOverlay` 次数 |
| S3 | `SceneLoadedHook` | `sceneLoaded` 回调 | `RooftopCanvasGuard.OnSceneLoaded()` L37 → `Refresh()` L47/L95 | 起止、扫描 root 数 / scaler 数、`Refresh` 累计次数 |
| S4 | `FirstStart` | 首帧所有 `Start` | `RooftopHome.Start()` L133/L143；`RewardedVideoManager.Start()` L103/L110 | 起止、子项：`ForceUpdateCanvases` L135、手动 `LateUpdate()` L136、`Bind(false)` L137、`AnimateHome` L139；`jslib` 读档次数 |
| S5 | `FirstFrameRender` | 首帧 `LateUpdate` 末 → 次帧 `Update` 首 | `RooftopHome.LateUpdate()` L154 末尾、`RooftopCanvasGuard.LateUpdate()` L39；配合 `Canvas.willRenderCanvases` 观察（**只读订阅**） | 区间长度、`Font.textureRebuilt` 事件次数/时刻、`ApplyLayout` 是否执行 |
| S6 | `FrameBudget` | t0 起 5 秒内**每帧** | 单一常驻轻量组件（Wave 2 新增，位置待 engineering-lead 定），在 `Update`/`LateUpdate` 记录 `Time.realtimeSinceStartupAsDouble` | 帧序号、帧间隔；仅记录 `dt > 16.7ms` 的帧（含 1143ms 长帧），写固定容量环形缓冲 |
| S7 | `Coroutines` | 各协程首轮 `yield return null` 前后 | `RooftopHome.ReportHomeReady()` L146/L151（**只加时间戳，不改 `yield return null`、不改 `reportedHomeReady`、不改 `StreetSkateReportHomeReady()` 调用**）；`RooftopHome.PopulateLevels()` L367/L397 | 触发帧号、耗时 |
| S8 | `AdPreload` | 广告预加载全链路 | `RewardedVideoManager.PreloadAfterFirstFrame()` L219/L223、`Preload()` L225/L245、`CreateAd()` L247/L297、`ReadHostEnvironment()` L299、`OnAdLoaded()` L316、`OnAdError()` L330、`Log()` L177 | `CreateAd` 起止、各 `Tap.*` 互操作前后、回调时间戳、`LastStage` |
| S9 | `StageLoad`（条件性） | 进入关卡 | `RooftopStageLoader.TryLoad()` L22/L33、`Load()` L35/L90（L40 `LoadAsync`、L76 `LoadSceneAsync`）、`SetupStage()` L109/L146（**L112 `Instantiate` 前后单独打点**）、`RooftopRun.Start()` L85/L129、`RooftopHud.BindGameplayLayout()` L38/L54 | 各段起止、Prefab 名、克隆对象数（可选）、`ForceUpdateCanvases` 次数 |

### 7.4 轻量记录实现约束（代码片段建议，**仅示意，本波不落代码**）

```csharp
// 仅示意：Wave 2 由 engineering-lead 实现；本波不写入工程
// 目标：固定容量、无装箱、无每帧字符串、5 秒后一次性输出
internal struct PerfSample { public int Frame; public double T; public double Dt; public int Id; }

// 采集：只在 dt > 阈值时写入环形缓冲（容量建议 512，静态推断，需实测校准）
// if (dt > 0.0167) buffer[head++ & 511] = new PerfSample { ... };
// 输出：窗口结束一次性 Debug.Log，格式固定，便于离线 grep
// Debug.Log($"[StreetSkate][Perf] ...");  // 全窗口仅 1 次
```

- 时间源：`Time.realtimeSinceStartupAsDouble`（WebGL 下映射到 `performance.now()`，单次调用微秒级 `[静态推断，未经实测]`）。
- 输出通道：沿用 `Debug.Log` → WebGL `console`；`StreetSkateMiniGame.jslib` 已有 `console.warn` 通道可参照。真机用 vConsole / Chrome DevTools 抓取 `[StreetSkate][Perf]` 前缀。
- **GC 与堆增长辅助观测（可选）**：`GC.CollectionCount(0..2)` 与 `ProfilerRecorder("GC Allocated In Frame")` 仅在 S6 长帧帧读取，不每帧读。
- **字体辅助观测（可选）**：订阅 `Font.textureRebuilt` 记录次数与时刻，用于证伪归因 #1。

### 7.5 WebGL 开销评估（静态推断，未经实测）

| 项 | 评估 | 缓解 |
| --- | --- | --- |
| `Time.realtimeSinceStartupAsDouble` | 单次微秒级；S6 每帧 1~2 次 | 仅在超阈值帧做写缓冲 |
| 环形缓冲写入 | 固定容量 `struct`，无分配 | 容量 512，溢出覆盖 |
| `Debug.Log` | WebGL 下走 JS console，**单条毫秒级 + 字符串分配** `[静态推断]` | 全窗口仅输出 1 条汇总，禁止每帧输出 |
| `ProfilerMarker.Auto()` | 非 Development Build 条件编译裁剪；Development Build 有微秒级 + 数据序列化开销 | 正式包关闭 ProfilerRecorder |
| `Font.textureRebuilt` / `Canvas.willRenderCanvases` 订阅 | 事件本身由引擎触发，订阅回调仅记时间戳 | 只读，不改 Canvas 状态 |
| **合计** | **结构性推断 < 0.05ms/帧量级，不隐藏画面、不改帧率、不改启动完成上报**；具体数值**必须用户实测填充** | — |

### 7.6 用户后续自行采集流程（本波不执行）

1. Wave 2 由 `engineering-lead` 按 §7.3 插入埋点（**唯一允许的代码改动范围**，须经主理人/用户批准）；本报告不落任何代码。
2. 用户自行决定是否构建 **Development Build 的 WebGL 测试包**（本波不构建、不导出、不上传）。
3. 在 TapTap 宿主 / Chrome DevTools / vConsole 抓取 `[StreetSkate][Perf]` 汇总日志与 `S6` 长帧帧号。
4. 记录：设备型号（重点 OPPO PCEM00）、网络、是否进入关卡、是否点击关卡列表、启动完成上报时刻。
5. 将日志文本回传，由 `quality-lead` 按 §6 逐条证伪 / 确认归因，并**回填真实耗时数字**（本报告一律留白）。
6. 对照实验（每次仅改 1 个变量）：预生成字符集 / ShaderVariantCollection / 关闭广告预加载 / 是否进关卡。每轮保留原始日志。

---

## 8. 延迟执行 / 分帧 / 懒加载方案（P0 / P1 / P2，**只给方案与片段，本波不落代码**）

> **收益口径（统一，禁止编造数值）**：
> - 单帧峰值改善量 `Δ = T_long_before − T_long_after`，两个量**均须用户实测**，本报告留白；
> - 结构性估算只给相对关系：把 `N` 个对象的单次同步克隆拆为 `M` 帧，单帧对象数由 `O(N)` 降为 `O(N/M)`（**结构性推断，非毫秒结论**）；
> - 启动总时长改善必须由平台侧重新测量，**不得用本报告估算值冒充平台实测值**；
> - 每条方案必须附「可证伪验证方法」与「回归风险」，并与 `perf-regression-plan.md` 的验收清单联动。

### P0（低风险，首页启动直接相关；建议 Wave 2 优先评估）

| ID | 方案 | 插入点 | 代码片段建议（示意） | 预期收益估算口径 | 风险 / 回归关注 |
| --- | --- | --- | --- | --- | --- |
| P0-1 | 广告预加载从「第 2 帧」延后到「首次激励视频请求前」或首页可交互后 N 帧 | `RewardedVideoManager.cs` L108 / L219–223 | 把 `StartCoroutine(PreloadAfterFirstFrame())` 改为由 `Show()` L117 首次调用时触发懒 `Preload()`；或保留协程但 `yield return new WaitForSecondsRealtime(...)` 移到启动窗口外 | 从 S8 区间移除 `CreateAd` 同步段；`Δ ≈ S8.CreateAd 实测耗时` | **TapTap 官方建议「及早初始化」以提升填充率**（源码 L38 注释）→ 可能影响广告填充/收益，**须产品与用户单独审批**；不得改变 `Show()` 的失败诊断行为 |
| P0-2 | `RooftopCanvasGuard.Refresh()` 去抖 + 缓存 + 日志降级 | `RooftopCanvasGuard.cs` L37 / L39–45 / L47–95 | `sceneLoaded` 与 `LateUpdate` 同帧合并为一次；缓存已配置 scaler 的 `HashSet`；`Debug.Log` L84/L94 用诊断宏包裹 | 减少 `Refresh()` 次数 `k`；`Δ ≈ k × 单次 Refresh 实测耗时` | 需保证分辨率/安全区变化时仍重新配置；否则 UI 缩放回归（安全区、4:3~2.4 宽高比） |
| P0-3 | 首页字体替换按可见性/激活态收窄 + 预生成静态字符集 | `RooftopHome.ApplyWebFont()` L113–119、`RooftopScreenLayout.SetWebFont()` L99–105 | 对 `GetComponentsInChildren<Text>(false)` 只处理当前激活面板；把首页用到的中文字符预生成到字体图集（Editor 侧预热，非运行时） | 减少首次 `Font.textureRebuilt` 次数与字形栅格化量；`Δ` 需 S5 实测 | **字重改写（Bold→Normal）是刻意的中文单字重兼容逻辑**（L102–104 注释），不得误删；字符集不全会出现缺字；构图/画质回归需比对 |
| P0-4 | 首帧布局去重：`Start` 内手动 `LateUpdate()` 改为依赖引擎自然 `LateUpdate` | `RooftopHome.cs` L136 | 删除 L136 手动调用，或加「本帧已 ApplyLayout」标志 | 减少同帧一次全量 `ApplyLayout`；`Δ ≈ 单次 ApplyLayout 实测耗时` | **可能改变首帧构图出现时机**（首帧 vs 次帧），需美术构图比对与用户确认；安全区/响应式布局必须逐项回归 |
| P0-5 | `Canvas.ForceUpdateCanvases()` 条件化 / 移除无条件调用 | `RooftopHome.cs` L135（条件，保留）、L249（无条件）、`RooftopHud.GameplayLayout.cs` L52 | L249 改为「Grid 内容变化时才调用」；L52 保留但记录调用次数 | 减少强制 Layout Rebuild 次数 | 关卡列表滚动位置 / Grid 尺寸可能首帧不正确，需 UI 回归 |

### P1（中风险，涉及进入关卡链路与渲染预热）

| ID | 方案 | 插入点 | 代码片段建议（示意） | 预期收益估算口径 | 风险 / 回归关注 |
| --- | --- | --- | --- | --- | --- |
| P1-1 | **把大 Prefab 拆为子 Prefab 分帧实例化**，替换 L112 单次 `Instantiate` | `RooftopStageLoader.SetupStage()` L109–146 | 按 root 分组预拆 Prefab；`foreach (var sub in subPrefabs) { Instantiate(sub); if (budget exceeded) yield return null; }`；**所有子对象创建完成后，仍严格执行 L140–145 的「同帧、按原顺序激活」** | 单帧克隆对象数 `O(N)→O(N/M)`；`Δ` 须 S9 实测 | **最高风险项**：L140–145 注释明确「no gameplay Start observes a partial scene」；分帧创建期间不得让任何对象 `activeSelf=true`；激活顺序必须与改前完全一致；**必须过回归计划第 6 节全部检查项** |
| P1-2 | `RooftopRun.Start()` 初始化按依赖分帧 | `RooftopRun.cs` L85–129 | 拆成 `IEnumerator InitializeStageSteps()`，按 `Initialize*` 依赖图分帧；`Restart()` L128 前必须全部完成 | 单帧初始化项数 10+ → 分摊；`Δ` 须实测 | 各 `Initialize*` 间存在隐式依赖（如 `FindHighlightCrossings` 依赖 `InitializeStreetLines`），需 engineering-lead 逐项确认；物理/预警/机关初始化顺序不得变 |
| P1-3 | `Resources.LoadAll<Sprite>` 改为按需单 Sprite / 预切图集 | `RooftopRun.cs` L720、`RooftopHud.cs` L162 | 用 `Resources.Load<Sprite>(path+name)` 按名称取；或把整图拆为独立 Sprite 资源 | 减少一次性解码纹理大小；`Δ` 须实测 | Sprite 名称/引用 GUID 变化会触发「美术引用完整性」回归；`highlightStickers` L45 静态缓存语义需保持 |
| P1-4 | ShaderVariantCollection 预热（**需先实测 WebGL 行为**） | `GraphicsSettings.asset` L37 `m_PreloadedShaders`；首页加载后分帧 `WarmUp()` | 收集首页/局内实际变体 → Editor 生成 SVC → 运行时分帧 `svc.WarmUpProgressively()` | 若首帧变体编译是长帧主因，`Δ ≈ 首帧 Shader 编译实测耗时` | **WebGL 上 `WarmUp` 可能仍是同步编译甚至更慢**（`[静态推断，未经实测]`）；且在首页「凭空预热」可能把长帧前移而非消除。**必须先做 §7.6 对照实验，未证实前不建议落地** |
| P1-5 | WebGL 初始堆评估（**仅交 release-ops-lead / 用户决策，本波不改**） | `ProjectSettings.asset` L747/L764–769 | 评估 `webGLInitialMemorySize` 由 32 调高以减少启动期 `memory.grow` 次数 | 若堆增长是长帧主因，`Δ ≈ 减少的 grow/GC 次数 × 单次实测耗时` | 属构建配置（T4 范围），**本波禁止修改**；提高初始内存会增加首屏内存占用，需平台侧评估 |

### P2（结构性 / 需跨角色协同，本波只给验收口径）

| ID | 方案 | 说明 | 风险 |
| --- | --- | --- | --- |
| P2-1 | 20 关 Prefab 资源复用（拆共享 Sprite / 材质 / 机关 Prefab） | 16–20 关各约 10 MB、2400 GO，存在大量重复序列化数据的**可能性** `[静态推断，未做逐字段去重分析]`。主责在 `engineering-lead` / `art-director`（T1/T2） | 会大规模改动 Prefab 结构 → **必须全量走 `perf-regression-plan.md` 的 20 关指纹比对**；本波不擅自判定「有多少可复用」 |
| P2-2 | 关卡资源按需/流式加载 | 目前 `Campaign Stages/*.asset` 仅 520 B，只按需引用 1 个 Prefab，**已是懒加载形态** `[静态推断]`；进一步优化空间在 Prefab 内部 | 不得破坏 `RooftopStageDefinition.StageId/StagePrefab` 契约 |
| P2-3 | 首资源下载 8.83s / WASM 5.47s 链路 | 属下载/压缩/CDN/分包范畴 | **硬约束：不配置 CDN、不开 WASM 分包**，本波不碰；归 `release-ops-lead` T4 |

---

## 9. 需 Editor 侧确认清单（本波无 MCP 权限，交主理人中转）

| # | 待确认项 | 为什么必须 Editor 侧 |
| --- | --- | --- |
| E1 | `a97c105638bdf8b4a8650670310a4cd3` 等 **23 个在 Assets `.meta` 中无法解析的 GUID**（离线扫描 29 个文件 / 68758 处引用 / 6454 处未解析，其中该 guid 独占 5844 处）究竟是**内置/包内资源**还是**真断链** | 离线无法访问 `Library/PackageCache` 与内置资源 GUID 表；需 `AssetDatabase.GUIDToAssetPath` |
| E2 | `unity-check-before.json` 报「38 个 GUID / 1543 处引用」与本报告口径（23 个 / 6454 处）**为何不一致** → 需统一扫描范围与白名单（`builtinGuidAllowlist`） | 需确认该脚本的扫描集合 |
| E3 | URP `Renderer2D` / `UniversalRenderPipelineAsset` 的**实际 Shader 变体数量与首帧编译行为**；`Editor.log` 中 `TextMeshPro/*`、`AVProVideo/*` 是否真被打进 WebGL 包 | 需 Build Report / Editor `ShaderUtil` 查询 |
| E4 | `webGLMemoryGrowthMode: 2` 在 Unity 2022.3.62 的确切语义与启动期实际 `memory.grow` 次数 | 需构造 Development Build 或 Editor Profiler |
| E5 | `Home Poster.png` / `NotoSansSC-UI.ttf` 的**运行时实际内存占用**（解压后纹理、字体图集大小） | 需 Editor 导入器 / Profiler |
| E6 | 20 关 Prefab 中 Collider2D 各 class id 与组件名的准确映射（本报告用字段级指纹规避，不做名称断言） | 需 `ClassIDAssignment` |
| E7 | `WebGL` 宏 `UNITY_MCP_READY;UNITY_MCP_DEPS_55`（L785）是否影响运行时程序集/启动 | 需构建配置确认（归 T4） |
| E8 | 首页 `CanvasScaler` 序列化为 `MatchWidthOrHeight`（L3683）而运行时被 `ConfigureScaler` 改为 `Expand` → **确认这是刻意设计还是配置漂移** | 需 Editor 中查看实际生效值 |

---

## 10. 未验证项声明（不得假装已验证）

| 项 | 状态 |
| --- | --- |
| 1143ms 长帧的真实成因与占比 | **未验证** —— 全部为静态假设，需 §7 埋点实测证伪 |
| 任一方案的实际收益（毫秒/秒） | **未验证** —— 本报告只给估算口径，无数值 |
| 埋点在 WebGL 上的真实开销 | **未验证** |
| `m_PreloadedShaders: []` 是否真的导致首帧 Shader 编译卡顿 | **未验证**（`P1-4` 明确要求先对照实验） |
| 动态字体图集是否触发多次 `textureRebuilt` | **未验证** |
| WASM 堆增长 / GC 是否与长帧重合 | **未验证** |
| 广告 `OnAdLoaded` 回调时刻是否落在 2–4s | **未验证** |
| 平台自动化测试在启动后 2–4s 是否进入关卡 / 点击关卡列表 | **[待澄清]**，直接影响归因 #4 / #8 |
| 「启动后」的时间零点是 `TJReportGameStart` 还是进程启动 | **[待澄清]**，直接影响整个归因排序 |
| `audit_levels.py` 与 `levels-before.json` 能否作为回归基线 | **结论：不能**（详见 `perf-regression-plan.md`） |

---

*本报告为 Wave 1 只读产出。所有结论标注「静态推断，未经实测」；质量门为建议性（advisory），最终放行由用户决定。*
