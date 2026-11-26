# 《禁忌力学》Unity UI 屏幕自适应排查报告（只读审计）

- **审计对象**：`E:/PrivateFile/UnityProject/Street_Skate`（Unity 2022.3.62f3c1，2D URP，TapTap 小游戏 / WebGL 双目标）
- **审计日期**：2026-11-26
- **审计性质**：**只读**。未修改任何代码、Scene、Prefab、资源、ProjectSettings；未执行 git 操作；未运行编辑器播放或构建。
- **审计方法**：
  1. 自写 Unity YAML 解析器（临时目录，工程外）逐文档解析 `*.prefab` / `*.unity`，还原 GameObject 层级、RectTransform、Canvas、CanvasScaler、Image、Text、Layout 组件；
  2. 读取 `*.png` 文件头取原始像素尺寸，与 UI 框体尺寸做比例比对；
  3. 逐行人工复核 UI 相关脚本；
  4. 直接检查真实构建产物（`Builds/StreetSkate-Mobile-20261125/`）中的 `index.html`、`style.css`、`game.json`、`weapp-adapter.js`、Unity 框架 JS。
- **未做**：未在真机/浏览器实测，未做分辨率切换实机验证。凡属推断均已标注「推测」。

---

## 0. 结论速览

1. **引擎侧不存在任何非等比缩放**。全量核对：HUD 预制体 123 个 RectTransform、首页 117 个 RectTransform，`m_LocalScale` 除各自的 Canvas 根（`0,0,0`，由 Canvas 接管）外**全部为 (1,1,1)**；运行时代码里的 `localScale` 赋值**全部是 `Vector3.one * scale` 单标量**。也就是说，**没有任何一处在"把 UI 拉扁"**——画布缩放本身是等比的。
2. **真正的问题是"固定像素布局没有跟随画布宽度"**，不是缩放比例问题。HUD 顶部信息簇用 `x = 124 / 475 / 747` 这类绝对坐标写死在 1280 宽的基准里，只做整体 `×1.16` 等比放大，不贴右边缘锚点。屏幕越宽，"压扁/错位"的观感越强：21:9 时右上角计分簇只到屏宽 **66%**，右侧 **34%** 空白。
3. **项目同时使用两套参考分辨率**（首页 1920×1080、局内 HUD 1280×720），在 `Expand` 模式下同一台设备上两套 UI 的物理尺寸相差 **1.5 倍**（1080p 屏：HUD 1.5 px/单位，首页 1.0 px/单位），这是"首页正常、局内别扭"这类主观差异的结构性来源。
4. 另有一处**静态**九宫格塌陷：`Campaign HUD/Safe frame/Race information/Action status` 高 28px，而所用 `Panel.png` 上下边框各 18px，中段算出 **−8px**，视觉上呈现被"压扁"的横条。此问题与屏幕比例无关，电脑端同样存在。
5. **最重要的一条**：项目里已有一份构建后处理补丁 `Assets/StreetSkate/Editor/MiniGameScreenAdapterFix.cs`，其注释直接写明——TapTap 转换产物 `plugins/screen-adapter.js` 在方向切换时混用 `screenWidth/screenHeight`（不随方向变化的物理尺寸），宿主随后把 `canvas.style` 设成**竖屏物理尺寸**，导致"横屏游戏的整帧被非等比拉伸，表现就是 UI 全部被压扁、分辨率异常"。**这才是"手机端 UI 被拉伸压扁"的真正机制**，而且它发生在 Unity 之外（容器层），Unity 侧无论怎么调都治不好。该补丁已随 11-25 的构建写入产物，详见 §7.4。

---

## 1. UI 系统整体架构与层级

### 1.1 架构总览

项目 UI 分两条互不相通的链路，**没有统一的 UI 框架层**：

| 链路 | 载体 | 设计基准 | 缩放策略 | 自适应方式 |
|---|---|---|---|---|
| 主菜单链路 | `Assets/Scenes/ForbiddenMechanicsHome.unity` 场景内 Canvas | 1920×1080 | `ScaleWithScreenSize + Expand` | 整个「1920×1080 设计框」等比缩放 + 居中，卡片单独 `FitCard` |
| 局内链路 | `Assets/StreetSkate/Campaign/Shared/Campaign HUD.prefab`（20 个关卡场景各内嵌一份实例） | 1280×720 | `ScaleWithScreenSize + Expand`（运行时强制） | 顶部簇 `×1.16` 放大、触控键按安全区归一化重排、地图/结算卡 `FitCard` |

全局还有一个运行时守卫：`RooftopCanvasGuard`（`RuntimeInitializeOnLoadMethod(BeforeSceneLoad)` 自建、`DontDestroyOnLoad`），它在每次场景加载和分辨率/安全区变化时，把所有 `CanvasScaler` 强制改为 `ScaleWithScreenSize + Expand`。

### 1.2 层级结构

**A. 主菜单（ForbiddenMechanicsHome.unity）**

```
Forbidden Mechanics Home            [Canvas, CanvasScaler, GraphicRaycaster, RooftopHome, RooftopAudio]
├── 1920 x 1080 reference           (固定 1920×1080，居中，运行时 safetyScale ≤ 1)
│   ├── Main menu                   (锚 1,0.5 / 枢 0,1 / 位置 -1920,540 → 铺满设计框)
│   │   ├── Title lockup            (标题字 + 墨迹装饰，全部绝对坐标)
│   │   ├── Canva roof and skater   (554×450)
│   │   ├── Canva menu panel        (430×722)
│   │   ├── Action stack            (314×584，4 个按钮)
│   │   ├── Canva foreground railing(1920×156)
│   │   └── Foreground base         (运行时按画布视口补底)
│   ├── Audio settings              (全屏遮罩 + Settings card 736×550)  [默认 inactive]
│   ├── Exit screen                 (全屏遮罩 + Exit card 736×410)      [默认 inactive]
│   ├── Harbor key art              (1920×1080, preserveAspect)
│   ├── Indigo edge lighting        (1040×1080, Simple 拉伸)           [默认 inactive]
│   └── Campaign browser            (全屏遮罩 + Campaign card 1424×884; 内含 ScrollRect + VerticalLayoutGroup)
│       └── Level confirmation      (736×332 二级遮罩)
├── Button layout editor            (RooftopControlLayoutEditor，全屏，Open 时才激活) [默认 inactive]
└── City backdrop                   (Sprite，CoverArtwork 铺满)
```

