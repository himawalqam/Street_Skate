using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreetSkate
{
    [RequireComponent(typeof(Image))]
    public sealed class RooftopHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private RooftopSkater.Control control;

        private readonly List<int> pointers = new List<int>(2);
        private RooftopSkater rider;
        private Image face;
        private Color restingColor;

        private void Awake()
        {
            face = GetComponent<Image>();
            restingColor = face.color;
        }

        internal RooftopSkater.Control Action => control;

        internal static Color PressedTint(Color resting) => resting * new Color(0.73f, 0.77f, 0.78f, 1f);

        public void Bind(RooftopSkater target)
        {
            rider = target;
        }

#if UNITY_EDITOR
        internal void BakeComicFace(Sprite artwork)
        {
            var background = GetComponent<Image>();
            RooftopComicUi.Flat(background, artwork != null ? Color.white : RooftopComicUi.Paper);
            background.sprite = artwork;
            var rect = (RectTransform)transform;
            if (control != RooftopSkater.Control.Manual)
            {
                bool right = control == RooftopSkater.Control.Right;
                rect.anchorMin = right ? Vector2.right : Vector2.zero;
                rect.anchorMax = rect.anchorMin;
                rect.pivot = rect.anchorMin;
                float left = control == RooftopSkater.Control.Jump ? 32f : 208f;
                rect.anchoredPosition = new Vector2(right ? -32f : left, 32f);
                rect.sizeDelta = new Vector2(144f, 61.5f);
            }

            foreach (string name in new[] { "Key hint", "Touch caption", "Control icon", "Control baseline" })
            {
                Transform child = transform.Find(name);
                if (child != null) DestroyImmediate(child.gameObject);
            }

            var label = transform.Find("Control").GetComponent<Text>();
            label.enabled = true;
            label.rectTransform.anchorMin = new Vector2(artwork != null ? 0.36f : 0.08f, 0.12f);
            label.rectTransform.anchorMax = new Vector2(0.93f, 0.9f);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            label.raycastTarget = false;
            label.fontSize = 25;
            label.fontStyle = FontStyle.Bold;
            label.color = RooftopComicUi.HudInk;
            label.alignment = TextAnchor.MiddleCenter;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = 25;
        }
#endif

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || pointers.Contains(eventData.pointerId)) return;

            pointers.Add(eventData.pointerId);
            face.color = PressedTint(restingColor);
            if (pointers.Count == 1) rider?.SetTouch(control, true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!pointers.Remove(eventData.pointerId) || pointers.Count != 0) return;

            ReleasePress(PointerPhase(eventData.pointerId) == TouchPhase.Canceled);
        }

        private void LateUpdate()
        {
            // 等 EventSystem 分发完本帧事件，再补处理漏掉的抬手。滑出按钮仍允许继续蓄力。
            for (int i = pointers.Count - 1; i >= 0; i--)
            {
                TouchPhase phase = PointerPhase(pointers[i]);
                if (phase != TouchPhase.Ended && phase != TouchPhase.Canceled) continue;

                pointers.RemoveAt(i);
                if (pointers.Count == 0) ReleasePress(phase == TouchPhase.Canceled);
            }
        }

        private static TouchPhase PointerPhase(int pointerId)
        {
            if (pointerId < 0) return Input.GetMouseButton(0) ? TouchPhase.Stationary : TouchPhase.Ended;

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.fingerId == pointerId) return touch.phase;
            }
            return TouchPhase.Ended;
        }

        private void ReleasePress(bool cancelled)
        {
            face.color = restingColor;
            rider?.SetTouch(control, false, cancelled);
        }

        private void OnDisable()
        {
            ClearPress();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ClearPress();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) ClearPress();
        }

        private void ClearPress()
        {
            if (pointers.Count == 0) return;

            pointers.Clear();
            ReleasePress(true);
        }
    }
}
