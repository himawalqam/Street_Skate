using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StreetSkate
{
    internal sealed class RooftopStageLoader : MonoBehaviour
    {
        internal const string SceneName = "ForbiddenMechanicsStage";

        private static RooftopStageLoader active;
        [SerializeField] private RooftopStageDefinition pendingStage;
        private RectTransform progressFill;
        private Text status;
        private int displayedPercent = -1;
        private string displayedMessage;

        internal static bool TryLoad(RooftopCampaign.Level level, Font font, Action onFailure)
        {
            if (active != null) return false;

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
                SetProgress(request.progress * 0.65f, "正在读取关卡");
                yield return null;
            }

            pendingStage = request.asset as RooftopStageDefinition;
            if (pendingStage == null || pendingStage.StageId != level.SceneName || pendingStage.StagePrefab == null ||
                pendingStage.StagePrefab.activeSelf ||
                !Application.CanStreamedLevelBeLoaded(SceneName))
            {
                Debug.LogError($"[StreetSkate] Could not load stage {level.SceneName}.");
                SetProgress(0f, "关卡加载失败，请重试");
                yield return new WaitForSecondsRealtime(1.5f);
                Finish();
                onFailure?.Invoke();
                yield break;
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
            ActivateStage(pendingStage.StagePrefab);
            SetProgress(1f, "赛道已就绪");
            yield return null;
            Finish();
        }

        private static void ActivateStage(GameObject prefab)
        {
            // The prefab wrapper stays inactive so Canvas, camera and gameplay Awake run after their original roots are restored.
            GameObject stage = Instantiate(prefab);
            foreach (CanvasScaler scaler in stage.GetComponentsInChildren<CanvasScaler>(true))
                RooftopScreenLayout.ConfigureScaler(scaler);

            int childCount = stage.transform.childCount;
            var roots = new GameObject[childCount];
            var enabled = new bool[childCount];
            for (int i = 0; i < childCount; i++)
            {
                Transform child = stage.transform.GetChild(0);
                roots[i] = child.gameObject;
                enabled[i] = child.gameObject.activeSelf;
                child.gameObject.SetActive(false);
                child.SetParent(null, true);
            }

            Destroy(stage);
            for (int i = 0; i < roots.Length; i++)
            {
                if (enabled[i]) roots[i].SetActive(true);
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
