using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StreetSkate
{
    /// <summary>
    /// 运行时统一所有场景 / 预制体 Canvas 的缩放策略，并输出分辨率诊断。
    /// 通过 RuntimeInitializeOnLoadMethod 自动创建，不需要在场景里手工挂组件。
    /// </summary>
    public sealed class RooftopCanvasGuard : MonoBehaviour
    {
        private static RooftopCanvasGuard instance;

        private readonly List<GameObject> sceneRoots = new List<GameObject>();
        private readonly List<CanvasScaler> sceneScalers = new List<CanvasScaler>();
        private int lastWidth = -1;
        private int lastHeight = -1;
        private Rect lastSafeArea = new Rect(0f, 0f, 1f, 1f);
        private ScreenOrientation lastOrientation = (ScreenOrientation)(-1);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;

            var host = new GameObject("RooftopCanvasGuard (auto)");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<RooftopCanvasGuard>();
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Refresh();

        private void LateUpdate()
        {
            if (Screen.width == lastWidth && Screen.height == lastHeight &&
                Screen.orientation == lastOrientation && Screen.safeArea == lastSafeArea) return;

            Refresh();
        }

        private void Refresh()
        {
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            lastOrientation = Screen.orientation;
            lastSafeArea = Screen.safeArea;

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;

                scene.GetRootGameObjects(sceneRoots);
                foreach (GameObject root in sceneRoots)
                {
                    root.GetComponentsInChildren(true, sceneScalers);
                    foreach (CanvasScaler scaler in sceneScalers)
                    {
                        RooftopScreenLayout.ConfigureScaler(scaler);
                        if (scaler.TryGetComponent(out Canvas canvas) &&
                            RooftopScreenLayout.HasNonUniformScale(canvas.transform, out Vector3 scale))
                        {
                            Debug.LogWarning(
                                $"[StreetSkate][UI] Canvas '{canvas.name}' 根节点出现非等比缩放 {scale}，会造成 UI 压扁，请检查外层容器。",
                                canvas);
                        }
                    }
                }
            }
            sceneRoots.Clear();
            sceneScalers.Clear();

            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 0f;
            Rect safe = RooftopScreenLayout.SafeArea();
            if (safe.xMin > 0.001f || safe.yMin > 0.001f || safe.xMax < 0.999f || safe.yMax < 0.999f)
            {
                // 真机排查用：确认刘海/挖孔/宿主可用区是否被正确上报。
                Debug.Log($"[StreetSkate][UI] safeArea x={safe.xMin:F3}..{safe.xMax:F3} y={safe.yMin:F3}..{safe.yMax:F3}");
            }

            string message = $"[StreetSkate][UI] {RooftopScreenLayout.Describe()} " +
                             $"referenceAspect={RooftopScreenLayout.ReferenceAspect:F3} scaler=ScaleWithScreenSize/Expand(uniform)";
            if (!RooftopScreenLayout.IsAspectSupported(aspect))
            {
                message += " [WARN] 当前宽高比超出 4:3~2.4 区间，已按等比缩放 + 安全区处理（应留白，不应拉伸）";
            }

            Debug.Log(message);
        }
    }
}
