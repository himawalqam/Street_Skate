using UnityEngine;

namespace StreetSkate
{
    [DisallowMultipleComponent]
    public sealed class RooftopAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip daytimeMusic;
        [SerializeField] private AudioClip eveningMusic;
        [SerializeField] private AudioClip wheelsLoop;
        [SerializeField] private AudioClip grindLoop;
        [SerializeField] private AudioClip ollie;
        [SerializeField] private AudioClip landing;
        [SerializeField] private AudioClip crash;
        [SerializeField] private AudioClip menuClick;
        [SerializeField] private AudioClip clear;

        private static AudioSource musicSource;
        private static RooftopAudio active;
        private AudioSource effects;
        private AudioSource wheels;
        private AudioSource grind;
        private AudioClip music;

        private const string MusicPrefKey = "StreetSkate.Settings.Music";
        private const string EffectsPrefKey = "StreetSkate.Settings.Effects";

        /// <summary>背景音乐开关，跨场景、跨会话保存（默认开启）。</summary>
        public static bool MusicEnabled => PlayerPrefs.GetInt(MusicPrefKey, 1) != 0;

        /// <summary>音效开关，跨场景、跨会话保存（默认开启）。</summary>
        public static bool EffectsEnabled => PlayerPrefs.GetInt(EffectsPrefKey, 1) != 0;

        public static void SetMusicEnabled(bool enabled)
        {
            PlayerPrefs.SetInt(MusicPrefKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMusicState();
            if (enabled) active?.StartMusic();
        }

        public static void SetEffectsEnabled(bool enabled)
        {
            PlayerPrefs.SetInt(EffectsPrefKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            active?.ApplyEffectsState();
        }

        internal void Bind(int stageIndex)
        {
            active = this;
            effects = CreateSource(gameObject);
            wheels = CreateSource(gameObject, wheelsLoop);
            grind = CreateSource(gameObject, grindLoop);
            wheels.volume = 0f;
            grind.volume = 0f;
            music = stageIndex < 12 ? daytimeMusic : eveningMusic;
            ApplyEffectsState();
            ApplyMusicState();
            if (Application.platform != RuntimePlatform.WebGLPlayer || musicSource != null) StartMusic();
        }

        private void OnDestroy()
        {
            if (active == this) active = null;
        }

        private static void ApplyMusicState()
        {
            if (musicSource == null) return;

            bool on = MusicEnabled;
            musicSource.mute = !on;
            if (on && musicSource.clip != null && !musicSource.isPlaying) musicSource.Play();
        }

        private void ApplyEffectsState()
        {
            bool on = EffectsEnabled;
            SetMuted(effects, !on);
            SetMuted(wheels, !on);
            SetMuted(grind, !on);
        }

        private static void SetMuted(AudioSource source, bool muted)
        {
            if (source != null) source.mute = muted;
        }

        internal void StartMusic()
        {
            if (music == null || !MusicEnabled) return;

            if (musicSource == null)
            {
                var player = new GameObject("Street Skate Music");
                DontDestroyOnLoad(player);
                musicSource = CreateSource(player, music);
                musicSource.volume = 0.30f;
            }

            if (musicSource.clip != music) musicSource.clip = music;
            ApplyMusicState();
        }

        internal void UpdateBoard(bool onDeck, bool onRail, float speed)
        {
            float pace = Mathf.InverseLerp(0.65f, RooftopSkater.TopSpeed, speed);
            SetLoop(wheels, onDeck ? 0.26f * pace : 0f, Mathf.Lerp(0.86f, 1.23f, pace));
            SetLoop(grind, onRail ? Mathf.Lerp(0.13f, 0.30f, pace) : 0f, Mathf.Lerp(0.9f, 1.14f, pace));
        }

        internal void PlayOllie() => Play(ollie, 0.48f);
        internal void PlayLanding(float speed) => Play(landing, Mathf.Lerp(0.23f, 0.62f, Mathf.InverseLerp(2f, 15f, speed)));
        internal void PlayCrash() => Play(crash, 0.68f);
        internal void PlayMenuClick() => Play(menuClick, 0.32f);
        internal void PlayClear() => Play(clear, 0.66f);

        private void Play(AudioClip clip, float volume)
        {
            if (clip != null && EffectsEnabled && effects != null) effects.PlayOneShot(clip, volume);
        }

        private static AudioSource CreateSource(GameObject owner, AudioClip loop = null)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.clip = loop;
            source.loop = loop != null;
            return source;
        }

        private static void SetLoop(AudioSource source, float volume, float pitch)
        {
            if (source.clip == null) return;

            source.volume = Mathf.MoveTowards(source.volume, volume, Time.unscaledDeltaTime * 2.6f);
            source.pitch = pitch;
            if (volume > 0f && !source.isPlaying) source.Play();
            if (volume <= 0f && source.volume <= 0f && source.isPlaying) source.Stop();
        }
    }
}
