using UnityEngine;
using UnityEngine.Serialization;

namespace StreetSkate
{
    [DisallowMultipleComponent]
    public sealed class RooftopAudio : MonoBehaviour
    {
        [FormerlySerializedAs("daytimeMusic")]
        [SerializeField] private AudioClip backgroundMusic;
        [SerializeField] private AudioClip wheelsLoop;
        [SerializeField] private AudioClip grindLoop;
        [SerializeField] private AudioClip ollie;
        [SerializeField] private AudioClip landing;
        [SerializeField] private AudioClip crash;
        [SerializeField] private AudioClip menuClick;
        [SerializeField] private AudioClip clear;
        [SerializeField] private AudioClip pickup;
        [SerializeField, Range(0f, 1f)] private float highlightVolume = 0.74f;
        [SerializeField] private AudioClip flipThreePraise;
        [SerializeField] private AudioClip flipFourPraise;
        [SerializeField] private AudioClip flipFivePraise;
        [SerializeField] private AudioClip longGapPraise;
        [SerializeField] private AudioClip perfectJumpPraise;

        private static AudioSource musicSource;
        private static RooftopAudio active;
        private AudioSource effects;
        private AudioSource wheels;
        private AudioSource grind;
        private AudioSource voice;
        private AudioSource hazardAlarm;
        private HazardWarning alarmOwner;
        private AudioClip previousPraise;
        private int nextBasicPraise;

        private const string MusicPrefKey = "StreetSkate.Settings.Music";
        private const string EffectsPrefKey = "StreetSkate.Settings.Effects";
        private const float HighlightHandoffFraction = 0.80f;

        internal bool CanAdvanceHighlight
        {
            get
            {
                if (voice == null || !voice.isPlaying) return true;

                AudioClip clip = voice.clip;
                return clip != null && voice.timeSamples >= clip.samples * HighlightHandoffFraction;
            }
        }

        /// <summary>背景音乐开关，跨场景、跨会话保存（默认开启）。</summary>
        public static bool MusicEnabled => RooftopPreferences.GetInt(MusicPrefKey, 1) != 0;

        /// <summary>音效开关，跨场景、跨会话保存（默认开启）。</summary>
        public static bool EffectsEnabled => RooftopPreferences.GetInt(EffectsPrefKey, 1) != 0;

        public static void SetMusicEnabled(bool enabled)
        {
            RooftopPreferences.SetInt(MusicPrefKey, enabled ? 1 : 0);
            RooftopPreferences.Save();
            ApplyMusicState();
            if (enabled) active?.StartMusic();
        }

        public static void SetEffectsEnabled(bool enabled)
        {
            RooftopPreferences.SetInt(EffectsPrefKey, enabled ? 1 : 0);
            RooftopPreferences.Save();
            active?.ApplyEffectsState();
        }

        internal void Bind(bool gameplay = true)
        {
            active = this;
            if (gameplay)
            {
                if (effects == null) effects = CreateSource(gameObject);
                wheels = CreateSource(gameObject, wheelsLoop);
                grind = CreateSource(gameObject, grindLoop);
                voice = CreateSource(gameObject);
                wheels.volume = 0f;
                grind.volume = 0f;
                ApplyEffectsState();
            }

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
            SetMuted(voice, !on);
            SetMuted(hazardAlarm, !on);
            if (!on && alarmOwner != null) StopHazardAlarm(alarmOwner);
            if (!on) StopHighlight();
        }

        private static void SetMuted(AudioSource source, bool muted)
        {
            if (source != null) source.mute = muted;
        }

        internal void StartMusic()
        {
            if (backgroundMusic == null || !MusicEnabled) return;

            if (musicSource == null)
            {
                var player = new GameObject("Street Skate Music");
                DontDestroyOnLoad(player);
                musicSource = CreateSource(player, backgroundMusic);
                musicSource.volume = 0.30f;
            }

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

        internal void PlayPickup() => Play(pickup, 0.66f);

        internal void PlayHazardAlarm(HazardWarning owner, AudioClip clip)
        {
            if (clip == null || !EffectsEnabled || (hazardAlarm != null && hazardAlarm.isPlaying)) return;

            if (hazardAlarm == null) hazardAlarm = CreateSource(gameObject);
            alarmOwner = owner;
            hazardAlarm.clip = clip;
            hazardAlarm.volume = 0.36f;
            hazardAlarm.Play();
        }

        internal void PauseHazardAlarm(HazardWarning owner, bool paused)
        {
            if (alarmOwner != owner || hazardAlarm == null) return;
            if (paused) hazardAlarm.Pause();
            else hazardAlarm.UnPause();
        }

        internal void StopHazardAlarm(HazardWarning owner)
        {
            if (alarmOwner != owner) return;

            alarmOwner = null;
            if (hazardAlarm == null) return;

            hazardAlarm.Stop();
            hazardAlarm.clip = null;
        }

        private AudioClip GetHighlightClip(RooftopHighlight highlight)
        {
            return highlight switch
            {
                RooftopHighlight.FlipOne or RooftopHighlight.FlipTwo => PickBasicFlipPraise(),
                RooftopHighlight.FlipThree => flipThreePraise,
                RooftopHighlight.FlipFour or RooftopHighlight.Loop => flipFourPraise,
                RooftopHighlight.FlipFive => flipFivePraise,
                RooftopHighlight.LongGap => longGapPraise,
                RooftopHighlight.PerfectJump => perfectJumpPraise,
                RooftopHighlight.PickupLetsDoThis => flipThreePraise,
                RooftopHighlight.PickupNotAfraid => longGapPraise,
                _ => null
            };
        }

        private AudioClip PickBasicFlipPraise()
        {
            AudioClip fallback = null;
            const int variantCount = 3;
            for (int variant = 0; variant < variantCount; variant++)
            {
                AudioClip clip = nextBasicPraise switch
                {
                    0 => flipThreePraise,
                    1 => flipFourPraise,
                    _ => flipFivePraise
                };
                nextBasicPraise = (nextBasicPraise + 1) % variantCount;
                if (clip == null) continue;
                if (clip != previousPraise) return clip;
                fallback = clip;
            }
            return fallback;
        }

        internal bool TryPlayHighlight(RooftopHighlight highlight)
        {
            if (voice == null || !voice.isActiveAndEnabled || !EffectsEnabled || highlightVolume <= 0f) return false;

            AudioClip clip = GetHighlightClip(highlight);
            if (clip == null) return false;

            voice.Stop();
            voice.clip = clip;
            previousPraise = clip;
            voice.volume = highlightVolume;
            voice.Play();
            return true;
        }

        internal void StopHighlight()
        {
            if (voice != null) voice.Stop();
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip == null || !EffectsEnabled) return;

            if (effects == null) effects = CreateSource(gameObject);
            effects.PlayOneShot(clip, volume);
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
