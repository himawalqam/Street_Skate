# 《禁忌力学》全项目美术改造

## 改造结果

在原有 URP 2D 项目上更新了 20 个正式关卡、主页和公共 HUD。场景检查发现 20 关均未启用后处理或 Volume。原天空和建筑纹理明度偏低，Sprite 色调和全局 2D 灯进一步压低对比度。改造从纹理、场景分层与光照配色入手。

| 关卡 | 区域 | 场景级及 Play Mode 加载检查 |
| --- | --- | --- |
| 01–04 | 晨光街区，蓝天、暖色住宅、水塔、珊瑚墙绘 | 01_FIRSTPUSH、02_RAILSCHOOL、03_ROOFTOPSTEPS、04_MORNINGCIRCUIT |
| 05–08 | 工业区，浅钢蓝天空、铁锈橙、铆接墙牌和起重机 | 05_LOADINGDOCKS、06_CRANEYARD、07_SCAFFOLDLINE、08_SHIFTCHANGE |
| 09–12 | 高港区，青色海港天光、珊瑚色港区标识与码头剪影 | 09_WATERFRONT、10_BREAKWATER、11_CONTAINERROOFS、12_HARBORCIRCUIT |
| 13–16 | 日落城，杏橙夕阳、暗紫阴影与粉砖建筑 | 13_AMBERLINE、14_SUNSETRELAY、15_LONGSHADOWS、16_LASTLIGHT |
| 17–20 | 霓虹街区，蓝黑月夜、暖色窗口和局部青色招牌 | 17_NEONENTRY、18_NIGHTFREIGHT、19_SKYLINERELAY、20_MIDNIGHTRUN |

1800 个建筑立面使用按楼栋分配的配色和共享窗墙模块。屋檐、窗框与墙面采用烘焙硬边影。建筑标识和屋顶设备使用现有遮挡顺序，墙绘只含渲染组件。改造批次保存前逐关比对了 3038 个碰撞体的序列化数据。

20 关的装饰背景使用绑定关卡相机的 Canvas。每区保留独立配色，天空与日月固定在屏幕坐标，一层简化楼群以每秒 16 个屏幕像素向左循环。速度只由时间决定。场景停用了旧天空、远楼和中景楼渲染器，赛道和机关沿用原来的镜头。

人物继续使用原有骨骼和动画。鞋、服装的渲染色调及滑板轮廓得到强化，角色保留同一套主配色。运动反馈复用 32 个效果 Sprite 的对象池。高速使用方向性青色速度线，磨栏使用黄橙色尖片，起跳、花式和甩线使用短弧，落地沿用原有事件。危险预警统一为红色区域提示和黄黑边界。

## 文件与对象

- `Assets/Scenes/Stages/*.unity` 的 20 个正式关卡更新背景、建筑立面和渲染材质引用。每关使用一个 `Comic - Background` Canvas，并在选定立面使用 `Comic - Wall marking`。原有多层背景对象保留为停用状态。
- `Assets/Scenes/ForbiddenMechanicsHome.unity` 更新主页海报、原 Logo 及人物剪影、导航、关卡选择和按键布局背景。关卡封面来自相应关卡的 Unity 相机画面。
- `Assets/StreetSkate/Campaign/Shared/Campaign HUD.prefab` 保存局内 HUD、屋顶地图、结算、按键外观、移动触屏图标、分段蓄力条和音频开关外观。按键布局预览复制同一 Prefab 的按键与蓄力条视觉层，并采用同一套布局尺寸。运行时更新区域强调色、按钮状态、数值和星级。
- `Assets/StreetSkate/Art/Urban Comic/` 包含 5 个可在 Inspector 中查看的区域主题、5 张静态天空、5 张左右无缝的楼群纹理、6 套窗墙模块、5 张区域墙贴、1 个立面图集、5 个区域砌体材质、1 个共享场景材质，以及主页背景、Logo 衍生图和人物衍生图。
- 已移除 21 张无引用的旧背景图及其 Unity 元数据。仍由关卡烘焙工具或试验场景使用的素材保留。
- `Assets/StreetSkate/Resources/Urban Comic/` 保存 20 张场景封面、切角底板、星星、4 张触屏图标、运动尖片和黄黑预警条纹及共享材质。原始素材保留。
- `Tools/make-comic-art.cjs` 生成五区背景、墙面、标识和公共图标。`Assets/StreetSkate/Editor/RooftopComicMigration.cs` 负责导入、烘焙场景和 Prefab，以及镜头覆盖和截图。
- 运行时改动集中在 `RooftopComicTheme`、`RooftopSkylineScroll`、`RooftopComicUi`、`RooftopRun`、`RooftopSurfaceFeedback`、`RooftopHome`、`RooftopHud` 及其 HUD、挂线和教学分部、`RooftopHoldButton`、`RooftopAudioToggle`、`RooftopControlLayoutEditor`、`HazardWarning` 与 `HazardScreenAlert`。