**B. 局内 HUD（Campaign HUD.prefab）**

```
Campaign HUD                        [Canvas, CanvasScaler, GraphicRaycaster, RooftopHud, RooftopAudio]
└── Safe frame                      (锚 0,0–1,1，运行时按 Screen.safeArea 收缩)
    ├── Ollie meter                 (锚 0.5,0.12，464×62.8，蓄力条)
    ├── Race information            (锚 0,1，sizeDelta 0×0 —— 纯定位容器)
    │   ├── Masthead                (124,-16) 218×46   关卡名 / 区域
    │   ├── Levels                  (18,-16)   94×46   金标计数
    │   ├── Route                   (475,-16) 258×46   速度 + 进度条
    │   ├── Scoreboard              (747,-16) 202×46   分数 / 标签
    │   └── Action status           (124,-69) 520×28   状态提示
    ├── Level map                   (全屏遮罩 + Map card 1080×514，20 个关卡按钮 5×4 网格)  [默认 inactive]
    ├── Touch controls              (LEFT / RIGHT / OLLIE / MANUAL，运行时归一化重排)
    └── Results                     (全屏遮罩 + Run card 650×314，成功/失败共用)            [默认 inactive]
```

**C. 运行时动态生成的 UI**（不在任何 Prefab 里）

| 生成点 | 代码位置 | 父级 | 内容 |
|---|---|---|---|
| 高亮贴纸 "Highlight lettering" | `RooftopHud.cs:210-240` | `Safe frame` | 图片 + 翻转计数文字，`SetAsLastSibling` |
| 教程遮罩 "Mechanism tutorial" | `RooftopHud.Tutorial.cs:80-109` | `canvas.rootCanvas` | 4 块遮罩 + 4 条描边 + 1 张说明卡 |
| 关卡列表行 | `RooftopHome.cs:245-262` | `Campaign browser/Campaign scroll/Viewport/Level rows` | 每关一行 1296×70，由 VLG 排列 |

> **不存在嵌套 Canvas**：全工程只有 2 个 Canvas（首页 1 个 + HUD 预制体 1 个），每个场景运行时只有 1 个；所有遮罩层都是同一 Canvas 下的兄弟节点。

---

## 2. 主要 Canvas 参数对照表

| 项 | 主菜单 Canvas | 局内 HUD Canvas |
|---|---|---|
| 场景 / Prefab | `Assets/Scenes/ForbiddenMechanicsHome.unity` → `Forbidden Mechanics Home` | `Assets/StreetSkate/Campaign/Shared/Campaign HUD.prefab` → `Campaign HUD`（20 个关卡场景内嵌实例，实例名 `08  Campaign HUD`） |
| Render Mode | **ScreenSpaceCamera**（`m_Camera = 338945953`，Main Camera，正交 size 5，viewPort 0,0–1,1，`planeDistance = 5`） | **ScreenSpaceOverlay** |
| UI Scale Mode（序列化） | `ScaleWithScreenSize` | `ScaleWithScreenSize` |
| Screen Match Mode（序列化） | `Expand`（`m_ScreenMatchMode = 1`） | `MatchWidthOrHeight`（`m_ScreenMatchMode = 0`） |
| Match（序列化） | 0.5（Expand 下不参与） | **0.5**（MatchWidthOrHeight 下本会生效） |
| Reference Resolution | **1920 × 1080** | **1280 × 720** |
| Reference Pixels Per Unit | 100 | 100 |
| Scale Factor | 1 | 1 |
| Transform Scale | 序列化 `(0,0,0)`，由 Canvas 驱动 | 序列化 `(0,0,0)`，由 Canvas 驱动 |
| 运行时实际取值 | 被 `RooftopCanvasGuard` 改写为 `ScaleWithScreenSize + Expand`（与原值一致，无副作用） | 被 `RooftopCanvasGuard` 改写为 `ScaleWithScreenSize + Expand`（**覆盖了序列化的 MatchWidthOrHeight 0.5**） |
| 嵌套 Canvas | 无 | 无 |
| GraphicRaycaster | 有（根节点） | 有（根节点） |
| 其它根组件 | `RooftopHome`、`RooftopAudio` | `RooftopHud`、`RooftopAudio` |

**判断依据**：`ForbiddenMechanicsHome.unity:3998-4019`（Canvas 块）、CanvasScaler 块 `m_UiScaleMode:1 / m_ReferenceResolution:{x:1920,y:1080} / m_ScreenMatchMode:1`；`Campaign HUD.prefab:250-281`（`m_RenderMode:0`、`m_UiScaleMode:1`、`m_ReferenceResolution:{x:1280,y:720}`、`m_ScreenMatchMode:0`、`m_MatchWidthOrHeight:0.5`）。

**20 个关卡实例的差异**：逐场景比对 `m_Modifications`，**除 `Stage title` 文本外没有任何 UI 参数差异**，HUD 根 RectTransform 的 pivot/anchor/position 都被归零；`01_FIRSTPUSH` 未覆盖 `Stage title`（其值等于预制体默认 `01  初次滑行`）。**结论：20 个关卡的 UI 配置可合并汇报，无差异关卡。**

**关键推论（Expand + 两套基准）**：`Expand` 模式下 **画布高度恒等于参考高度、宽度随比例变化**：

- HUD：画布高恒为 **720**，宽 = `720 × 屏幕比例`；`scaleFactor = 屏幕高 / 720`
- 首页：画布高恒为 **1080**，宽 = `1080 × 屏幕比例`；`scaleFactor = 屏幕高 / 1080`

同一台 1080p 手机上，HUD 里 1 个 UI 单位 = 1.5 物理像素，首页里 1 个 UI 单位 = 1.0 物理像素 → **同一 18px 字号，局内实际比首页大 50%**。

---

## 3. 游戏主页 UI 的实际布局配置

### 3.1 布局机制

- 页面主体是 **`1920 x 1080 reference`** 一个固定尺寸 RectTransform（`anchorMin = anchorMax = (0.5,0.5)`，`sizeDelta = 1920×1080`）。
- `RooftopHome.ApplyLayout`（`RooftopHome.cs:117-133`）每次画布尺寸/安全区变化时执行：
  - `safetyScale = min(1, FitScale(safeSize, 1920×1080))`（第 123 行）→ **严格等比**缩小，从不放大；
  - `designFrame.localScale = Vector3.one * safetyScale`（第 124 行）→ 等比；
  - `designFrame.anchoredPosition = canvasSize × (safeArea.center − 0.5)`（第 125 行）→ 居中并让位于安全区。
