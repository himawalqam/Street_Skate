# 在另一台 Windows 电脑使用 Unity MCP

本项目固定使用 Unity 2022.3.62f3c1、IvanMurzak Unity MCP 1.15.0 和本地服务器 9.6.4。仓库里的 `Packages/UnityMcpOffline` 保存 UPM 安装包，`Assets/Plugins/NuGet` 保存核心插件所需的 DLL 和安装记录。Unity 通过 `Packages/manifest.json` 直接读取本地包。

## 第一次打开这个检出目录

1. 拉取或克隆仓库。在打开 Unity 前，从项目根目录运行：

   ```powershell
   powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\UnityMcp\Prepare-Windows.ps1
   ```

2. 用 Unity Hub 打开项目。若 Unity 询问是否启用新版 Input System 的原生后端，选择 **No**，保留当前游戏的旧版输入后端。
3. 打开 **Window → AI Game Dev**，确认正在使用本机服务器。如果 Unity 或 Codex 已经打开，重新打开 Codex 的项目，使它读取当前目录对应的连接地址。已有自定义连接的电脑可在 AI Game Dev 中为 Codex 重新配置。

脚本会校验 Windows x64 服务器发行包并在本地生成 Unity 所用的服务器缓存。它会更新标准的本地 Codex 地址以匹配检出路径。脚本更新的是机器上的配置，换目录后运行一次即可。

## 仓库内的安装范围

- Animation、InputSystem、Navigation、ParticleSystem、ProBuilder、Splines、Terrain、Tilemap 和 Timeline 均使用兼容 MCP 1.15.0 的 2.1.8 扩展。
- Timeline 使用扩展要求的 1.8.12。InputSystem 使用 1.8.2，扩展可编辑 Input Actions，项目的原生输入后端由 Player Settings 决定。
- 项目镜头继续使用 Cinemachine 2.10.7。官方 MCP Cinemachine 2.1.8 扩展基于 Cinemachine 3.1.6 的新 API，安装前需要单独迁移并验证游戏镜头。
- Windows x64 服务器由 Git 仓库提供。其它平台需要使用相应的官方服务器发行包。Unity 编辑器、Unity 许可证以及项目原有的非 MCP 依赖仍按各自的安装方式准备。

UPM 包保留各自的许可文件。服务器是上游原始发布 ZIP，SHA-256 写在准备脚本中，Apache 2.0 许可随包保存在 `Tools/UnityMcp`。
