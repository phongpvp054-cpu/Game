using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace BlockBlast
{
                 
                                                                          
                                                                                    
                                  
                                                
                  
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }
        private PortraitGameHUD tropicalHud;

                                                                              
        public bool HasConfiguredWinModal => winModal != null;

                                                                        
        [Header("Header Elements")]
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI highScoreText;
        [SerializeField] private TextMeshProUGUI roundText;

                                                                         
        [Header("Rocket Goal")]
        [Tooltip("Hiển thị tiến độ như: 🚀 1 / 3")]
        [SerializeField] private TextMeshProUGUI rocketGoalText;

                                                                         
        [Header("Footer Elements")]
        [SerializeField] private TextMeshProUGUI movesText;
        [SerializeField] private Button restartButton;

        [Header("Scene HUD")]
        [SerializeField] private TextMeshProUGUI coinsText;
        [SerializeField] private TextMeshProUGUI bottomMessageText;
        [SerializeField] private Button pauseButton;

        [Header("Boosters")]
        [SerializeField] private Button hammerButton;
        [SerializeField] private Button bombButton;
        [SerializeField] private Button shuffleButton;
        [SerializeField] private Button extraMovesButton;
        [SerializeField] private TextMeshProUGUI hammerCountText;
        [SerializeField] private TextMeshProUGUI bombCountText;
        [SerializeField] private TextMeshProUGUI shuffleCountText;
        [SerializeField] private TextMeshProUGUI extraMovesCountText;

                                                                         
        [Header("Game Over Modals")]
        [SerializeField] private GameObject winModal;
        [SerializeField] private GameObject loseModal;

        [SerializeField] private TextMeshProUGUI winScoreText;
        [SerializeField] private TextMeshProUGUI winCoinsText;
        [SerializeField] private Button btnNextRound;
        [SerializeField] private Button btnRetryFromWin;

        [SerializeField] private TextMeshProUGUI loseMovesText;                                  
        [SerializeField] private Button btnRetry;

                                                                          
                                                                             
        [Header("Settings Panel")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Slider settingsVfxVolumeSlider;
        [SerializeField] private Slider settingsMusicVolumeSlider;
        [SerializeField] private Button settingsContinueButton;
        [SerializeField] private Button settingsRestartButton;

                                                                         
        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void Start()
        {
            tropicalHud = PortraitGameHUD.Install(transform, pauseButton);
                                                       
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += RefreshUI;
                GameManager.Instance.OnWin              += ShowWinModal;
                GameManager.Instance.OnLose             += ShowLoseModal;
                RefreshUI();
            }

                              
            if (restartButton != null)
                restartButton.onClick.AddListener(OnRestartClicked);
            if (pauseButton != null)
                pauseButton.onClick.AddListener(OnPauseClicked);
            if (hammerButton != null)
                hammerButton.onClick.AddListener(() => OnTargetedBoosterClicked(BoosterType.Hammer));
            if (bombButton != null)
                bombButton.onClick.AddListener(() => OnTargetedBoosterClicked(BoosterType.Bomb));
            if (shuffleButton != null)
                shuffleButton.onClick.AddListener(() => OnInstantBoosterClicked(BoosterType.Shuffle));
            if (extraMovesButton != null)
                extraMovesButton.onClick.AddListener(() => OnInstantBoosterClicked(BoosterType.ExtraMoves));

                                                
            if (btnNextRound != null)
                btnNextRound.onClick.AddListener(OnNextRoundClicked);

                                                    
            if (btnRetryFromWin != null)
                btnRetryFromWin.onClick.AddListener(OnRetryCurrentLevelClicked);

                                          
            if (btnRetry != null)
                btnRetry.onClick.AddListener(OnRetryCurrentLevelClicked);

                                           
            HideAllModals();
            BuildSettingsPanelIfNeeded();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= RefreshUI;
                GameManager.Instance.OnWin              -= ShowWinModal;
                GameManager.Instance.OnLose             -= ShowLoseModal;
            }
        }

                                                                          
                                                           
                                                                          
        public void SetTutorialVisible(bool visible)
        {
            if (bottomMessageText != null)
                bottomMessageText.transform.parent.gameObject.SetActive(!visible);
        }

        public void RefreshUI()
        {
            if (GameManager.Instance == null) return;
            var gm = GameManager.Instance;
            if (tropicalHud != null) tropicalHud.Refresh(gm);

            if (scoreText    != null) scoreText.text    = gm.Score.ToString("N0");
            if (highScoreText != null) highScoreText.text = gm.HighScore.ToString("N0");
            if (roundText    != null) roundText.text    = $"MÀN {gm.CurrentRound}/{gm.TotalLevels}";

                                               
            if (movesText != null)
            {
                movesText.text  = $"LƯỢT: {gm.MovesRemaining}";
                movesText.color = gm.MovesRemaining <= 3 ? new Color(1f, 0.3f, 0.2f) : Color.white;
            }

                             
            if (rocketGoalText != null)
                rocketGoalText.text = $"{gm.CollectedRockets} / {gm.TargetRockets}";

            if (coinsText != null) coinsText.text = gm.Coins.ToString("N0");

            GridManager grid = GridManager.Instance;
            if (grid == null) return;
            UpdateBooster(hammerButton, hammerCountText, grid.GetBoosterCount(BoosterType.Hammer), grid.SelectedBooster == BoosterType.Hammer);
            UpdateBooster(bombButton, bombCountText, grid.GetBoosterCount(BoosterType.Bomb), grid.SelectedBooster == BoosterType.Bomb);
            UpdateBooster(shuffleButton, shuffleCountText, grid.GetBoosterCount(BoosterType.Shuffle), false);
            UpdateBooster(extraMovesButton, extraMovesCountText, grid.GetBoosterCount(BoosterType.ExtraMoves), false);

            if (bottomMessageText != null)
            {
                bottomMessageText.text = gm.IsPaused ? "TẠM DỪNG — chạm nút để tiếp tục"
                    : grid.SelectedBooster == BoosterType.Hammer ? "CHẠM MỘT Ô ĐỂ DÙNG BÚA"
                    : grid.SelectedBooster == BoosterType.Bomb ? "CHẠM TÂM VÙNG MUỐN NỔ"
                    : "CHỌN TRỢ LỰC HOẶC GHÉP BLOCK";
            }
        }

        private static void UpdateBooster(Button button, TextMeshProUGUI countText, int count, bool selected)
        {
            if (button != null)
            {
                button.interactable = count > 0;
                ColorBlock colors = button.colors;
                colors.normalColor = selected ? new Color(1f, 0.79f, 0.29f) : Color.white;
                button.colors = colors;
            }
            if (countText != null) countText.text = count.ToString();
        }

                                                                          
                      
                                                                          
        private void ShowWinModal()
        {
            HideAllModals();
            if (winModal == null) return;

            winModal.SetActive(true);

            if (GameManager.Instance != null)
            {
                if (btnNextRound != null)
                    btnNextRound.gameObject.SetActive(!GameManager.Instance.IsFinalLevel);
                if (winScoreText != null)
                    winScoreText.text = $"Điểm: {GameManager.Instance.Score:N0}";
                if (winCoinsText != null)
                    winCoinsText.text = "+50 XU";
            }
        }

                                                                          
                     
                                                                          
        private void ShowLoseModal()
        {
            HideAllModals();
            if (loseModal == null) return;

            loseModal.SetActive(true);

            if (loseMovesText != null && GameManager.Instance != null)
                loseMovesText.text = $"Hết lượt!\nĐã cứu {GameManager.Instance.CollectedRockets} / {GameManager.Instance.TargetRockets} chú khỉ";
        }

        private void HideAllModals()
        {
            if (winModal  != null) winModal.SetActive(false);
            if (loseModal != null) loseModal.SetActive(false);
        }

                                                                          
                      
                                                                          
        private void OnRestartClicked()
        {
            HideAllModals();
            if (GameManager.Instance != null)
                GameManager.Instance.StartNewGame();
            if (GridManager.Instance != null)
                GridManager.Instance.GenerateGrid();
        }

        private void OnNextRoundClicked()
        {
            HideAllModals();
            if (GameManager.Instance != null)
                GameManager.Instance.AdvanceToNextRound();
        }

        private void OnRetryCurrentLevelClicked()
        {
            HideAllModals();
            if (GameManager.Instance != null)
                GameManager.Instance.RestartCurrentLevel();
        }

        private void OnPauseClicked()
        {
            if (settingsPanel == null)
                BuildSettingsPanelIfNeeded();

            if (settingsPanel != null && settingsPanel.activeSelf)
            {
                CloseSettings();
                return;
            }

            OpenSettings();
        }

        private void OpenSettings()
        {
            if (GameManager.Instance == null || GameManager.Instance.IsGameOver) return;

            GameManager.Instance.SetPaused(true);
            if (settingsVfxVolumeSlider != null)
                settingsVfxVolumeSlider.SetValueWithoutNotify(GameAudio.Instance != null ? GameAudio.Instance.VfxVolume : 1f);
            if (settingsMusicVolumeSlider != null)
                settingsMusicVolumeSlider.SetValueWithoutNotify(GameAudio.Instance != null ? GameAudio.Instance.MusicVolume : 1f);
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        private void CloseSettings()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (GameManager.Instance != null && !GameManager.Instance.IsGameOver)
                GameManager.Instance.SetPaused(false);
        }

        private void RestartFromSettings()
        {
            CloseSettings();
            HideAllModals();
            if (GameManager.Instance != null)
                GameManager.Instance.StartNewGame();
            if (GridManager.Instance != null)
                GridManager.Instance.GenerateGrid();
        }

        private void BuildSettingsPanelIfNeeded()
        {
            if (settingsPanel != null)
            {
                WireSettingsPanel();
                return;
            }

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;

            Transform existing = canvas.transform.Find("SettingsPanel");
            if (existing != null)
            {
                settingsPanel = existing.gameObject;
                                                                            
                                                                        
                settingsVfxVolumeSlider = existing.Find("VfxVolumeSlider")?.GetComponent<Slider>();
                settingsMusicVolumeSlider = existing.Find("MusicVolumeSlider")?.GetComponent<Slider>();
                settingsRestartButton = existing.Find("RestartButton")?.GetComponent<Button>();
                settingsContinueButton = existing.Find("ContinueButton")?.GetComponent<Button>();
                WireSettingsPanel();
                return;
            }

            settingsPanel = new GameObject("SettingsPanel", typeof(RectTransform), typeof(Image));
            settingsPanel.transform.SetParent(canvas.transform, false);
            RectTransform panelRect = settingsPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(460f, 500f);
            Image panelImage = settingsPanel.GetComponent<Image>();
            panelImage.color = new Color(0.025f, 0.13f, 0.17f, 0.97f);

            CreateSettingsLabel("SETTINGS", settingsPanel.transform, new Vector2(0f, 135f), new Vector2(420f, 55f), 30f, TextAlignmentOptions.Center);
            CreateSettingsLabel("VFX / Sound Effects", settingsPanel.transform, new Vector2(-120f, 75f), new Vector2(240f, 42f), 20f, TextAlignmentOptions.Left);
            CreateSettingsLabel("Hiệu ứng match, booster, rocket", settingsPanel.transform, new Vector2(0f, 42f), new Vector2(420f, 28f), 13f, TextAlignmentOptions.Center);

            settingsVfxVolumeSlider = CreateSettingsSlider("VfxVolumeSlider", settingsPanel.transform, new Vector2(0f, 5f), GameAudio.Instance != null ? GameAudio.Instance.VfxVolume : 1f);
            settingsVfxVolumeSlider.onValueChanged.AddListener(OnSettingsVfxVolumeChanged);

            CreateSettingsLabel("Background Music", settingsPanel.transform, new Vector2(-120f, -65f), new Vector2(240f, 42f), 20f, TextAlignmentOptions.Left);
            CreateSettingsLabel("Nhạc nền môi trường", settingsPanel.transform, new Vector2(0f, -98f), new Vector2(420f, 28f), 13f, TextAlignmentOptions.Center);
            settingsMusicVolumeSlider = CreateSettingsSlider("MusicVolumeSlider", settingsPanel.transform, new Vector2(0f, -135f), GameAudio.Instance != null ? GameAudio.Instance.MusicVolume : 1f);
            settingsMusicVolumeSlider.onValueChanged.AddListener(OnSettingsMusicVolumeChanged);

            settingsRestartButton = CreateSettingsButton("Chơi lại", settingsPanel.transform, new Vector2(0f, -195f), new Color(0.95f, 0.58f, 0.12f, 1f));
            settingsRestartButton.onClick.AddListener(RestartFromSettings);
            settingsContinueButton = CreateSettingsButton("Tiếp tục", settingsPanel.transform, new Vector2(0f, -260f), new Color(0.10f, 0.72f, 0.62f, 1f));
            settingsContinueButton.onClick.AddListener(CloseSettings);

            settingsPanel.SetActive(false);
        }

        private void WireSettingsPanel()
        {
            if (settingsPanel == null) return;

            if (settingsVfxVolumeSlider != null)
            {
                settingsVfxVolumeSlider.onValueChanged.RemoveListener(OnSettingsVfxVolumeChanged);
                settingsVfxVolumeSlider.onValueChanged.AddListener(OnSettingsVfxVolumeChanged);
            }
            if (settingsMusicVolumeSlider != null)
            {
                settingsMusicVolumeSlider.onValueChanged.RemoveListener(OnSettingsMusicVolumeChanged);
                settingsMusicVolumeSlider.onValueChanged.AddListener(OnSettingsMusicVolumeChanged);
            }
            if (settingsRestartButton != null)
            {
                settingsRestartButton.onClick.RemoveListener(RestartFromSettings);
                settingsRestartButton.onClick.AddListener(RestartFromSettings);
            }
            if (settingsContinueButton != null)
            {
                settingsContinueButton.onClick.RemoveListener(CloseSettings);
                settingsContinueButton.onClick.AddListener(CloseSettings);
            }
            settingsPanel.SetActive(false);
        }

        private void OnSettingsVfxVolumeChanged(float value)
        {
            if (GameAudio.Instance != null)
                GameAudio.Instance.SetVfxVolume(value);
        }

        private void OnSettingsMusicVolumeChanged(float value)
        {
            if (GameAudio.Instance != null)
                GameAudio.Instance.SetMusicVolume(value);
        }

        private TextMeshProUGUI CreateSettingsLabel(string text, Transform parent, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
        {
            GameObject labelObject = new GameObject(text, typeof(RectTransform));
            labelObject.transform.SetParent(parent, false);
            RectTransform rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = Color.white;
            if (scoreText != null) label.font = scoreText.font;
            return label;
        }

        private Button CreateSettingsButton(string text, Transform parent, Vector2 position, Color color)
        {
            GameObject buttonObject = new GameObject(text + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(300f, 50f);
            rect.anchoredPosition = position;
            buttonObject.GetComponent<Image>().color = color;
            Button button = buttonObject.GetComponent<Button>();
            CreateSettingsLabel(text, buttonObject.transform, Vector2.zero, new Vector2(300f, 50f), 20f, TextAlignmentOptions.Center);
            return button;
        }

        private Slider CreateSettingsSlider(string name, Transform parent, Vector2 position, float initialValue)
        {
            GameObject sliderObject = new GameObject(name, typeof(RectTransform), typeof(Slider));
            sliderObject.transform.SetParent(parent, false);
            RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
            sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
            sliderRect.sizeDelta = new Vector2(360f, 32f);
            sliderRect.anchoredPosition = position;
            Slider slider = sliderObject.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = Mathf.Clamp01(initialValue);
            CreateSliderVisuals(slider);
            return slider;
        }

        private static void CreateSliderVisuals(Slider slider)
        {
            GameObject background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(slider.transform, false);
            RectTransform backgroundRect = background.GetComponent<RectTransform>();
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = new Vector2(0f, 8f);
            backgroundRect.offsetMax = new Vector2(0f, -8f);
            background.GetComponent<Image>().color = new Color(0.02f, 0.07f, 0.09f, 1f);

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(slider.transform, false);
            RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.25f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.75f);
            fillAreaRect.offsetMin = new Vector2(8f, 0f);
            fillAreaRect.offsetMax = new Vector2(-8f, 0f);
            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = new Color(0.10f, 0.72f, 0.62f, 1f);
            slider.fillRect = fillRect;

            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(slider.transform, false);
            handle.GetComponent<Image>().color = Color.white;
            RectTransform handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(28f, 28f);
            slider.handleRect = handleRect;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
        }

        private void OnTargetedBoosterClicked(BoosterType type)
        {
            if (GridManager.Instance != null)
                GridManager.Instance.SelectBooster(type);
            RefreshUI();
        }

        private void OnInstantBoosterClicked(BoosterType type)
        {
            if (GridManager.Instance != null)
                GridManager.Instance.TryUseInstantBooster(type);
            RefreshUI();
        }
    }
}
