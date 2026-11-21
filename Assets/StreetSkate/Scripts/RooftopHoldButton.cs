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

        internal RooftopSkater.Control Action => control;

        internal static Color PressedTint(Color resting) => resting * new Color(0.73f, 0.77f, 0.78f, 1f);

        public void Bind(RooftopSkater target)
        {
            rider = target;
        }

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
