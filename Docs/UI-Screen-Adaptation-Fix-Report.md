# 《禁忌力学》UI 屏幕自适应修复报告

- **修改日期**：2026-11-26
- **Unity 版本**：2022.3.62f3c1
- **约束遵守**：未改动美术素材、配色、字体、DOTween 用法、物理/相机/关卡/机关；未修改 20 个关卡场景；未提交 Git。
- **前置报告**：`Docs/UI-Screen-Adaptation-Audit.md`（本报告基于最新工程状态重新读取，未直接沿用旧结论）

---

## 0. 先纠正一处：Expand 的真实语义

旧审计报告按「Canvas 高度恒等于参考高度」推算 4:3，**这是错的**（任务书第六条也明确提醒了）。

`CanvasScaler.ScaleWithScreenSize + Expand` 的 `scaleFactor = min(screenW / refW, screenH / refH)`，画布尺寸 = 屏幕尺寸 / scaleFactor：

| 比例 | HUD 画布（ref 1280×720） | 主页画布（ref 1920×1080） |
|---|---|---|
| 16:9 / 18:9 / 20:9 / 21:9（≥16:9） | 高度锁 720，宽度随比例增长 | 高度锁 1080，宽度随比例增长 |
| **4:3（<16:9）** | **宽度锁 1280，高度增长为 960** | **宽度锁 1920，高度增长为 1440** |

即：**窄屏是高度变富余，宽屏是宽度变富余**。本次所有布局公式均按此实现，HUD 横排模块的可用宽度在 4:3 下仍是 1280，因此不会被压缩。

---

## 1. 修改文件清单

| 文件 | 类型 | 改动要点 |
|---|---|---|
| `Assets/StreetSkate/Campaign/Shared/Campaign HUD.prefab` | 预制体 | 顶部信息簇改横向 Stretch；Route 居中、Scoreboard 靠右；Action status 九宫格参数；CanvasScaler 序列化值；新增 5 个模块引用 |
| `Assets/Scenes/ForbiddenMechanicsHome.unity` | 场景 | `Level confirmation` 全屏遮罩改 Stretch（与运行时一致） |
| `Assets/StreetSkate/Scripts/RooftopHud.GameplayLayout.cs` | 代码 | 重写顶部簇布局：逐模块等比缩放 + 宽度自适应收缩，去掉整容器 1.16 缩放 |
| `Assets/StreetSkate/Scripts/RooftopHome.cs` | 代码 | 设计框宽度随安全区生长；主视觉 Cover；动画与布局冲突处理 |
| `Assets/StreetSkate/Scripts/RooftopScreenLayout.cs` | 代码 | `UseLargerControls` 改为触摸能力判定；`ConfigureScaler` 幂等化 |
| `Assets/StreetSkate/Scripts/RooftopCanvasGuard.cs` | 代码 | 增加安全区 inset 诊断日志 |
| `Assets/StreetSkate/Scripts/RooftopControlLayoutEditor.cs` | 代码 | 编辑器预览尺寸与实机对齐（避让框此前大 1.5 倍） |

> 备份：`%TEMP%/ui_audit/Campaign HUD.prefab.bak`、`ForbiddenMechanicsHome.unity.bak`（可逐字节回滚）。

---

## 2. 具体 GameObject 修改前后参数

### 2.1 Campaign HUD.prefab

