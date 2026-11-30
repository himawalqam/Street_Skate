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
        [SerializeField] private Image touchIcon;
        [SerializeField] private Text touchCaption;
        [SerializeField] private Text[] keyboardCaptions;

        private readonly HashSet<int> pointers = new HashSet<int>();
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
            ShowPlatformFace(RooftopScreenLayout.UseLargerControls);
        }

        internal void ShowPlatformFace(bool touch)
        {
            if (touchIcon == null || touchCaption == null) return;

            touchIcon.enabled = touch;
            touchCaption.enabled = touch;
            foreach (Text key in keyboardCaptions)
                key.enabled = !touch;
        }

#if UNITY_EDITOR
        internal void BakeComicFace(Color color)
        {
            RooftopComicUi.Plate(GetComponent<Image>(), color);
            var rect = (RectTransform)transform;
            if (touchCaption == null)
            {
                keyboardCaptions = GetComponentsInChildren<Text>(true);
                Text caption = transform.Find("Control")?.GetComponent<Text>();
                if (caption == null) return;

                touchCaption = Instantiate(caption, rect, false);
                touchCaption.name = "Touch caption";
                touchCaption.raycastTarget = false;
            }

            touchCaption.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            touchCaption.rectTransform.anchorMax = new Vector2(1f, 0.31f);
            touchCaption.rectTransform.offsetMin = Vector2.zero;
            touchCaption.rectTransform.offsetMax = Vector2.zero;
            touchCaption.resizeTextForBestFit = true;
            touchCaption.resizeTextMinSize = 10;
            touchCaption.resizeTextMaxSize = 19;
            touchCaption.alignment = TextAnchor.MiddleCenter;

            touchIcon = RooftopComicUi.Decoration(rect, "Control icon", RooftopComicUi.Paper);
            touchIcon.sprite = Resources.Load<Sprite>("Urban Comic/Control " + control);
            touchIcon.preserveAspect = true;
            touchIcon.rectTransform.anchorMin = new Vector2(0.24f, 0.34f);
            touchIcon.rectTransform.anchorMax = new Vector2(0.76f, 0.88f);
            touchIcon.rectTransform.offsetMin = Vector2.zero;
            touchIcon.rectTransform.offsetMax = Vector2.zero;
            ShowPlatformFace(false);
        }
#endif

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !pointers.Add(eventData.pointerId)) return;

            face.color = PressedTint(restingColor);
            if (pointers.Count == 1) rider?.SetTouch(control, true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!pointers.Remove(eventData.pointerId) || pointers.Count != 0) return;

            face.color = restingColor;
            rider?.SetTouch(control, false);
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
            face.color = restingColor;
            rider?.SetTouch(control, false, true);
        }
    }
}