- 所有子元素用 **左上角锚点 + 绝对坐标**（`anchorMin = anchorMax = (0,1)`，`pivot = (0,1)`），因此完全依赖设计框尺寸，不随画布宽度变化。
- 覆盖层（设置/退出/关卡浏览器/确认框）在 `Awake` 中被 `PrepareOverlay` 重挂到画布根并 `Stretch`，卡片再交给 `FitCard` 等比缩放（`RooftopHome.cs:84-94`、`129-132`）。

### 3.2 关键元素实际参数

| 元素 | Anchor | Pivot | AnchoredPos | SizeDelta | 图片类型 / 保持比例 | 原生像素 |
|---|---|---|---|---|---|---|
| Main menu | (1, 0.5)–(1, 0.5) | (0, 1) | (-1920, 540) | 1920×1080 | — | — |
| Canva title artwork | (0,1)–(0,1) | (0,1) | (0, 0) | 612×274 | Simple / **preserveAspect = true** | 613×272 |
| Canva roof and skater | (0,1)–(0,1) | (0,1) | (0, -499) | 554×450 | Simple / true | 554×452 |
| Canva menu panel | (0,1)–(0,1) | (0,1) | (1370, -180) | 430×722 | Simple / true | 430×721 |
| Action stack（4 按钮） | (0,1)–(0,1) | (0,1) | (1428, -280) | 314×584 | Sliced / false | 314×104 等 |
| Start skating | (0,1)–(0,1) | (0,1) | (0, 0) | 314×146 | Sliced / false | 314×145 |
| Harbor key art | (0,1)–(0,1) | (0,1) | (0, 0) | 1920×1080 | Simple / true | 1920×1080 |
| Canva foreground railing | (0,1)–(0,1) | (0,1) | (0, -924) | 1920×156 | Simple / true | 1920×156 |
| Indigo edge lighting | (0,1)–(0,1) | (0,1) | (880, 0) | 1040×1080 | **Simple / false** | **256×4** |
| Campaign card | (0,1)–(0,1) | (0,1) | (248, -98) | 1424×884 | Simple / false（纯色） | — |
| Level rows（滚动内容） | (0,1)–(0,1) | (0,1) | (46, -242) | 1296×540 | VerticalLayoutGroup + ContentSizeFitter | — |
| Setting card / Exit card / Confirmation card | 居中或左上 | 0.5 | — | 736×550 / 736×410 / 736×332 | 纯色底 | — |

### 3.3 主页的问题点

1. **设计岛（design island）**：`1920×1080` 固定框 + `safetyScale` 上限 1，意味着**宽屏永远不加宽，只在两侧留空**。21:9 下两侧各 300px 空档由背景 cover 填补，但 UI 主体（标题 + 菜单面板）整体停在屏宽 **83%** 范围内，右侧视觉重心塌陷。
2. **4:3 时整体缩小 25%**（`safetyScale = 1440/1920 = 0.75`），上下各留 135px 黑边；因为严格等比，**不会变形**，但小屏观感会"边距过大"。
3. `Indigo edge lighting` 用 256×4 的渐变条拉伸成 1040×1080（横向 4.06×、纵向 270×），属**故意拉伸的渐变**；当前 `m_IsActive = 0`，不显示，一旦启用即为明显非等比变形。
4. 唯一使用布局组的地方是关卡列表（`VerticalLayoutGroup spacing 9 + ContentSizeFitter vertical`），行高由 `LayoutElement preferredHeight = 70` 固定，**宽度跟随 1296 的父级**（`childForceExpandWidth = 1`）；父级本身是固定像素，因此列表在宽屏上也不会拉宽。

---

## 4. 游戏内关卡 UI 的实际布局配置

### 4.1 布局机制（三层叠加）

1. **Canvas 层**：`Expand` + 1280×720 → 高度锁定 720，宽度随比例变化（960 ~ 1680）。
2. **安全区层**：`RooftopHud.ApplySafeArea`（`RooftopHud.cs:127-152`）把 `Safe frame` 的 `anchorMin/Max` 设为 `Screen.safeArea` 归一化值（第 135-136 行）；`Level map` / `Results` 两个全屏遮罩用 `StretchOverSafeFrame` 反向拉伸铺满整屏（第 139-140 行）。
3. **游戏层**：`RefreshGameplayLayout`（`RooftopHud.GameplayLayout.cs:32-47`）计算
   `scale = FitScale(safeFrame.rect.size, 1280×720) × (移动端或 WebGL ? 1.16 : 1)`（第 40 行，`RooftopControlLayout.Scale`，`RooftopControlLayoutEditor.cs:79-83`），然后：
   - `gameplayHeader.localScale = one × scale`（第 41 行）——**等比**；
   - `chargePanel.localScale = one × scale`（第 42 行）——**等比**；
   - 触控键用归一化坐标重排（第 43-46 行）。

### 4.2 关键元素实际参数

| 元素 | Anchor | Pivot | AnchoredPos | SizeDelta | 运行时处理 |
|---|---|---|---|---|---|
| Safe frame | (0,0)–(1,1) | (0.5,0.5) | 0,0 | 0,0 | 锚点 = safeArea |
| Race information | (0,1)–(0,1) | (0,1) | 0,0 | **0×0** | `localScale = 1.16`（整簇），**内部 x 坐标写死** |
| ├ Masthead | (0,1) | (0,1) | **124**, -16 | 218×46 | 跟随父级缩放 |
| ├ Levels | (0,1) | (0,1) | **18**, -16 | 94×46 | 同上 |
| ├ Route | (0,1) | (0,1) | **475**, -16 | 258×46 | 同上 |
| ├ Scoreboard | (0,1) | (0,1) | **747**, -16 | 202×46 | 同上（设计意图是右上角） |
| └ Action status | (0,1) | (0,1) | **124**, -69 | 520×**28** | 同上（九宫格塌陷点） |
| Ollie meter | (0.5,0.12) | (0.5,0) | 0, -62.8 | 464×62.8 | `localScale = 1.16` |
| Level map / Map card | 全屏 / (0.5,0.5) | — / 0.5 | 0,0 | 0,0 / **1080×514** | 遮罩铺满屏；卡片 `FitCard`，移动端偏好 1.16 |
| Results / Run card | 全屏 / (0.5,0.5) | — / 0.5 | 0,0 | 0,0 / **650×314** | 遮罩铺满屏；卡片 `FitCard`，移动端偏好 1.28 |
| Touch LEFT | (0,0) | (0,0) | 265.8, 63.2 | 117.6×98.5 | 归一化 (0.254, 0.156) 后重锚 |
| Touch RIGHT | (0,0) | (0,0) | 1106.6, 63.2 | 141.4×98.5 | 归一化 (0.920, 0.156) |
| Touch OLLIE | (0,0) | (1,0) | 215.8, 60 | 173.3×98.5 | 归一化 (0.101, 0.152) |
| Touch MANUAL | (0,0) | (0.5,0.5) | 333, 54 | 103×62 | 固定 (0.26, 0.075) |