| GameObject | 属性 | 修改前 | 修改后 | 目的 |
|---|---|---|---|---|
| `Campaign HUD`（CanvasScaler） | `m_ScreenMatchMode` | `0`（MatchWidthOrHeight, match 0.5） | **`1`（Expand）** | 序列化值与原运行时策略一致，编辑器预览不再与真机不符 |
| `Safe frame/Race information` | `m_AnchorMax` | `(0, 1)` | **`(1, 1)`** | 变成横向 Stretch 容器，宽度跟随安全区 |
| 同上 | `m_SizeDelta` | `(0, 0)` | **`(0, 104)`** | 容纳两行信息（上排 46 + 下排 28 + 间距） |
| 同上 | `m_AnchorMin / m_Pivot` | `(0,1) / (0,1)` | 不变 | 贴安全区左上，向下展开 |
| `…/Race information/Route` | `m_AnchorMin`、`m_AnchorMax` | `(0,1)`、`(0,1)` | **`(0.5,1)`、`(0.5,1)`** | 速度/进度居中 |
| 同上 | `m_Pivot` | `(0, 1)` | **`(0.5, 1)`** | 以中心为缩放基准 |
| 同上 | `m_AnchoredPosition` | `(475, -16)` | **`(0, -16)`** | 由绝对坐标改为居中锚定 |
| `…/Race information/Scoreboard` | `m_AnchorMin`、`m_AnchorMax` | `(0,1)`、`(0,1)` | **`(1,1)`、`(1,1)`** | 贴右上角 |
| 同上 | `m_Pivot` | `(0, 1)` | **`(1, 1)`** | 以右上角为基准 |
| 同上 | `m_AnchoredPosition` | `(747, -16)` | **`(-18, -16)`** | 右边距 18（设计单位） |
| `…/Race information/Action status`（Image） | `m_PixelsPerUnitMultiplier` | `1` | **`0.5`** | 18px 边框在 28px 高度下中段为 −8px，按 0.5 缩放边框后中段 10px |
| `Campaign HUD`（RooftopHud） | 新增字段 | — | `levelsBlock / mastheadBlock / statusBlock / routeBlock / scoreboardBlock` | 指向 Levels / Masthead / Action status / Route / Scoreboard |

**未改动**：Levels、Masthead 的锚点与坐标（原本就是左侧正确锚定）；Ollie meter；Level map；Results；Touch controls。

### 2.2 ForbiddenMechanicsHome.unity

| GameObject | 属性 | 修改前 | 修改后 |
|---|---|---|---|
| `Forbidden Mechanics Home/Campaign browser/Level confirmation` | `m_AnchorMin` / `m_AnchorMax` | `(0,1)` / `(0,1)` | **`(0,0)` / `(1,1)`** |
| 同上 | `m_SizeDelta` | `(1920, 1080)` | **`(0, 0)`** |
| 同上 | `m_Pivot` | `(0, 1)` | **`(0.5, 0.5)`** |

> 运行时 `RooftopHome.PrepareOverlay` 本来就会 `Stretch` 该遮罩，此改动只是让序列化值与运行态一致，避免编辑器里看到 1920×1080 的硬边。

**用户已手动调整的部分全部保留**：`Main menu`（Stretch）、`Title lockup`（左锚）、`Canva roof and skater`（左中锚）、`Canva menu panel` / `Action stack`（右锚 + 新增 VerticalLayoutGroup）、`Canva menu heading`（横向 Stretch）、`Canva foreground railing` / `Foreground base`（底部 Stretch）、`Harbor key art`（Stretch）、`Indigo edge lighting`（右锚）、三张弹窗卡（FitCard）。

---

## 3. 各模块处理方案

### 3.1 HUD 顶部信息簇（核心改动）

**结构**（锚点负责横向定位，代码只负责等比缩放与纵向偏移）：

```
Safe frame                      (SafeArea 锚定)
└── Race information            anchor(0,1)-(1,1)  ← 横向 Stretch，localScale 恒为 1
    ├── Levels                  左锚 (0,1)   x=18×s
    ├── Masthead                左锚 (0,1)   x=124×s
    ├── Action status           左锚 (0,1)   x=124×s, y=-69×s（第二行）
    ├── Route                   中锚 (0.5,1) x=0,     y=-16×s
    └── Scoreboard              右锚 (1,1)   x=-18×s, y=-16×s
```

**缩放公式**（`RooftopHud.GameplayLayout.ResolveHeaderScale`）：

```
preferred = UseLargerControls ? 1.16 : 1.0
capacity  = (safeWidth/2 − 24) / 471          // 471 = 左簇右缘(342) + Route 半宽(129)
s         = clamp(min(preferred, capacity), 0.5, …)
```

- **不再对 Stretch 容器整体乘 1.16**（任务书第五节第 9 条）。
- 宽度不足时左右模块各自向锚点收缩，永不重叠；`capacity` 是解析解，不需要试错。
- 因为 Expand 保证 HUD 画布宽度 ≥ 1280，实际 `capacity ≥ 1.31 > 1.16`，所以常规设备上 s 恒为 1.16（触屏）/ 1.0（桌面），收缩分支只在极端安全区（左右各扣 >60px）时兜底。

**16:9 下的构图变化（有意为之，请确认观感）**：

