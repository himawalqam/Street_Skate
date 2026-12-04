
using System;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using TapTapMiniGame;
#endif

namespace StreetSkate
{
    /// <summary>
    /// TapTap 小游戏激励视频统一入口。
    ///
    /// 运行环境说明（TapTap 官方小游戏广告文档）：
    /// - 真实广告只在 TapTap App 内的小游戏宿主里可用；浏览器 / 普通 WebGL 包 /
    ///   微信开发者工具模拟器不注入 tap(tj).createRewardedVideoAd，必然失败。
    /// - 开发包 / 扫码测试包可以测广告，但广告位必须处于「测试中 / 已开启」并配置测试工具；
    ///   正式广告位需要提交审核通过后才能正常填充。
    /// - 因此这里把广告位做成可配置（正式位 / 测试位），并对每个阶段输出可检索的诊断日志，
    ///   方便在真机 vConsole / Chrome DevTools 里区分「宿主不支持」「广告位未生效」「无填充」。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RewardedVideoManager : MonoBehaviour
    {
        public static RewardedVideoManager Instance { get; private set; }

        [Header("TapTap 小游戏 · 激励视频广告位")]
        [Tooltip("正式广告位 ID。需在 Dirichlet 广告平台创建、提审并通过后才能正常填充。")]
        [SerializeField] private string adUnitId = "1078553";

        [Tooltip("测试广告位 ID（后台「测试中」的广告位）。留空表示与正式广告位相同。")]
        [SerializeField] private string testAdUnitId = "";

        [Tooltip("Development Build / 测试包自动优先使用测试广告位。")]
        [SerializeField] private bool useTestAdUnitInDebug = true;

        [Tooltip("启动即创建并预加载广告实例，TapTap 官方建议「及早初始化」以提升填充成功率。")]
        [SerializeField] private bool preloadOnStart = true;

        [SerializeField, Min(5f)] private float requestTimeoutSeconds = 30f;

        /// <summary>运行时临时覆盖广告位，便于扫码真机排查时切换测试位（不写回资源）。</summary>
        public static string AdUnitIdOverride { get; set; }

        /// <summary>当前实际使用的广告位 ID。</summary>
        public string ActiveAdUnitId
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(AdUnitIdOverride)) return AdUnitIdOverride.Trim();
                if (useTestAdUnitInDebug && IsTestEnvironment && !string.IsNullOrWhiteSpace(testAdUnitId))
                    return testAdUnitId.Trim();
                return string.IsNullOrWhiteSpace(adUnitId) ? string.Empty : adUnitId.Trim();
            }
        }

        /// <summary>最近一次失败原因（含阶段），供 UI / 调试面板读取。</summary>
        public string LastError { get; private set; } = string.Empty;
        public int LastErrorCode { get; private set; }

        /// <summary>宿主是否提供 createRewardedVideoAd 能力。</summary>
        public bool HostAdApiAvailable { get; private set; }

        /// <summary>最近一次广告流程阶段，便于真机日志定位。</summary>
        public string LastStage { get; private set; } = "Idle";

#if UNITY_WEBGL && !UNITY_EDITOR
        private const int DiagnosticLogCapacity = 24;
        private readonly Queue<string> diagnosticLog = new Queue<string>(DiagnosticLogCapacity);
        private TapRewardedVideoAd ad;
        private Request activeRequest;
        private bool adLoaded;
        private bool initialLoadPending;
        private string createdAdUnitId;
        private string hostEnvironment;
#endif

        private bool IsTestEnvironment
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                if (!string.IsNullOrEmpty(hostEnvironment)) return hostEnvironment == "develop" || hostEnvironment == "trial";
#endif
                return Debug.isDebugBuild;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            Log("Awake", "广告管理器就绪");
        }

        private void Start()
        {
            Log("Start", $"正式位={adUnitId} 测试位={testAdUnitId} 当前位={ActiveAdUnitId} " +
                         $"预加载={preloadOnStart} 超时={requestTimeoutSeconds:0}s");
#if UNITY_WEBGL && !UNITY_EDITOR
            if (preloadOnStart) StartCoroutine(PreloadAfterHomeRender());
#endif
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Show(Action onReward, Action<string> onFailure, Action<bool> onClosed = null)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!isActiveAndEnabled || activeRequest != null)
            {
                FailNow("激励视频当前无法请求（已有进行中的请求或组件未启用）。", onFailure);
                return;
            }

            var request = new Request(onReward, onFailure, onClosed, requestTimeoutSeconds);
            activeRequest = request;
            Log("Show", "收到激励视频请求");
            try
            {
                if (ad != null && createdAdUnitId != ActiveAdUnitId) DestroyAd();
                if (ad == null && !CreateAd())
                {
                    Fail(request, LastError);
                    return;
                }

                request.CloseHandler = result => OnAdClosed(request, result);
                ad.OnClose(request.CloseHandler);

                if (adLoaded)
                {
                    Log("Load", "复用启动时预加载的广告素材");
                    ShowLoadedAd(request);
                }
                else if (initialLoadPending)
                {
                    request.AwaitingInitialLoad = true;
                    Log("Load", "等待宿主正在进行的首次自动加载");
                }
                else
                {
                    LoadForRequest(request);
                }
            }
            catch (Exception exception)
            {
                Fail(request, $"创建或加载激励视频异常：{exception.Message}");
            }