触控键重排细节（`RooftopControlLayoutEditor.cs`）：`PlaceButton`（191-203 行）把 `anchorMin = anchorMax = 归一化坐标`、`pivot = 0.5`、`anchoredPosition = 0`、`localScale = one × scale` —— **几何上完全等比**；`ClampToFrame`（182-189 行）把纵向限制在 `0 ~ 0.78`，避免与顶部 HUD 重叠；`FindFreePosition` 在 16×16 网格里找不重叠位置。

### 4.3 HUD 的问题点（按影响排序）

**P0-1 顶部信息簇与画布宽度解耦**
`Race information` 的 `sizeDelta = 0×0`，4 个信息块用绝对 x（124 / 475 / 747）排布，整体只做 `×1.16`。屏幕变宽时它不动，只有触摸键贴边，于是**右上角的分数/标签簇被"留在"屏宽 2/3 处**：

| 比例 | 画布宽（UI 单位） | 计分簇右缘（px） | 占屏宽 | 右侧空白 |
|---|---|---|---|---|
| 16:9 | 1280 | 1101 | 86% | 14% |
| 18:9 | 1440 | 1101 | 76% | 24% |
| 19.5:9 | 1560 | 1101 | 71% | 29% |
| 20:9 | 1600 | 1101 | 69% | 31% |
| 21:9 | 1680 | 1101 | 66% | **34%** |
| 4:3 | 960 | 826 | 86% | 14% |

这是"比例失调"最直接的来源：所有元素尺寸都对，但**构图重心整体偏左**。

**P0-2 两套参考分辨率**
首页 1920×1080、HUD 1280×720，`Expand` 下同一设备物理比例差 1.5 倍（见 §2 末）。

**P1-1 `×1.16` 移动端倍率叠加固定像素布局**
`UseLargerControls = isMobilePlatform || WebGLPlayer`（`RooftopScreenLayout.cs:17`）→ **只要跑 WebGL 就 +16%**。它作用于顶部簇与触控键，却不作用于地图卡以外的整屏布局，导致窄屏（4:3）时顶部簇 `0.75×1.16 = 0.87`、宽屏时 `1.0×1.16 = 1.16`，**同一套坐标在两种极端比例下相差 33% 的占用宽度**。

**P1-2 `Action status` 九宫格塌陷（静态缺陷，与比例无关）**
`Action status` 高 28px，`Panel.png` 的 `spriteBorder` 上下各 18px → 中段 `28 − 36 = −8px`。uGUI 在边框和超出高度时会压缩中段，视觉上就是被"压扁"的横条。同类临界项：`Masthead`（46 高，中段 10px）、`Scoreboard`（46 高，中段 10px）、`Route`（46，中段 10）、`Levels`（46，中段 10）。

**P2-1 教程卡固定高度**
`RooftopHud.Tutorial.cs:47-49`：`width = min(690, 画布宽 × 0.82)`，高度**硬编码 146**；文字靠 `resizeTextForBestFit`（下限 12）自动缩，4:3 时宽 690/960 = 72% 尚可，但窄屏 + 长文案会触发字号跳变，观感像"文字缩水"。

**P2-2 贴纸/高亮**
`RooftopHud.cs:177-186`：`width = min(250, 画布宽 × 0.36)`，`sizeDelta = (width, width × 贴图高宽比)` —— **尺寸按贴图比例推导**，`preserveAspect = true`，入场动画 `localScale = one × 0.73 → DOScale(1)`（186 / 197 行）—— 等比，安全。

---

## 5. 公共 Prefab 的 UI 配置（Campaign HUD）

| 项 | 实际值 |
|---|---|
| 文件 | `Assets/StreetSkate/Campaign/Shared/Campaign HUD.prefab`（328 KB，123 个 GameObject） |
| 组件统计 | Image **64**、Text（legacy uGUI）**55**、Canvas 1、CanvasScaler 1、GraphicRaycaster 1 |
| 布局组件 | **HorizontalLayoutGroup 0 / VerticalLayoutGroup 0 / GridLayoutGroup 0 / ContentSizeFitter 0 / AspectRatioFitter 0 / LayoutElement 0** —— 全绝对定位 |
| 图片策略 | **Sliced + 有边框 40 个**（边框多为 18px，`Group Frame.png` 16px）／**Simple + preserveAspect 7 个**／**无 sprite 纯色块 17 个**。**没有"Simple + 不保持比例 + 有贴图"的危险组合**（唯一例外见 §3.3-3，在首页且未激活） |
| 文字策略 | 全部 legacy `Text`；`m_BestFit = 1` 的 15 个，其余 40 个固定字号（11–54）；**全部 55 个都是 `HorizontalOverflow = Wrap`、`VerticalOverflow = Truncate`** → 超长不溢出，但会截断 |
| 字体 | 内置 Arial（`fileID 10102`）；WebGL 下 `RooftopHud.Awake` 会整体替换为 `webChineseFont` 并**取消加粗**（`RooftopScreenLayout.cs:76-82`），说明 WebGL 中文字体是单独的粗体字库 |
| 层级异常 | `Race information` 的 GameObject **Layer = 0（Default）**，而同 Canvas 其余 UI 为 Layer 5（UI）。Overlay 模式下不影响渲染与点击，但属不一致项，若将来改为 ScreenSpaceCamera 会被相机 Culling Mask 裁掉 |

**差异关卡**：无。20 个场景的实例只有 `Stage title` 文本不同（`01_FIRSTPUSH` 沿用预制体默认值）。

---

## 6. 可能导致 UI 变形的具体对象与代码

### 6.1 对象清单（含路径与当前参数）