| 模块 | 旧位置（触屏 s=1.16） | 新位置 | 变化 |
|---|---|---|---|
| Route | 551 – 850 | 490 – 790 | 左移约 61px，回到画布正中 |
| Scoreboard | 866 – 1101（右留 179px） | 1025 – 1259（右留 21px） | 右移约 159px，贴右上角 |

桌面（s=1.0）同理：Route 475–733 → 511–769；Scoreboard 747–949 → 1060–1262。左侧 Levels / Masthead / Action status 位置不变（124×s 与原 124×1.16 等价）。

### 3.2 主页设计框

`RooftopHome.ApplyLayout` 由「固定 1920×1080 居中 + 最多缩小」改为：

```csharp
safetyScale = min(1, FitScale(safeSize, designSize));      // designSize 在 Awake 缓存
designWidth = max(1920, safeSize.x / safetyScale);         // 宽屏生长，窄屏不缩
designFrame.localScale = one * safetyScale;
designFrame.sizeDelta  = (designWidth, 1080);
designFrame.anchoredPosition = canvasSize * (safeArea.center − 0.5);
```

- **16:9 下 `designWidth == 1920`，构图与原来逐像素一致**。
- 宽屏（18:9 ~ 21:9）设计框直接长到屏幕宽度：左侧标题/人物贴左，右侧菜单面板/按钮贴右，不再出现右侧大片空白。
- 4:3 下画布 1920×1440、设计框 1920×1080 → 上下各 180px 黑边（与改动前完全一致）。
- 主视觉 `Harbor key art` 改为 `CoverArtwork`（等比铺满设计框、允许上下裁切）；它与全屏 `City backdrop` 使用**同一张贴图**（guid `a893a45ad…`），Cover 后两者比例一致，宽屏不再出现"接缝"。
- `FitForegroundBase` 保留：栏杆底座仍按画布视口补边，覆盖安全区外区域。

### 3.3 CanvasScaler 与全局机制

| 检查项 | 结论 |
|---|---|
| 序列化配置与运行时一致 | HUD 已改为 `Expand`；主页本来就是 `Expand`；`RooftopCanvasGuard` 的改写现在是幂等 no-op |
| 是否覆盖了不该覆盖的配置 | 只改 `uiScaleMode / screenMatchMode / matchWidthOrHeight`，**不动 `referenceResolution`**（两套基准按任务要求保留） |
| 重复计算缩放 | 布局脚本全部使用 `RectTransform.rect.size`（画布单位），不再乘 `scaleFactor`；CanvasScaler 只负责把画布映射到屏幕，二者不叠加 |
| 等比性 | 所有 `localScale` 仍为单标量；本次新增代码无一处写非等比 scale |

### 3.4 图片与九宫格

| 组件 | 检查结果 | 处理 |
|---|---|---|
| Action status | 520×28，`Panel.png` 边框 18/18/18/18 → 中段 −8px（负值，九宫格塌陷） | **ppm 1 → 0.5**（边框 9px，中段 10px） |
| Masthead / Scoreboard / Levels / Route | 46 高、边框 18 → 中段 10px（正值，未塌陷） | 不改，避免改变美术观感 |
| Ollie meter | 464×62.8，`Group Frame.png` 边框 16 → 中段 30.8px | 不改（宽高比与九宫格均正常） |
| 其余 40 个 Sliced + 7 个 Simple(preserveAspect) | 无 Simple+拉伸+有贴图 的组合 | 不改 |
| 纯色遮罩/渐变 | 允许拉伸 | 不改 |

> 未修改任何 Sprite 的 Border、未批量把 Sliced 改 Simple。

### 3.5 触控按钮

| 问题 | 处理 |
|---|---|
| 编辑器预览与实机尺寸不一致 | `Resolve/Move/Resize/ButtonSize/ClampToFrame/ButtonBounds/MeterBounds` 全部增加 `artworkScale` 参数；编辑器调用传 `PreviewArtworkScale = 1.5`，实机传 1。此前避让框按 1 倍计算、绘制按 1/1.5，导致框比画面大 1.5 倍 |
| 与 HUD 信息模块缩放耦合 | 已分离：信息模块用 `ResolveHeaderScale`（宽度驱动），按钮用 `RooftopControlLayout.Scale`（`FitScale(1280×720)` 驱动） |
| 移动端放大 | 保留 1.16，判定改为触摸能力（见 3.6） |
| 安全区 | 按钮父级为 `Safe frame`，归一化坐标 + `ClampToFrame` 上限 0.78，天然不越界、不与顶部簇重叠 |
| 用户已保存的键位 | 完全保留：`PlayerPrefs` 键名、`SavedLayout` 结构、恢复逻辑均未改动 |