#elif UNITY_EDITOR
            Debug.Log("[TapTap][Ad] stage=EditorPreview Editor 环境只提供模拟弹窗，不会请求真实广告。", this);
            ShowEditorPreview(onReward, onFailure, onClosed);
#else
            const string message = "当前不是 TapTap 小游戏宿主；请在 TapTap App 内扫码打开测试包验证激励视频。";
            FailNow(message, onFailure);
#endif
        }

        private void FailNow(string message, Action<string> onFailure)
        {
            LastError = message;
            LastErrorCode = 0;
            Log("Fail", message);
            onFailure?.Invoke(message);
        }

        private void Log(string stage, string message)
        {
            LastStage = stage;
            string unit = ActiveAdUnitId;
#if UNITY_WEBGL && !UNITY_EDITOR
            unit = createdAdUnitId ?? unit;
#endif
            string entry = $"[TapTap][Ad] stage={stage} unit={unit} platform={Application.platform} {message}";
            Debug.Log(entry, this);
#if UNITY_WEBGL && !UNITY_EDITOR
            if (diagnosticLog.Count == DiagnosticLogCapacity) diagnosticLog.Dequeue();
            diagnosticLog.Enqueue($"{Time.realtimeSinceStartup:0.000}s {entry}");
#endif
        }

