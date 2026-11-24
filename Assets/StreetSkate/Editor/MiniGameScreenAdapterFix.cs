#if UNITY_EDITOR
using System;
using System.IO;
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
    /// 本工具在每次打开编辑器时检查产物并自动写回修复版，重新构建后不会失效；
    /// 也可从菜单 Street Skate/MiniGame/Fix Screen Adapter 手动执行。
    /// </summary>
    internal static class MiniGameScreenAdapterFix
    {
        private const string ConfigPath = "Assets/TapTapMiniGame/Editor/MiniGameConfig.asset";
        private const string FallbackDst = "E:/PrivateFile/OutPutFile/Sreet_Skate";
        private const string RelativePath = "minigame/plugins/screen-adapter.js";
        private const string Marker = "[StreetSkate][ScreenAdapter]";
        private const string MenuPath = "Street Skate/MiniGame/Fix Screen Adapter";

        [MenuItem(MenuPath)]
        private static void ApplyFromMenu() => Apply(true);

        [InitializeOnLoadMethod]
        private static void AutoApply()
        {
            EditorApplication.delayCall += () => { Apply(false); };
        }

        private static bool Apply(bool verbose)
        {
            string path = Path.Combine(ResolveDst(), RelativePath);
            if (!File.Exists(path))
            {
                if (verbose)
                {
                    Debug.LogWarning($"[StreetSkate][UI] 未找到小游戏产物 {path}；请先用 TapTap 小游戏工具构建一次。");
                }
                return false;
            }

            string current = File.ReadAllText(path);
            if (current.Contains(Marker))
            {
                if (verbose) Debug.Log($"[StreetSkate][UI] 屏幕适配产物已是修复版：{path}");
                return true;
            }

            string backup = path + ".bak";
            if (!File.Exists(backup)) File.Copy(path, backup);
            File.WriteAllText(path, AdaptedScript);
            Debug.Log($"[StreetSkate][UI] 已修复小游戏屏幕适配产物：{path}（原文件备份为 {Path.GetFileName(backup)}）");
            return true;
        }

        private static string ResolveDst()
        {
            try
            {
                ScriptableObject config = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ConfigPath);
                if (config != null)
                {
                    var serialized = new SerializedObject(config);
                    string dst = serialized.FindProperty("ProjectConf")?.FindPropertyRelative("DST")?.stringValue;
                    if (!string.IsNullOrWhiteSpace(dst)) return dst.Replace('\\', '/');
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[StreetSkate][UI] 读取 MiniGameConfig 失败，使用默认输出目录：{exception.Message}");
            }

            return FallbackDst;
        }

        private const string AdaptedScript = @"/* [StreetSkate][ScreenAdapter]
   横屏 16:9 画布守卫：统一窗口逻辑尺寸、修正 canvas CSS 宽高比。
   由 MiniGameScreenAdapterFix 自动写入，请勿手工删除本标记。 */
(function () {
  var TAG = ""[StreetSkate][ScreenAdapter]"";

  function pickCanvas() {
    try { if (typeof canvas !== ""undefined"" && canvas) return canvas; } catch (e) {}
    try { if (typeof GameGlobal !== ""undefined"" && GameGlobal.canvas) return GameGlobal.canvas; } catch (e) {}
    return null;
  }

  function windowSize() {
    try {
      if (typeof tj === ""undefined"") return null;
      var info = tj.getWindowInfo ? tj.getWindowInfo() : tj.getSystemInfoSync();
      var w = info.windowWidth || info.screenWidth;
      var h = info.windowHeight || info.screenHeight;
      var dpr = info.pixelRatio || info.devicePixelRatio || 1;
      if (!(w > 0 && h > 0)) return null;
      // game.json 为 landscape；宿主若仍返回竖屏物理尺寸则交换，避免整帧被压扁。
      if (w < h) { var t = w; w = h; h = t; }
      return { w: w, h: h, dpr: dpr };
    } catch (e) { return null; }
  }

  var lastLog = """";
  function sync(reason) {
    var s = windowSize();
    if (!s) return;
    try { window.innerWidth = s.w; window.innerHeight = s.h; } catch (e) {}
    var c = pickCanvas();
    var styleW = s.w + ""px"", styleH = s.h + ""px"";
    // 宿主 UnityPlugin 之后可能重设 style；这里以低频守卫把 CSS 尺寸拉回窗口真实比例。
    if (c && c.style && (c.style.width !== styleW || c.style.height !== styleH)) {
      c.style.width = styleW;
      c.style.height = styleH;
    }
    var msg = TAG + "" "" + reason + "" window="" + s.w + ""x"" + s.h + "" dpr="" + s.dpr +
      "" buffer="" + (c ? c.width + ""x"" + c.height : ""n/a"") +
      "" css="" + (c && c.style ? c.style.width + ""x"" + c.style.height : ""n/a"");
    if (msg !== lastLog) { console.log(msg); lastLog = msg; }
  }

  try {
    if (typeof tj !== ""undefined"") {
      tj.onWindowResize && tj.onWindowResize(function (res) {
        if (res && res.windowWidth > 0 && res.windowHeight > 0) {
          var w = res.windowWidth, h = res.windowHeight;
          if (w < h) { var t = w; w = h; h = t; }
          try { window.innerWidth = w; window.innerHeight = h; } catch (e) {}
        }
        sync(""resize"");
      });
      tj.onDeviceOrientationChange && tj.onDeviceOrientationChange(function () { sync(""orientation""); });
    }
  } catch (e) { console.warn(TAG + "" register failed: "" + e); }

  sync(""boot"");
  // weapp-adapter / UnityPlugin 在 game.js 中随后加载，会覆盖 innerWidth / canvas.style。
  [0, 50, 200, 500, 1500].forEach(function (delay) {
    setTimeout(function () { sync(""boot+"" + delay); }, delay);
  });
  setInterval(function () { sync(""guard""); }, 1000);
})();
";
    }
}
#endif
