using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreetSkate
{
    internal sealed class RooftopControlLayout
    {
        private const string PreferenceKey = "StreetSkate.Settings.ControlLayout.v1";
        private const int LayoutVersion = 2;
        private const float TouchPadding = 8f;
        private const float DefaultSizeScale = 1.25f;
        private const int BrakeIndex = (int)RooftopSkater.Control.Left;
        private const int JumpIndex = (int)RooftopSkater.Control.Jump;
        internal const float MinSize = 0.75f / DefaultSizeScale;
        internal const float MaxSize = 1.5f / DefaultSizeScale;
        private static readonly Vector2 ReferenceSize = new Vector2(1280f, 720f);
        private readonly Vector2[] defaults = new Vector2[3];
        private readonly Vector2[] sizes = new Vector2[3];
        private readonly Vector2[] positions = new Vector2[3];
        private readonly Vector2[] resolvedPositions = new Vector2[3];
        private readonly float[] scales = new float[3];

        [Serializable]
        private sealed class SavedLayout
        {
            public int version;
            public Vector2[] positions;
            public float[] scales;
        }

        internal RooftopControlLayout(RooftopHoldButton[] source)
        {
            foreach (RooftopHoldButton button in source)
            {
                int index = (int)button.Action;
                var rect = (RectTransform)button.transform;
                sizes[index] = rect.sizeDelta;
                Vector2 center = rect.anchoredPosition + Vector2.Scale(rect.sizeDelta, Vector2.one * 0.5f - rect.pivot);
                defaults[index] = rect.anchorMin + new Vector2(center.x / ReferenceSize.x, center.y / ReferenceSize.y);
                if (RooftopScreenLayout.UseLargerControls)
                {
                    float offset = button.Action switch
                    {
                        RooftopSkater.Control.Left => 54f,
                        RooftopSkater.Control.Right => -14f,
                        _ => 14f
                    };
                    defaults[index].x += offset / ReferenceSize.x;
                }
            }

            (defaults[BrakeIndex], defaults[JumpIndex]) = (defaults[JumpIndex], defaults[BrakeIndex]);
            RestoreDefaults();
            if (!RooftopPreferences.HasKey(PreferenceKey)) return;
            try
            {
                SavedLayout saved = JsonUtility.FromJson<SavedLayout>(RooftopPreferences.GetString(PreferenceKey));
                if (saved?.positions == null || saved.positions.Length != positions.Length) return;
                foreach (Vector2 point in saved.positions)
                {
                    if (!(point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f)) return;
                }
                Array.Copy(saved.positions, positions, positions.Length);

                // 兼容旧版仅保存位置的数据，缺失或无效比例沿用默认值。
                if (saved.scales == null || saved.scales.Length != scales.Length) return;
                for (int i = 0; i < scales.Length; i++)
                {
                    // 旧存档的 125% 对应现在的 100%，保留用户选定的实际大小。
                    float size = saved.version < LayoutVersion ? saved.scales[i] / DefaultSizeScale : saved.scales[i];
                    if (size >= MinSize && size <= MaxSize) scales[i] = size;
                }
            }
            catch (ArgumentException)
            {
                // Ignore invalid local data and use the prefab layout.
            }
        }

        internal void RestoreDefaults()
        {
            Array.Copy(defaults, positions, positions.Length);
            for (int i = 0; i < scales.Length; i++) scales[i] = 1f;
        }

        internal void Save()
        {
            var saved = new SavedLayout { version = LayoutVersion, positions = positions, scales = scales };
            RooftopPreferences.SetString(PreferenceKey, JsonUtility.ToJson(saved));
            RooftopPreferences.Save();
        }

        internal static float FitArtwork(Vector2 frame) => RooftopScreenLayout.FitScale(frame, ReferenceSize);

        internal static float Scale(Vector2 frame)
        {
            float scale = FitArtwork(frame);
            if (!RooftopScreenLayout.UseLargerControls || frame.y <= 0f) return scale;

            float wide = Mathf.InverseLerp(16f / 9f, 2.05f, frame.x / frame.y);
            return scale * Mathf.Lerp(1.26f, 1.36f, wide);
        }

        internal static float MeterScale(Vector2 frame) => FitArtwork(frame) * (RooftopScreenLayout.UseLargerControls ? 1.24f : 1f);

        internal float SizeOf(RooftopSkater.Control action) => scales[(int)action];

        internal void Resolve(Vector2 frame, float artworkScale = 1f)
        {
            for (int i = 0; i < positions.Length; i++)
            {
                Vector2 position = positions[i];
                Vector2 size = ButtonSize(i, frame, artworkScale);
                if (i == JumpIndex && position == defaults[i] && positions[BrakeIndex] == defaults[BrakeIndex])
                {
                    Rect brake = ButtonBounds(resolvedPositions[BrakeIndex], ButtonSize(BrakeIndex, frame, artworkScale), frame, artworkScale);
                    float halfWidth = ButtonBounds(position, size, frame, artworkScale).width * 0.5f;
                    // 放大后的默认键留在同一排，并按实际屏宽让出触控边缘。
                    position.x = Mathf.Max(position.x, (brake.xMax + halfWidth + 1f) / frame.x);
                }
                resolvedPositions[i] = FindFreePosition(position, size, frame, i, -1, artworkScale);
            }
        }

        internal void Apply(RectTransform target, RooftopSkater.Control action, Vector2 frame, float artworkScale = 1f)
        {
            int index = (int)action;
            float scale = Scale(frame);
            PlaceButton(target, resolvedPositions[index], ButtonScale(index, scale, artworkScale), TouchPadding * scale);
        }

        internal void ApplyManual(RectTransform target, Vector2 frame)
        {
            float scale = Scale(frame);
            Vector2 size = target.sizeDelta * scale;
            Vector2 position = FindFreePosition(new Vector2(0.26f, 0.075f), size, frame, positions.Length);
            PlaceButton(target, position, scale, TouchPadding * scale);
        }

        internal bool Move(RooftopSkater.Control action, Vector2 position, Vector2 frame, float artworkScale = 1f)
        {
            int index = (int)action;
            Vector2 size = ButtonSize(index, frame, artworkScale);
            position = ClampToFrame(position, size, frame, artworkScale);
            if (!IsFree(position, size, frame, positions.Length, index, artworkScale)) return false;
            positions[index] = position;
            resolvedPositions[index] = position;
            return true;
        }

        internal void Resize(RooftopSkater.Control action, float delta, Vector2 frame, float artworkScale = 1f)
        {
            int index = (int)action;
            float size = Mathf.RoundToInt((scales[index] + delta) * 100f) / 100f;
            scales[index] = Mathf.Clamp(size, MinSize, MaxSize);
            positions[index] = FindFreePosition(resolvedPositions[index], ButtonSize(index, frame, artworkScale), frame, positions.Length, index, artworkScale);
        }

        private Vector2 ButtonSize(int index, Vector2 frame, float artworkScale = 1f) =>
            sizes[index] * ButtonScale(index, Scale(frame), artworkScale);

        private float ButtonScale(int index, float scale, float artworkScale) =>
            scale * DefaultSizeScale * scales[index] / Mathf.Max(0.01f, artworkScale);

        private Vector2 FindFreePosition(Vector2 position, Vector2 size, Vector2 frame, int placedCount, int skip = -1,
            float artworkScale = 1f)
        {
            position = ClampToFrame(position, size, frame, artworkScale);
            if (IsFree(position, size, frame, placedCount, skip, artworkScale)) return position;

            // 比例或安全区变化后，选择离保存位置最近的空位。
            Vector2 best = position;
            float bestDistance = float.PositiveInfinity;
            const int divisions = 16;
            for (int y = 0; y <= divisions; y++)
            {
                for (int x = 0; x <= divisions; x++)
                {
                    var point = new Vector2(x / (float)divisions, y / (float)divisions);
                    point = ClampToFrame(point, size, frame, artworkScale);
                    float distance = Vector2.Scale(point - position, frame).sqrMagnitude;
                    if (distance >= bestDistance || !IsFree(point, size, frame, placedCount, skip, artworkScale)) continue;

                    best = point;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private bool IsFree(Vector2 position, Vector2 size, Vector2 frame, int placedCount, int skip,
            float artworkScale = 1f)
        {
            Rect bounds = ButtonBounds(position, size, frame, artworkScale);
            for (int i = 0; i < placedCount; i++)
            {
                if (i != skip && bounds.Overlaps(ButtonBounds(resolvedPositions[i], ButtonSize(i, frame, artworkScale), frame, artworkScale)))
                    return false;
            }
            return true;
        }

        private static Rect ButtonBounds(Vector2 position, Vector2 size, Vector2 frame, float artworkScale = 1f)
        {
            size += Vector2.one * ((2f * TouchPadding + 4f) * Scale(frame) / Mathf.Max(0.01f, artworkScale));
            Vector2 center = Vector2.Scale(position, frame);
            return new Rect(center - size * 0.5f, size);
        }

        private static Vector2 ClampToFrame(Vector2 position, Vector2 size, Vector2 frame, float artworkScale = 1f)
        {
            float padding = (TouchPadding + 6f) * Scale(frame) / Mathf.Max(0.01f, artworkScale);
            float x = (size.x * 0.5f + padding) / frame.x;
            float y = (size.y * 0.5f + padding) / frame.y;
            // The top of the safe area belongs to the HUD and the platform overlay.
            return new Vector2(Mathf.Clamp(position.x, x, 1f - x), Mathf.Clamp(position.y, y, 0.78f - y));
        }

        private static void PlaceButton(RectTransform target, Vector2 position, float scale, float touchPadding)
        {
            target.anchorMin = target.anchorMax = position;
            target.pivot = Vector2.one * 0.5f;
            target.anchoredPosition = Vector2.zero;
            target.localScale = Vector3.one * scale;
            if (target.TryGetComponent(out Image image))
            {
                // 视觉边缘外留少量触控余量，布局避让也按同样的范围计算。
                float inset = -touchPadding / scale;
                image.raycastPadding = new Vector4(inset, inset, inset, inset);
            }
        }
    }

    public sealed class RooftopControlLayoutEditor : MonoBehaviour
    {
        private const float HeaderReferenceScale = 1.5f;

        [SerializeField] private RectTransform frame;
        [SerializeField] private RectTransform header;
        [SerializeField] private Image backdrop;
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
        private Vector2 lastViewportSize;
        private Rect lastSafeArea;
        private RooftopSkater.Control selectedAction = RooftopSkater.Control.Jump;
        private Text sizeLabel;
        private Button smaller;
        private Button larger;
        private readonly Outline[] selectionOutlines = new Outline[3];

        internal bool IsOpen => gameObject.activeSelf;

        internal void Bind(RooftopHoldButton[] controls, RectTransform meter, Action closed)
        {
            source = controls;
            sourceMeter = meter;
            onClosed = closed;
            RooftopComicUi.Plate(header.GetComponent<Image>(), RooftopComicUi.Ink);
            RooftopComicUi.Button(reset, new Color32(52, 74, 93, 255));
            RooftopComicUi.Button(cancel, new Color32(52, 74, 93, 255));
            RooftopComicUi.Button(save, RooftopComicUi.Gold);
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

            CreateSizeControls();
            foreach (RooftopHoldButton control in controls)
            {
                RectTransform handle = handles[(int)control.Action];
                ClearPreviewArt(handle);
                handle.sizeDelta = ((RectTransform)control.transform).sizeDelta;
                RooftopHoldButton face = Instantiate(control, handle, false);
                face.name = "HUD artwork";
                face.enabled = false;
                RooftopScreenLayout.Stretch((RectTransform)face.transform);
                ConfigureArtwork(face.transform);
                var artwork = face.GetComponent<Image>();
                var outline = artwork.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color32(255, 219, 135, 255);
                outline.effectDistance = new Vector2(3f, -3f);
                outline.enabled = false;
                selectionOutlines[(int)control.Action] = outline;
                AddDrag(handle, artwork, control.Action);
            }

            if (previewMeter != null && meter != null)
            {
                ClearPreviewArt(previewMeter);
                previewMeter.anchorMin = meter.anchorMin;
                previewMeter.anchorMax = meter.anchorMax;
                previewMeter.pivot = meter.pivot;
                previewMeter.sizeDelta = meter.sizeDelta;
                RectTransform artwork = Instantiate(meter, previewMeter, false);
                artwork.name = "HUD artwork";
                artwork.gameObject.SetActive(true);
                RooftopScreenLayout.Stretch(artwork);
                ConfigureArtwork(artwork);
            }
        }

        private static void ClearPreviewArt(RectTransform target)
        {
            foreach (Transform child in target) child.gameObject.SetActive(false);
            if (target.TryGetComponent(out Image plate)) plate.color = Color.clear;
        }

        private static void ConfigureArtwork(Transform artwork)
        {
            artwork.localScale = Vector3.one;
            foreach (Graphic graphic in artwork.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
        }

        internal void Open()
        {
            layout = new RooftopControlLayout(source);
            lastSize = Vector2.zero;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            UpdateFrame(RooftopScreenLayout.SafeArea());
            SelectAction(selectedAction);
            EventSystem.current?.SetSelectedGameObject(save.gameObject);
        }

        internal void Close()
        {
            gameObject.SetActive(false);
            onClosed?.Invoke();
        }

        private void LateUpdate() => UpdateFrame(RooftopScreenLayout.SafeArea());

        private void UpdateFrame(Rect safeArea)
        {
            Vector2 viewportSize = ((RectTransform)transform).rect.size;
            if (viewportSize != lastViewportSize)
            {
                lastViewportSize = viewportSize;
                if (backdrop != null && backdrop.sprite != null)
                    RooftopScreenLayout.CoverArtwork(backdrop.rectTransform, backdrop.sprite.rect.size, viewportSize);
            }

            if (safeArea != lastSafeArea)
            {
                frame.anchorMin = safeArea.min;
                frame.anchorMax = safeArea.max;
            }

            Vector2 size = frame.rect.size;
            if (size == lastSize && safeArea == lastSafeArea) return;

            lastSize = size;
            lastSafeArea = safeArea;
            header.localScale = Vector3.one * (RooftopControlLayout.Scale(size) / HeaderReferenceScale);
            if (previewMeter != null && sourceMeter != null)
            {
                float artworkScale = RooftopControlLayout.FitArtwork(size);
                previewMeter.anchoredPosition = sourceMeter.anchoredPosition * artworkScale;
                previewMeter.localScale = Vector3.one * RooftopControlLayout.MeterScale(size);
            }
            RefreshHandles();
        }

        private void RefreshHandles()
        {
            if (lastSize.x <= 0f || lastSize.y <= 0f) return;

            layout.Resolve(lastSize);
            foreach (RooftopHoldButton control in source)
                layout.Apply(handles[(int)control.Action], control.Action, lastSize);
            UpdateSizeControls();
        }

        private void CreateSizeControls()
        {
            Text template = reset.GetComponentInChildren<Text>(true);
            sizeLabel = Instantiate(template, header, false);
            sizeLabel.name = "Button size label";
            sizeLabel.raycastTarget = false;
            sizeLabel.alignment = TextAnchor.MiddleCenter;
            PlaceSizeControl(sizeLabel.rectTransform, 120f, 244f);

            smaller = CreateSizeButton("-", 28f, -0.05f);
            larger = CreateSizeButton("+", 376f, 0.05f);
        }

        private Button CreateSizeButton(string symbol, float x, float delta)
        {
            Button button = Instantiate(cancel, header, false);
            button.name = $"Button size {symbol}";
            button.onClick = new Button.ButtonClickedEvent();
            button.GetComponentInChildren<Text>(true).text = symbol;
            PlaceSizeControl((RectTransform)button.transform, x, 80f);
            button.onClick.AddListener(() =>
            {
                if (lastSize.x <= 0f || lastSize.y <= 0f) return;

                layout.Resize(selectedAction, delta, lastSize);
                RefreshHandles();
            });
            return button;
        }

        private static void PlaceSizeControl(RectTransform rect, float x, float width)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -133f);
            rect.sizeDelta = new Vector2(width, 64f);
        }

        private void SelectAction(RooftopSkater.Control action)
        {
            selectedAction = action;
            for (int i = 0; i < selectionOutlines.Length; i++)
                selectionOutlines[i].enabled = i == (int)action;
            UpdateSizeControls();
        }

        private void UpdateSizeControls()
        {
            float size = layout.SizeOf(selectedAction);
            string action = selectedAction switch
            {
                RooftopSkater.Control.Left => "刹车",
                RooftopSkater.Control.Right => "加速",
                _ => "跳跃"
            };
            sizeLabel.text = $"{action}  {Mathf.RoundToInt(size * 100f)}%";
            smaller.interactable = size > RooftopControlLayout.MinSize;
            larger.interactable = size < RooftopControlLayout.MaxSize;
        }

        private void AddDrag(RectTransform handle, Image artwork, RooftopSkater.Control action)
        {
            Color idle = artwork.color;
            var events = handle.gameObject.AddComponent<EventTrigger>();
            Vector2 grabOffset = Vector2.zero;
            int? pointer = null;

            AddEvent(events, EventTriggerType.PointerDown, data =>
            {
                if (data.button == PointerEventData.InputButton.Left) SelectAction(action);
            });
            AddEvent(events, EventTriggerType.BeginDrag, data =>
            {
                if (pointer.HasValue || data.button != PointerEventData.InputButton.Left || !LocalPoint(data, out Vector2 point)) return;

                pointer = data.pointerId;
                grabOffset = (Vector2)frame.InverseTransformPoint(handle.position) - point;
                artwork.color = RooftopHoldButton.PressedTint(idle);
            });
            AddEvent(events, EventTriggerType.Drag, data =>
            {
                if (pointer != data.pointerId || !LocalPoint(data, out Vector2 point) || lastSize.x <= 0f || lastSize.y <= 0f) return;

                Vector2 nearCorner = point + grabOffset - frame.rect.min;
                var normalized = new Vector2(nearCorner.x / lastSize.x, nearCorner.y / lastSize.y);
                if (layout.Move(action, normalized, lastSize))
                    layout.Apply(handle, action, lastSize);
            });
            AddEvent(events, EventTriggerType.EndDrag, data =>
            {
                if (pointer != data.pointerId) return;

                pointer = null;
                artwork.color = idle;
            });

            // Each newly opened editor starts without an in-progress gesture.
            void ClearDrag()
            {
                pointer = null;
                artwork.color = idle;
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
