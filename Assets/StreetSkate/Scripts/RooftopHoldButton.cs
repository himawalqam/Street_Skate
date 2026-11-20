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

        private readonly HashSet<int> pointers = new HashSet<int>();
        private RooftopSkater rider;
        private Image face;
        private Color restingColor;

        private void Awake()
        {
            face = GetComponent<Image>();
            restingColor = face.color;
        }

        internal bool IsOllie => control == RooftopSkater.Control.Jump;

        internal void BindManual(RooftopSkater target)
        {
            control = RooftopSkater.Control.Manual;
            rider = target;
            GetComponentInChildren<Text>(true).text = "平衡";
        }

        public void Bind(RooftopSkater target)
        {
            rider = target;
            if (control == RooftopSkater.Control.Left && target.UsesTrackControls &&
                GetComponentInChildren<Text>(true) is Text label &&
                (label.text == "LEFT" || label.text == "LIFT"))
            {
                label.text = "刹车 / 翻滚";
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !pointers.Add(eventData.pointerId)) return;

            face.color = Color.Lerp(restingColor, Color.white, 0.28f);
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
