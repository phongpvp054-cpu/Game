using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBlast
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Main screen")]
        public Button startButton;
        public Button progressButton;
        public Button settingsButton;
        public RectTransform safeArea;
        [Header("Progress")]
        public GameObject progressPanel;
        public Text progressSummary;
        public Transform levelGrid;
        public Button levelTemplate;
        public Button closeProgressButton;
        [Header("Settings")]
        public GameObject settingsPanel;
        public Slider musicSlider;
        public Slider effectsSlider;
        public Button closeSettingsButton;
        [Header("Level button colors")]
        public Color completedColor = new Color(1f,0.76f,0.18f);
        public Color unlockedColor = new Color(0.24f,0.8f,0.43f);
        public Color lockedColor = new Color(0.32f,0.4f,0.43f);

        private GameManager manager;
        private readonly List<Canvas> hiddenCanvases = new List<Canvas>();
        private readonly List<GraphicRaycaster> hiddenRaycasters = new List<GraphicRaycaster>();
        private readonly List<GameObject> levelButtons = new List<GameObject>();
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        public static MainMenuController Open(GameManager game)
        {
            GameObject prefab = Resources.Load<GameObject>("UI/MainMenu/MainMenu");
            MainMenuController menu = prefab != null
                ? Instantiate(prefab).GetComponent<MainMenuController>() : MainMenuViewFactory.Create();
            menu.Initialize(game);
            return menu;
        }

        public void Initialize(GameManager game)
        {
            manager = game;
            foreach (Canvas canvas in FindObjectsOfType<Canvas>())
            {
                if (canvas.transform.IsChildOf(transform) || !canvas.enabled) continue;
                hiddenCanvases.Add(canvas); canvas.enabled = false;
            }
            foreach (GraphicRaycaster raycaster in FindObjectsOfType<GraphicRaycaster>())
            {
                if (raycaster.transform.IsChildOf(transform) || !raycaster.enabled) continue;
                hiddenRaycasters.Add(raycaster); raycaster.enabled = false;
            }
            progressPanel.SetActive(false);
            settingsPanel.SetActive(false);
            startButton.onClick.AddListener(StartLatestLevel);
            progressButton.onClick.AddListener(ShowProgress);
            settingsButton.onClick.AddListener(ShowSettings);
            closeProgressButton.onClick.AddListener(() => { Click(); progressPanel.SetActive(false); });
            closeSettingsButton.onClick.AddListener(() => { Click(); settingsPanel.SetActive(false); });
            musicSlider.onValueChanged.AddListener(value => GameAudio.Instance?.SetMusicVolume(value));
            effectsSlider.onValueChanged.AddListener(value => GameAudio.Instance?.SetVfxVolume(value));
            UpdateSafeArea();
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize != new Vector2Int(Screen.width,Screen.height))
                UpdateSafeArea();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                progressPanel.SetActive(false);
                settingsPanel.SetActive(false);
            }
        }

        private void UpdateSafeArea()
        {
            lastSafeArea = Screen.safeArea;
            lastScreenSize = new Vector2Int(Screen.width,Screen.height);
            if (safeArea == null || Screen.width <= 0 || Screen.height <= 0) return;
            safeArea.anchorMin = new Vector2(lastSafeArea.xMin / Screen.width,lastSafeArea.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(lastSafeArea.xMax / Screen.width,lastSafeArea.yMax / Screen.height);
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
        }

        private void Click() => GameAudio.Instance?.PlayClick();

        public void StartLatestLevel() => StartLevel(CampaignProgress.GetUnlockedLevel(manager.TotalLevels));

        public void StartLevel(int level)
        {
            if (manager == null || level < 1 || level > CampaignProgress.GetUnlockedLevel(manager.TotalLevels)) return;
            Click();
            manager.BeginFromMainMenu(level);
            RestoreGameplayCanvases();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        public void ShowProgress()
        {
            Click(); settingsPanel.SetActive(false);
            int total = manager.TotalLevels, unlocked = CampaignProgress.GetUnlockedLevel(manager.TotalLevels);
            progressSummary.text = $"Đã hoàn thành {CampaignProgress.CountCompleted(total)} / {total} màn\n" +
                $"Điểm cao nhất: {manager.HighScore:N0}    •    Xu: {manager.Coins:N0}";
            foreach (GameObject button in levelButtons) { button.SetActive(false); Destroy(button); }
            levelButtons.Clear();
            for (int level = 1; level <= total; level++)
            {
                int selectedLevel = level;
                Button button = Instantiate(levelTemplate,levelGrid);
                button.name = "Level " + level;
                button.gameObject.SetActive(true);
                bool completed = CampaignProgress.IsCompleted(level);
                button.GetComponentInChildren<Text>().text = completed ? level + " ✓" : level.ToString();
                button.image.color = completed ? completedColor : level <= unlocked ? unlockedColor : lockedColor;
                button.interactable = level <= unlocked;
                button.onClick.AddListener(() => StartLevel(selectedLevel));
                levelButtons.Add(button.gameObject);
            }
            progressPanel.SetActive(true);
            Canvas.ForceUpdateCanvases();
            ScrollRect scroll = levelGrid.GetComponentInParent<ScrollRect>();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
        }

        public void ShowSettings()
        {
            Click(); progressPanel.SetActive(false);
            musicSlider.SetValueWithoutNotify(GameAudio.Instance != null ? GameAudio.Instance.MusicVolume : 1f);
            effectsSlider.SetValueWithoutNotify(GameAudio.Instance != null ? GameAudio.Instance.VfxVolume : 1f);
            settingsPanel.SetActive(true);
        }

        private void RestoreGameplayCanvases()
        {
            foreach (Canvas canvas in hiddenCanvases) if (canvas != null) canvas.enabled = true;
            foreach (GraphicRaycaster raycaster in hiddenRaycasters) if (raycaster != null) raycaster.enabled = true;
            hiddenCanvases.Clear(); hiddenRaycasters.Clear();
        }

        private void OnDestroy() => RestoreGameplayCanvases();
    }
}