| # | GameObject 路径 | 当前参数 | 判定 | 依据 |
|---|---|---|---|---|
| 1 | `Campaign HUD/Safe frame/Race information`（+ 4 个子块） | 容器 `sizeDelta 0×0`；子块 x = 124/475/747；`localScale = 1.16` | **构图错位（已确认）** | 绝对坐标 + 父级 0 尺寸，不随画布宽度变化 |
| 2 | `Campaign HUD/Safe frame/Race information/Action status` | 520×28；`Panel.png` 边框 18/18/18/18 | **九宫格塌陷（已确认）** | 中段高度 −8px |
| 3 | `Campaign HUD/Safe frame/Ollie meter` | 464×62.8，锚 (0.5,0.12) | 等比，安全 | 锚点居中 + 单标量缩放 |
| 4 | `Campaign HUD/Safe frame/Touch controls/*` | 归一化锚点 + `localScale` 单标量 | 等比，安全 | `PlaceButton` 只写单标量 |
| 5 | `Campaign HUD/Safe frame/Level map/Map card` | 1080×514，FitCard 0.836–1.16 | 等比，安全；4:3 时占宽 94% | `FitCard` 用 `min` 求单标量 |
| 6 | `Campaign HUD/Safe frame/Results/Run card` | 650×314，FitCard 1.28 | 等比，安全 | 同上 |
| 7 | `Forbidden Mechanics Home/1920 x 1080 reference` | 1920×1080 固定，`safetyScale ≤ 1` | **构图不铺满（已确认）** | 宽屏两侧留白 120–300px |
| 8 | `.../Indigo edge lighting` | 1040×1080 Simple / preserveAspect=false；贴图 256×4 | **非等比拉伸（当前 inactive）** | 横向 4.06×、纵向 270× |
| 9 | `.../Campaign browser/Campaign card` | 1424×884 固定 | 等比；4:3 下由 FitCard 收 0.75 | — |
| 10 | `.../Button layout editor` | 全屏 Image，raycastTarget = 1 | 默认 inactive，激活时**会拦截全屏点击** | `RooftopControlLayoutEditor.Open/Close` |
| 11 | 运行时 `Mechanism tutorial` | 宽 `min(690, 0.82×画布宽)`，高固定 146 | 非等比框体 + 自动字号 | `RooftopHud.Tutorial.cs:47-49` |

### 6.2 代码清单（影响尺寸/位置/缩放的全部位置）

| 文件 | 行 | 方法 | 做什么 | 等比? | 时机 |
|---|---|---|---|---|---|
| `RooftopScreenLayout.cs` | 31-35 | `FitScale` | `min(avail/design)` 单标量 | ✅ | 工具方法 |
| `RooftopScreenLayout.cs` | 37-45 | `CoverArtwork` | 锚点置中 + `sizeDelta = 贴图 × max(...)` | ✅ | 首帧/尺寸变化 |
| `RooftopScreenLayout.cs` | 64-74 | `FitCard` | `anchorMin=Max=safeArea.center`，`localScale = one × min(pref, fit)` | ✅ | 尺寸变化 |
| `RooftopScreenLayout.cs` | 89-97 | `ConfigureScaler` | 改 `uiScaleMode / screenMatchMode / match`，**不改 referenceResolution** | ✅ | 场景加载 |
| `RooftopCanvasGuard.cs` | 20-28 | `Bootstrap` | 自建 `DontDestroyOnLoad` 宿主 | — | BeforeSceneLoad |
| `RooftopCanvasGuard.cs` | 44-64 | `Refresh` | `FindObjectsOfTypeAll<CanvasScaler>` 全量改写；检测根节点非等比缩放并告警 | ✅ | 场景加载 / 分辨率变化 |
| `RooftopHome.cs` | 84-94 | `PrepareOverlay` | 覆盖层重挂 + `Stretch` + 卡片 pivot 置中 | ✅ | Awake |
| `RooftopHome.cs` | 117-133 | `ApplyLayout` | `safetyScale` / `localScale` / `anchoredPosition` / 4 次 `FitCard` | ✅ | 画布尺寸变化 |
| `RooftopHome.cs` | 135-147 | `FitForegroundBase` | 用 `InverseTransformPoint` 把栏杆底座延伸到视口边缘（改 offsetMin/Max） | ✅ | 同上 |
| `RooftopHome.cs` | 245-262 | `BuildLevelList` | `Instantiate(levelTemplate)` 到 VLG 内容节点 | ✅ | Awake |
| `RooftopHud.cs` | 125 | `LateUpdate` | 每帧调 `ApplySafeArea` | — | 每帧 |
| `RooftopHud.cs` | 127-152 | `ApplySafeArea` | 安全区锚点、遮罩反拉伸、两卡 `FitCard`、变化时刷新游戏层 | ✅ | 尺寸变化 |
| `RooftopHud.cs` | 174-186 | `ShowHighlight` | `sizeDelta = (w, w×贴图比)`、`localScale = 0.73` | ✅ | 触发高亮 |
| `RooftopHud.cs` | 287-288 / 367-368 | `SetScore` / `UpdateCharge` | `localScale = 1.13/1.15 → DOScale(1)` 弹性反馈 | ✅ | 分数/蓄力变化 |
| `RooftopHud.GameplayLayout.cs` | 32-47 | `RefreshGameplayLayout` | 顶部簇与蓄力条 `localScale`、触控键重排 | ✅ | 安全区尺寸变化 |
| `RooftopControlLayoutEditor.cs` | 79-83 | `Scale` | `FitScale(frame,1280×720) × (1.16 if 移动/WebGL)` | ✅ | — |
| `RooftopControlLayoutEditor.cs` | 191-203 | `PlaceButton` | 归一化锚点 + 单标量缩放 + `raycastPadding` | ✅ | — |
| `RooftopControlLayoutEditor.cs` | 182-189 | `ClampToFrame` | 纵向夹到 `0 ~ 0.78` | ✅ | — |
| `RooftopHud.Tutorial.cs` | 47-49 / 87-98 | `SetTutorialProgress` / `BuildTutorialOverlay` | 卡片宽高、遮罩四块矩形、卡片锚点 0.77 | ⚠️ 高度固定 | 教程触发 |
| `RooftopUiMotion.cs` | 23-39 | `SlideIn` | `DOAnchorPos` 位移 + `CanvasGroup` 淡入（**不碰缩放**） | ✅ | 界面切换 |
| `RooftopUiMotion.cs` | 8-21 | `Reveal` | 只改 alpha | ✅ | — |

**未出现的调用**（确认无风险）：

