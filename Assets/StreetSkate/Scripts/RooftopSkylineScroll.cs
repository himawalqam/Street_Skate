using UnityEngine;
using UnityEngine.UI;

namespace StreetSkate
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RawImage))]
    public sealed class RooftopSkylineScroll : MonoBehaviour
    {
        private const float PixelsPerSecond = 16f;
        private RawImage skyline;
        private float phase;

        private void OnEnable()
        {
            skyline = GetComponent<RawImage>();
            // Start on a different part of the seamless strip for each course.
            phase = skyline.uvRect.x;
            Advance(0f);
        }

        private void OnRectTransformDimensionsChange() => Advance(0f);

        private void Update()
        {
            if (Application.IsPlaying(gameObject)) Advance(Time.deltaTime);
        }

        private void Advance(float seconds)
        {
            if (skyline == null || skyline.texture == null || skyline.canvas == null) return;

            Rect area = skyline.rectTransform.rect;
            float viewportWidth = skyline.canvas.rootCanvas.pixelRect.width;
            if (area.width <= 0f || area.height <= 0f || viewportWidth <= 0f) return;

            float span = area.width * skyline.texture.height / (area.height * skyline.texture.width);
            phase = Mathf.Repeat(phase + PixelsPerSecond * seconds * span / viewportWidth, 1f);
            var uv = new Rect(phase, 0f, span, 1f);
            if (skyline.uvRect != uv) skyline.uvRect = uv;
        }
    }
}
