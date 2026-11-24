using UnityEngine;

public class FrameRateProbe : MonoBehaviour
{
    public static FrameRateProbe Instance { get; private set; }
    private float timer;
    private int frames;
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

    }
    private void Start()
    {
        QualitySettings.vSyncCount = 0;

#if UNITY_WEBGL && !UNITY_EDITOR
        Application.targetFrameRate = -1;
        TapTapMiniGame.Tap.SetPreferredFramesPerSecond(60);
#else
        Application.targetFrameRate = 120;
#endif

        Debug.Log($"TargetFPS: {Application.targetFrameRate}");
    }

    private void Update()
    {
        timer += Time.unscaledDeltaTime;
        frames++;

        if (timer >= 2f)
        {
            //Debug.Log($"Actual FPS: {frames / timer:F1}");
            frames = 0;
            timer = 0f;
        }
    }
}