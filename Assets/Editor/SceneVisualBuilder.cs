using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlockBlast.Editor
{
    /// <summary>
    /// Builds the scene-owned presentation hierarchy once, in Edit Mode. The
    /// resulting objects are ordinary uGUI/SpriteRenderer objects and remain
    /// fully editable in the Hierarchy and Inspector afterwards.
    /// </summary>
    public static class SceneVisualBuilder
    {
        private static readonly Color PanelColor = new Color(0.035f, 0.16f, 0.20f, 0.94f);
        private static readonly Color AccentColor = new Color(0.10f, 0.72f, 0.62f, 1f);
        private static readonly Color GoldColor = new Color(1f, 0.76f, 0.16f, 1f);

        [MenuItem("Block Blast/Build Visual Scene")]
        public static void BuildVisualScene()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Build Visual Scene", "Hãy thoát Play Mode trước khi tạo visual Scene.", "Đóng");
                return;
            }

            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build Block Blast Visual Scene");

            BuildGameSystems();
            BuildEnvironment();
            UIManager ui = BuildCanvas();
            WireUiReferences(ui);

            UnityEngine.SceneManagement.Scene activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            Selection.activeGameObject = ui != null ? ui.gameObject : FindRoot("Canvas")?.gameObject;
            Undo.CollapseUndoOperations(undoGroup);
        }

        private static void BuildGameSystems()
        {
            Transform systems = GetOrCreate("GameSystems", null);
            GameManager gameManager = Object.FindObjectOfType<GameManager>();
            GridManager gridManager = Object.FindObjectOfType<GridManager>();
            Transform board = gameManager != null ? gameManager.transform : gridManager != null ? gridManager.transform : null;
            if (board != null)
            {
                if (board.parent != systems)
                    Undo.SetTransformParent(board, systems, "Organize Game Systems");
                // Game Board is also GridManager.gridOrigin. A stale authored
                // rotation here flips the entire runtime board in Simulator.
                board.localRotation = Quaternion.identity;
                board.localScale = Vector3.one;
            }
        }

        private static void BuildEnvironment()
        {
            Transform environment = GetOrCreate("Environment", null);
            Sprite jungleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/jungle_background.png");
            Sprite tileSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/block_tile_tropical.png");

            SpriteRenderer background = GetOrCreateSpriteRenderer("Jungle Background", environment, jungleSprite, -100);
            // Fill the portrait camera with the authored jungle art instead
            // of leaving the background as a tiny patch behind the board.
            background.transform.localScale = new Vector3(0.78f, 0.78f, 1f);

            SpriteRenderer dimmer = GetOrCreateSpriteRenderer("Background Dimmer", environment, tileSprite, -90);
            dimmer.color = new Color(0.01f, 0.025f, 0.06f, 0.12f);
            if (dimmer.transform.localScale == Vector3.one)
                dimmer.transform.localScale = new Vector3(14f, 20f, 1f);

            SpriteRenderer ignition = GetOrCreateSpriteRenderer("Ignition Line", environment, tileSprite, 10);
            ignition.color = new Color(1f, 0.30f, 0.12f, 1f);
            ignition.transform.localScale = new Vector3(5f, 0.012f, 1f);

            PortraitBackdrop backdrop = Object.FindObjectOfType<PortraitBackdrop>();
            if (backdrop != null) backdrop.ConfigureSceneVisuals(background, dimmer);
            GridManager grid = Object.FindObjectOfType<GridManager>();
            if (grid != null) grid.ConfigureSceneIgnitionLine(ignition.gameObject);
        }

        private static UIManager BuildCanvas()
        {
            Transform canvasTransform = GetOrCreate("Canvas", null);
            NormalizeUiTransform(canvasTransform);
            Canvas canvas = GetOrAdd<Canvas>(canvasTransform.gameObject);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = GetOrAdd<CanvasScaler>(canvasTransform.gameObject);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            GetOrAdd<GraphicRaycaster>(canvasTransform.gameObject);

            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                GameObject eventSystem = Create("EventSystem", null);
                eventSystem.AddComponent<EventSystem>();
                eventSystem.AddComponent<StandaloneInputModule>();
            }

            UIManager ui = canvasTransform.GetComponent<UIManager>();
            if (ui == null) ui = canvasTransform.gameObject.AddComponent<UIManager>();

            Transform topHud = GetOrCreate("TopHUD", canvasTransform);
            // Keep the portrait HUD compact so the board remains the visual focus.
            SetAnchors(topHud, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -200f), Vector2.zero);
            Image topImage = GetOrAdd<Image>(topHud.gameObject);
            topImage.color = new Color(0.015f, 0.07f, 0.11f, 0.84f);

            Transform scoreBoard = GetOrCreate("ScoreBoard", topHud);
            SetAnchors(scoreBoard, new Vector2(0f, 0f), new Vector2(0.72f, 1f), new Vector2(26f, 22f), new Vector2(-12f, -22f));
            HorizontalLayoutGroup statsLayout = GetOrAdd<HorizontalLayoutGroup>(scoreBoard.gameObject);
            statsLayout.spacing = 12f;
            statsLayout.childControlWidth = true;
            statsLayout.childControlHeight = true;
            statsLayout.childForceExpandWidth = true;
            statsLayout.childForceExpandHeight = true;

            CreateStatPanel(scoreBoard, "ScorePanel", "ĐIỂM", "0", null);
            CreateStatPanel(scoreBoard, "HighScorePanel", "CAO NHẤT", "0", null);
            CreateStatPanel(scoreBoard, "MovesPanel", "LƯỢT", "0", null);
            CreateStatPanel(scoreBoard, "RocketTargetPanel", "TÊN LỬA", "0 / 0", null);

            Transform coin = GetOrCreate("CoinPanel", topHud);
            SetAnchors(coin, new Vector2(0.74f, 0.18f), new Vector2(0.98f, 0.56f), Vector2.zero, Vector2.zero);
            GetOrAdd<Image>(coin.gameObject).color = PanelColor;
            CreateText("Label", coin, "XU", 28, new Color(1f, 0.88f, 0.36f), TextAlignmentOptions.Left, new Vector2(0.08f, 0f), new Vector2(0.48f, 1f));
            CreateText("Value", coin, "0", 34, GoldColor, TextAlignmentOptions.Right, new Vector2(0.46f, 0f), new Vector2(0.92f, 1f));

            Button pause = CreateButton("PauseButton", topHud, "TẠM DỪNG", new Color(0.15f, 0.45f, 0.42f, 1f));
            SetAnchors(pause.transform, new Vector2(0.74f, 0.62f), new Vector2(0.98f, 0.90f), Vector2.zero, Vector2.zero);

            Transform message = GetOrCreate("BottomMessage", canvasTransform);
            SetAnchors(message, new Vector2(0.05f, 0f), new Vector2(0.95f, 0f), new Vector2(0f, 152f), new Vector2(0f, 194f));
            GetOrAdd<Image>(message.gameObject).color = new Color(0.01f, 0.07f, 0.10f, 0.78f);
            CreateText("Text", message, "CHỌN TRỢ LỰC HOẶC GHÉP BLOCK", 27, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            Transform boosterPanel = GetOrCreate("BoosterPanel", canvasTransform);
            SetAnchors(boosterPanel, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 18f), new Vector2(-24f, 138f));
            GetOrAdd<Image>(boosterPanel.gameObject).color = new Color(0.015f, 0.09f, 0.12f, 0.95f);
            GridLayoutGroup boosters = GetOrAdd<GridLayoutGroup>(boosterPanel.gameObject);
            boosters.padding = new RectOffset(16, 16, 8, 8);
            boosters.cellSize = new Vector2(235f, 106f);
            boosters.spacing = new Vector2(12f, 0f);
            boosters.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            boosters.constraintCount = 4;
            CreateBooster(boosterPanel, "Hammer", "BÚA", "Assets/Resources/Boosters/booster_hammer.png");
            CreateBooster(boosterPanel, "Bomb", "BOM", "Assets/Resources/Boosters/booster_bomb.png");
            CreateBooster(boosterPanel, "Shuffle", "XÁO", "Assets/Resources/Boosters/booster_shuffle.png");
            CreateBooster(boosterPanel, "ExtraMoves", "+5 LƯỢT", "Assets/Resources/Boosters/booster_moves.png");

            BuildSettingsPanel(canvasTransform);
            BuildModals(canvasTransform);
            return ui;
        }

        private static void BuildSettingsPanel(Transform canvas)
        {
            // Once the panel exists it is an authored scene object. Preserve
            // all positions/sizes changed by the designer in the Inspector.
            if (canvas == null || canvas.Find("SettingsPanel") != null)
                return;

            Transform panel = GetOrCreate("SettingsPanel", canvas);
            SetAnchors(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-230f, -250f), new Vector2(230f, 250f));
            GetOrAdd<Image>(panel.gameObject).color = new Color(0.025f, 0.13f, 0.17f, 0.97f);

            CreateText("Title", panel, "SETTINGS", 30, Color.white, TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.96f));
            CreateText("VfxTitle", panel, "VFX / SOUND EFFECTS", 20, Color.white, TextAlignmentOptions.Left,
                new Vector2(0.10f, 0.66f), new Vector2(0.90f, 0.76f));
            CreateText("VfxDescription", panel, "Match, booster, rocket", 13, new Color(0.72f, 0.86f, 0.86f), TextAlignmentOptions.Center,
                new Vector2(0.08f, 0.59f), new Vector2(0.92f, 0.66f));
            CreateEditorSlider("VfxVolumeSlider", panel, new Vector2(0.12f, 0.49f), new Vector2(0.88f, 0.56f));

            CreateText("MusicTitle", panel, "BACKGROUND MUSIC", 20, Color.white, TextAlignmentOptions.Left,
                new Vector2(0.10f, 0.38f), new Vector2(0.90f, 0.48f));
            CreateText("MusicDescription", panel, "Nhạc nền môi trường", 13, new Color(0.72f, 0.86f, 0.86f), TextAlignmentOptions.Center,
                new Vector2(0.08f, 0.31f), new Vector2(0.92f, 0.38f));
            CreateEditorSlider("MusicVolumeSlider", panel, new Vector2(0.12f, 0.21f), new Vector2(0.88f, 0.28f));

            Button restart = CreateButton("RestartButton", panel, "CHƠI LẠI", new Color(0.95f, 0.58f, 0.12f, 1f));
            SetAnchors(restart.transform, new Vector2(0.16f, 0.08f), new Vector2(0.48f, 0.18f), Vector2.zero, Vector2.zero);
            Button continueButton = CreateButton("ContinueButton", panel, "TIẾP TỤC", AccentColor);
            SetAnchors(continueButton.transform, new Vector2(0.52f, 0.08f), new Vector2(0.84f, 0.18f), Vector2.zero, Vector2.zero);
            panel.gameObject.SetActive(false);
        }

        /// <summary>
        /// Creates only the serialized settings hierarchy when an older scene
        /// is missing it. This is intentionally idempotent and never rebuilds
        /// the board, level data, or other visual layout.
        /// </summary>
        public static void BuildSettingsPanelOnly()
        {
            if (Application.isPlaying) return;

            Transform canvas = FindRoot("Canvas");
            if (canvas == null) return;

            BuildSettingsPanel(canvas);
            UIManager ui = canvas.GetComponent<UIManager>();
            WireUiReferences(ui);

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Materializes the persistent High Score HUD element only.</summary>
        public static void BuildHighScorePanelOnly()
        {
            if (Application.isPlaying) return;

            Transform scoreBoard = FindDeep("Canvas/TopHUD/ScoreBoard");
            if (scoreBoard == null) return;

            CreateStatPanel(scoreBoard, "HighScorePanel", "CAO NHẤT", "0", null);
            UIManager ui = FindRoot("Canvas")?.GetComponent<UIManager>();
            WireUiReferences(ui);

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Slider CreateEditorSlider(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            Transform root = GetOrCreate(name, parent);
            SetAnchors(root, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            Slider slider = GetOrAdd<Slider>(root.gameObject);
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            Transform background = GetOrCreate("Background", root);
            SetAnchors(background, Vector2.zero, Vector2.one, new Vector2(0f, 8f), new Vector2(0f, -8f));
            GetOrAdd<Image>(background.gameObject).color = new Color(0.02f, 0.07f, 0.09f, 1f);

            Transform fillArea = GetOrCreate("Fill Area", root);
            SetAnchors(fillArea, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));
            Transform fill = GetOrCreate("Fill", fillArea);
            SetAnchors(fill, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GetOrAdd<Image>(fill.gameObject).color = AccentColor;
            slider.fillRect = fill as RectTransform;

            Transform handle = GetOrCreate("Handle", root);
            SetAnchors(handle, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-14f, -14f), new Vector2(14f, 14f));
            Image handleImage = GetOrAdd<Image>(handle.gameObject);
            handleImage.color = Color.white;
            slider.handleRect = handle as RectTransform;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        private static void CreateStatPanel(Transform parent, string name, string label, string value, Sprite icon)
        {
            Transform panel = GetOrCreate(name, parent);
            GetOrAdd<Image>(panel.gameObject).color = PanelColor;
            Transform iconRoot = GetOrCreate("Icon", panel);
            Image image = GetOrAdd<Image>(iconRoot.gameObject);
            image.sprite = icon;
            image.color = icon != null ? Color.white : AccentColor;
            SetAnchors(iconRoot, new Vector2(0.05f, 0.16f), new Vector2(0.16f, 0.84f), Vector2.zero, Vector2.zero);
            CreateText("Label", panel, label, 24, new Color(0.62f, 0.94f, 0.91f), TextAlignmentOptions.Center, new Vector2(0.14f, 0.52f), new Vector2(0.96f, 0.94f));
            CreateText("Value", panel, value, 42, Color.white, TextAlignmentOptions.Center, new Vector2(0.14f, 0.06f), new Vector2(0.96f, 0.62f));
        }

        private static void CreateBooster(Transform parent, string name, string label, string spritePath)
        {
            Button button = CreateButton(name, parent, string.Empty, PanelColor);
            Image icon = GetOrAdd<Image>(GetOrCreate("Icon", button.transform).gameObject);
            icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            icon.preserveAspect = true;
            SetAnchors(icon.transform, new Vector2(0.08f, 0.25f), new Vector2(0.48f, 0.92f), Vector2.zero, Vector2.zero);
            CreateText("Label", button.transform, label, 25, Color.white, TextAlignmentOptions.Left, new Vector2(0.53f, 0.48f), new Vector2(0.95f, 0.88f));
            Transform count = GetOrCreate("Count", button.transform);
            GetOrAdd<Image>(count.gameObject).color = GoldColor;
            SetAnchors(count, new Vector2(0.61f, 0.10f), new Vector2(0.92f, 0.45f), Vector2.zero, Vector2.zero);
            CreateText("Text", count, "0", 28, new Color(0.02f, 0.12f, 0.12f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
        }

        private static void BuildModals(Transform canvas)
        {
            Transform win = GetOrCreate("WinModal", canvas);
            SetAnchors(win, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GetOrAdd<Image>(win.gameObject).color = new Color(0f, 0f, 0f, 0.68f);
            Transform card = GetOrCreate("Card", win);
            SetAnchors(card, new Vector2(0.14f, 0.31f), new Vector2(0.86f, 0.69f), Vector2.zero, Vector2.zero);
            GetOrAdd<Image>(card.gameObject).color = PanelColor;
            CreateText("Title", card, "HOÀN THÀNH!", 58, GoldColor, TextAlignmentOptions.Center, new Vector2(0.05f, 0.67f), new Vector2(0.95f, 0.93f));
            CreateText("Score", card, "Điểm: 0", 36, Color.white, TextAlignmentOptions.Center, new Vector2(0.05f, 0.48f), new Vector2(0.95f, 0.66f));
            CreateText("Coins", card, "+50 XU", 32, GoldColor, TextAlignmentOptions.Center, new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.51f));
            Button retry = CreateButton("RetryButton", card, "CHƠI LẠI", AccentColor);
            SetAnchors(retry.transform, new Vector2(0.12f, 0.17f), new Vector2(0.88f, 0.31f), Vector2.zero, Vector2.zero);
            Button next = CreateButton("NextButton", card, "MÀN TIẾP THEO", GoldColor);
            SetAnchors(next.transform, new Vector2(0.12f, 0.03f), new Vector2(0.88f, 0.15f), Vector2.zero, Vector2.zero);

            Transform lose = GetOrCreate("LoseModal", canvas);
            SetAnchors(lose, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GetOrAdd<Image>(lose.gameObject).color = new Color(0f, 0f, 0f, 0.68f);
            Transform loseCard = GetOrCreate("Card", lose);
            SetAnchors(loseCard, new Vector2(0.14f, 0.35f), new Vector2(0.86f, 0.65f), Vector2.zero, Vector2.zero);
            GetOrAdd<Image>(loseCard.gameObject).color = PanelColor;
            CreateText("Title", loseCard, "HẾT LƯỢT!", 58, new Color(1f, 0.35f, 0.22f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.61f), new Vector2(0.95f, 0.90f));
            CreateText("Moves", loseCard, "Hết lượt", 32, Color.white, TextAlignmentOptions.Center, new Vector2(0.05f, 0.35f), new Vector2(0.95f, 0.60f));
            Button retryLose = CreateButton("RetryButton", loseCard, "CHƠI LẠI", AccentColor);
            SetAnchors(retryLose.transform, new Vector2(0.12f, 0.08f), new Vector2(0.88f, 0.25f), Vector2.zero, Vector2.zero);

            // These objects remain authored in the hierarchy but are owned by
            // UIManager at runtime; an edit-mode scene must open without either
            // result overlay covering the board.
            win.gameObject.SetActive(false);
            lose.gameObject.SetActive(false);
        }

        private static void WireUiReferences(UIManager ui)
        {
            if (ui == null) return;
            SerializedObject serialized = new SerializedObject(ui);
            SetReference(serialized, "scoreText", FindDeep("Canvas/TopHUD/ScoreBoard/ScorePanel/Value")?.GetComponent<TextMeshProUGUI>());
            SetReference(serialized, "highScoreText", FindDeep("Canvas/TopHUD/ScoreBoard/HighScorePanel/Value")?.GetComponent<TextMeshProUGUI>());
            SetReference(serialized, "movesText", FindDeep("Canvas/TopHUD/ScoreBoard/MovesPanel/Value")?.GetComponent<TextMeshProUGUI>());
            SetReference(serialized, "rocketGoalText", FindDeep("Canvas/TopHUD/ScoreBoard/RocketTargetPanel/Value")?.GetComponent<TextMeshProUGUI>());
            SetReference(serialized, "roundText", FindDeep("Canvas/TopHUD/ScoreBoard/ScorePanel/Label")?.GetComponent<TextMeshProUGUI>());
            SetReference(serialized, "coinsText", FindDeep("Canvas/TopHUD/CoinPanel/Value")?.GetComponent<TextMeshProUGUI>());
            SetReference(serialized, "bottomMessageText", FindDeep("Canvas/BottomMessage/Text")?.GetComponent<TextMeshProUGUI>());
            SetReference(serialized, "pauseButton", FindDeep("Canvas/TopHUD/PauseButton")?.GetComponent<Button>());
            SetReference(serialized, "hammerButton", FindDeep("Canvas/BoosterPanel/Hammer")?.GetComponent<Button>());
            SetReference(serialized, "bombButton", FindDeep("Canvas/BoosterPanel/Bomb")?.GetComponent<Button>());
            SetReference(serialized, "shuffleButton", FindDeep("Canvas/BoosterPanel/Shuffle")?.GetComponent<Button>());
            SetReference(serialized, "extraMovesButton", FindDeep("Canvas/BoosterPanel/ExtraMoves")?.GetComponent<Button>());
            SetReference(serialized, "hammerCountText", FindDeep("Canvas/BoosterPanel/Hammer/Count/Text")?.GetComponent<TextMeshProUGUI>());
            SetReference(serialized, "bombCountText", FindDeep("Canvas/BoosterPanel/Bomb/Count/Text")?.GetComponent<TextMeshProUGUI>());
            SetReference(serialized, "shuffleCountText", FindDeep("Canvas/BoosterPanel/Shuffle/Count/Text")?.GetComponent<TextMeshProUGUI>());
            SetReference(serialized, "extraMovesCountText", FindDeep("Canvas/BoosterPanel/ExtraMoves/Count/Text")?.GetComponent<TextMeshProUGUI>());
            SetReference(serialized, "winModal", FindDeep("Canvas/WinModal")?.gameObject);
            SetReference(serialized, "loseModal", FindDeep("Canvas/LoseModal")?.gameObject);
            SetReference(serialized, "winScoreText", FindDeep("Canvas/WinModal/Card/Score")?.GetComponent<TextMeshProUGUI>());
            SetReference(serialized, "winCoinsText", FindDeep("Canvas/WinModal/Card/Coins")?.GetComponent<TextMeshProUGUI>());
            SetReference(serialized, "btnNextRound", FindDeep("Canvas/WinModal/Card/NextButton")?.GetComponent<Button>());
            SetReference(serialized, "btnRetryFromWin", FindDeep("Canvas/WinModal/Card/RetryButton")?.GetComponent<Button>());
            SetReference(serialized, "loseMovesText", FindDeep("Canvas/LoseModal/Card/Moves")?.GetComponent<TextMeshProUGUI>());
            SetReference(serialized, "btnRetry", FindDeep("Canvas/LoseModal/Card/RetryButton")?.GetComponent<Button>());
            SetReference(serialized, "settingsPanel", FindDeep("Canvas/SettingsPanel")?.gameObject);
            SetReference(serialized, "settingsVfxVolumeSlider", FindDeep("Canvas/SettingsPanel/VfxVolumeSlider")?.GetComponent<Slider>());
            SetReference(serialized, "settingsMusicVolumeSlider", FindDeep("Canvas/SettingsPanel/MusicVolumeSlider")?.GetComponent<Slider>());
            SetReference(serialized, "settingsRestartButton", FindDeep("Canvas/SettingsPanel/RestartButton")?.GetComponent<Button>());
            SetReference(serialized, "settingsContinueButton", FindDeep("Canvas/SettingsPanel/ContinueButton")?.GetComponent<Button>());
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ui);
        }

        private static void SetReference(SerializedObject serialized, string propertyName, Object value)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null) property.objectReferenceValue = value;
        }

        private static Button CreateButton(string name, Transform parent, string text, Color color)
        {
            Transform root = GetOrCreate(name, parent);
            Image image = GetOrAdd<Image>(root.gameObject);
            image.color = color;
            Button button = GetOrAdd<Button>(root.gameObject);
            button.targetGraphic = image;
            if (!string.IsNullOrEmpty(text))
                CreateText("Text", root, text, 27, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            return button;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, Color color,
            TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax)
        {
            Transform root = GetOrCreate(name, parent);
            TextMeshProUGUI label = GetOrAdd<TextMeshProUGUI>(root.gameObject);
            label.text = text;
            label.font = GetOrCreateDefaultFont();
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = alignment;
            label.enableWordWrapping = false;
            SetAnchors(root, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            return label;
        }

        private static TMP_FontAsset GetOrCreateDefaultFont()
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        }

        private static SpriteRenderer GetOrCreateSpriteRenderer(string name, Transform parent, Sprite sprite, int sortingOrder)
        {
            Transform root = GetOrCreate(name, parent);
            SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(root.gameObject);
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private static Transform GetOrCreate(string name, Transform parent)
        {
            Transform existing = parent == null ? FindRoot(name) : parent.Find(name);
            Transform result = existing != null ? existing : Create(name, parent).transform;
            if (result is RectTransform) NormalizeUiTransform(result);
            return result;
        }

        private static GameObject Create(string name, Transform parent)
        {
            // RectTransform is required only for the Canvas and its descendants.
            // World-space objects such as Environment and GameSystems must retain
            // ordinary Transforms, otherwise their screen/layout state can leak
            // into the game view when a previous build was incomplete.
            bool isUiObject = name == "Canvas" ||
                              (parent != null && parent.GetComponentInParent<Canvas>() != null);
            GameObject result = isUiObject
                ? new GameObject(name, typeof(RectTransform))
                : new GameObject(name);
            Undo.RegisterCreatedObjectUndo(result, "Build Block Blast Visual Scene");
            if (parent != null) Undo.SetTransformParent(result.transform, parent, "Build Block Blast Visual Scene");
            return result;
        }

        private static T GetOrAdd<T>(GameObject gameObject) where T : Component
        {
            T component = gameObject.GetComponent<T>();
            return component != null ? component : Undo.AddComponent<T>(gameObject);
        }

        private static Transform FindRoot(string name)
        {
            foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == name) return root.transform;
            return null;
        }

        private static Transform FindDeep(string path)
        {
            string[] names = path.Split('/');
            Transform current = FindRoot(names[0]);
            for (int i = 1; current != null && i < names.Length; i++) current = current.Find(names[i]);
            return current;
        }

        private static void SetAnchors(Transform transform, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rect = transform as RectTransform;
            if (rect == null) return;
            NormalizeUiTransform(rect);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private static void NormalizeUiTransform(Transform transform)
        {
            if (!(transform is RectTransform rect)) return;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }
    }
}
