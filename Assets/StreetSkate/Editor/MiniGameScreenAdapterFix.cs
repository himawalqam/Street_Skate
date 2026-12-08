#if UNITY_EDITOR
using System.IO;
using System.Reflection;
using minihost.editor;
using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    /// <summary>
    /// 修复 TapTap 小游戏转换产物 plugins/screen-adapter.js。
    ///
    /// 原产物的问题：窗口 resize 用 windowWidth/windowHeight，而方向变化却用
    /// screenWidth/screenHeight（不随方向变化的物理尺寸），两者口径不一致；
    /// 宿主插件随后又把 canvas.style 设成竖屏物理尺寸，导致横屏游戏的整帧被
    /// 非等比拉伸 —— 表现就是「UI 全部被压扁、分辨率异常」。
    ///
    /// 在 TapTap 转换完成、生成 ZIP 前写入修复版。
    /// </summary>
    internal static class MiniGameScreenAdapterFix
    {
        private const string ConfigPath = "Assets/TapTapMiniGame/Editor/MiniGameConfig.asset";
        private const string Marker = "[StreetSkate][ScreenAdapter]";
        private const string MenuPath = "Street Skate/MiniGame/Fix Screen Adapter";
        // SDK 的后处理回调没有参数，从转换器读取本次导出的配置（含自定义输出目录）。
        private static readonly FieldInfo ExportConfig = typeof(TJConvertCore).GetField("config", BindingFlags.Static | BindingFlags.NonPublic);

        [MenuItem(MenuPath)]
        private static void ApplyFromMenu()
        {
            var config = AssetDatabase.LoadAssetAtPath<TJEditorScriptObject>(ConfigPath);
            if (config == null || string.IsNullOrWhiteSpace(config.ProjectConf.DST)) return;
            Apply(config.ProjectConf.DST);
            Debug.Log("[StreetSkate][UI] 此菜单仅检查解包目录。要更新 ZIP，请重新生成 TapTap 小游戏。");
        }

        [InitializeOnLoadMethod]
        private static void RegisterExportHook()
        {
            TJConvertCore.RegisterPostProcessHandler(ApplyToExport);
        }

        private static void ApplyToExport()
        {
            if (!(ExportConfig?.GetValue(null) is TJEditorScriptObject config))
            {
                Debug.LogWarning("[StreetSkate][UI] TapTap 转换器未提供当前导出配置，无法更新屏幕适配脚本。");
                return;
            }

            if (config.CompileOptions.autoAdaptScreen) Apply(config.ProjectConf.DST);
        }

        private static void Apply(string outputDirectory)
        {
            string path = Path.Combine(outputDirectory, TJConvertCore.miniGameDir, "plugins", "screen-adapter.js");
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[StreetSkate][UI] 未找到小游戏屏幕适配脚本：{path}");
                return;
            }

            if (File.ReadAllText(path) == AdaptedScript) return;
            File.WriteAllText(path, AdaptedScript);
            Debug.Log($"{Marker} 已修复导出的屏幕适配脚本：{path}");
        }

        private const string AdaptedScript = @"/* [StreetSkate][ScreenAdapter] TapTap 横屏窗口尺寸适配 */
(function () {
  if (typeof tj === ""undefined"") return;

  function sync(info) {
    if (!info || typeof window === ""undefined"") return;
    var w = info.windowWidth;
    var h = info.windowHeight;
    if (!(w > 0 && h > 0)) {
      w = info.screenWidth;
      h = info.screenHeight;
    }
    if (!(w > 0 && h > 0)) return;
    // 旧宿主可能在横屏时暂时返回竖屏尺寸。
    var width = Math.max(w, h);
    var height = Math.min(w, h);
    window.innerWidth = width;
    window.innerHeight = height;

    var c = typeof canvas !== ""undefined"" ? canvas : null;
    if (!c || !c.style || !(c.width > 0 && c.height > 0)) return;
    // 等渲染缓冲区匹配后再更新显示尺寸，避免把未完成 resize 的帧拉伸。
    if (Math.abs(c.width / c.height / (width / height) - 1) > 0.01) return;
    c.style.width = width + ""px"";
    c.style.height = height + ""px"";
  }

  function syncWindow() {
    try {
      var info = tj.getWindowInfo ? tj.getWindowInfo() : tj.getSystemInfoSync();
      sync(info);
    } catch (error) {
      console.warn(""[StreetSkate][ScreenAdapter] "" + error);
    }
  }

  if (tj.onWindowResize) tj.onWindowResize(function (size) {
    sync(size);
    setTimeout(function () { sync(size); }, 0);
  });
  if (tj.onDeviceOrientationChange) tj.onDeviceOrientationChange(function () {
    syncWindow();
    setTimeout(syncWindow, 100);
  });
  // 等宿主适配器初始化后再同步横屏尺寸，保留宿主提供的原始像素比。
  setTimeout(syncWindow, 0);
})();
";
    }
}
#endif