#if UNITY_EDITOR
        internal static void ShowEditorPreview(Action onReward, Action<string> onFailure, Action<bool> onClosed)
        {
            int choice = UnityEditor.EditorUtility.DisplayDialogComplex(
                "模拟激励视频",
                "请选择本次广告结果，验证游戏收到回调后的行为。\n真实广告只能在 TapTap App 内的测试包 / 正式包验证。",
                "完整观看", "提前关闭", "加载失败");

            ApplyEditorPreviewChoice(choice, onReward, onFailure, onClosed);
        }

        private static void ApplyEditorPreviewChoice(int choice, Action onReward, Action<string> onFailure, Action<bool> onClosed)
        {
            if (choice == 2)
            {
                onFailure?.Invoke("模拟广告加载失败。");
                return;
            }

            // 回调顺序与 TapTap 激励视频一致，先发奖，再通知关闭。
            bool completed = choice == 0;
            if (completed) onReward?.Invoke();
            onClosed?.Invoke(completed);
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        private IEnumerator PreloadAfterHomeRender()
        {
            yield return null;
            // Give the home screen its first rendered frames before calling the host SDK.
            yield return new WaitForSecondsRealtime(0.5f);
            if (isActiveAndEnabled) Preload();
        }

        private void Preload()
        {
            if (ad != null) return;

            try
            {
                if (CreateAd())
                {
                    Log("Preload", "等待宿主自动加载素材");
                }
                else
                {
                    Log("Preload", LastError);
                }
            }
            catch (Exception exception)
            {
                DestroyAd();
                Log("Preload", $"预加载异常（点击时重试）：{exception.Message}");
            }
        }

        private bool CreateAd()
        {
            ReadHostEnvironment();

            bool supported;
            try
            {
                supported = Tap.CanIUse("createRewardedVideoAd");
            }
            catch (Exception exception)
            {
                supported = false;
                Log("CanIUse", $"宿主能力探测异常（多半是未注入 tj/tap）：{exception.Message}");
            }

            HostAdApiAvailable = supported;
            Log("CanIUse", $"createRewardedVideoAd={supported}");
            if (!supported)
            {
                LastError = "当前宿主不支持激励视频广告，请在 TapTap App 内打开小游戏。";
                return false;
            }

            string unit = ActiveAdUnitId;
            Log("Host", $"envVersion={hostEnvironment ?? "unknown"} 测试位已配置={!string.IsNullOrWhiteSpace(testAdUnitId)}");
            if (string.IsNullOrWhiteSpace(unit))
            {
                LastError = "广告位 ID 为空。";
                return false;
            }

            var createdAd = Tap.CreateRewardedVideoAd(new TapCreateRewardedVideoAdParam
            {
                adUnitId = unit,
                multiton = false
            });
            if (createdAd == null || string.IsNullOrEmpty(createdAd.instanceId))
            {
                LastError = "宿主未返回有效广告实例（instanceId 为空）。";
                return false;
            }

            ad = createdAd;
            createdAdUnitId = unit;
            adLoaded = false;
            initialLoadPending = true;
            createdAd.OnLoad(OnAdLoaded);
            createdAd.OnError(OnAdError);
            Log("Create", $"实例创建成功 instanceId={createdAd.instanceId}");
            return true;
        }

        private void ReadHostEnvironment()
        {
            if (!string.IsNullOrEmpty(hostEnvironment)) return;

            try
            {
                if (Tap.CanIUse("getAccountInfoSync"))
                {
                    hostEnvironment = Tap.GetAccountInfoSync()?.miniProgram?.envVersion;
                }
            }
            catch (Exception exception)
            {
                Log("Host", $"读取小游戏版本类型失败：{exception.Message}");
            }
        }

        private void OnAdLoaded(TapADLoadResponse _)
        {
            initialLoadPending = false;
            adLoaded = true;
            Log("OnLoad", "宿主素材已就绪");

            var request = activeRequest;
            if (request?.AwaitingInitialLoad == true)
            {
                request.AwaitingInitialLoad = false;
                ShowLoadedAd(request);
            }
        }

        private void OnAdError(TapADErrorResponse error)
        {
            initialLoadPending = false;
            adLoaded = false;
            LogSdkError("OnError", error?.errCode ?? 0, error?.errMsg);

            var request = activeRequest;
            if (request == null) return;

            request.EventError = error;
            if (request.AwaitingInitialLoad) FailSdk(request, "首次自动加载");
        }

        private static string FormatError(int errorCode, string errorMessage)
        {
            string code = errorCode != 0 ? $"({errorCode}) " : string.Empty;
            return code + (string.IsNullOrEmpty(errorMessage) ? "宿主未返回错误说明" : errorMessage);
        }

        private void FailSdk(Request request, string phase, int errorCode = 0, string errorMessage = null)
        {
            if (errorCode == 0) errorCode = request.EventError?.errCode ?? 0;
            if (string.IsNullOrEmpty(errorMessage)) errorMessage = request.EventError?.errMsg;
            Fail(request, $"激励视频{phase}失败：{FormatError(errorCode, errorMessage)}", errorCode);
        }

        private void LogSdkError(string stage, int errorCode, string errorMessage)
        {
            Log(stage, $"errCode={errorCode} errMsg={errorMessage ?? "(空)"}");
        }

        private void LoadForRequest(Request request)
        {
            request.EventError = null;
            request.Deadline = Time.realtimeSinceStartup + requestTimeoutSeconds;
            try
            {
                Log("Load", "调用 Load()");
                ad.Load(_ =>
                {
                    if (activeRequest != request) return;
                    Log("Load", "素材加载成功");
                    ShowLoadedAd(request);
                }, error =>
                {
                    if (activeRequest != request) return;

                    LogSdkError("LoadFail", error?.errCode ?? 0, error?.errMsg);
                    FailSdk(request, "加载", error?.errCode ?? 0, error?.errMsg);
                });
            }
            catch (Exception exception)
            {
                FailSdk(request, "加载", errorMessage: exception.Message);
            }
        }

        private void Update()
        {
            var request = activeRequest;
            if (request == null || request.ShowConfirmed || Time.realtimeSinceStartup < request.Deadline) return;

            string phase = request.ShowRequested ? "展示" : "加载";
            if (request.EventError == null) Fail(request, $"激励视频{phase}超时（宿主未回调）。");
            else FailSdk(request, phase);
        }

        private void OnDisable() => ReleaseAd();

        private void ShowLoadedAd(Request request)
        {
            if (activeRequest != request || request.ShowRequested) return;

            request.ShowRequested = true;
            request.EventError = null;
            adLoaded = false;
            request.Deadline = Time.realtimeSinceStartup + requestTimeoutSeconds;
            try
            {
                var target = ad;
                if (target == null)
                {
                    Fail(request, "广告实例已释放，无法展示。");
                    return;
                }

                Log("Show", "素材就绪，调用 Show()");
                target.Show(_ =>
                {
                    if (activeRequest != request) return;
                    request.ShowConfirmed = true;
                    Log("Show", "宿主确认展示");
                }, error => OnAdShowFailed(request, error));
            }
            catch (Exception exception)
            {
                Fail(request, $"展示激励视频异常：{exception.Message}");
            }
        }

        private void OnAdShowFailed(Request request, TapTextResponse error)
        {
            if (activeRequest != request) return;

            LogSdkError("ShowFail", error?.errCode ?? 0, error?.errMsg);
            int errorCode = error?.errCode ?? 0;
            if (errorCode == 0) errorCode = request.EventError?.errCode ?? 0;
            if (request.RetriedShow || errorCode != 0)
            {
                FailSdk(request, "展示", errorCode, error?.errMsg);
                return;
            }

            Log("Show", $"首次展示失败，重新加载一次：{FormatError(error?.errCode ?? 0, error?.errMsg)}");
            request.RetriedShow = true;
            request.ShowRequested = false;
            LoadForRequest(request);
        }

        private void OnAdClosed(Request request, TapRewardedVideoAdOnCloseResponse result)
        {
            if (activeRequest != request || !request.ShowRequested) return;

            // 先结束请求，避免重复的关闭回调重复发奖。
            activeRequest = null;
            adLoaded = false;
            var closedAd = ad;
            if (closedAd != null) DetachCloseHandler(closedAd, request);

            bool completed = result != null && result.isEnded;
            Log("Close", $"isEnded={completed}（仅完整观看才发奖）");
            if (completed) request.OnReward?.Invoke();
            request.OnClosed?.Invoke(completed);
        }

        private void Fail(Request request, string message, int errorCode = 0)
        {
            if (activeRequest != request) return;

            string text = $"[推广位 {createdAdUnitId ?? ActiveAdUnitId}] {message}";
            LastError = text;
            LastErrorCode = errorCode;
            Log("Fail", text);

            // 先使旧回调失效，再释放失败的实例，让下一次点击重新创建广告。
            string report = IsTestEnvironment
                ? $"[TapTap][Ad] envVersion={hostEnvironment ?? "unknown"} code={errorCode}\n{string.Join("\n", diagnosticLog)}"
                : null;
            ReleaseAd();
            request.OnFailure?.Invoke(text);
            if (report != null) ShowFailureDiagnostics(text, report);
        }

        private void ShowFailureDiagnostics(string message, string report)
        {
            try
            {
                Tap.ShowModal(new ShowModalOption
                {
                    title = "TapTap 广告诊断",
                    content = message,
                    showCancel = true,
                    cancelText = "关闭",
                    confirmText = "复制日志",
                    success = result =>
                    {
                        if (!result.confirm) return;

                        Tap.SetClipboardData(new SetClipboardDataOption
                        {
                            data = report,
                            fail = error => Debug.LogWarning($"[TapTap][Ad] 复制诊断失败：{error.errMsg}", this)
                        });
                    },
                    fail = error => Debug.LogWarning($"[TapTap][Ad] 诊断弹窗失败：{error.errMsg}", this)
                });
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[TapTap][Ad] 打开诊断弹窗异常：{exception.Message}", this);
            }
        }

        private void ReleaseAd()
        {
            var releasedRequest = activeRequest;
            activeRequest = null;
            if (ad != null && releasedRequest != null) DetachCloseHandler(ad, releasedRequest);
            DestroyAd();
        }

        private void DestroyAd()
        {
            adLoaded = false;
            initialLoadPending = false;
            createdAdUnitId = null;
            var releasedAd = ad;
            ad = null;
            if (releasedAd == null) return;

            try
            {
                try
                {
                    releasedAd.OffLoad(OnAdLoaded);
                    releasedAd.OffError(OnAdError);
                }
                finally
                {
                    releasedAd.Destroy();
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[TapTap][Ad] stage=Release 释放激励视频实例失败：{exception.Message}", this);
            }
        }

        private void DetachCloseHandler(TapRewardedVideoAd instance, Request request)
        {
            if (request.CloseHandler == null) return;

            try
            {
                instance.OffClose(request.CloseHandler);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[TapTap][Ad] stage=Release 移除广告关闭回调失败：{exception.Message}", this);
            }
        }

        private sealed class Request
        {
            public readonly Action OnReward;
            public readonly Action<string> OnFailure;
            public readonly Action<bool> OnClosed;
            public Action<TapRewardedVideoAdOnCloseResponse> CloseHandler;
            public TapADErrorResponse EventError;
            public float Deadline;
            public bool AwaitingInitialLoad;
            public bool ShowRequested;
            public bool ShowConfirmed;
            public bool RetriedShow;

            public Request(Action onReward, Action<string> onFailure, Action<bool> onClosed, float timeoutSeconds)
            {
                OnReward = onReward;
                OnFailure = onFailure;
                OnClosed = onClosed;
                Deadline = Time.realtimeSinceStartup + timeoutSeconds;
            }
        }
#endif
    }
}
