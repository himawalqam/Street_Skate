using System;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using TapTapMiniGame;
#endif

namespace StreetSkate
{
    /// <summary>
    /// TapTap 小游戏激励视频统一入口（检查点复活）。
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
                if (useTestAdUnitInDebug && Debug.isDebugBuild && !string.IsNullOrWhiteSpace(testAdUnitId))
                    return testAdUnitId.Trim();
                return string.IsNullOrWhiteSpace(adUnitId) ? string.Empty : adUnitId.Trim();
            }
        }

        /// <summary>最近一次失败原因（含阶段），供 UI / 调试面板读取。</summary>
        public string LastError { get; private set; } = string.Empty;

        /// <summary>宿主是否提供 createRewardedVideoAd 能力。</summary>
        public bool HostAdApiAvailable { get; private set; }

        /// <summary>最近一次广告流程阶段，便于真机日志定位。</summary>
        public string LastStage { get; private set; } = "Idle";

#if UNITY_WEBGL && !UNITY_EDITOR
        private TapRewardedVideoAd ad;
        private Request activeRequest;
        private bool adLoaded;
#endif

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
            if (preloadOnStart) Preload();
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
            Log("Show", "收到检查点广告请求");
            try
            {
                if (ad == null && !CreateAd())
                {
                    Fail(request, HostAdApiAvailable
                        ? "宿主未返回有效的广告实例（广告位未生效 / 未开启 / 未填充）。"
                        : "当前宿主不支持 tap.createRewardedVideoAd：请在 TapTap App 内扫码打开测试包，勿用浏览器或普通 WebGL 包。");
                    return;
                }

                var requestedAd = ad;
                request.ErrorHandler = error => FailSdk(request, request.ShowRequested ? "展示" : "加载", error);
                request.CloseHandler = result => OnAdClosed(request, result);
                requestedAd.OnClose(request.CloseHandler);
                // 宿主主动发出的错误事件可能早于 Load 或 Show 的失败回调。
                requestedAd.OnError(request.ErrorHandler);
                if (activeRequest != request) return;

                if (adLoaded)
                {
                    Log("Load", "复用启动时预加载的广告素材");
                    ShowLoadedAd(request);
                }
                else
                {
                    requestedAd.Load(_ =>
                    {
                        if (activeRequest != request) return;
                        adLoaded = true;
                        Log("Load", "素材加载成功");
                        ShowLoadedAd(request);
                    }, error => FailSdk(request, "加载", error));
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
            Log("Fail", message);
            onFailure?.Invoke(message);
        }

        private void Log(string stage, string message)
        {
            LastStage = stage;
            Debug.Log($"[TapTap][Ad] stage={stage} unit={ActiveAdUnitId} platform={Application.platform} {message}", this);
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
        private void Preload()
        {
            try
            {
                if (ad == null && !CreateAd())
                {
                    Log("Preload", "宿主不支持或广告位无效，跳过预热（点击时仍会重试）");
                    return;
                }

                ad.Load(_ =>
                {
                    adLoaded = true;
                    Log("Preload", "素材预加载成功");
                }, error => Log("Preload", $"素材预加载失败（点击时重试）：{FormatError(error)}"));
            }
            catch (Exception exception)
            {
                Log("Preload", $"预加载异常（点击时重试）：{exception.Message}");
            }
        }

        private bool CreateAd()
        {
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
            if (!supported) return false;

            string unit = ActiveAdUnitId;
            if (string.IsNullOrWhiteSpace(unit))
            {
                Log("Create", "广告位 ID 为空，跳过创建");
                return false;
            }

            var createdAd = Tap.CreateRewardedVideoAd(new TapCreateRewardedVideoAdParam
            {
                adUnitId = unit,
                multiton = false
            });
            if (createdAd == null || string.IsNullOrEmpty(createdAd.instanceId))
            {
                Log("Create", "宿主返回空实例（instanceId 为空），广告位可能未生效");
                return false;
            }

            ad = createdAd;
            adLoaded = false;
            Log("Create", $"实例创建成功 instanceId={createdAd.instanceId}");
            return true;
        }

        private static string FormatError(TapADErrorResponse error)
        {
            if (error == null) return "宿主未返回错误说明";
            string code = error.errCode != 0 ? $"({error.errCode}) " : string.Empty;
            return code + (string.IsNullOrEmpty(error.errMsg) ? "宿主未返回错误说明" : error.errMsg);
        }

        private void FailSdk(Request request, string phase, TapADErrorResponse error)
        {
            Fail(request, $"激励视频{phase}失败：{FormatError(error)}");
        }

        private void Update()
        {
            var request = activeRequest;
            if (request == null || request.ShowConfirmed || Time.realtimeSinceStartup < request.Deadline) return;

            Fail(request, request.ShowRequested ? "激励视频展示超时（宿主未回调 onClose）。" : "激励视频加载超时（无填充或宿主未回调）。");
        }

        private void OnDisable() => ReleaseAd();

        private void ShowLoadedAd(Request request)
        {
            if (activeRequest != request || request.ShowRequested) return;

            request.ShowRequested = true;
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
                    request.ShowConfirmed = true;
                    Log("Show", "宿主确认展示");
                }, error => Fail(request, $"激励视频展示失败：{FormatError(error)}"));
            }
            catch (Exception exception)
            {
                Fail(request, $"展示激励视频异常：{exception.Message}");
            }
        }

        private void OnAdClosed(Request request, TapRewardedVideoAdOnCloseResponse result)
        {
            if (activeRequest != request || !request.ShowRequested) return;

            // 先结束请求，避免重复的关闭回调重复发奖。
            activeRequest = null;
            adLoaded = false;
            var closedAd = ad;
            if (closedAd != null) DetachHandlers(closedAd, request);

            bool completed = result != null && result.isEnded;
            Log("Close", $"isEnded={completed}（仅完整观看才发奖）");
            if (completed) request.OnReward?.Invoke();
            request.OnClosed?.Invoke(completed);
        }

        private void Fail(Request request, string message)
        {
            if (activeRequest != request) return;

            string text = $"[推广位 {ActiveAdUnitId}] {message}";
            LastError = text;
            Log("Fail", text);

            // 先使旧回调失效，再释放失败的实例，让下一次点击重新创建广告。
            ReleaseAd();
            request.OnFailure?.Invoke(text);
        }

        private void ReleaseAd()
        {
            var releasedRequest = activeRequest;
            activeRequest = null;
            adLoaded = false;
            var releasedAd = ad;
            ad = null;
            if (releasedAd == null) return;

            try
            {
                if (releasedRequest != null) DetachHandlers(releasedAd, releasedRequest);
                releasedAd.Destroy();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[TapTap][Ad] stage=Release 释放激励视频实例失败：{exception.Message}", this);
            }
        }

        private static void DetachHandlers(TapRewardedVideoAd instance, Request request)
        {
            if (request.ErrorHandler != null) instance.OffError(request.ErrorHandler);
            if (request.CloseHandler != null) instance.OffClose(request.CloseHandler);
        }

        private sealed class Request
        {
            public readonly Action OnReward;
            public readonly Action<string> OnFailure;
            public readonly Action<bool> OnClosed;
            public Action<TapADErrorResponse> ErrorHandler;
            public Action<TapRewardedVideoAdOnCloseResponse> CloseHandler;
            public readonly float Deadline;
            public bool ShowRequested;
            public bool ShowConfirmed;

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