- `Screen.SetResolution` —— **全工程 0 处**
- `CanvasScaler.scaleFactor =` 直接赋值 —— **0 处**
- `CanvasScaler.referenceResolution =` 赋值 —— **0 处**
- `Screen.width / Screen.height` —— 仅 3 处，全部用于**计算宽高比与安全区**（`RooftopCanvasGuard.cs:66`、`RooftopScreenLayout.cs:101/29`），**没有用于布局像素计算**
- 非等比 `localScale`（x ≠ y）—— **0 处**；DOTween 的 `DOScale` 全部是 `float` 或 `Vector3.one × k`
- `CanvasScaler` 的 3 个 `scaleFactor` 相关 DOTween —— 无

---

## 7. WebGL 与 TapTap 小游戏环境适配

### 7.1 构建配置事实

| 项 | 值 | 出处 |
|---|---|---|
| WebGL 模板 | **`Builtin:Default`**（未使用 TapTap 专用模板） | `ProjectSettings.asset:755` |
| 默认网页尺寸 | 1280 × 720 | `ProjectSettings.asset:47-48` |
| 窗口可缩放 | `resizableWindow: 0` | `ProjectSettings.asset:97` |
| 屏幕方向 | `defaultScreenOrientation: 3`（AutoRotation）；仅允许 LandScapeLeft/Right；竖屏 0 | `ProjectSettings.asset:5-12` |
| 小游戏方向 | `"deviceOrientation": "landscape"` | `Builds/.../minigame/game.json` |
| TapTap 配置 | `Orientation: 1`、`loadingBarWidth: 240`、`isCoverviewCustomized: 1`、`HideAfterCallMain: 1` | `Assets/TapTapMiniGame/Editor/MiniGameConfig.asset` |
| 构建产物 | `Builds/StreetSkate-Mobile-20261125/{webgl, minigame}`、`Builds/StreetSkate-WebGL` | — |

### 7.2 网页路径（index.html + CSS）

`Builds/StreetSkate-Mobile-20261125/webgl/index.html`：

- 画布标签：`<canvas id="unity-canvas" width=1280 height=720 tabindex="-1">`
- 移动端分支（UA 命中 iPhone/iPad/iPod/Android）：追加 `viewport` meta，给 container 与 canvas 加 `unity-mobile` 类；**桌面分支**才写 `canvas.style.width = "1280px"; canvas.style.height = "720px"`。
- CSS（`TemplateData/style.css`）：
  - `#unity-container.unity-mobile { position: fixed; width: 100%; height: 100% }`
  - `.unity-mobile #unity-canvas { width: 100%; height: 100% }`

**判断**：移动端 canvas 的 CSS 尺寸 = 视口尺寸，而 Unity 默认 `matchWebGLToCanvasSize = true`（index.html 注释明确说明"Unity keeps WebGL canvas render target size matched with the DOM size of the canvas element (scaled by window.devicePixelRatio)"），即**渲染缓冲会跟随 DOM 尺寸**，二者比例一致 → **引擎接管之后不会出现非等比拉伸**。

**但存在首帧窗口期**：`createUnityInstance` 之前，canvas 的绘制缓冲是 `1280×720`（宽高属性），而 CSS 已把它拉成 `100%×100%` 视口。若设备是 20:9（2.22），这 16:9 的位图会被横向拉长 **1.25 倍**。加载条/黑屏期间可见，引擎接管后自动纠正。**这是"刚进游戏一瞬间画面变形"的成因，不是持续变形。**

### 7.3 小游戏路径

- `weapp-adapter.js` 用 `tj.getSystemInfoSync()` 取 `screenWidth / screenHeight / devicePixelRatio`，导出为 `window.innerWidth / innerHeight / devicePixelRatio`。
- Unity 框架 JS 的触摸换算为 `(clientX - left) × window._ScaleRate × (canvas.width / window.innerWidth / devicePixelRatio)`，**`_ScaleRate` 是单一标量**（对 x、y 用同一值），且在框架与 adapter 中均**未定义**，应由宿主容器注入（**推测**）。
- `game.json` 声明 `deviceOrientation: landscape`，与 PlayerSettings 的横屏锁定一致。

**判断**：小游戏路径的画布尺寸来自系统逻辑分辨率 × DPR，**同比例**，未见硬编码设计分辨率（无 750 / 1280 之类常量参与画布尺寸计算）。

### 7.4 宿主屏幕适配脚本（本次「拉伸压扁」的根因线索 · 已打补丁）

**证据 1｜项目自述**：`Assets/StreetSkate/Editor/MiniGameScreenAdapterFix.cs:10-19` 类注释原文——

> 原产物的问题：窗口 resize 用 `windowWidth/windowHeight`，而方向变化却用 `screenWidth/screenHeight`（不随方向变化的物理尺寸），两者口径不一致；宿主插件随后又把 `canvas.style` 设成竖屏物理尺寸，导致**横屏游戏的整帧被非等比拉伸** —— 表现就是「**UI 全部被压扁、分辨率异常**」。

**证据 2｜产物实际内容**：`Builds/StreetSkate-Mobile-20261125/minigame/plugins/screen-adapter.js`（1554 字节，11-25 10:33）已带 `[StreetSkate][ScreenAdapter]` 标记，说明补丁**已生效**于该次构建。补丁逻辑（`MiniGameScreenAdapterFix.cs:68-115`）：

1. 优先取 `tj.getWindowInfo().windowWidth/windowHeight`，失败才退回 `screenWidth/screenHeight`；
2. `var width = Math.max(w, h); var height = Math.min(w, h);` —— **强制横屏**，规避"旧宿主在横屏时暂时返回竖屏尺寸"；
3. 覆写 `window.innerWidth / window.innerHeight`；
4. **在 `canvas.width/canvas.height` 的宽高比与目标宽高比误差 > 1% 时直接 return，不写 `canvas.style`** —— 即"等渲染缓冲匹配后再改显示尺寸，避免把未完成 resize 的帧拉伸"。

**证据 3｜挂载方式**：`[InitializeOnLoadMethod] RegisterExportHook()` → `TJConvertCore.RegisterPostProcessHandler(ApplyToExport)`，转换完成、生成 ZIP 前覆写该文件（`MiniGameScreenAdapterFix.cs:37-66`）。

**结论**：容器层的非等比拉伸机制清楚，且已被补丁堵住。**这解释了"为什么电脑端正常、手机端被压扁"**——桌面根本不存在这条链路。

**补丁的残余风险（需注意，但不能据此断言已出问题）**：