主页插画由内置图像生成工具制作。使用的提示为原创横向港区滑板漫画海报，右侧由坡道、厂房、水塔、起重机和集装箱构成，左侧保留深蓝留白供原 Logo 与导航叠加，采用硬阴影、套色印刷和少量网点，画面无字、无人。人物和 Logo 由项目原图做独立衍生。中文界面复用项目自带的 Noto Sans SC 和 ZCOOL QingKe HuangYou，许可证文件均为 SIL OFL 1.1。

## 早期改造的 Play Mode 验证

- 通过 Unity MCP 加载 20 关，核对主题、共用 HUD、已启用的渲染器和 Shader。五区分别保存同机位编辑器画面对比。
- 每关检查 4 种宽高比、3 个正交高度、5 处赛道位置，共 1200 个视口样本。检查天空覆盖和远、中景水平边界及底边，另查了 10 张城市层底部纹理的透明度。
- 第 05 关通过实际输入触发加速、蓄力起跳和后空翻。第 02 关从轨道上方定位后使用原有物理接触触发磨栏和火花。第 19 关从跨楼点进入原有挂线状态并松开，检查了绳索和释放效果。五种现有危险通过原有攻击入口分别激活预警并核对四条警戒边。
- 打开主页、设置、关卡选择和屋顶地图。确认 20 张封面可滚动浏览，能进入选关确认，地图有 20 个可读编号及两组音频开关。用仅内存中的测试状态检查了未解锁卡片及不可点状态，并恢复该状态。通过既有界面入口检查了失败和通关画面，其中通关截图使用展示数据。
- 1920×1080 和 1600×720 触屏模拟均对照了按键编辑器和局内 HUD。三个按键及蓄力条的边界差异小于 0.001 像素，均使用相同的 Prefab Sprite、颜色及文字配置，三个编辑把手均通过 UI 射线命中检查。

## 匀速背景的编辑器验证

通过 Unity MCP 在编辑模式检查 20 关的背景 Canvas。在 4:3、16:9 和 20:9 的 60 组测试中核对了视口覆盖、每秒 16 像素的位移、循环后的相位，以及相机移动缩放带来的位移为零。5 张楼群图的左右边缘像素相同。此次验证没有进入 Play Mode。

## 编辑器性能对比

使用五个代表关卡起点，1920×1080，Unity Editor Game View 静止采样。Draw Calls 和 Batches 取稳定样本中间值，纹理内存取 Unity 纹理统计。此表是静态背景替换前的历史对比。

| 关卡 | Draw Calls / Batches 改造前 → 改造后 | 纹理 MiB 改造前 → 改造后 | Editor 帧时 ms 改造前 → 改造后 |
| --- | ---: | ---: | ---: |
| 01 初次滑行 | 37 → 26 | 44.7 → 47.1 | 7.94 → 7.69 |
| 05 装卸码头 | 38 → 25 | 58.9 → 61.3 | 7.37 → 8.72 |
| 09 滨水步道 | 34 → 25 | 65.1 → 67.6 | 9.29 → 8.69 |
| 13 代表关 | 37 → 29 | 65.2 → 67.7 | 8.63 → 7.65 |
| 17 代表关 | 38 → 29 | 69.2 → 71.7 | 6.50 → 9.60 |

## 验收边界

参考作品的色块、冷暖关系与漫画线条用于本项目的平面图层和模块化建筑。角色仍是原来的 2D 骨骼人物，局部墙绘仍可做更细的手绘定制。仍待完整通关回归、真实移动设备和生产 WebGL 验证。Editor 帧时有波动，不能作为发布平台帧率承诺。未生成 Player 或 WebGL 包。静态背景版本已作为 `f1eccdd` 推送，楼群匀速滚动是随后完成的工作区改动。

## 截图

- 第 05 关同机位 [改造前](../artifacts/urban-comic/before/05_LOADINGDOCKS.png) · [改造后](../artifacts/urban-comic/after/05_LOADINGDOCKS.png)
- [主页](../artifacts/urban-comic/after/Title.png) · [关卡选择](../artifacts/urban-comic/after/Levels.png) · [屋顶地图](../artifacts/urban-comic/after/Map.png) · [结算](../artifacts/urban-comic/after/Result.png)
- PC [局内 HUD](../artifacts/urban-comic/after/HUD-parity.png) · [按键布局](../artifacts/urban-comic/after/Control-layout-parity.png)
- 20:9 [局内触屏 HUD](../artifacts/urban-comic/after/HUD-touch-parity.png) · [按键布局](../artifacts/urban-comic/after/Control-layout-touch-parity.png)
