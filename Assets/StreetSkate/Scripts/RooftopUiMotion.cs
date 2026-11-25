using DG.Tweening;
using UnityEngine;

namespace StreetSkate
{
    internal static class RooftopUiMotion
    {
        internal static Sequence Reveal(GameObject overlay)
        {
            if (!Application.isPlaying) return null;

            CanvasGroup group = GetGroup(overlay);
            group.alpha = 0.65f;
            Sequence reveal = DOTween.Sequence().SetUpdate(true);
            reveal.Join(group.DOFade(1f, 0.22f).SetEase(Ease.OutQuad));
            reveal.OnKill(() =>
            {
                if (group != null) group.alpha = 1f;
            });
            return reveal;
        }

        internal static Sequence SlideIn(RectTransform rect, float offset, float duration)
        {
            CanvasGroup group = GetGroup(rect.gameObject);
            Vector2 destination = rect.anchoredPosition;
            rect.anchoredPosition = destination + Vector2.right * offset;
            group.alpha = 0.6f;

            Sequence slide = DOTween.Sequence();
            slide.Join(rect.DOAnchorPos(destination, duration).SetEase(Ease.OutCubic));
            slide.Join(group.DOFade(1f, duration * 0.65f).SetEase(Ease.OutQuad));
            slide.OnKill(() =>
            {
                if (rect != null) rect.anchoredPosition = destination;
                if (group != null) group.alpha = 1f;
            });
            return slide;
        }

        private static CanvasGroup GetGroup(GameObject target)
        {
            if (target.TryGetComponent(out CanvasGroup group)) return group;
            return target.AddComponent<CanvasGroup>();
        }
    }
}
