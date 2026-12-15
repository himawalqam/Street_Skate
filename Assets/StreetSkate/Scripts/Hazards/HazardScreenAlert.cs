using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StreetSkate
{
    internal sealed class HazardScreenAlert : MaskableGraphic
    {
        private static readonly Color32 WarningRed = new Color32(217, 24, 43, 255);
        private static readonly Color32 DodgeGold = new Color32(255, 213, 111, 255);
        private readonly List<HazardWarning> warnings = new List<HazardWarning>(2);
        private Canvas overlay;
        private Text banner;
        private int waves;
        private bool paused;
        private float dodgeUntil;
        private byte rimAlpha;
        private byte stripeAlpha;
        private bool dodge;

        internal Canvas Overlay => overlay;

        internal static HazardScreenAlert Create(Transform parent, Font font)
        {
            var root = new GameObject("Urban hazard screen alert", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(parent, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;

            var frame = new GameObject("Danger edges", typeof(RectTransform), typeof(CanvasRenderer), typeof(HazardScreenAlert));
            frame.transform.SetParent(root.transform, false);
            var alert = frame.GetComponent<HazardScreenAlert>();
            alert.overlay = canvas;
            alert.raycastTarget = false;
            alert.rectTransform.anchorMin = Vector2.zero;
            alert.rectTransform.anchorMax = Vector2.one;
            alert.rectTransform.sizeDelta = Vector2.zero;

            var label = new GameObject("Warning banner", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(root.transform, false);
            alert.banner = label.GetComponent<Text>();
            alert.banner.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            alert.banner.fontStyle = FontStyle.BoldAndItalic;
            alert.banner.alignment = TextAnchor.MiddleCenter;
            alert.banner.raycastTarget = false;
            alert.banner.horizontalOverflow = HorizontalWrapMode.Overflow;
            alert.banner.verticalOverflow = VerticalWrapMode.Overflow;
            alert.banner.rectTransform.anchorMin = Vector2.zero;
            alert.banner.rectTransform.anchorMax = Vector2.zero;
            alert.banner.rectTransform.sizeDelta = new Vector2(360f, 42f);
            canvas.enabled = false;
            return alert;
        }

        internal void Show(HazardWarning warning)
        {
            if (!warnings.Contains(warning)) warnings.Add(warning);
        }

        internal void Hide(HazardWarning warning) => warnings.Remove(warning);
        internal void BeginWave() => waves++;
        internal void EndWave() => waves = Mathf.Max(0, waves - 1);
        internal void PulseDodge() => dodgeUntil = Time.time + 0.55f;

        internal void SetPaused(bool value)
        {
            paused = value;
            if (paused) overlay.enabled = false;
        }

        internal void Clear()
        {
            warnings.Clear();
            waves = 0;
            dodgeUntil = 0f;
            overlay.enabled = false;
        }

        private void LateUpdate()
        {
            bool showWarning = warnings.Count != 0;
            bool showDodge = !showWarning && Time.time < dodgeUntil;
            bool show = !paused && (showWarning || waves > 0 || showDodge);
            if (overlay.enabled != show) overlay.enabled = show;
            if (!show) return;

            float progress = 0f;
            foreach (HazardWarning warning in warnings) progress = Mathf.Max(progress, warning.Progress);
            float energy = 0.16f;
            if (showWarning)
            {
                float pulse = 0.5f - 0.5f * Mathf.Cos(progress * (7f + progress * 8f));
                energy = Mathf.Lerp(0.24f, 0.77f, progress) + pulse * 0.11f;
            }
            else if (showDodge)
            {
                energy = Mathf.InverseLerp(0f, 0.55f, dodgeUntil - Time.time) * 0.55f;
            }

            byte nextRimAlpha = (byte)(energy * 195f);
            byte nextStripeAlpha = (byte)(energy * 175f);
            if (nextRimAlpha != rimAlpha || nextStripeAlpha != stripeAlpha || showDodge != dodge)
            {
                rimAlpha = nextRimAlpha;
                stripeAlpha = nextStripeAlpha;
                dodge = showDodge;
                SetVerticesDirty();
            }

            bool showBanner = showWarning || dodge;
            if (banner.enabled != showBanner)
            {
                banner.enabled = showBanner;
                SetVerticesDirty();
            }
            if (!showBanner) return;

            banner.text = dodge ? "PERFECT DODGE" : progress > 0.84f ? "DANGER" : "WARNING";
            banner.color = dodge ? (Color)DodgeGold : RooftopComicUi.Paper;
            Rect safe = Screen.safeArea;
            int size = Mathf.Clamp(Mathf.RoundToInt(safe.height * 0.033f), 16, 40);
            var anchor = new Vector2(safe.center.x, safe.yMin + safe.height * 0.82f);
            if (banner.fontSize != size || banner.rectTransform.anchoredPosition != anchor)
            {
                banner.fontSize = size;
                banner.rectTransform.anchoredPosition = anchor;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float edge = Mathf.Min(rect.width, rect.height) * 0.085f;
            Color32 rim = dodge ? DodgeGold : WarningRed;
            rim.a = rimAlpha;
            Color32 fade = rim;
            fade.a = 0;
            float x = rect.xMin, y = rect.yMin, right = rect.xMax, top = rect.yMax;
            AddQuad(mesh, new Vector2(x, y), new Vector2(x + edge, y), new Vector2(x + edge, top), new Vector2(x, top), rim, fade, fade, rim);
            AddQuad(mesh, new Vector2(right - edge, y), new Vector2(right, y), new Vector2(right, top), new Vector2(right - edge, top), fade, rim, rim, fade);
            AddQuad(mesh, new Vector2(x, top - edge), new Vector2(right, top - edge), new Vector2(right, top), new Vector2(x, top), fade, fade, rim, rim);
            AddQuad(mesh, new Vector2(x, y), new Vector2(right, y), new Vector2(right, y + edge), new Vector2(x, y + edge), rim, rim, fade, fade);
            // Use the existing warning mesh so the lettering stays legible over bright skies.
            if (banner != null && banner.enabled)
            {
                Vector2 center = banner.rectTransform.anchoredPosition + rect.min;
                float unit = banner.fontSize;
                float half = unit * (dodge ? 5.1f : 3.25f);
                var rise = new Vector2(unit * 0.21f, unit * 0.85f);
                var span = new Vector2(half, 0);
                Color32 ink = RooftopComicUi.Ink;
                AddQuad(mesh, center - span - rise, center + span - rise,
                    center + span + rise, center - span + rise, ink, ink, ink, ink);
                Color32 tab = dodge ? DodgeGold : new Color32(255, 65, 39, 255);
                Vector2 mark = Vector2.right * (unit * 0.34f);
                AddQuad(mesh, center - span - rise, center - span - rise + mark,
                    center - span + rise + mark, center - span + rise, tab, tab, tab, tab);
            }
            if (dodge) return;

            float stripe = Mathf.Max(5f, edge * 0.15f);
            Color32 paint = new Color32(255, 170, 79, stripeAlpha);
            for (int i = 0; i < 7; i++)
            {
                float offset = (i * 2 + 1) * stripe;
                AddStripe(mesh, x + offset, top, stripe, paint);
                AddStripe(mesh, right - stripe * 3f - offset, top, stripe, paint);
            }
        }

        private static void AddStripe(VertexHelper mesh, float x, float top, float width, Color32 paint)
        {
            AddQuad(mesh, new Vector2(x + width, top - width), new Vector2(x + width * 2f, top - width),
                new Vector2(x + width, top), new Vector2(x, top), paint, paint, paint, paint);
        }

        private static void AddQuad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d,
            Color32 ca, Color32 cb, Color32 cc, Color32 cd)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(a, ca, Vector2.zero);
            mesh.AddVert(b, cb, Vector2.zero);
            mesh.AddVert(c, cc, Vector2.zero);
            mesh.AddVert(d, cd, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
