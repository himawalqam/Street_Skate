using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StreetSkate
{
    public sealed class RooftopHome : MonoBehaviour
    {
        internal const string SceneName = "ForbiddenMechanicsHome";

        [SerializeField] private RooftopCampaign campaign;
        [SerializeField] private RooftopAudio audioFeedback;
        [SerializeField] private GameObject home;
        [SerializeField] private GameObject levels;
        [SerializeField] private GameObject settings;
        [SerializeField] private GameObject exitScreen;
        [SerializeField] private GameObject levelConfirmation;
        [SerializeField] private CanvasGroup levelBrowserControls;
        [SerializeField] private Text selectedLevelLabel;
        [SerializeField] private Button cancelLevelButton;
        [SerializeField] private ScrollRect levelList;
        [SerializeField] private Button levelTemplate;
        [SerializeField] private Button startButton;
        [SerializeField] private Button levelsButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button exitButton;
        [SerializeField] private Button levelsBackButton;
        [SerializeField] private Button settingsBackButton;
        [SerializeField] private Button exitBackButton;
        [SerializeField] private Text musicStatus;
        [SerializeField] private Text effectsStatus;
        [SerializeField] private RectTransform titleArtwork;
        [SerializeField] private RectTransform menuStack;
        [SerializeField] private RooftopHud controlLayoutSource;
        [SerializeField] private Button controlLayoutButton;
        [SerializeField] private RooftopControlLayoutEditor controlLayoutEditor;
        [SerializeField] private RectTransform screenBackdrop;
        [SerializeField] private RectTransform foregroundBase;
        [SerializeField] private Font webChineseFont;

        private bool loading;
        private int pendingLevel = -1;
        private Button pendingLevelRow;
        private Sequence screenMotion;
        private RectTransform designFrame;
        private RectTransform canvasFrame;
        private Vector2 designSize = new Vector2(1920f, 1080f);
        private RectTransform keyArtwork;
        private Vector2 keyArtworkSize;
        private Vector2 backdropArtworkSize;
        private RectTransform levelsCard;
        private RectTransform settingsCard;
        private RectTransform exitCard;
        private RectTransform confirmationCard;
        private Vector2 lastCanvasSize;
        private Rect lastSafeArea;

        private void Awake()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer && webChineseFont != null)
            {
                foreach (Text label in GetComponentsInChildren<Text>(true))
                    RooftopScreenLayout.SetWebFont(label, webChineseFont);
            }

            designFrame = home.transform.parent as RectTransform;
            canvasFrame = designFrame.parent as RectTransform;
            // 设计基准固定为 1920x1080；之后 designFrame 宽度会随安全区宽度生长，
            // 因此基准尺寸必须在首次布局前缓存，避免被自身宽高影响缩放系数。
            Vector2 currentDesign = designFrame.rect.size;
            designSize = currentDesign.x > 0f && currentDesign.y > 0f ? currentDesign : new Vector2(1920f, 1080f);

            keyArtwork = designFrame.Find("Harbor key art") as RectTransform;
            if (keyArtwork != null && keyArtwork.TryGetComponent(out Image keyImage) && keyImage.sprite != null)
                keyArtworkSize = keyImage.sprite.rect.size;
            if (screenBackdrop != null)
            {
                if (screenBackdrop.TryGetComponent(out Image image) && image.sprite != null)
                    backdropArtworkSize = image.sprite.rect.size;
                screenBackdrop.SetParent(canvasFrame, false);
                screenBackdrop.SetAsFirstSibling();
            }

            levelsCard = PrepareOverlay(levels, canvasFrame);
            settingsCard = PrepareOverlay(settings, canvasFrame);
            exitCard = PrepareOverlay(exitScreen, canvasFrame);
            confirmationCard = PrepareOverlay(levelConfirmation, (RectTransform)levels.transform);
            BuildLevelList();
            RefreshAudio();
            BindControlLayoutSettings();
        }

        private static RectTransform PrepareOverlay(GameObject overlay, RectTransform parent)
        {
            var rect = (RectTransform)overlay.transform;
            if (rect.parent != parent) rect.SetParent(parent, false);
            RooftopScreenLayout.Stretch(rect);

            // 场景里第一项是卡片，其余是列表模板或二级遮罩。
            var card = (RectTransform)rect.GetChild(0);
            card.pivot = Vector2.one * 0.5f;
            return card;
        }

        private void Start()
        {
            Canvas.ForceUpdateCanvases();
            LateUpdate();
            audioFeedback.Bind(0);
            Focus(startButton);
            AnimateHome();
        }

        private void LateUpdate()
        {
            Vector2 canvasSize = canvasFrame.rect.size;
            if (canvasSize.x <= 0f || canvasSize.y <= 0f) return;
            Rect safeArea = RooftopScreenLayout.SafeArea();
            if (canvasSize == lastCanvasSize && safeArea == lastSafeArea) return;

            lastCanvasSize = canvasSize;
            lastSafeArea = safeArea;
            ApplyLayout(canvasSize, safeArea, RooftopScreenLayout.UseLargerControls);
        }

        private void ApplyLayout(Vector2 canvasSize, Rect safeArea, bool largerControls)
        {
            if (screenBackdrop != null)
                RooftopScreenLayout.CoverArtwork(screenBackdrop, backdropArtworkSize, canvasSize);

            Vector2 safeSize = Vector2.Scale(canvasSize, safeArea.size);
            // 高度/宽度双向取小，保证 4:3 等窄屏时整体等比缩小、不溢出。
            float safetyScale = Mathf.Min(1f, RooftopScreenLayout.FitScale(safeSize, designSize));

            // 关键：设计框宽度跟随可用宽度生长（宽屏不再两侧留白），
            // 左侧元素贴左、右侧面板贴右，从而获得真正的响应式布局；
            // 16:9 下 designWidth == 1920，与原有构图完全一致。
            float designWidth = safetyScale > 0.0001f ? safeSize.x / safetyScale : designSize.x;
            designWidth = Mathf.Max(designSize.x, designWidth);

            screenMotion?.Kill();
            screenMotion = null;
            designFrame.localScale = Vector3.one * safetyScale;
            designFrame.sizeDelta = new Vector2(designWidth, designSize.y);
            designFrame.anchoredPosition = Vector2.Scale(canvasSize, safeArea.center - Vector2.one * 0.5f);

            // 主视觉背景按 Cover 等比铺满设计框（允许裁切），宽屏下与全屏背景无接缝。
            if (keyArtwork != null)
                RooftopScreenLayout.CoverArtwork(keyArtwork, keyArtworkSize, new Vector2(designWidth, designSize.y));
            FitForegroundBase();

            float dialogScale = largerControls ? 1.25f : 1f;
            RooftopScreenLayout.FitCard(levelsCard, safeArea, canvasSize, largerControls ? 1.15f : 1f);
            RooftopScreenLayout.FitCard(settingsCard, safeArea, canvasSize, dialogScale);
            RooftopScreenLayout.FitCard(exitCard, safeArea, canvasSize, dialogScale);
            RooftopScreenLayout.FitCard(confirmationCard, safeArea, canvasSize, dialogScale);
        }

        private void FitForegroundBase()
        {
            if (foregroundBase == null) return;

            var menu = (RectTransform)foregroundBase.parent;
            Rect viewport = canvasFrame.rect;
            Vector3 bottomLeft = menu.InverseTransformPoint(canvasFrame.TransformPoint(viewport.min));
            Vector3 bottomRight = menu.InverseTransformPoint(canvasFrame.TransformPoint(new Vector2(viewport.xMax, viewport.yMin)));
            // 延伸栏杆下方的纯色底座，栏杆和人物仍跟随首页设计框。
            Vector2 top = foregroundBase.offsetMax;
            foregroundBase.offsetMin = (Vector2)bottomLeft - menu.rect.min;
            foregroundBase.offsetMax = new Vector2(bottomRight.x - menu.rect.xMax, top.y);
        }

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;

            if (controlLayoutEditor != null && controlLayoutEditor.IsOpen)
            {
                controlLayoutEditor.Close();
                return;
            }

            if (pendingLevel >= 0)
            {
                CancelLevelSelection();
                return;
            }

            if (levels.activeSelf || settings.activeSelf || exitScreen.activeSelf)
                BackToHome();
        }

        public void Begin() => OpenLevel(0);

        public void ShowLevels()
        {
            PlayClick();
            SetScreen(levels);
            Canvas.ForceUpdateCanvases();
            levelList.verticalNormalizedPosition = 1f;
            Focus(levelsBackButton);
        }

        public void ShowSettings()
        {
            PlayClick();
            SetScreen(settings);
            Focus(settingsBackButton);
        }

        public void BackToHome()
        {
            if (pendingLevel >= 0)
            {
                CancelLevelSelection();
                return;
            }

            PlayClick();
            Button focus = levels.activeSelf ? levelsButton : settings.activeSelf ? settingsButton : exitButton;
            SetScreen(home);
            Focus(focus);
        }

        public void ToggleMusic()
        {
            RooftopAudio.SetMusicEnabled(!RooftopAudio.MusicEnabled);
            PlayClick();
            RefreshAudio();
        }

        public void ToggleEffects()
        {
            RooftopAudio.SetEffectsEnabled(!RooftopAudio.EffectsEnabled);
            PlayClick();
            RefreshAudio();
        }

        public void Quit()
        {
            PlayClick();
            if (Application.isEditor || Application.platform == RuntimePlatform.WebGLPlayer)
            {
                SetScreen(exitScreen);
                Focus(exitBackButton);
                return;
            }

            Application.Quit();
        }

        private void BindControlLayoutSettings()
        {
            if (controlLayoutSource == null || controlLayoutButton == null || controlLayoutEditor == null) return;

            controlLayoutEditor.Bind(controlLayoutSource.LayoutControls, controlLayoutSource.LayoutMeter, () =>
            {
                settings.SetActive(true);
                Focus(controlLayoutButton);
            });
            controlLayoutButton.onClick.AddListener(() =>
            {
                PlayClick();
                settings.SetActive(false);
                controlLayoutEditor.Open();
            });
        }

        private void BuildLevelList()
        {
            for (int i = 0; i < campaign.Count; i++)
            {
                int index = i;
                RooftopCampaign.Level level = campaign.GetLevel(index);
                Button row = Instantiate(levelTemplate, levelList.content);
                row.name = $"Stage {index + 1:00}";
                row.transform.Find("Number").GetComponent<Text>().text = $"{index + 1:00}";
                row.transform.Find("Name").GetComponent<Text>().text = level.Title;
                row.transform.Find("District").GetComponent<Text>().text = level.District;
                int stars = campaign.GetStars(index);
                row.interactable = campaign.IsUnlocked(index);
                row.transform.Find("Progress").GetComponent<Text>().text = !row.interactable ? "未解锁" : $"{stars} / 3 星";
                row.onClick.AddListener(() => RequestLevel(index, row));
                row.gameObject.SetActive(true);
            }
        }

        private void RequestLevel(int index, Button row)
        {
            if (loading || pendingLevel >= 0 || !campaign.IsUnlocked(index)) return;

            PlayClick();
            pendingLevel = index;
            pendingLevelRow = row;
            selectedLevelLabel.text = $"第 {index + 1:00} 关 · {campaign.GetLevel(index).Title}";
            levelList.StopMovement();
            levelBrowserControls.interactable = false;
            levelBrowserControls.blocksRaycasts = false;
            levelConfirmation.SetActive(true);
            Focus(cancelLevelButton);
        }

        public void ConfirmLevelSelection()
        {
            if (pendingLevel < 0) return;

            int index = pendingLevel;
            CloseLevelConfirmation();
            OpenLevel(index);
        }

        public void CancelLevelSelection()
        {
            if (pendingLevel < 0) return;

            PlayClick();
            CloseLevelConfirmation();
        }

        private void CloseLevelConfirmation()
        {
            pendingLevel = -1;
            levelConfirmation.SetActive(false);
            levelBrowserControls.interactable = true;
            levelBrowserControls.blocksRaycasts = true;
            Focus(pendingLevelRow);
            pendingLevelRow = null;
        }

        private void OpenLevel(int index)
        {
            if (loading || !campaign.IsUnlocked(index)) return;

            string sceneName = campaign.GetLevel(index).SceneName;
            if (!Application.CanStreamedLevelBeLoaded(sceneName)) return;

            PlayClick();
            loading = true;
            SceneManager.LoadScene(sceneName);
        }

        private void RefreshAudio()
        {
            bool musicOn = RooftopAudio.MusicEnabled;
            bool effectsOn = RooftopAudio.EffectsEnabled;
            musicStatus.text = musicOn ? "开启" : "关闭";
            effectsStatus.text = effectsOn ? "开启" : "关闭";
        }

        private void PlayClick()
        {
            audioFeedback.StartMusic();
            audioFeedback.PlayMenuClick();
        }

        private void SetScreen(GameObject active)
        {
            screenMotion?.Kill();
            home.SetActive(active == home);
            levels.SetActive(active == levels);
            settings.SetActive(active == settings);
            exitScreen.SetActive(active == exitScreen);
            if (active == home)
                AnimateHome();
            else
                screenMotion = RooftopUiMotion.Reveal(active);
        }

        private void AnimateHome()
        {
            if (!Application.isPlaying || titleArtwork == null || menuStack == null) return;

            screenMotion?.Kill();
            screenMotion = DOTween.Sequence().SetUpdate(true);
            screenMotion.Join(RooftopUiMotion.SlideIn(titleArtwork, -34f, 0.48f));
            screenMotion.Insert(0.07f, RooftopUiMotion.SlideIn(menuStack, 38f, 0.42f));
        }

        private void OnDisable() => screenMotion?.Kill();

        private static void Focus(Button button)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