### 3.6 安全区与设备判定

```csharp
// RooftopScreenLayout
if (Application.isMobilePlatform) return true;
if (WebGL)  larger = Input.touchSupported || SystemInfo.deviceType == Handheld;
else        larger = Input.touchSupported && SystemInfo.deviceType != Desktop;
```

- 桌面浏览器不再被当成移动端（任务书第八节第 9 条），触屏浏览器/小游戏宿主仍放大。
- 设备判断不可靠时退化为 `deviceType` 二次判定，保留兼容性回退。
- `RooftopCanvasGuard` 新增安全区诊断：只要 `Screen.safeArea` 不是全屏就输出 `safeArea x=… y=…`，方便真机确认刘海/胶囊（无需改代码即可验证待定项）。

### 3.7 动画与自适应冲突

| 风险 | 处理 |
|---|---|
| 布局变化时动画把元素留在偏移位置 | `ApplyLayout` 中 `screenMotion?.Kill()`；`SlideIn` / `Reveal` 的 `OnKill` 会把 `anchoredPosition` 复位并把 alpha 归 1 |
| 分辨率变化导致入场动画反复播放 | `AnimateHome` 只在 `Start()` 与 `SetScreen(home)` 调用；布局刷新路径不触发重播 |
| 每帧重建布局 / 重复 Tween | 主页与 HUD 都有尺寸/安全区变化检测，只有变化时才重算；Tween 由 `scoreMotion/chargeMotion/highlightTween` 单例持有，重复触发前先 `Kill` |

---

## 4. 多分辨率检查结果

### 4.1 HUD 顶部簇（Unity 内实测）

> 方法：MCP `execute_code` 在**隔离预览场景**中实例化 HUD 预制体，关闭 Canvas/CanvasScaler 后直接设定画布尺寸，反射调用真实方法 `RefreshGameplayLayout`，读回各模块实际 rect。未保存任何场景。

| 画布（对应屏幕） | s | Levels 右缘 | Route 区间 | Scoreboard 区间 | Action status 右缘 | 结果 |
|---|---|---|---|---|---|---|
| 1280×720（16:9） | 1.160 | 130 | 490–790 | 1025–1280 | 747 | 无重叠 |
| 1440×720（18:9） | 1.160 | 130 | 570–870 | 1185–1440 | 747 | 无重叠 |
| 1560×720（19.5:9） | 1.160 | 130 | 630–930 | 1305–1560 | 747 | 无重叠 |
| 1600×720（20:9） | 1.160 | 130 | 650–950 | 1345–1600 | 747 | 无重叠 |
| 1680×720（21:9） | 1.160 | 130 | 690–990 | 1425–1680 | 747 | 无重叠 |
| 1280×960（4:3） | 1.160 | 130 | 490–790 | 1025–1280 | 747 | 无重叠 |

Scoreboard 左缘 = `画布宽 − 18×s − 202×s`，右边距恒为 `18×s`（触屏 20.9px），即 6 种比例下都真正贴住右上角且边距一致；Route 始终位于画布几何中心。

### 4.2 主页（几何推算，未运行）

| 比例 | 画布 | safetyScale | 设计框宽 | 占屏宽 | 上下黑边 |
|---|---|---|---|---|---|
| 16:9 | 1920×1080 | 1.000 | 1920 | 100% | 0 |
| 18:9 | 2160×1080 | 1.000 | 2160 | 100% | 0 |
| 19.5:9 | 2340×1080 | 1.000 | 2340 | 100% | 0 |
| 20:9 | 2400×1080 | 1.000 | 2400 | 100% | 0 |
| 21:9 | 2520×1080 | 1.000 | 2520 | 100% | 0 |
| 4:3 | 1920×1440 | 1.000 | 1920 | 100% | 180 |

### 4.3 弹窗与结算卡（推算，公式未改）

| 卡片 | 16:9 | 4:3（HUD 画布 1280×960） | 21:9 |
|---|---|---|---|
| Map card 1080×514 | 1.114 → 1203×573 | 1.114 → 1203×573 | 1.16 → 1253×596 |
| Run card 650×314 | 1.28 → 832×402 | 1.28 → 832×402 | 1.28 → 832×402 |
| 主页 Campaign card 1424×884 | fit 1.148 → 1635×1015 | fit 1.267 → 1.15 → 1638×1017 | fit 1.148 → 1635×1015 |

