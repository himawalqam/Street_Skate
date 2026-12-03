# TapTap 关卡分包

工作区默认使用本地模式。主页使用 `Rooftop Campaign.asset` 中的关卡名称、区域和解锁信息。全部关卡都可随 Player 构建进入游戏，适合在没有 CDN 时继续开发和验证。

## 配置 CDN 并准备发布

1. 在 WebGL 平台打开 Unity 菜单 `Street Skate > Stage Distribution > Select CDN Settings`。在 Inspector 填写实际的版本化 HTTPS 目录。目录路径应包含 TapTap 转换工具中配置的 Bundle Path Identifier，默认是 `StreamingAssets`。例如在自己的域名下使用 `StreamingAssets/StageBundles/发布版本/`，每次变更资源时换一个版本目录。
2. 执行 `Use Remote Stages`。第一关定义留在 `Resources`，其余 19 个定义移出 `Resources`，GUID 保持一致。点击 `Validate Stage Distribution` 可检查关卡定义和首包依赖。
3. 执行 `Build WebGL Stage Bundles`，选择一个空目录。将目录里的 `campaign-shared.bundle` 和 19 个 `stage-*.bundle` 文件上传至配置的 HTTPS 目录。确认可以用完整 URL 访问，并确保 CDN 的跨域规则允许 WebGL 客户端读取。
4. 保持远程模式，用现有 TapTap 工具导出 WebGL 和小游戏包。真机依次核对第一关、首次进入远程关、连续进关和断网后重试。每次更改脚本、关卡或共享资源时，使用同一项目版本生成 Player 与 Bundle。
5. 要恢复完全本地的工作区，执行 `Use Local Stages`。20 个定义会回到 `Resources`。

各远程关只下载当前关和必要的公共 Bundle。共同引用的项目资产进入一个共享 Bundle。第一关和主页仍需独立可用，兼用于本地首场景和远程关的素材可能在 Player 与共享 Bundle 各有一份。TapTap 适配层负责磁盘缓存，版本化 URL 避免复用旧文件。可选的 `Preload Next On Results` 默认关闭，开启后只在成绩页预取一关，滑行途中不启动预取。切走或返回主页会取消未消费的预取。

远程下载失败会保留当前场景并允许重试。独立包是否满足首包和真机耗时目标，要用新包测量。

[TapTap 的 AssetBundle 按需加载说明](https://developer.taptap.cn/minigameapidoc/dev/tutorial/performance/launch/assetBundle/) · [Unity 的 AssetBundle 依赖说明](https://docs.unity3d.com/2022.3/Documentation/Manual/AssetBundles-Dependencies.html)
