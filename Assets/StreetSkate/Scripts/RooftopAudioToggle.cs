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
    /// 视觉状态：选中项使用黄色高亮 Sprite，未选中项使用深蓝 Sprite；
    /// 关闭时整组按钮（外框与标题）额外降亮，以便一眼分辨当前状态。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class RooftopAudioToggle : MonoBehaviour
    {
        [SerializeField] private RooftopAudioChannel channel = RooftopAudioChannel.Music;
        [SerializeField] private Button button;
        [SerializeField] private Image frame;
        [SerializeField] private Image header;
        [SerializeField] private Image onBadge;
        [SerializeField] private Image offBadge;
        [SerializeField] private Sprite onActive;
        [SerializeField] private Sprite onIdle;
        [SerializeField] private Sprite offActive;
        [SerializeField] private Sprite offIdle;

        private static readonly Color EnabledTint = Color.white;
        private static readonly Color DisabledTint = new Color(0.62f, 0.68f, 0.74f, 1f);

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
            if (onBadge != null) onBadge.sprite = on ? onActive : onIdle;
            if (offBadge != null) offBadge.sprite = on ? offIdle : offActive;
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