| 风险 | 依据 | 后果 |
|---|---|---|
| 仅在 `config.CompileOptions.autoAdaptScreen == true` 时生效 | `MiniGameScreenAdapterFix.cs:51` | 关掉 TapTap 面板的"自动适配屏幕"，补丁静默不执行，问题原样复现 |
| 路径写死 `plugins/screen-adapter.js` | 第 56 行；`File.Exists` 失败只 `LogWarning` | TapTap SDK 升级若改产物结构，补丁会**静默跳过**，构建看似成功但未修复 |
| 补丁只修 `canvas.style`，不反馈给 Unity 的 `Screen.safeArea` | 全链路无 safeArea/inset 传递 | 画面不再拉伸，但顶部 HUD 仍可能压在胶囊/状态栏下（见 §9.2 U-02） |
| `Math.max/min` 强制横屏 | 第 82-83 行 | 若宿主确实返回竖屏尺寸，画面会被"当作横屏宽高"处理，可能与宿主视口不符（推测） |

### 7.5 结论与风险

| 问题 | 结论 | 依据 / 状态 |
|---|---|---|
| 网页容器是否可能非等比缩放 Unity 画面 | **持续变形：否**；加载首帧窗口期存在但画布内容为空（仅背景色 + DOM 加载条），通常不可见 | CSS 100%×100% + `matchWebGLToCanvasSize`；首帧位图为空 |
| 渲染分辨率与显示尺寸是否可能不一致 | 会（DPR 差异），但**只影响清晰度，不影响布局** | CanvasScaler 以 `Screen.width/height`（= 渲染尺寸）计算 |
| **TapTap 小游戏是否曾导致整帧非等比拉伸** | **是，机制已确证且已打补丁**：转换产物把 `canvas.style` 写成竖屏物理尺寸 → 整帧压扁 | `MiniGameScreenAdapterFix.cs:10-19` 自述 + 产物 `plugins/screen-adapter.js` 已带补丁标记 |
| 补丁是否在所有构建中必然生效 | **否**，依赖 `autoAdaptScreen == true` 且产物路径不变 | `MiniGameScreenAdapterFix.cs:51,56` |
| 宿主是否 letterbox / 是否扣状态栏 | **未能验证**（只影响 UI 可用区，不改变等比性） | 需真机 `RooftopScreenLayout.Describe()` 日志 |
| 方向锁定链路 | 一致（PlayerSettings 横屏 + game.json landscape + MiniGameConfig Orientation 1 + 补丁 max/min 强制横屏） | 未见某一处相反 |

---

## 8. 不同屏幕比例下的实际表现分析

计算前提：`Expand` 模式；HUD 参考 1280×720（画布高恒 720）；首页参考 1920×1080（画布高恒 1080）；移动端/WebGL 额外 `×1.16`；`Safe frame` 在 WebGL/小游戏中等于全屏（`Screen.safeArea` 返回整屏）。

| 比例 | HUD 画布 | HUD scaleFactor | 计分簇占宽 | 首页画布 | 首页设计岛 | 首页两侧留白 | 观测结论 |
|---|---|---|---|---|---|---|---|
| **16:9** | 1280×720 | 1.0 | 86% | 1920×1080 | 1920×1080 | 0 | 基准，构图正确；仅有 `Action status` 九宫格塌陷这一静态缺陷 |
| **18:9** | 1440×720 | 1.0 | 76% | 2160×1080 | 1920×1080 | 120×2 | HUD 右上角开始"离边"，触控键仍贴边 → 头重脚轻 |
| **19.5:9** | 1560×720 | 1.0 | 71% | 2340×1080 | 1920×1080 | 210×2 | 同上，右侧空白 29%；iPhone 刘海机型需靠 `Screen.safeArea` 收缩（WebGL 下 safeArea 恒为全屏 → **刘海遮挡风险**） |
| **20:9** | 1600×720 | 1.0 | 69% | 2400×1080 | 1920×1080 | 240×2 | 右侧空白 31%；地图卡片被 1.16 上限锁住不再变大，视觉上"卡片偏小" |
| **21:9** | 1680×720 | 1.0 | 66% | 2520×1080 | 1920×1080 | 300×2 | 最明显：顶部信息簇全挤在左侧 2/3，右侧 34% 空；首页菜单面板停在 83% 处 |
| **4:3** | 960×720 | **0.75**（移动端 0.87） | 86% | 1440×1080 | 1440×810（`safetyScale 0.75`） | 上下 135 | 无拉伸；HUD 元素偏大（占屏比例上升），地图卡 902×429、结算卡 832×402（占宽 87%），首页上下黑边明显 |

**自测分辨率覆盖不足（重要前提）**：仓库里两次构建的自测尺寸分别是 `Builds/StreetSkate-WebGL/index.html`（canvas 属性与 CSS 均为 **960×600**，比例 1.6）与 `Builds/StreetSkate-Mobile-20261125/webgl/index.html`（**1280×720**，1.778）。**两者都覆盖不到真机的 19.5:9 ~ 20:9（2.17 ~ 2.22）**，而代码逻辑按 4:3 ~ 2.4 自适应 —— 意味着上表后四列描述的宽屏表现，在现有自测流程中**从未被看到过**。这也解释了为什么问题会拖到手机端才暴露。

**逐项结论**

- **几何变形（拉伸/压扁）**：6 种比例下**均不会**因 CanvasScaler 产生几何变形。唯一的几何变形点是 §6.1 第 8 项（`Indigo edge lighting`，未激活）。
- **构图错位（观感上的"比例失调"）**：从 18:9 开始出现，20:9 / 21:9 最严重，集中在 HUD 顶部簇。
- **溢出/裁切**：4:3 下所有元素仍在画面内（顶部簇 826/960、地图卡 902/960、结算卡 832/960），**无裁切**；但边距只剩 6%–13%，加上触摸键 `ClampToFrame` 的 0.78 上限，手指区与信息区会贴得很近。
- **刘海/挖孔**：WebGL 与小游戏 `Screen.safeArea` 通常返回整屏，`Safe frame` 等于全屏，**横向刘海可能压住 `Levels`（x=18）与 `Ollie meter` 左端**。属推测，需真机确认。

---

## 9. 已确认问题与未验证疑似问题

### 9.1 已确认（基于文件内容可直接判定）

