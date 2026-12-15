using System.Collections;
using DG.Tweening;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace StreetSkate
{
    public sealed class RooftopHome : MonoBehaviour
    {
        internal const string SceneName = "ForbiddenMechanicsHome";
        private const double LevelRowBudgetSeconds = 0.004;
        private static readonly ProfilerMarker InitializeHome = new ProfilerMarker("StreetSkate.Home.Initialize");
        private static readonly ProfilerMarker StartHome = new ProfilerMarker("StreetSkate.Home.Start");
        private static readonly ProfilerMarker LayoutHome = new ProfilerMarker("StreetSkate.Home.Layout");
        private static readonly ProfilerMarker BuildLevelRows = new ProfilerMarker("StreetSkate.Home.BuildLevelRows");

#if UNITY_WEBGL && !UNITY_EDITOR
        private static bool reportedHomeReady;
        private double startedAwake;
        private double finishedAwake;
        private double startDuration;
        private bool splashFinishedAtAwake;

        [DllImport("__Internal")]
        private static extern int StreetSkatePresentHome();
#endif

        [SerializeField] private RooftopCampaign campaign;
        [SerializeField] private RooftopAudio audioFeedback;
        [SerializeField] private GameObject home;
        [SerializeField] private GameObject levels;
        [SerializeField] private GameObject settings;
        [SerializeField] private GameObject levelConfirmation;
        [SerializeField] private CanvasGroup levelBrowserControls;
        [SerializeField] private Text selectedLevelLabel;
        [SerializeField] private Button cancelLevelButton;
        [SerializeField] private ScrollRect levelList;
        [SerializeField] private Button levelTemplate;
        [SerializeField] private Button startButton;
        [SerializeField] private Button levelsButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button workshopButton;
        [SerializeField] private Text startProgress;
        [SerializeField] private Button levelsBackButton;
        [SerializeField] private Button settingsBackButton;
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
        private Vector2 backdropArtworkSize;
        private RectTransform levelsCard;
        private RectTransform settingsCard;
        private RectTransform confirmationCard;
        private Vector2 lastCanvasSize;
        private Rect lastSafeArea;
        private RooftopWorkshopPage workshop;
        private RooftopTutorialPage tutorial;
        private Button tutorialButton;
        private int nextLevelRow;
        private Coroutine levelListLoad;
        private bool levelBrowserPrepared;
        private bool controlLayoutBound;
        private bool settingsPrepared;
        private int nextUncleared;

        private void Awake()
        {
            using var sample = InitializeHome.Auto();
#if UNITY_WEBGL && !UNITY_EDITOR
            startedAwake = Time.realtimeSinceStartupAsDouble;
            splashFinishedAtAwake = UnityEngine.Rendering.SplashScreen.isFinished;
#endif
            ApplyWebFont(gameObject, includeInactive: false);

            designFrame = home.transform.parent as RectTransform;
            canvasFrame = designFrame.parent as RectTransform;
            // 设计基准固定为 1920x1080；之后 designFrame 宽度会随安全区宽度生长，
            // 因此基准尺寸必须在首次布局前缓存，避免被自身宽高影响缩放系数。
            Vector2 currentDesign = designFrame.rect.size;
            designSize = currentDesign.x > 0f && currentDesign.y > 0f ? currentDesign : new Vector2(1920f, 1080f);
            AddTutorialButton();

            if (screenBackdrop != null)
            {
                if (screenBackdrop.TryGetComponent(out Image image) && image.sprite != null)
                    backdropArtworkSize = image.sprite.rect.size;
                screenBackdrop.SetParent(canvasFrame, false);
                screenBackdrop.SetAsFirstSibling();
            }

            if (controlLayoutSource != null && controlLayoutButton != null && controlLayoutEditor != null)
                controlLayoutButton.onClick.AddListener(OpenControlLayout);
#if UNITY_WEBGL && !UNITY_EDITOR
            finishedAwake = Time.realtimeSinceStartupAsDouble;
#endif
        }

        private void ApplyWebFont(GameObject root, bool includeInactive = true)
        {
            if (Application.platform != RuntimePlatform.WebGLPlayer || webChineseFont == null) return;

            foreach (Text label in root.GetComponentsInChildren<Text>(includeInactive))
                RooftopScreenLayout.SetWebFont(label, webChineseFont);
        }

        private void AddTutorialButton()
        {
            tutorialButton = Instantiate(settingsButton, menuStack);
            tutorialButton.name = "Tutorial";
            if (tutorialButton.TryGetComponent(out RooftopMenuGraphic icon)) icon.UseGuideSymbol();
            tutorialButton.transform.SetSiblingIndex(settingsButton.transform.GetSiblingIndex());
            tutorialButton.GetComponentInChildren<Text>(true).text = RooftopTutorialPage.Title;
            // The source button has a persistent scene callback, so replace the event.
            tutorialButton.onClick = new Button.ButtonClickedEvent();
            tutorialButton.onClick.AddListener(ShowTutorial);
            menuStack.GetComponent<VerticalLayoutGroup>().spacing = 12f;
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
            using var sample = StartHome.Auto();
#if UNITY_WEBGL && !UNITY_EDITOR
            double started = Time.realtimeSinceStartupAsDouble;
#endif
            if (canvasFrame.rect.width <= 0f || canvasFrame.rect.height <= 0f) Canvas.ForceUpdateCanvases();
            LateUpdate();
            nextUncleared = campaign.FirstUnclearedLevel();
            startButton.interactable = campaign.Count > 0;
            startProgress.text = campaign.Count > 0 ? $"第 {StartIndex + 1:00} 关" : string.Empty;
            audioFeedback.Bind(gameplay: false);
            Focus(startButton);
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!reportedHomeReady)
            {
                startDuration = Time.realtimeSinceStartupAsDouble - started;
                StartCoroutine(ReportHomeReady());
#if DEVELOPMENT_BUILD
                StartCoroutine(MeasureStartupFrames());
#endif
            }
#else
            AnimateHome();
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private IEnumerator ReportHomeReady()
        {
            // Give Unity a frame to present the laid-out menu before handing over the display.
            double waitStarted = Time.realtimeSinceStartupAsDouble;
            while (lastCanvasSize.x <= 0f || lastCanvasSize.y <= 0f) yield return null;
            double layoutReady = Time.realtimeSinceStartupAsDouble;
            yield return null;

            double frameReady = Time.realtimeSinceStartupAsDouble;
            Debug.Log($"[StreetSkate][Startup] Home frame ready, homeToFrameMs={(frameReady - startedAwake) * 1000:F0} " +
                      $"awakeMs={(finishedAwake - startedAwake) * 1000:F1} startMs={startDuration * 1000:F1} " +
                      $"layoutWaitMs={(layoutReady - waitStarted) * 1000:F1} frameWaitMs={(frameReady - layoutReady) * 1000:F1} " +
                      $"splashFinishedAtAwake={splashFinishedAtAwake} splashFinishedAtHomeFrame={UnityEngine.Rendering.SplashScreen.isFinished}");

            const int maxAttempts = 12;
            var retryDelay = new WaitForSecondsRealtime(0.25f);
            for (int attempt = 0; attempt < maxAttempts && !reportedHomeReady; attempt++)
            {
                if (StreetSkatePresentHome() != 0)
                {
                    reportedHomeReady = true;
                    yield break;
                }

                yield return retryDelay;
            }

            if (!reportedHomeReady)
                Debug.LogWarning("[StreetSkate][Startup] TapTap did not acknowledge the home frame.");
        }

#if DEVELOPMENT_BUILD
        private IEnumerator MeasureStartupFrames()
        {
            double previous = Time.realtimeSinceStartupAsDouble;
            double longest = 0d;
            double longestAt = 0d;
            int longFrames = 0;
            while (previous - startedAwake < 5d)
            {
                yield return null;
                double now = Time.realtimeSinceStartupAsDouble;
                double frame = now - previous;
                if (frame > 0.05d) longFrames++;
                if (frame > longest)
                {
                    longest = frame;
                    longestAt = now - startedAwake;
                }
                previous = now;
            }

            Debug.Log($"[StreetSkate][Startup] longestFrameMs={longest * 1000:F1} " +
                      $"longestAfterHomeAwakeMs={longestAt * 1000:F1} framesOver50ms={longFrames}");
        }
#endif
#endif

        private void LateUpdate()
        {
            Vector2 canvasSize = canvasFrame.rect.size;
            if (canvasSize.x <= 0f || canvasSize.y <= 0f) return;
            Rect safeArea = RooftopScreenLayout.SafeArea();
            if (canvasSize == lastCanvasSize && safeArea == lastSafeArea) return;

            lastCanvasSize = canvasSize;
            lastSafeArea = safeArea;
            using var sample = LayoutHome.Auto();
            ApplyLayout(canvasSize, safeArea, RooftopScreenLayout.UseLargerControls);
        }

        private void ApplyLayout(Vector2 canvasSize, Rect safeArea, bool largerControls)
        {
            if (screenBackdrop != null)
            {
                RooftopScreenLayout.CoverArtwork(screenBackdrop, backdropArtworkSize, canvasSize);
                // 宽屏从底部裁切，窄屏保留左侧菜单底色和右侧滑手。
                Vector2 crop = screenBackdrop.sizeDelta - canvasSize;
                screenBackdrop.anchoredPosition = new Vector2(crop.x * 0.08f, -crop.y * 0.5f);
            }

            Vector2 safeSize = Vector2.Scale(canvasSize, safeArea.size);
            // 高度/宽度双向取小，保证 4:3 等窄屏时整体等比缩小、不溢出。
            float safetyScale = Mathf.Min(1f, RooftopScreenLayout.FitScale(safeSize, designSize));

            // 宽屏按安全区宽度计算菜单留白。
            float designWidth = safetyScale > 0.0001f ? safeSize.x / safetyScale : designSize.x;
            designWidth = Mathf.Max(designSize.x, designWidth);

            screenMotion?.Kill();
            screenMotion = null;
            designFrame.localScale = Vector3.one * safetyScale;
            designFrame.sizeDelta = new Vector2(designWidth, designSize.y);
            designFrame.anchoredPosition = Vector2.Scale(canvasSize, safeArea.center - Vector2.one * 0.5f);

            float inset = designWidth * 0.06f;
            titleArtwork.anchoredPosition = new Vector2(inset, titleArtwork.anchoredPosition.y);
            menuStack.anchoredPosition = new Vector2(inset, menuStack.anchoredPosition.y);
            FitForegroundBase();

            float dialogScale = largerControls ? 1.25f : 1f;
            RooftopScreenLayout.FitCard(levelsCard, safeArea, canvasSize, largerControls ? 1.15f : 1f);
            RooftopScreenLayout.FitCard(settingsCard, safeArea, canvasSize, dialogScale);
            RooftopScreenLayout.FitCard(confirmationCard, safeArea, canvasSize, dialogScale);
            if (workshop != null) RooftopScreenLayout.FitCard(workshop.Card, safeArea, canvasSize, 1f);
            if (tutorial != null) RooftopScreenLayout.FitCard(tutorial.Card, safeArea, canvasSize, 1f);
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
            if (loading || !Input.GetKeyDown(KeyCode.Escape)) return;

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

            if (levels.activeSelf || settings.activeSelf || workshop?.Root.activeSelf == true ||
                tutorial?.Root.activeSelf == true)
                BackToHome();
        }

        private int StartIndex => nextUncleared >= 0 ? nextUncleared : campaign.Count - 1;

        public void StartGame()
        {
            if (home.activeSelf && campaign.Count > 0) OpenLevel(StartIndex);
        }

        public void ShowLevels()
        {
            if (loading) return;

            PlayClick();
            if (!levelBrowserPrepared)
            {
                levelsCard = PrepareOverlay(levels, canvasFrame);
                confirmationCard = PrepareOverlay(levelConfirmation, (RectTransform)levels.transform);
                FitOverlay(levelsCard, 1.15f);
                FitOverlay(confirmationCard);
                ApplyWebFont(levels);
                RooftopComicUi.SkinOverlay(levels);
                RooftopComicUi.SkinOverlay(levelConfirmation);
                RooftopComicUi.Emphasize(levelsBackButton, RooftopComicUi.Paper);
                PrepareLevelGrid();
                levelBrowserPrepared = true;
            }

            SetScreen(levels);
            Canvas.ForceUpdateCanvases();
            levelList.verticalNormalizedPosition = 1f;
            Focus(levelsBackButton);
            if (levelListLoad == null && nextLevelRow < campaign.Count)
                levelListLoad = StartCoroutine(PopulateLevels());
        }

        public void ShowWorkshop()
        {
            if (loading) return;

            if (workshop == null)
            {
                RooftopWorkshopCatalog catalog = RooftopWorkshopCatalog.Load();
                if (catalog == null) return;

                bool useWebFont = Application.platform == RuntimePlatform.WebGLPlayer && webChineseFont != null;
                Font font = useWebFont ? webChineseFont : selectedLevelLabel.font;
                workshop = new RooftopWorkshopPage(canvasFrame, catalog, font, useWebFont, PlayClick, BackToHome);
                RooftopScreenLayout.FitCard(workshop.Card, RooftopScreenLayout.SafeArea(), canvasFrame.rect.size, 1f);
            }

            PlayClick();
            workshop.Open();
            SetScreen(workshop.Root);
            screenMotion?.Join(RooftopUiMotion.SlideIn(workshop.Card, 26f, 0.28f));
            Focus(workshop.BackButton);
        }

        public void ShowSettings()
        {
            if (loading) return;

            PlayClick();
            if (!settingsPrepared)
            {
                settingsCard = PrepareOverlay(settings, canvasFrame);
                FitOverlay(settingsCard);
                ApplyWebFont(settings);
                RooftopComicUi.SkinOverlay(settings);
                RooftopComicUi.Emphasize(settingsBackButton, RooftopComicUi.Paper);
                RooftopComicUi.Emphasize(controlLayoutButton, RooftopComicUi.HudTeal);
                settingsPrepared = true;
            }

            RefreshAudio();
            SetScreen(settings);
            Focus(settingsBackButton);
        }

        private void ShowTutorial()
        {
            if (loading) return;

            if (tutorial == null)
            {
                bool useWebFont = Application.platform == RuntimePlatform.WebGLPlayer && webChineseFont != null;
                Font font = useWebFont ? webChineseFont : selectedLevelLabel.font;
                tutorial = new RooftopTutorialPage(canvasFrame, font, useWebFont, PlayClick, BackToHome);
                FitOverlay(tutorial.Card, 1f);
            }

            PlayClick();
            SetScreen(tutorial.Root);
            Focus(tutorial.ActiveTopic);
        }

        public void BackToHome()
        {
            if (loading) return;

            if (pendingLevel >= 0)
            {
                CancelLevelSelection();
                return;
            }

            PlayClick();
            Button focus = levels.activeSelf ? levelsButton : settings.activeSelf ? settingsButton :
                tutorial?.Root.activeSelf == true ? tutorialButton : workshopButton;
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

        private void OpenControlLayout()
        {
            if (!controlLayoutBound)
            {
                ApplyWebFont(controlLayoutEditor.gameObject);
                controlLayoutEditor.Bind(controlLayoutSource.LayoutControls, controlLayoutSource.LayoutMeter, () =>
                    {
                        settings.SetActive(true);
                        Focus(controlLayoutButton);
                    });
                controlLayoutBound = true;
            }

            PlayClick();
            settings.SetActive(false);
            controlLayoutEditor.Open();
        }

        private IEnumerator PopulateLevels()
        {
            yield return null;

            while (levels.activeSelf && !loading && nextLevelRow < campaign.Count)
            {
                using (BuildLevelRows.Auto())
                {
                    double deadline = Time.realtimeSinceStartupAsDouble + LevelRowBudgetSeconds;
                    int batchEnd = Mathf.Min(nextLevelRow + 4, campaign.Count);
                    do
                    {
                        CreateLevelRow(nextLevelRow);
                        nextLevelRow++;
                    }
                    while (nextLevelRow < batchEnd && Time.realtimeSinceStartupAsDouble < deadline);
                }

                yield return null;
            }

            levelListLoad = null;
        }

        private void CreateLevelRow(int index)
        {
            RooftopCampaign.Level level = campaign.GetLevel(index);
            Button row = Instantiate(levelTemplate, levelList.content);
            row.name = $"Stage {index + 1:00}";
            row.transform.Find("Number").GetComponent<Text>().text = $"{index + 1:00}";
            row.transform.Find("Name").GetComponent<Text>().text = level.Title;
            row.transform.Find("District").GetComponent<Text>().text = level.District;
            int stars = campaign.GetStars(index);
            row.interactable = campaign.IsUnlocked(index);
            StyleLevelRow(row, index, stars, index == nextUncleared);
            ApplyWebFont(row.gameObject);
            row.onClick.AddListener(() => RequestLevel(index, row));
            row.gameObject.SetActive(true);
        }

        private void PrepareLevelGrid()
        {
            // The original table headings don't correspond to the two-column grid.
            Transform card = levelList.transform.parent;
            foreach (string name in new[] { "Stage column", "District column", "Progress column" })
                card.Find(name)?.gameObject.SetActive(false);
            if (card.Find("Campaign instruction")?.GetComponent<Text>() is Text instruction)
                RooftopComicUi.PlaceText(instruction, new Vector2(24, -107), new Vector2(1100, 62), 31, RooftopComicUi.HudTeal);
            var scroll = (RectTransform)levelList.transform;
            scroll.anchoredPosition += Vector2.up * 40f;
            scroll.sizeDelta += Vector2.up * 72f;
            levelList.viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, scroll.rect.height);
            if (levelList.verticalScrollbar != null)
                ((RectTransform)levelList.verticalScrollbar.transform).SetSizeWithCurrentAnchors(
                    RectTransform.Axis.Vertical, scroll.rect.height);
            if (card.Find("Header divider") is RectTransform divider) divider.anchoredPosition += Vector2.up * 40f;
            RectTransform original = levelList.content;
            var levelGrid = new GameObject("Level grid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            var content = (RectTransform)levelGrid.transform;
            content.SetParent(original.parent, false);
            content.anchorMin = original.anchorMin;
            content.anchorMax = original.anchorMax;
            content.pivot = original.pivot;
            content.sizeDelta = original.sizeDelta;
            content.anchoredPosition = original.anchoredPosition;
            original.gameObject.SetActive(false);
            levelList.content = content;

            var grid = levelGrid.GetComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.cellSize = new Vector2(624f, 142f);
            grid.spacing = new Vector2(20f, 16f);
            grid.padding = new RectOffset(12, 12, 8, 12);
            grid.childAlignment = TextAnchor.UpperCenter;
            levelGrid.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private static void StyleLevelRow(Button row, int index, int stars, bool nextUncleared)
        {
            Color accent = RooftopComicUi.District(index);
            bool current = nextUncleared && row.interactable;
            RooftopComicUi.Button(row, current ? RooftopComicUi.Flame : RooftopComicUi.Slate);
            if (current) accent = RooftopComicUi.Ink;
            Text number = row.transform.Find("Number").GetComponent<Text>();
            RooftopComicUi.PlaceText(number, new Vector2(24f, -27f), new Vector2(104f, 82f), 70, accent);
            number.fontStyle = FontStyle.BoldAndItalic;
            Text title = row.transform.Find("Name").GetComponent<Text>();
            RooftopComicUi.PlaceText(title, new Vector2(142f, -19f), new Vector2(442f, 58f), 40,
                current ? RooftopComicUi.Ink : RooftopComicUi.Paper);
            Text district = row.transform.Find("District").GetComponent<Text>();
            RooftopComicUi.PlaceText(district, new Vector2(144f, -84f), new Vector2(236f, 34f), 25, accent);
            Text progress = row.transform.Find("Progress").GetComponent<Text>();
            progress.text = !row.interactable ? "未解锁" : nextUncleared ? "当前进度" : $"{stars}/3";
            Color statusTint = current ? RooftopComicUi.Ink : row.interactable ? RooftopComicUi.Gold : RooftopComicUi.Dull;
            RooftopComicUi.PlaceText(progress, new Vector2(390f, -84f), new Vector2(190f, 34f), 25, statusTint);
            progress.alignment = TextAnchor.MiddleRight;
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

            PlayClick();
            Font font = Application.platform == RuntimePlatform.WebGLPlayer ? webChineseFont : selectedLevelLabel.font;
            loading = RooftopStageLoader.TryLoad(campaign.GetLevel(index), font, () => loading = false);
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

        private void FitOverlay(RectTransform card, float largerScale = 1.25f)
        {
            float scale = RooftopScreenLayout.UseLargerControls ? largerScale : 1f;
            RooftopScreenLayout.FitCard(card, RooftopScreenLayout.SafeArea(), canvasFrame.rect.size, scale);
        }

        private void SetScreen(GameObject active)
        {
            screenMotion?.Kill();
            home.SetActive(active == home);
            levels.SetActive(active == levels);
            settings.SetActive(active == settings);
            if (workshop != null) workshop.Root.SetActive(active == workshop.Root);
            if (tutorial != null) tutorial.Root.SetActive(active == tutorial.Root);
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

        private void OnDisable()
        {
            if (levelListLoad != null)
            {
                StopCoroutine(levelListLoad);
                levelListLoad = null;
            }

            screenMotion?.Kill();
        }

        private static void Focus(Button button)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
