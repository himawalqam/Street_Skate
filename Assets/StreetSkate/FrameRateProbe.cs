using UnityEngine;
using UnityEngine.Rendering;

public sealed class FrameRateProbe : MonoBehaviour
{
    private static FrameRateProbe instance;
#if UNITY_WEBGL && !UNITY_EDITOR
    private const int MiniGameFrameRate = 60;
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureStarted()
    {
        if (instance == null) new GameObject(nameof(FrameRateProbe)).AddComponent<FrameRateProbe>();
    }

    private void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if (instance != this) return;

        ApplyFrameRate();
#if UNITY_WEBGL && !UNITY_EDITOR
        TapTapMiniGame.Tap.OnShow(ReapplyMiniGameFrameRate);
#endif
    }

    private void OnDestroy()
    {
        if (instance != this) return;

#if UNITY_WEBGL && !UNITY_EDITOR
        TapTapMiniGame.Tap.OffShow(ReapplyMiniGameFrameRate);
#endif
        instance = null;
    }

    private static void ApplyFrameRate()
    {
        OnDemandRendering.renderFrameInterval = 1;
        QualitySettings.vSyncCount = 0;

#if UNITY_WEBGL && !UNITY_EDITOR
        // Unity uses the host's animation callbacks, whose cadence is set by TapTap.
        Application.targetFrameRate = -1;
        TapTapMiniGame.Tap.SetPreferredFramesPerSecond(MiniGameFrameRate);
        Debug.Log("[StreetSkate][FPS] TapTap render request: 60 FPS (every Unity frame).");
#elif (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        int refreshRate = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
        Application.targetFrameRate = refreshRate > 0 ? refreshRate : 60;
#else
        Application.targetFrameRate = 120;
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    private static void ReapplyMiniGameFrameRate(TapTapMiniGame.OnShowListenerResult result) => ApplyFrameRate();
#endif
}
