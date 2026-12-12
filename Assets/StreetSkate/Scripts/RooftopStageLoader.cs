using System;
using System.Collections;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StreetSkate
{
    internal sealed class RooftopStageLoader : MonoBehaviour
    {
        internal const string SceneName = "ForbiddenMechanicsStage";
        private const double SetupFrameBudget = 0.004;
        private static readonly ProfilerMarker CloneStage = new ProfilerMarker("StreetSkate.Stage.Clone");
        private static readonly ProfilerMarker RestoreFacade = new ProfilerMarker("StreetSkate.Stage.RestoreFacade");
        private static readonly ProfilerMarker ActivateStage = new ProfilerMarker("StreetSkate.Stage.Activate");

        private static RooftopStageLoader active;
        [SerializeField] private RooftopStageDefinition pendingStage;
        private RectTransform progressFill;
        private Text status;
        private int displayedPercent = -1;
        private string displayedMessage;

        internal static bool TryLoad(RooftopCampaign.Level level, Font font, Action onFailure)
        {
            if (active != null || !Application.CanStreamedLevelBeLoaded(SceneName)) return false;

            var root = new GameObject("Stage loading", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(root);
            active = root.AddComponent<RooftopStageLoader>();
            active.CreateView(font);
            active.StartCoroutine(active.Load(level, onFailure));
            return true;
        }

        private IEnumerator Load(RooftopCampaign.Level level, Action onFailure)
        {
            SetProgress(0f, "正在读取关卡");
            yield return null;

            ResourceRequest request = Resources.LoadAsync<RooftopStageDefinition>(RooftopStageDefinition.ResourceFolder + level.SceneName);
            while (!request.isDone)
            {
                SetProgress(request.progress * 0.62f, "正在读取关卡");
                yield return null;
            }

            pendingStage = request.asset as RooftopStageDefinition;
            bool local = pendingStage != null;
            if (!local)
            {
                RooftopStageDistribution settings = RooftopStageDistribution.Load();
                if (settings != null && settings.RemoteEnabled && settings.TryGetBundleDirectory(out Uri directory))
                    yield return LoadRemote(directory, level.SceneName);
            }

            if (pendingStage == null || pendingStage.StageId != level.SceneName ||
                pendingStage.StagePrefab == null || pendingStage.StagePrefab.activeSelf)
            {
                Debug.LogError($"[StreetSkate] Could not load stage {level.SceneName}.");
                RooftopStageBundles.CancelPrefetch();
                if (SceneManager.GetActiveScene().name == RooftopHome.SceneName) RooftopStageBundles.ReleaseShared();
                SetProgress(0f, "关卡加载失败，请重试");
                yield return new WaitForSecondsRealtime(1.5f);
                Finish();
                onFailure?.Invoke();
                yield break;
            }

            if (local)
            {
                RooftopStageBundles.CancelPrefetch();
                RooftopStageBundles.ReleaseShared();
            }

            SetProgress(0.65f, "正在准备场景");
            AsyncOperation operation = SceneManager.LoadSceneAsync(SceneName);
            while (!operation.isDone)
            {
                SetProgress(0.65f + 0.28f * Mathf.Clamp01(operation.progress / 0.9f), "正在准备场景");
                yield return null;
            }

            SetProgress(0.95f, "正在布置赛道");
            yield return null;
            yield return SetupStage(pendingStage.StagePrefab);
            pendingStage = null;
            SetProgress(1f, "赛道已就绪");
            yield return null;
            Finish();
        }

        private IEnumerator LoadRemote(Uri directory, string stageId)
        {
            AssetBundle bundle = null;
            yield return RooftopStageBundles.Load(directory, stageId,
                progress => SetProgress(progress * 0.52f, "正在读取关卡"), result => bundle = result);
            if (bundle == null) yield break;

            AssetBundleRequest request = bundle.LoadAssetAsync<RooftopStageDefinition>(stageId);
            while (!request.isDone)
            {
                SetProgress(0.52f + request.progress * 0.1f, "正在读取关卡");
                yield return null;
            }
            pendingStage = request.asset as RooftopStageDefinition;
            bundle.Unload(pendingStage == null);
        }

        private static IEnumerator SetupStage(GameObject prefab)
        {
            // Restore presentation while the clone is inactive, then activate the whole stage together.
            GameObject stage;
            using (CloneStage.Auto())
            {
                stage = Instantiate(prefab);
                ExtendLandingEdges(stage);
            }
            yield return null;

            if (stage.TryGetComponent(out RooftopFacadeTiles packed))
            {
                double facadeDeadline = Time.realtimeSinceStartupAsDouble + SetupFrameBudget;
                foreach (RooftopFacadeTiles.Facade facade in packed.Facades)
                {
                    using (RestoreFacade.Auto())
                    {
                        facade.Restore();
                    }
                    if (Time.realtimeSinceStartupAsDouble < facadeDeadline) continue;

                    yield return null;
                    facadeDeadline = Time.realtimeSinceStartupAsDouble + SetupFrameBudget;
                }
                Destroy(packed);
            }

            yield return null;
            using (ActivateStage.Auto())
            {
                stage.SetActive(true);
            }
        }

        private static void ExtendLandingEdges(GameObject stage)
        {
            // 只改关卡实例的静态屋顶入口，保留起跳端、斜坡轮廓、钢轨和机关原有的几何形状。
            const float margin = 0.32f;
            foreach (EdgeCollider2D edge in stage.GetComponentsInChildren<EdgeCollider2D>(true))
            {
                if (edge.usedByEffector || edge.attachedRigidbody != null || edge.pointCount < 2 ||
                    !edge.name.StartsWith("Rideable deck", StringComparison.Ordinal)) continue;

                Vector2[] points = edge.points;
                if (points[1].x <= points[0].x) continue;

                var extended = new Vector2[points.Length + 1];
                extended[0] = points[0] - Vector2.right * margin;
                points.CopyTo(extended, 1);
                edge.points = extended;
            }
        }

        private void Finish()
        {
            active = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void CreateView(Font font)
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            RooftopScreenLayout.ConfigureScaler(GetComponent<CanvasScaler>());

            Image shade = AddImage((RectTransform)transform, "Backdrop", new Color32(9, 17, 28, 250));
            RooftopScreenLayout.Stretch(shade.rectTransform);

            Image track = AddImage(shade.rectTransform, "Track", new Color32(54, 67, 84, 255));
            track.raycastTarget = false;
            track.rectTransform.sizeDelta = new Vector2(480f, 18f);
            Image fill = AddImage(track.rectTransform, "Fill", RooftopComicUi.Gold);
            fill.raycastTarget = false;
            progressFill = fill.rectTransform;
            RooftopScreenLayout.Stretch(progressFill);

            var label = new GameObject("Status", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            label.transform.SetParent(shade.transform, false);
            status = label.GetComponent<Text>();
            status.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            status.fontSize = 28;
            status.alignment = TextAnchor.MiddleCenter;
            status.raycastTarget = false;
            status.rectTransform.sizeDelta = new Vector2(620f, 48f);
            status.rectTransform.anchoredPosition = new Vector2(0f, 54f);
        }

        private static Image AddImage(RectTransform parent, string name, Color color)
        {
            var child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            child.transform.SetParent(parent, false);
            var image = child.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private void SetProgress(float value, string message)
        {
            progressFill.anchorMax = new Vector2(value, 1f);
            int percent = Mathf.RoundToInt(value * 100f);
            if (displayedPercent == percent && displayedMessage == message) return;

            displayedPercent = percent;
            displayedMessage = message;
            status.text = $"{message}  {percent}%";
        }
    }
}