### 4.4 验证等级声明

| 项目 | 等级 |
|---|---|
| C# 编译 | **实测**：`Assembly-CSharp.dll` 17:30:47 重新生成，Console 0 error / 0 warning |
| 预制体资源加载、新增引用解析 | **实测**：Unity 内读取，5 个字段分别指向 Levels / Masthead / Action status / Route / Scoreboard |
| HUD 顶部簇 6 种尺寸 | **实测**：反射调用真实布局方法（表 4.1） |
| 主页布局 / 弹窗卡片 | **推算**：按序列化参数与代码公式计算，未运行 |
| 真机、WebGL、TapTap 小游戏 | **未验证** |
| 视觉观感（美术对齐、文字截断） | **未验证**（需要人眼确认） |

---

## 5. 编译结果

```
Assembly-CSharp.dll  2026-11-26 17:30:47  174592 bytes
Console (error/warning) : 0 条
```
编译过程中曾出现并已修复一条错误：`RooftopControlLayoutEditor.cs(90,117) CS1503: Argument 5: cannot convert from 'float' to 'int'`（`FindFreePosition` 新增可选参数后调用少传一个实参，已补 `-1`）。

---

## 6. 尚未解决 / 待验证

| 编号 | 事项 | 说明与验证方法 |
|---|---|---|
| V-01 | WebGL / 小游戏下 `Screen.safeArea` 的真实值 | 已加日志：运行后看 `[StreetSkate][UI] safeArea x=…`；若恒为全屏，则刘海遮挡仍可能存在 |
| V-02 | TapTap 宿主 `windowWidth/Height` 是否已扣状态栏/胶囊 | 补丁已按"可用窗口"取值；真机看 `screen-adapter.js` 生效后的画面比例即可判定 |
| V-03 | 主页 6 种比例的实机观感 | 需在编辑器 Game 视图切 6 种尺寸或真机截屏；重点看标题与菜单面板的相对间距 |
| V-04 | `Harbor key art` Cover 裁切幅度 | 20:9 下按 1.25 倍 Cover，上下各裁约 135px（共 270），确认是否切到关键元素 |
| V-05 | 关卡地图 20 个按钮在 4:3 的可读性 | Map card 1203×573 于 1280×960 内，理论可容纳；需人眼确认字号 |
| V-06 | 文字截断 | HUD 55 个 Text 全为 `VerticalOverflow = Truncate`，长关卡名仍可能被吞字（本次未改字号/文案） |

**未修改但建议后续评估**（本次遵守"不改美术"未动）：
- `Masthead` / `Scoreboard` / `Route` / `Levels` 的 46px 高度 + 18px 边框，中段仅 10px，边框偏厚；如需更"透气"可把 ppm 调到 0.8。
- 默认键位归一化仍除以固定 `1280×720`（`RooftopControlLayout` 构造函数），宽屏下默认落点按比例外扩，属预期行为，但与"顶部固定簇"的间距会变大。

---

## 7. 回滚

| 文件 | 备份 |
|---|---|
| `Campaign HUD.prefab` | `%TEMP%/ui_audit/Campaign HUD.prefab.bak` |
| `ForbiddenMechanicsHome.unity` | `%TEMP%/ui_audit/ForbiddenMechanicsHome.unity.bak` |
| 7 个脚本 | 均由 `git diff` 可逐文件回退（未提交） |

---

## 8. 追加修复：WebGL / 小游戏文字「压扁」与「缺字」

### 8.1 两次现象与一次误判

| 阶段 | 现象 | 当时结论 | 是否成立 |
|---|---|---|---|
| 第一次 | 包内中文被横向压窄、挤在一起 | 字体 `ZCOOL QingKe HuangYou` 为窄体 | **成立** |
| 第二次 | 换字体后大量汉字空白（设置、关卡选择…） | 以为新字体不支持 | **成立但选错了字体** |

第一次修复把 `webChineseFont` 换成工程内已有的 `Street Skate CJK.ttf`，解决了"压扁"，却引入了"缺字"——因为那个文件只是**530 字的子集**。

### 8.2 关键教训：`Font.HasCharacter` 对动态字体不可信

