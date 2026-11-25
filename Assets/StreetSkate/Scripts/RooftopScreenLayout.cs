using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StreetSkate
{
    /// <summary>
    /// 全项目统一的屏幕 / 安全区 / 画布缩放口径。
    /// 设计基准恒为 16:9 横屏（首页 1920x1080、局内 HUD 1280x720），
    /// 缩放只允许等比，任何非等比拉伸都要在诊断日志里报出来。
    /// </summary>
    internal static class RooftopScreenLayout
    {
        internal const float ReferenceAspect = 16f / 9f;
        internal const float MinSupportedAspect = 4f / 3f;   // 偏方屏 / 老设备
        internal const float MaxSupportedAspect = 2.4f;      // 20:9 以上的长屏

        internal static bool UseLargerControls => Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer;

        internal static Rect SafeArea(Rect area, Vector2 screen)
        {
            if (!(screen.x > 0f && screen.y > 0f)) return new Rect(0f, 0f, 1f, 1f);

            var safe = Rect.MinMaxRect(
                Mathf.Clamp01(area.xMin / screen.x), Mathf.Clamp01(area.yMin / screen.y),
                Mathf.Clamp01(area.xMax / screen.x), Mathf.Clamp01(area.yMax / screen.y));
            return safe.width > 0f && safe.height > 0f ? safe : new Rect(0f, 0f, 1f, 1f);
        }

        internal static Rect SafeArea() => SafeArea(Screen.safeArea, new Vector2(Screen.width, Screen.height));

        internal static float FitScale(Vector2 available, Vector2 design)
        {
            if (design.x <= 0f || design.y <= 0f) return 1f;
            return Mathf.Min(available.x / design.x, available.y / design.y);
        }

        internal static float CoverScale(Vector2 available, Vector2 design)
        {
            if (design.x <= 0f || design.y <= 0f) return 1f;
            return Mathf.Max(available.x / design.x, available.y / design.y);
        }

        internal static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        internal static void StretchOverSafeFrame(RectTransform rect, Rect safeArea)
        {
            Vector2 inverseSize = new Vector2(1f / safeArea.width, 1f / safeArea.height);
            rect.anchorMin = Vector2.Scale(-safeArea.min, inverseSize);
            rect.anchorMax = Vector2.Scale(Vector2.one - safeArea.min, inverseSize);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        internal static void FitCard(RectTransform card, Rect safeArea, Vector2 canvasSize, float preferredScale)
        {
            if (card == null) return;

            Vector2 available = Vector2.Scale(canvasSize, safeArea.size) * 0.94f;
            float scale = Mathf.Min(preferredScale, FitScale(available, card.rect.size));
            card.anchorMin = safeArea.center;
            card.anchorMax = safeArea.center;
            card.anchoredPosition = Vector2.zero;
            card.localScale = Vector3.one * scale;
        }

        internal static void SetWebFont(Text label, Font font)
        {
            label.font = font;
            // 该中文字体本身笔画较粗，合成粗体会让小字号的笔画粘连。
            if (label.fontStyle == FontStyle.Bold) label.fontStyle = FontStyle.Normal;
            if (label.fontStyle == FontStyle.BoldAndItalic) label.fontStyle = FontStyle.Italic;
        }

        /// <summary>
        /// 统一所有 Canvas 的缩放策略。Expand = 取宽/高缩放的较小值，
        /// 单一标量 scaleFactor，保证文字、图片、控件按比例缩放且完整落在屏幕内（不溢出、不变形）。
        /// 不用 MatchWidthOrHeight(0)（纯按宽度），否则 4:3 / 竖屏时纵向会溢出。
        /// </summary>
        internal static void ConfigureScaler(CanvasScaler scaler)
        {
            if (scaler == null) return;

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            // Expand 下该值不参与计算，但统一为 0.5 可避免序列化里残留「纯宽度匹配」的误导值。
            scaler.matchWidthOrHeight = 0.5f;
        }

        /// <summary>扫描当前已加载场景里的所有 CanvasScaler 并统一配置（幂等，可重复调用）。</summary>
        internal static void ConfigureAllScalers()
        {
            foreach (CanvasScaler scaler in Resources.FindObjectsOfTypeAll<CanvasScaler>())
            {
                if (scaler == null || !scaler.gameObject.scene.IsValid()) continue;
                ConfigureScaler(scaler);
            }
        }

        internal static void LogDiagnostics(string source)
        {
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 0f;
            string message = $"[StreetSkate][UI] {source} · {Describe()} " +
                             $"referenceAspect={ReferenceAspect:F3} scaler=ScaleWithScreenSize/Expand(uniform)";
            if (!IsAspectSupported(aspect))
            {
                message += " [WARN] 宽高比超出 4:3~2.4，按等比缩放 + 安全区留白处理（不应拉伸）";
            }

            Debug.Log(message);
        }

        internal static string Describe()
        {
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 0f;
            Rect safe = SafeArea();
            return $"Screen={Screen.width}x{Screen.height} aspect={aspect:F3} " +
                   $"safeArea=({safe.xMin:F3},{safe.yMin:F3})-({safe.xMax:F3},{safe.yMax:F3}) " +
                   $"orientation={Screen.orientation} dpi={Screen.dpi:F0}";
        }

        internal static bool IsAspectSupported(float aspect)
            => aspect >= MinSupportedAspect - 0.01f && aspect <= MaxSupportedAspect + 0.01f;

        internal static bool HasNonUniformScale(Transform root, out Vector3 scale)
        {
            scale = root != null ? root.localScale : Vector3.one;
            return Mathf.Abs(scale.x - scale.y) > 0.001f || Mathf.Abs(scale.x - scale.z) > 0.001f;
        }
    }
}
