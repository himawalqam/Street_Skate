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

        private bool loading;
        private int pendingLevel = -1;
        private Button pendingLevelRow;
        private Sequence screenMotion;

        private void Awake()
        {
            BuildLevelList();
            RefreshAudio();
            BindControlLayoutSettings();
        }

        private void Start()
        {
            audioFeedback.Bind(0);
            Focus(startButton);
            AnimateHome();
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
                screenMotion = RooftopUiMotion.Reveal(active, active.transform.GetChild(0) as RectTransform);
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