排查时曾用 `Font.HasCharacter` 校验 616 个汉字，返回 **616/616 全覆盖**，据此误判"字体没问题"。
实际该 API 对 Dynamic 字体几乎恒返回 true（它只表示"可以尝试栅格化"）。

**可靠做法：直接解析 TTF 的 `cmap` 表**（本次用 `fontTools` 读取 format 4/12 分段并校验 glyphID），结果：

| 字体 | cmap 总字符 | 中文字数 | 工程 616 字缺口 |
|---|---|---|---|
| `Street Skate CJK.ttf` | 530 | 426 | **249** |
| `Street Skate Layout.ttf` | 37 | 28 | 593 |
| `ZCOOL QingKe HuangYou.ttf` | 9429 | 9176 | 0（完整，但字形窄：字宽/字高 = 0.726） |
| **`NotoSansSC-UI.ttf`（本次生成）** | **914** | 742 | **0** |

即：**ZCOOL 完整但压扁，Street Skate CJK 方正但缺字**，两者都不能单用。

### 8.3 修复方案：生成一个"方正 + 完整"的子集字体

- 源字体：`C:/Windows/Fonts/NotoSansSC-VF.ttf`（Noto Sans SC，**SIL Open Font License 1.1**，可随游戏分发）
- 用 `fontTools.varLib.instancer` 把可变字体实例化为 **wght=400**（Regular）
- 用 `fontTools.subset` 只保留：工程内出现过的 616 个汉字 + ASCII 可打印字符 + 通用标点（U+2000–206F）+ CJK 标点（U+3000–303F）+ 全角字符（U+FF01–FF5E）+ 常用符号
- 产物：`Assets/StreetSkate/Art/NotoSansSC-UI.ttf`，**992 请求字符 → 914 字形，267 KB**，advance = 1000/1000（方正）

### 8.4 落地改动

| 文件 | 改动 |
|---|---|
| `Assets/StreetSkate/Art/NotoSansSC-UI.ttf` | 新增字体资产（guid `b7845daa1779be544ac5d96c0bdba164`） |
| `Campaign HUD.prefab` | **55 个 Text 的 `m_Font` 全部指向新字体**；`webChineseFont` 同 |
| `ForbiddenMechanicsHome.unity` | **45 个 Text 的 `m_Font` 全部指向新字体**；`webChineseFont` 同；设置卡标题高度 62 → 72（容纳 Noto 行高） |

> 之前 Home 里 30 个 Text 绑的是 530 字子集、7 个绑 37 字的 `Street Skate Layout`、8 个是 Arial；HUD 55 个全是 Arial。
> 也就是说**编辑器所见与包内所见本来就不一致**。本次把 100 个 Text 统一到同一字体，做到所见即所得。

### 8.5 验证

| 项目 | 结果 |
|---|---|
| cmap 覆盖 | **实测**：字体 914 字形，覆盖工程 **714 个 UI 字符，缺失 0**（含 `–` 等标点） |
| Home 排版 | **实测**：45 个 Text 换字体后重排，仅 `Forbidden Mechanics` 高出 6px（该文字为美术图下方的装饰副本，不可见） |
| HUD 排版 | **实测**：55 个 Text 重排，仅 `Key hint` 超高（`resizeTextForBestFit` 自动缩小） |
| 视觉确认 | **实测**：Game 视图截图，主菜单 / 开始滑行 / 关卡选择 / 设置 / 退出游戏 全部正常显示、字形方正 |
| 编译 | 0 error / 0 warning（Console 仅有既存的 `UNITY_MINIGAME` define 与广告 404 日志） |
| 小游戏实机 | **未验证**（需重新构建） |

### 8.6 待确认

- **字重**：本次实例化为 Regular(400)。原设计在编辑器里用 Arial Bold，若觉得包内字偏细，可把 `wght` 改为 600/700 重新生成（同一套脚本，1 分钟）。
- **OFL 合规**：Noto Sans SC 为 SIL OFL 1.1，发布前需随包附上 OFL 许可证文本与版权声明（建议放 `Docs/` 并在致谢页标注）。
- **大字号**：标题类文字本身是图片，不受影响；若将来用文字做 60px 以上标题，可考虑单独生成一个更大 `fontSize` 的静态图集版本。
- **缺字兜底**：字体按工程现有文案生成，若后续新增文案含生僻字，需要重新生成子集（`make_font.py` 可复用）。
