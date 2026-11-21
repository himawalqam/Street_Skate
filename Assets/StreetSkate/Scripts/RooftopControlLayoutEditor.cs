using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreetSkate
{
    internal sealed class RooftopControlLayout
    {
        private const string PreferenceKey = "StreetSkate.Settings.ControlLayout.v1";
        private static readonly Vector2 ReferenceSize = new Vector2(1280f, 720f);
        private readonly Vector2[] defaults = new Vector2[3];
        private readonly Vector2[] sizes = new Vector2[3];
        private readonly Vector2[] positions = new Vector2[3];
        private readonly RectTransform chargeMeter;

        [Serializable]
        private sealed class SavedLayout
        {
            public Vector2[] positions;
        }

        internal RooftopControlLayout(RooftopHoldButton[] source, RectTransform chargeMeter)
        {
            this.chargeMeter = chargeMeter;
            foreach (RooftopHoldButton button in source)
            {
                int index = (int)button.Action;
                var rect = (RectTransform)button.transform;
                sizes[index] = rect.sizeDelta;
                Vector2 center = rect.anchoredPosition + Vector2.Scale(rect.sizeDelta, Vector2.one * 0.5f - rect.pivot);
                defaults[index] = rect.anchorMin + new Vector2(center.x / ReferenceSize.x, center.y / ReferenceSize.y);
            }

            RestoreDefaults();
            if (!PlayerPrefs.HasKey(PreferenceKey)) return;
            try
            {
                Vector2[] saved = JsonUtility.FromJson<SavedLayout>(PlayerPrefs.GetString(PreferenceKey))?.positions;
                if (saved == null || saved.Length != positions.Length) return;
                foreach (Vector2 point in saved)
                {
                    if (!(point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f)) return;
                }
                Array.Copy(saved, positions, positions.Length);
            }
            catch (ArgumentException)
            {
                // Ignore invalid local data and use the prefab layout.
            }
        }

        internal void RestoreDefaults() => Array.Copy(defaults, positions, positions.Length);

        internal void Save()
        {
            PlayerPrefs.SetString(PreferenceKey, JsonUtility.ToJson(new SavedLayout { positions = positions }));
            PlayerPrefs.Save();
        }

        internal static float Scale(Vector2 frame) => Mathf.Min(frame.x / ReferenceSize.x, frame.y / 360f);

        internal void Apply(RectTransform target, RooftopSkater.Control action, Vector2 frame)
        {
            int index = (int)action;
            Vector2 size = sizes[index] * Scale(frame);
            Place(target, FitSavedPosition(positions[index], size, frame), size);
        }

        internal void ApplyManual(RectTransform target, Vector2 frame)
        {
            Vector2 size = sizes[(int)RooftopSkater.Control.Jump] * Scale(frame);
            Vector2 position = ClampToFrame(new Vector2(0.26f, 0.075f), size, frame);
            for (int row = 0; row < 3 && OverlapsControl(position, size, frame); row++)
                position = ClampToFrame(position + Vector2.up * (size.y + 8f) / frame.y, size, frame);
            Place(target, position, size);
        }

        internal bool Move(RooftopSkater.Control action, Vector2 position, Vector2 frame)
        {
            int index = (int)action;
            Vector2 size = sizes[index] * Scale(frame);
            position = ClampToFrame(position, size, frame);
            if (OverlapsMeter(position, size, frame) || OverlapsControl(position, size, frame, index)) return false;
            positions[index] = position;
            return true;
        }

        private bool OverlapsControl(Vector2 position, Vector2 size, Vector2 frame, int movingIndex = -1)
        {
            float scale = Scale(frame);
            for (int i = 0; i < positions.Length; i++)
            {
                if (i == movingIndex) continue;

                Vector2 otherSize = sizes[i] * scale;
                Vector2 otherPosition = FitSavedPosition(positions[i], otherSize, frame);
                Vector2 delta = Vector2.Scale(position - otherPosition, frame);
                Vector2 extents = (size + otherSize) * 0.5f;
                if (Mathf.Abs(delta.x) < extents.x && Mathf.Abs(delta.y) < extents.y) return true;
            }
            return false;
        }

        private Vector2 FitSavedPosition(Vector2 position, Vector2 size, Vector2 frame)
        {
            position = ClampToFrame(position, size, frame);
            if (!OverlapsMeter(position, size, frame)) return position;

            Rect meter = MeterBounds(frame);
            const float spacing = 6f;
            float below = meter.yMin - size.y * 0.5f - spacing;
            float above = meter.yMax + size.y * 0.5f + spacing;
            position.y = (below >= size.y * 0.5f + spacing ? below : above) / frame.y;
            return ClampToFrame(position, size, frame);
        }

        private bool OverlapsMeter(Vector2 position, Vector2 size, Vector2 frame)
        {
            if (chargeMeter == null) return false;

            Vector2 center = Vector2.Scale(position, frame);
            return new Rect(center - size * 0.5f, size).Overlaps(MeterBounds(frame));
        }

        private Rect MeterBounds(Vector2 frame)
        {
            float scale = Scale(frame);
            Vector2 size = chargeMeter.sizeDelta * scale;
            Vector2 corner = Vector2.Scale(chargeMeter.anchorMin, frame) +
                chargeMeter.anchoredPosition * scale - Vector2.Scale(size, chargeMeter.pivot);
            return new Rect(corner, size);
        }

        private static Vector2 ClampToFrame(Vector2 position, Vector2 size, Vector2 frame)
        {
            const float padding = 6f;
            float x = (size.x * 0.5f + padding) / frame.x;
            float y = (size.y * 0.5f + padding) / frame.y;
            // The top of the safe area belongs to the HUD and the platform overlay.
            return new Vector2(Mathf.Clamp(position.x, x, 1f - x), Mathf.Clamp(position.y, y, 0.78f - y));
        }

        internal static void Place(RectTransform target, Vector2 position, Vector2 size)
        {
            target.anchorMin = target.anchorMax = position;
            target.pivot = Vector2.one * 0.5f;
            target.anchoredPosition = Vector2.zero;
            target.sizeDelta = size;
        }
    }

    public sealed class RooftopControlLayoutEditor : MonoBehaviour
    {
        [SerializeField] private RectTransform frame;
        [SerializeField] private RectTransform header;
        [SerializeField] private RectTransform[] handles;
        [SerializeField] private RectTransform previewMeter;
        [SerializeField] private Button reset;
        [SerializeField] private Button cancel;
        [SerializeField] private Button save;

        private RooftopHoldButton[] source;
        private RectTransform sourceMeter;
        private RooftopControlLayout layout;
        private Action onClosed;
        private Action resetDrags;
        private Vector2 lastSize;
        private Rect lastSafeArea;

        internal bool IsOpen => gameObject.activeSelf;

        internal void Bind(RooftopHoldButton[] controls, RectTransform meter, Action closed)
        {
            source = controls;
            sourceMeter = meter;
            onClosed = closed;
            reset.onClick.AddListener(() =>
            {
                layout.RestoreDefaults();
                RefreshHandles();
            });
            cancel.onClick.AddListener(Close);
            save.onClick.AddListener(() =>
            {
                layout.Save();
                Close();
            });

            foreach (RooftopHoldButton control in controls)
                AddDrag(handles[(int)control.Action].GetComponent<Image>(), control.Action);
        }

        internal void Open()
        {
            layout = new RooftopControlLayout(source, sourceMeter);
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            UpdateFrame();
            EventSystem.current?.SetSelectedGameObject(save.gameObject);
        }

        internal void Close()
        {
            gameObject.SetActive(false);
            onClosed?.Invoke();
        }

        private void LateUpdate() => UpdateFrame();

        private void UpdateFrame()
        {
            Rect safeArea = Screen.safeArea;
            if (Screen.width > 0 && Screen.height > 0 && safeArea.width > 0 && safeArea.height > 0)
            {
                frame.anchorMin = new Vector2(safeArea.xMin / Screen.width, safeArea.yMin / Screen.height);
                frame.anchorMax = new Vector2(safeArea.xMax / Screen.width, safeArea.yMax / Screen.height);
            }

            Vector2 size = frame.rect.size;
            if (size == lastSize && safeArea == lastSafeArea) return;

            lastSize = size;
            lastSafeArea = safeArea;
            float scale = RooftopControlLayout.Scale(size);
            float previewScale = scale / 1.5f;
            header.localScale = Vector3.one * previewScale;
            if (previewMeter != null) previewMeter.localScale = Vector3.one * previewScale;
            RefreshHandles();
        }

        private void RefreshHandles()
        {
            if (lastSize.x <= 0f || lastSize.y <= 0f) return;

            foreach (RooftopHoldButton control in source)
                layout.Apply(handles[(int)control.Action], control.Action, lastSize);
        }

        private void AddDrag(Image handle, RooftopSkater.Control action)
        {
            Color idle = handle.color;
            var events = handle.gameObject.AddComponent<EventTrigger>();
            Vector2 grabOffset = Vector2.zero;
            int? pointer = null;

            AddEvent(events, EventTriggerType.BeginDrag, data =>
            {
                if (pointer.HasValue || data.button != PointerEventData.InputButton.Left || !LocalPoint(data, out Vector2 point)) return;

                pointer = data.pointerId;
                grabOffset = (Vector2)frame.InverseTransformPoint(handle.rectTransform.position) - point;
                handle.color = RooftopHoldButton.PressedTint(idle);
            });
            AddEvent(events, EventTriggerType.Drag, data =>
            {
                if (pointer != data.pointerId || !LocalPoint(data, out Vector2 point) || lastSize.x <= 0f || lastSize.y <= 0f) return;

                Vector2 nearCorner = point + grabOffset - frame.rect.min;
                var normalized = new Vector2(nearCorner.x / lastSize.x, nearCorner.y / lastSize.y);
                if (layout.Move(action, normalized, lastSize))
                    layout.Apply(handle.rectTransform, action, lastSize);
            });
            AddEvent(events, EventTriggerType.EndDrag, data =>
            {
                if (pointer != data.pointerId) return;

                pointer = null;
                handle.color = idle;
            });

            // Each newly opened editor starts without an in-progress gesture.
            void ClearDrag()
            {
                pointer = null;
                handle.color = idle;
            }
            resetDrags += ClearDrag;
        }

        private void OnDisable()
        {
            resetDrags?.Invoke();
            lastSize = Vector2.zero;
        }

        private bool LocalPoint(PointerEventData data, out Vector2 point) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, data.position, data.pressEventCamera, out point);

        private static void AddEvent(EventTrigger target, EventTriggerType kind, Action<PointerEventData> callback)
        {
            var entry = new EventTrigger.Entry { eventID = kind };
            entry.callback.AddListener(data => callback((PointerEventData)data));
            target.triggers.Add(entry);
        }
    }
}
