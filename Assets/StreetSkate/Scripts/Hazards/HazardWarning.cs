using UnityEngine;
using UnityEngine.UI;

namespace StreetSkate
{
    [DisallowMultipleComponent]
    public sealed class HazardWarning : MonoBehaviour
    {
        [Header("World warning")]
        [SerializeField] private SpriteRenderer fill;
        [SerializeField] private LineRenderer[] borders;
        [SerializeField] private SpriteRenderer landingMark;
        [SerializeField] private ParticleSystem anticipation;
        [SerializeField] private HazardParticleEffect anticipationEffect;
        [SerializeField] private Color tint = new Color(1f, 0.18f, 0.25f);
        [SerializeField, Range(0.02f, 0.4f)] private float fillOpacity = 0.19f;
        [SerializeField, Min(0.05f)] private float dashLength = 0.45f;

        [Header("Screen warning")]
        [SerializeField] private Canvas overlay;
        [SerializeField] private RectTransform indicator;
        [SerializeField] private RectTransform arrow;
        [SerializeField] private CanvasGroup indicatorOpacity;
        [SerializeField] private AudioClip alarm;

        private RooftopRun run;
        private Vector2 source;
        private Vector2 direction;
        private bool showing;
        private bool indicatorMoved;
        private static Material comicStripe;
        internal float Progress { get; private set; }

        internal void UseSharedCanvas(Canvas shared)
        {
            if (indicatorMoved || shared == null) return;

            overlay.enabled = false;
            indicator.SetParent(shared.transform, false);
            indicatorMoved = true;
        }

        internal void Show(RooftopRun owner, Rect area, Vector2 at, Vector2 attackDirection)
        {
            run = owner;
            source = at;
            direction = attackDirection;
            showing = true;
            if (comicStripe == null) comicStripe = Resources.Load<Material>("Urban Comic/Warning Stripe");
            if (comicStripe != null)
            {
                foreach (LineRenderer border in borders) border.sharedMaterial = comicStripe;
            }
            SetSpriteRect(fill, area);
            fill.enabled = true;
            var bottomLeft = new Vector2(area.xMin, area.yMin);
            var topRight = new Vector2(area.xMax, area.yMax);
            var bottomRight = new Vector2(area.xMax, area.yMin);
            var topLeft = new Vector2(area.xMin, area.yMax);
            SetBorder(borders[0], bottomLeft, bottomRight);
            SetBorder(borders[1], bottomRight, topRight);
            SetBorder(borders[2], topRight, topLeft);
            SetBorder(borders[3], topLeft, bottomLeft);
            if (landingMark != null)
            {
                SetSpriteRect(landingMark, new Rect(area.xMin, area.yMin, area.width, 0.1f));
                landingMark.enabled = true;
            }
            if (anticipation == null && anticipationEffect != null) anticipation = anticipationEffect.GetInstance();
            if (anticipation != null)
            {
                anticipation.transform.position = source;
                anticipation.Play();
            }

            if (!indicatorMoved) overlay.enabled = true;
            indicator.gameObject.SetActive(true);
            run.ShowHazardWarning(this);
            Canvas.willRenderCanvases += PlaceIndicator;
            PlaceIndicator();
            run.PlayHazardAlarm(this, alarm);
            Tick(0f);
        }

        private void SetBorder(LineRenderer border, Vector2 a, Vector2 b)
        {
            border.SetPosition(0, a);
            border.SetPosition(1, b);
            border.textureScale = new Vector2(Mathf.Max(1f, Vector2.Distance(a, b) / dashLength), 1f);
            border.enabled = true;
        }

        internal void Tick(float progress)
        {
            Progress = progress;
            float phase = progress * (1.5f + progress * 2.5f);
            float pulse = 0.5f + Mathf.Sin(phase * 2f * Mathf.PI) * 0.5f;
            float energy = Mathf.Lerp(0.35f, 0.86f, progress) + pulse * 0.14f;
            Color baseTint = comicStripe != null ? new Color32(255, 73, 61, 255) : tint;
            Color color = Color.Lerp(baseTint, new Color(1f, 0.53f, 0.41f), progress * 0.5f);
            color.a = fillOpacity * energy;
            fill.color = color;
            color.a = energy;
            foreach (LineRenderer border in borders)
            {
                Color stripeTint = comicStripe != null ? new Color(1f, 1f, 1f, energy) : color;
                border.startColor = stripeTint;
                Color tail = stripeTint;
                tail.a *= 0.55f + 0.45f * pulse;
                border.endColor = tail;
            }
            if (landingMark != null) landingMark.color = color;
            indicatorOpacity.alpha = 0.55f + energy * 0.45f;
        }

        private void PlaceIndicator()
        {
            Camera camera = run.HazardCamera;
            if (camera == null) return;

            Rect viewport = camera.pixelRect;
            Rect safe = Screen.safeArea;
            float scale = Mathf.Clamp(viewport.height / 720f, 0.65f, 1.8f);
            float inset = 35f * scale;
            float left = Mathf.Max(viewport.xMin, safe.xMin) + inset;
            float right = Mathf.Max(left, Mathf.Min(viewport.xMax, safe.xMax) - inset);
            float bottom = Mathf.Max(viewport.yMin + viewport.height * 0.23f, safe.yMin + inset);
            float top = Mathf.Max(bottom,
                Mathf.Min(viewport.yMax - viewport.height * 0.105f, safe.yMax - inset));
            Vector3 target = camera.WorldToScreenPoint(source);
            float x = Mathf.Clamp(target.x, left, right);
            float y = Mathf.Clamp(target.y, bottom, top);
            if (direction.x < -0.5f) x = right;
            if (direction.x > 0.5f) x = left;
            if (direction.y < -0.5f) y = top;
            if (direction.y > 0.5f) y = bottom;

            indicator.position = new Vector3(x, y);
            indicator.localScale = Vector3.one * scale;
            arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        internal void SetPaused(bool paused)
        {
            if (!showing) return;

            run.PauseHazardAlarm(this, paused);
            if (anticipation != null)
            {
                if (paused) anticipation.Pause();
                else anticipation.Play();
            }
            if (!indicatorMoved) overlay.enabled = !paused;
            indicator.gameObject.SetActive(!paused);
        }

        internal void Hide()
        {
            if (!showing) return;

            showing = false;
            Canvas.willRenderCanvases -= PlaceIndicator;
            run.StopHazardAlarm(this);
            run.HideHazardWarning(this);
            run = null;
            fill.enabled = false;
            foreach (LineRenderer border in borders) border.enabled = false;
            if (landingMark != null) landingMark.enabled = false;
            if (anticipation != null) anticipation.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            overlay.enabled = false;
            indicator.gameObject.SetActive(false);
        }

        private void OnDisable() => Hide();

        private void OnDestroy()
        {
            if (indicatorMoved && indicator != null) Destroy(indicator.gameObject);
        }

        internal static void SetSpriteRect(SpriteRenderer sprite, Rect area)
        {
            Transform pose = sprite.transform;
            Bounds bounds = sprite.sprite.bounds;
            Vector3 parentScale = pose.parent == null ? Vector3.one : pose.parent.lossyScale;
            pose.localScale = new Vector3(area.width / (bounds.size.x * Mathf.Abs(parentScale.x)),
                area.height / (bounds.size.y * Mathf.Abs(parentScale.y)), 1f);
            pose.position = area.center;
            pose.position -= pose.TransformVector(bounds.center);
        }
    }
}