| 编号 | 问题 | 位置 | 影响 |
|---|---|---|---|
| C-01 | HUD 顶部信息簇用绝对 x 坐标、与画布宽度无关 | `Campaign HUD.prefab` `Race information` 子节点；`RooftopHud.GameplayLayout.cs:41` | 18:9 起构图偏左，21:9 右侧空 34% |
| C-02 | 两套参考分辨率（1920×1080 / 1280×720）共存 | 两处 CanvasScaler | 同设备 UI 物理尺寸差 1.5 倍 |
| C-03 | `Action status` 九宫格中段为负（28 − 36 = −8） | `Action status` + `Panel.png` border 18 | 该横条视觉被压扁（桌面端同样存在） |
| C-04 | 首页为 1920×1080 固定设计岛，宽屏不加宽 | `1920 x 1080 reference` + `RooftopHome.cs:123-125` | 21:9 两侧 300px 空档，UI 不贴合屏幕 |
| C-05 | WebGL 加载首帧存在 16:9 位图被拉成视口比例 | `index.html` canvas `width/height` + `.unity-mobile #unity-canvas{100%,100%}` | 窗口期存在，但此时画布尚无渲染内容（背景色 + DOM 加载条），**通常不可见** |
| C-11 | **容器层曾把整帧非等比拉伸**（横屏游戏被按竖屏物理尺寸设 `canvas.style`） | `MiniGameScreenAdapterFix.cs:10-19` 自述；补丁见 §7.4 | 这就是"手机端 UI 压扁、分辨率异常"的直接机制；11-25 构建已修复，但补丁依赖开关与固定路径 |
| C-12 | 按键布局编辑器预览的避让框比实际绘制大 1.5 倍 | `RooftopControlLayoutEditor.cs:127`（`ButtonSize` 用全量 `Scale`）vs `:97,325`（绘制用 `Scale/1.5`） | 编辑器里调出的键距会比实机更散；仅影响自定义按键，不影响自适应 |
| C-13 | 默认键位归一化除以固定 1280×720 | `RooftopControlLayoutEditor.cs:37-38` | 20:9 下默认键位落点由 324.6 变 405.8（等比但相对顶部固定簇更远）；不形变 |
| C-06 | HUD 序列化 `MatchWidthOrHeight / 0.5` 与运行时 `Expand` 不一致 | `Campaign HUD.prefab:280-281` vs `RooftopScreenLayout.cs:89-97` + `RooftopCanvasGuard.cs:55` | **未进入 Play 的编辑态**按 Match 0.5 插值（20:9 时画布约 1431×644），运行后被改成 Expand（1600×720）→ 编辑器预览与真机布局不一致 |
| C-07 | `Indigo edge lighting` 256×4 贴图拉伸成 1040×1080 | 首页 | 当前 inactive；启用即明显变形 |
| C-08 | `Race information` Layer = 0，其余 UI = 5 | HUD 预制体 | 当前无影响；改相机模式会丢渲染 |
| C-09 | 20 个关卡 UI 参数完全一致，仅关卡标题不同 | 各 `*.unity` 的 `m_Modifications` | 无差异关卡，可统一处理 |
| C-10 | 55 个 Text 全为 `VerticalOverflow = Truncate` | HUD 预制体 | 长文案被截断而非溢出（遮挡换成了"吞字"） |

### 9.2 未验证 / 疑似（需真机或运行时确认）

| 编号 | 疑似问题 | 为什么未确认 | 验证方式 |
|---|---|---|---|
| U-01 | 手机端 UI "明显拉伸" 的实际主因是否为**宿主容器适配** | 只读审计无法进入真机 | 真机截图量取 UI 元素宽高比，与本文 §8 数值比对；若 16:9 基准元素宽高比 ≠ 本文值 → 容器在缩放 |
| U-02 | 刘海/挖孔遮挡（WebGL `Screen.safeArea` 恒为全屏） | 需真机 | 在 `RooftopCanvasGuard` 打日志看 `Screen.safeArea` 实值（不改代码可用其现成日志 `[StreetSkate][UI]`） |
| U-03 | `window._ScaleRate` 未在包内定义，触摸坐标可能整体偏移 | 由宿主注入，包内找不到赋值 | 真机点按触摸键，看落点是否偏移（偏移量若成比例即为该值异常） |
| U-04 | TapTap 宿主是否对小游戏画面做 letterbox / 拉伸 | 宿主侧行为 | TapTap 开发者工具中切换 18:9 / 20:9 模拟器对比 |
| U-05 | 首帧拉伸是否被玩家感知 | 需录屏 | 录制冷启动 0–2s |
| U-06 | `×1.16`（WebGL 恒真）是否为误判——桌面浏览器也被放大 | 代码确为 `|| WebGLPlayer`，但设计意图未知 | 与设计确认是否只想要移动端放大 |

---

## 10. 附录：审计方法与数据来源

- **解析器**：临时目录 `%TEMP%/ui_audit/`（工程外，不参与版本管理），自行实现 Unity YAML 文档切分 + 缩进块解析，输出 GameObject 树、RectTransform、Image、Text、Layout 组件属性。
- **比对文件**：`Campaign HUD.prefab`（123 个 GameObject / 528 个 YAML 文档）、`ForbiddenMechanicsHome.unity`、`01_FIRSTPUSH.unity`（另 19 个关卡仅比对 `m_Modifications`）。
- **像素数据**：直接读 PNG IHDR（如 `Background.png` 1920×1080、`Hero.png` 554×452、`Ink fade.png` 256×4）。
- **代码**：`Assets/StreetSkate/Scripts/` 下 55 个脚本全量 grep + 逐行复核 10 个 UI 相关文件；另复核构建后处理 `Assets/StreetSkate/Editor/MiniGameScreenAdapterFix.cs`（其字符串常量即产物脚本全文）。
- **构建产物**：`Builds/StreetSkate-Mobile-20261125/` 的 `webgl/index.html`、`TemplateData/style.css`、`minigame/game.json`、`minigame/plugins/screen-adapter.js`、`weapp-adapter.js`、`webgl.wasm.framework.unityweb.js`；对照 `Builds/StreetSkate-WebGL/index.html`（960×600）。
- **本次未做**：Unity MCP 场景读取（避免触发场景切换/序列化副作用）、真机与浏览器实测、分辨率切换验证。

> 本报告仅为诊断，未对工程做任何改动。第 9 节的修复方向（例如：顶部簇改为右锚点 + 两端对齐、统一参考分辨率、抬高 `Action status` 高度或增大边框留白、首页改为全宽响应式）需另行评估后再实施。
