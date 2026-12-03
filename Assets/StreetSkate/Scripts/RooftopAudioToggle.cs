using UnityEngine;
using UnityEngine.UI;

namespace StreetSkate
{
    /// <summary>按钮所控制的音频通道。</summary>
    public enum RooftopAudioChannel
    {
        Music = 0,
        Effects = 1
    }

    /// <summary>
    /// 屋顶地图右侧的音频开关按钮。
    /// 使用一个整组 Button 承载「图标 + 名称 + 开/关状态」，点击即在开与关之间切换。
    /// 视觉状态：选中项使用黄色底板，未选中项使用深蓝底板。
    /// 关闭时整组按钮（外框与标题）额外降亮，以便一眼分辨当前状态。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class RooftopAudioToggle : MonoBehaviour
    {
        [SerializeField] private RooftopAudioChannel channel = RooftopAudioChannel.Music;
        [SerializeField] private Button button;
        [SerializeField] private Image frame;
        [SerializeField] private Graphic header;
        [SerializeField] private Image onBadge;
        [SerializeField] private Image offBadge;

        private static readonly Color EnabledTint = Color.white;
        private static readonly Color DisabledTint = new Color(0.62f, 0.68f, 0.74f, 1f);
        [SerializeField] private Text onText;
        [SerializeField] private Text offText;

        private bool IsOn => channel == RooftopAudioChannel.Music
            ? RooftopAudio.MusicEnabled
            : RooftopAudio.EffectsEnabled;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(Toggle);
            Refresh();
        }

        private void OnEnable() => Refresh();

#if UNITY_EDITOR
        internal void ApplyComicSkin(Font font)
        {
            RooftopComicUi.Plate(frame, new Color32(49, 71, 93, 255));
            RooftopComicUi.Plate(onBadge, RooftopComicUi.Gold);
            RooftopComicUi.Plate(offBadge, RooftopComicUi.Ink);
            onText = AddLabel(onBadge, font, "Audio 开", "开", 18);
            offText = AddLabel(offBadge, font, "Audio 关", "关", 18);
            if (header is Image previous)
            {
                previous.sprite = null;
                previous.enabled = false;
                header = AddLabel(previous, font, "Audio channel title", channel == RooftopAudioChannel.Music ? "背景音乐" : "音效", 22);
            }
            Refresh();
        }

        private static Text AddLabel(Graphic parent, Font font, string name, string value, int size)
        {
            if (parent == null) return null;

            Text label = parent.transform.Find(name)?.GetComponent<Text>();
            if (label == null)
            {
                label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                label.transform.SetParent(parent.transform, false);
            }
            label.text = value;
            label.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            RooftopScreenLayout.Stretch(label.rectTransform);
            return label;
        }
#endif

        /// <summary>点击整组按钮：切换当前通道的开关并立刻刷新视觉与声音。</summary>
        public void Toggle() => SetState(!IsOn);

        /// <summary>点击「开 / 关」状态图：直接设定目标状态。</summary>
        public void SetState(bool on)
        {
            if (channel == RooftopAudioChannel.Music) RooftopAudio.SetMusicEnabled(on);
            else RooftopAudio.SetEffectsEnabled(on);

            Refresh();
        }

        private void Refresh()
        {
            bool on = IsOn;

            // 黄色 = 当前生效的状态，深蓝 = 未生效的状态。
            if (onBadge != null) onBadge.color = on ? RooftopComicUi.Gold : RooftopComicUi.Ink;
            if (offBadge != null) offBadge.color = on ? RooftopComicUi.Ink : RooftopComicUi.Gold;
            if (onText != null) onText.color = on ? RooftopComicUi.Ink : RooftopComicUi.Paper;
            if (offText != null) offText.color = on ? RooftopComicUi.Paper : RooftopComicUi.Ink;
            if (header != null) header.color = on ? EnabledTint : DisabledTint;

            if (button != null)
            {
                ColorBlock colors = button.colors;
                colors.normalColor = on ? EnabledTint : DisabledTint;
                colors.selectedColor = colors.normalColor;
                button.colors = colors;
            }

            if (frame != null) frame.SetAllDirty();
        }
    }
}
