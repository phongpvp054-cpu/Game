using System;
using System.Collections.Generic;
using BlockBlast;
using UnityEditor;
using UnityEngine;

namespace BlockBlast.Editor
{
                 
                                                                     
                                                                               
                  
    public sealed class BlockBlastLevelEditorWindow : EditorWindow
    {
        private const float SidebarWidth = 230f;
        private const float CellSize = 44f;
        private const int RocketCode = (int)BlockColor.Rocket;
        private const int WoodenCrateCode = (int)ObstacleType.WoodenCrate;
        private const int VineLockCode = (int)ObstacleType.VineLock;
        private const int HoneyCode = (int)ObstacleType.Honey;
        private const int FrozenIceCode = (int)ObstacleType.FrozenIce;
        private const int CorrosiveThornVineCode = (int)ObstacleType.CorrosiveThornVine;
        private const int PinkJellyCode = (int)ObstacleType.PinkJelly;
        private const int MossCode = (int)ObstacleType.Moss;
        private const int LicoriceSwirlCode = (int)ObstacleType.LicoriceSwirl;

        private static readonly Color AutoColor = new Color(0.23f, 0.25f, 0.29f);
        private static readonly Color RocketColor = new Color(1f, 0.38f, 0.08f);
        private static readonly Color WoodenCrateColor = new Color(0.49f, 0.25f, 0.07f);
        private static readonly Color VineLockColor = new Color(0.14f, 0.54f, 0.20f);
        private static readonly Color HoneyColor = new Color(1f, 0.64f, 0.08f);
        private static readonly Color FrozenIceColor = new Color(0.25f, 0.77f, 1f);
        private static readonly Color CorrosiveThornVineColor = new Color(0.12f, 0.42f, 0.12f);
        private static readonly Color PinkJellyColor = new Color(1f, 0.32f, 0.62f);
        private static readonly Color MossColor = new Color(0.42f, 0.7f, 0.12f);
        private static readonly Color LicoriceSwirlColor = new Color(0.18f, 0.15f, 0.25f);
        private static readonly Color[] BlockColors =
        {
            default,
            new Color(1f, 0.78f, 0.16f), new Color(0.95f, 0.24f, 0.20f),
            new Color(0.56f, 0.33f, 0.88f), new Color(0.75f, 0.78f, 0.84f),
            new Color(0.20f, 0.58f, 1f), new Color(0.22f, 0.78f, 0.38f),
            new Color(1f, 0.50f, 0.12f), new Color(1f, 0.35f, 0.65f)
        };

        private LevelDatabase database;
        private int selectedLevelIndex;
        private int selectedCode = 1;
        private int selectedSpawnCode = 1;
        private int selectedSpecialColorCode = (int)BlockColor.Yellow;
        private int selectedSpawnLayerIndex;
        private Vector2 levelListScroll;
        private Vector2 contentScroll;
        private Vector2 spawnLayerScroll;

        [MenuItem("Block Blast/Level Editor")]
        private static void OpenFromMenu() => Open(Selection.activeObject as LevelDatabase);

        public static void Open(LevelDatabase targetDatabase)
        {
            BlockBlastLevelEditorWindow window = GetWindow<BlockBlastLevelEditorWindow>("Level Editor");
            window.minSize = new Vector2(760f, 520f);
            window.database = targetDatabase != null ? targetDatabase : FindDatabase();
            window.selectedLevelIndex = 0;
            window.selectedSpawnLayerIndex = 0;
            window.Show();
        }

        private void OnSelectionChange()
        {
            if (Selection.activeObject is LevelDatabase selectedDatabase)
            {
                database = selectedDatabase;
                selectedLevelIndex = 0;
                selectedSpawnLayerIndex = 0;
                Repaint();
            }
        }

        private void OnGUI()
        {
            DrawToolbar();
            if (database == null)
            {
                DrawNoDatabaseState();
                return;
            }

            EnsureDatabase();
            selectedLevelIndex = Mathf.Clamp(selectedLevelIndex, 0, Mathf.Max(0, database.levels.Count - 1));
            EditorGUILayout.BeginHorizontal();
            DrawLevelList();
            DrawLevelContent();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            EditorGUI.BeginChangeCheck();
            LevelDatabase next = (LevelDatabase)EditorGUILayout.ObjectField(database, typeof(LevelDatabase), false, GUILayout.MinWidth(280f));
            if (EditorGUI.EndChangeCheck())
            {
                database = next;
                selectedLevelIndex = 0;
                GUI.FocusControl(null);
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Build Visual Scene", EditorStyles.toolbarButton, GUILayout.Width(110f)))
                SceneVisualBuilder.BuildVisualScene();
            if (GUILayout.Button("Chọn asset", EditorStyles.toolbarButton, GUILayout.Width(78f)) && database != null)
                Selection.activeObject = database;
            EditorGUILayout.EndHorizontal();
        }

        private void DrawNoDatabaseState()
        {
            GUILayout.FlexibleSpace();
            EditorGUILayout.HelpBox("Chọn BlockBlastLevelDatabase.asset hoặc tạo một Level Database mới.", MessageType.Info);
            if (GUILayout.Button("Tạo Level Database")) CreateDatabase();
            GUILayout.FlexibleSpace();
        }

        private void DrawLevelList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(SidebarWidth));
            EditorGUILayout.LabelField("LEVELS", EditorStyles.boldLabel);
            levelListScroll = EditorGUILayout.BeginScrollView(levelListScroll, GUI.skin.box, GUILayout.ExpandHeight(true));
            for (int i = 0; i < database.levels.Count; i++)
            {
                LevelDefinition level = database.levels[i];
                string name = level == null || string.IsNullOrWhiteSpace(level.levelName) ? $"Level {i + 1}" : level.levelName;
                string state = level != null && level.useAuthoredGrid ? "Vẽ tay" : "Tự sinh";
                if (GUILayout.Toggle(i == selectedLevelIndex, $"{i + 1:00}  {name}\n{state}", "Button", GUILayout.Height(42f)))
                    selectedLevelIndex = i;
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ Thêm")) AddLevel();
            using (new EditorGUI.DisabledScope(database.levels.Count == 0))
            {
                if (GUILayout.Button("Nhân bản")) DuplicateSelectedLevel();
                if (GUILayout.Button("Xóa")) DeleteSelectedLevel();
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void DrawLevelContent()
        {
            EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            if (database.levels.Count == 0)
            {
                EditorGUILayout.HelpBox("Chưa có level. Chọn + Thêm để bắt đầu.", MessageType.Info);
                EditorGUILayout.EndVertical();
                return;
            }

            LevelDefinition level = GetSelectedLevel();
            contentScroll = EditorGUILayout.BeginScrollView(contentScroll, GUILayout.ExpandWidth(true));
            DrawSettings(level);
            EditorGUILayout.Space(10f);
            DrawPalette(level);
            EditorGUILayout.Space(6f);
            DrawGrid(level);
            EditorGUILayout.Space(6f);
            DrawSpawnLayers(level);
            EditorGUILayout.Space(6f);
            DrawActions(level);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawSettings(LevelDefinition level)
        {
            EditorGUILayout.LabelField($"LEVEL {selectedLevelIndex + 1}", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            string levelName = EditorGUILayout.TextField("Tên", level.levelName);
            int boardWidth = EditorGUILayout.IntSlider("Số cột", level.boardWidth, 3, LevelDatabase.GridWidth);
            int boardHeight = EditorGUILayout.IntSlider("Số hàng", level.boardHeight, 3, LevelDatabase.GridHeight);
            int moves = Mathf.Max(1, EditorGUILayout.IntField("Số lượt", level.moves));
            int targetRockets = Mathf.Max(2, EditorGUILayout.IntField("Mục tiêu Rocket", level.targetRockets));
            int colorCount = EditorGUILayout.IntSlider("Số màu", level.availableColorCount, 3, 8);
            int visibleRockets = Mathf.Max(2, EditorGUILayout.IntField("Rocket cùng lúc", level.rocketsVisibleAtOnce));
            bool useAuthoredGrid = EditorGUILayout.Toggle("Dùng layout vẽ tay", level.useAuthoredGrid);
            bool useAuthoredSpawnLayers = EditorGUILayout.Toggle("Tự xếp lớp spawn kế tiếp", level.useAuthoredSpawnLayers);
            bool loopAuthoredSpawnLayers = EditorGUILayout.Toggle("Lặp lại lớp khi hết", level.loopAuthoredSpawnLayers);
            bool useDeterministicRefill = EditorGUILayout.Toggle("Refill cố định theo lớp", level.useDeterministicRefill);
            if (EditorGUI.EndChangeCheck())
            {
                Record("Sửa thông số level");
                level.levelName = levelName;
                level.boardWidth = boardWidth;
                level.boardHeight = boardHeight;
                level.moves = moves;
                level.targetRockets = targetRockets;
                level.availableColorCount = colorCount;
                level.rocketsVisibleAtOnce = visibleRockets;
                level.useAuthoredGrid = useAuthoredGrid;
                level.useAuthoredSpawnLayers = useAuthoredSpawnLayers;
                level.loopAuthoredSpawnLayers = loopAuthoredSpawnLayers;
                level.useDeterministicRefill = useDeterministicRefill;
                ValidateGridCodes(level);
                ValidateSpawnLayers(level);
                MarkDatabaseDirty();
            }

            EditorGUILayout.HelpBox(level.useAuthoredGrid
                    ? "Auto (0) không phải ô trống: GridManager sẽ sinh block cho ô này theo generator hiện tại. Obstacle sinh một block ngẫu nhiên phía dưới lớp cản."
                    : "Board khởi đầu dùng generator hiện tại. Grid đã lưu được giữ nguyên nhưng game không đọc đến khi bật layout vẽ tay.",
                level.useAuthoredGrid ? MessageType.Info : MessageType.None);

            if (level.useAuthoredSpawnLayers)
                EditorGUILayout.HelpBox(
                    level.loopAuthoredSpawnLayers
                        ? "Mỗi cột đọc lần lượt các lớp spawn; sau lớp cuối, nó quay lại lớp 1. Refill cố định sẽ lấp đầy cột thay vì lấy chiều cao ngẫu nhiên."
                        : "Mỗi lớp chứa block kế tiếp cho từng cột. Khi một cột cần refill, nó lần lượt đọc các lớp của chính cột đó. Ô Auto trong lớp vẫn dùng generator.",
                    MessageType.Info);
        }

        private void DrawPalette(LevelDefinition level)
        {
            bool selectedSpecial = SpecialBlockCode.TryDecode(selectedCode, out _, out BlockColor selectedFruitColor);
            if (selectedCode != 0 && selectedCode != RocketCode && !BoardObstacle.TryGetType(selectedCode, out _) &&
                (selectedSpecial ? (int)selectedFruitColor > level.availableColorCount : selectedCode > level.availableColorCount))
                selectedCode = 1;

            EditorGUILayout.LabelField("PALETTE", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Mã màu đúng BlockColor trong game. Chỉ các màu thuộc Số màu hiện tại mới được xếp.", EditorStyles.miniLabel);
            EditorGUILayout.BeginHorizontal();
            DrawPaletteButton(0, "Auto\nGenerator", AutoColor);
            for (int code = 1; code <= level.availableColorCount; code++)
                DrawPaletteButton(code, $"{code}\n{(BlockColor)code}", GetColor(code));
            DrawPaletteButton(RocketCode, "9\nRocket", RocketColor);
            DrawPaletteButton(WoodenCrateCode, "Thùng\n3 hit", WoodenCrateColor);
            DrawPaletteButton(VineLockCode, "Dây leo\n1 hit + lan", VineLockColor);
            DrawPaletteButton(HoneyCode, "Mật ong\n1 hit", HoneyColor);
            DrawPaletteButton(FrozenIceCode, "Băng\n1 hit", FrozenIceColor);
            DrawPaletteButton(CorrosiveThornVineCode, "Gai\n2 hit + lan", CorrosiveThornVineColor);
            DrawPaletteButton(PinkJellyCode, "Jelly\n2 hit", PinkJellyColor);
            DrawPaletteButton(MossCode, "Rêu\n2 hit", MossColor);
            DrawPaletteButton(LicoriceSwirlCode, "Licorice\n1 hit", LicoriceSwirlColor);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Màu block đặc biệt", GUILayout.Width(145f));
            selectedSpecialColorCode = EditorGUILayout.IntSlider(selectedSpecialColorCode, 1, level.availableColorCount, GUILayout.Width(260f));
            BlockColor specialColor = (BlockColor)Mathf.Clamp(selectedSpecialColorCode, 1, level.availableColorCount);
            DrawPaletteButton(SpecialBlockCode.Encode(SpecialBlockType.StripedHorizontal, specialColor), "Sọc ngang", new Color(1f, 0.84f, 0.35f));
            DrawPaletteButton(SpecialBlockCode.Encode(SpecialBlockType.StripedVertical, specialColor), "Sọc dọc", new Color(1f, 0.69f, 0.24f));
            DrawPaletteButton(SpecialBlockCode.Encode(SpecialBlockType.Wrapped, specialColor), "Kẹo bọc", new Color(0.13f, 0.76f, 0.82f));
            DrawPaletteButton(SpecialBlockCode.Encode(SpecialBlockType.ColorBomb, specialColor), "Bom màu", new Color(0.40f, 0.20f, 0.12f));
            EditorGUILayout.EndHorizontal();
        }

        private void DrawPaletteButton(int code, string label, Color color)
        {
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = color;
            bool isSelected = GUILayout.Toggle(selectedCode == code, label, "Button", GUILayout.Width(78f), GUILayout.Height(42f));
            GUI.backgroundColor = previous;
            if (isSelected) selectedCode = code;
        }

        private void DrawGrid(LevelDefinition level)
        {
            level.EnsureGridSize();
            EditorGUILayout.LabelField("BÀN CỜ", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Băng, thùng, rêu, gai và licorice cản swap/match; phá bằng match kề bên. Mật ong/Jelly nằm dưới block và biến mất khi block tại ô đó được match.", EditorStyles.miniLabel);
            float gridWidth = level.boardWidth * CellSize;
            Rect container = GUILayoutUtility.GetRect(gridWidth, level.boardHeight * CellSize + 22f, GUILayout.ExpandWidth(false));
            GUI.Label(new Rect(container.x, container.y, gridWidth, 20f), "↑ Hàng trên cùng", EditorStyles.centeredGreyMiniLabel);

            for (int y = level.boardHeight - 1; y >= 0; y--)
            {
                int displayRow = level.boardHeight - 1 - y;
                for (int x = 0; x < level.boardWidth; x++)
                {
                    int code = level.GetGridCode(x, y);
                    Rect cell = new Rect(container.x + x * CellSize, container.y + 22f + displayRow * CellSize, CellSize - 3f, CellSize - 3f);
                    DrawGridCell(level, x, y, code, cell);
                }
            }
        }

        private void DrawGridCell(LevelDefinition level, int x, int y, int code, Rect rect)
        {
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = GetColor(code);
            string label = code == 0 ? "Auto" : code == RocketCode ? "Rocket" :
                BoardObstacle.TryGetType(code, out ObstacleType obstacle) ? obstacle.ToString() :
                SpecialBlockCode.TryDecode(code, out SpecialBlockType special, out BlockColor color)
                    ? $"{ShortSpecialName(special)}\n{color}" : ((BlockColor)code).ToString();
            if (GUI.Button(rect, label)) PaintCell(level, x, y);
            GUI.backgroundColor = previous;
        }

        private void DrawSpawnLayers(LevelDefinition level)
        {
            level.EnsureSpawnLayers();
            EditorGUILayout.LabelField("LỚP SPAWN KẾ TIẾP", EditorStyles.boldLabel);
            if (!level.useAuthoredSpawnLayers)
            {
                EditorGUILayout.LabelField("Bật “Tự xếp lớp spawn kế tiếp” để tự thiết kế block refill.", EditorStyles.miniLabel);
                return;
            }

            EditorGUILayout.LabelField(
                "Lớp 1 là block mới đầu tiên của mỗi cột, lớp 2 là block mới tiếp theo của cột đó. Rocket vẫn do hệ thống mục tiêu sinh riêng.",
                EditorStyles.miniLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ Lớp")) AddSpawnLayer(level);
            using (new EditorGUI.DisabledScope(level.spawnLayers.Count == 0))
            {
                if (GUILayout.Button("Nhân bản lớp")) DuplicateSpawnLayer(level);
                if (GUILayout.Button("Xóa lớp")) DeleteSpawnLayer(level);
                if (GUILayout.Button("Xóa lớp về Auto")) ClearSpawnLayer(level);
            }
            EditorGUILayout.EndHorizontal();

            if (level.spawnLayers.Count == 0)
            {
                EditorGUILayout.HelpBox("Chưa có lớp spawn. Chọn + Lớp để bắt đầu xếp block refill.", MessageType.Info);
                return;
            }

            selectedSpawnLayerIndex = Mathf.Clamp(selectedSpawnLayerIndex, 0, level.spawnLayers.Count - 1);
            spawnLayerScroll = EditorGUILayout.BeginScrollView(spawnLayerScroll, GUI.skin.box, GUILayout.Height(38f));
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < level.spawnLayers.Count; i++)
            {
                if (GUILayout.Toggle(i == selectedSpawnLayerIndex, $"Lớp {i + 1}", "Button", GUILayout.Width(64f)))
                    selectedSpawnLayerIndex = i;
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndScrollView();

            DrawSpawnPalette(level);
            DrawSpawnLayerGrid(level, level.spawnLayers[selectedSpawnLayerIndex]);
        }

        private void DrawSpawnPalette(LevelDefinition level)
        {
            bool specialSelected = SpecialBlockCode.TryDecode(selectedSpawnCode, out _, out BlockColor selectedFruit);
            if (selectedSpawnCode < 0 || (!specialSelected && selectedSpawnCode > level.availableColorCount) ||
                (specialSelected && (int)selectedFruit > level.availableColorCount))
                selectedSpawnCode = 1;

            EditorGUILayout.BeginHorizontal();
            DrawSpawnPaletteButton(0, "Auto\nGenerator", AutoColor);
            for (int code = 1; code <= level.availableColorCount; code++)
                DrawSpawnPaletteButton(code, $"{code}\n{(BlockColor)code}", GetColor(code));
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Block đặc biệt", GUILayout.Width(100f));
            selectedSpecialColorCode = EditorGUILayout.IntSlider(selectedSpecialColorCode, 1, level.availableColorCount, GUILayout.Width(220f));
            BlockColor color = (BlockColor)Mathf.Clamp(selectedSpecialColorCode, 1, level.availableColorCount);
            DrawSpawnPaletteButton(SpecialBlockCode.Encode(SpecialBlockType.StripedHorizontal, color), "Sọc ngang", new Color(1f,.84f,.35f));
            DrawSpawnPaletteButton(SpecialBlockCode.Encode(SpecialBlockType.StripedVertical, color), "Sọc dọc", new Color(1f,.69f,.24f));
            DrawSpawnPaletteButton(SpecialBlockCode.Encode(SpecialBlockType.Wrapped, color), "Kẹo bọc", new Color(.13f,.76f,.82f));
            DrawSpawnPaletteButton(SpecialBlockCode.Encode(SpecialBlockType.ColorBomb, color), "Bom màu", new Color(.4f,.2f,.12f));
            EditorGUILayout.EndHorizontal();
        }

        private void DrawSpawnPaletteButton(int code, string label, Color color)
        {
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = color;
            bool isSelected = GUILayout.Toggle(selectedSpawnCode == code, label, "Button", GUILayout.Width(78f), GUILayout.Height(42f));
            GUI.backgroundColor = previous;
            if (isSelected) selectedSpawnCode = code;
        }

        private void DrawSpawnLayerGrid(LevelDefinition level, SpawnLayerDefinition layer)
        {
            layer.EnsureSize();
            float gridWidth = level.boardWidth * CellSize;
            Rect container = GUILayoutUtility.GetRect(gridWidth, CellSize + 42f, GUILayout.ExpandWidth(false));
            GUI.Label(new Rect(container.x, container.y, gridWidth, 20f),
                $"LỚP {selectedSpawnLayerIndex + 1}: block mới kế tiếp của từng cột", EditorStyles.centeredGreyMiniLabel);
            for (int x = 0; x < level.boardWidth; x++)
            {
                int code = layer.GetCode(x);
                Rect columnLabel = new Rect(container.x + x * CellSize, container.y + 20f, CellSize - 3f, 18f);
                GUI.Label(columnLabel, $"C{x}", EditorStyles.centeredGreyMiniLabel);
                Rect cell = new Rect(container.x + x * CellSize, container.y + 40f, CellSize - 3f, CellSize - 3f);
                Color previous = GUI.backgroundColor;
                GUI.backgroundColor = GetColor(code);
                string label = code == 0 ? "Auto" :
                    SpecialBlockCode.TryDecode(code, out SpecialBlockType specialType, out BlockColor fruitColor)
                        ? $"{ShortSpecialName(specialType)}\n{fruitColor}" : ((BlockColor)code).ToString();
                if (GUI.Button(cell, label)) PaintSpawnLayerCell(level, layer, x);
                GUI.backgroundColor = previous;
            }
        }

        private void DrawActions(LevelDefinition level)
        {
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                if (GUILayout.Button("Build Level Preview"))
                    LevelPreviewBuilder.Build(database, selectedLevelIndex);
                if (GUILayout.Button("Clear Preview"))
                    LevelPreviewBuilder.ClearAllPreviews();
                if (GUILayout.Button("Save Level"))
                    LevelSerializer.Save(database, selectedLevelIndex);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(4f);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Xóa layout về Auto (0)"))
            {
                Record("Xóa layout level");
                Array.Clear(level.gridCodes, 0, level.gridCodes.Length);
                level.useAuthoredGrid = true;
                MarkDatabaseDirty();
            }
            if (GUILayout.Button("Chuyển về tự sinh hoàn toàn"))
            {
                Record("Dùng generator cho level");
                level.useAuthoredGrid = false;
                MarkDatabaseDirty();
            }
            EditorGUILayout.EndHorizontal();
        }

        private void PaintCell(LevelDefinition level, int x, int y)
        {
            Record("Xếp block trong level");
            level.EnsureGridSize();
            level.useAuthoredGrid = true;
            bool selectedSpecial = SpecialBlockCode.TryDecode(selectedCode, out _, out BlockColor selectedFruitColor);
            if (selectedCode != 0 && selectedCode != RocketCode && !BoardObstacle.TryGetType(selectedCode, out _) &&
                (selectedSpecial ? (int)selectedFruitColor > level.availableColorCount : selectedCode > level.availableColorCount))
                selectedCode = 1;
            if (selectedCode == RocketCode)
            {
                for (int row = 0; row < LevelDatabase.GridHeight; row++)
                    if (level.GetGridCode(x, row) == RocketCode)
                        level.SetGridCode(x, row, 0);
                level.SetGridCode(x, level.boardHeight - 1, RocketCode);
            }
            else
            {
                level.SetGridCode(x, y, selectedCode);
            }
            MarkDatabaseDirty();
        }

        private void PaintSpawnLayerCell(LevelDefinition level, SpawnLayerDefinition layer, int column)
        {
            Record("Xếp block spawn kế tiếp");
            level.useAuthoredSpawnLayers = true;
            if (selectedSpawnCode < 0 ||
                (SpecialBlockCode.TryDecode(selectedSpawnCode, out _, out BlockColor spawnFruitColor)
                    ? (int)spawnFruitColor > level.availableColorCount
                    : selectedSpawnCode > level.availableColorCount))
                selectedSpawnCode = 1;
            layer.SetCode(column, selectedSpawnCode);
            MarkDatabaseDirty();
        }

        private void AddSpawnLayer(LevelDefinition level)
        {
            Record("Thêm lớp spawn");
            level.EnsureSpawnLayers();
            level.spawnLayers.Add(new SpawnLayerDefinition());
            selectedSpawnLayerIndex = level.spawnLayers.Count - 1;
            MarkDatabaseDirty();
        }

        private void DuplicateSpawnLayer(LevelDefinition level)
        {
            Record("Nhân bản lớp spawn");
            SpawnLayerDefinition source = level.spawnLayers[selectedSpawnLayerIndex];
            source.EnsureSize();
            level.spawnLayers.Insert(selectedSpawnLayerIndex + 1, new SpawnLayerDefinition
            {
                blockCodes = (int[])source.blockCodes.Clone()
            });
            selectedSpawnLayerIndex++;
            MarkDatabaseDirty();
        }

        private void DeleteSpawnLayer(LevelDefinition level)
        {
            Record("Xóa lớp spawn");
            level.spawnLayers.RemoveAt(selectedSpawnLayerIndex);
            selectedSpawnLayerIndex = Mathf.Clamp(selectedSpawnLayerIndex, 0, Mathf.Max(0, level.spawnLayers.Count - 1));
            MarkDatabaseDirty();
        }

        private void ClearSpawnLayer(LevelDefinition level)
        {
            Record("Xóa block trong lớp spawn");
            SpawnLayerDefinition layer = level.spawnLayers[selectedSpawnLayerIndex];
            layer.EnsureSize();
            Array.Clear(layer.blockCodes, 0, layer.blockCodes.Length);
            MarkDatabaseDirty();
        }

        private void AddLevel()
        {
            Record("Thêm level");
            database.levels.Add(new LevelDefinition { levelName = $"Level {database.levels.Count + 1}" });
            selectedLevelIndex = database.levels.Count - 1;
            MarkDatabaseDirty();
        }

        private void DuplicateSelectedLevel()
        {
            LevelDefinition source = GetSelectedLevel();
            Record("Nhân bản level");
            LevelDefinition copy = new LevelDefinition
            {
                levelName = $"{source.levelName} Copy",
                boardWidth = source.boardWidth,
                boardHeight = source.boardHeight,
                moves = source.moves,
                targetRockets = source.targetRockets,
                availableColorCount = source.availableColorCount,
                rocketsVisibleAtOnce = source.rocketsVisibleAtOnce,
                useAuthoredGrid = source.useAuthoredGrid,
                gridCodes = source.gridCodes == null ? new int[LevelDatabase.GridWidth * LevelDatabase.GridHeight] : (int[])source.gridCodes.Clone(),
                underlyingFruitCodes = source.underlyingFruitCodes == null ? new int[LevelDatabase.GridWidth * LevelDatabase.GridHeight] : (int[])source.underlyingFruitCodes.Clone(),
                useAuthoredSpawnLayers = source.useAuthoredSpawnLayers,
                loopAuthoredSpawnLayers = source.loopAuthoredSpawnLayers,
                useDeterministicRefill = source.useDeterministicRefill,
                spawnLayers = CloneSpawnLayers(source.spawnLayers)
            };
            database.levels.Insert(selectedLevelIndex + 1, copy);
            selectedLevelIndex++;
            MarkDatabaseDirty();
        }

        private void DeleteSelectedLevel()
        {
            if (!EditorUtility.DisplayDialog("Xóa level", $"Xóa {GetSelectedLevel().levelName}?", "Xóa", "Hủy")) return;
            Record("Xóa level");
            database.levels.RemoveAt(selectedLevelIndex);
            selectedLevelIndex = Mathf.Clamp(selectedLevelIndex, 0, Mathf.Max(0, database.levels.Count - 1));
            MarkDatabaseDirty();
        }

        private LevelDefinition GetSelectedLevel()
        {
            LevelDefinition level = database.levels[selectedLevelIndex];
            if (level != null) return level;
            Record("Khởi tạo level");
            level = new LevelDefinition { levelName = $"Level {selectedLevelIndex + 1}" };
            database.levels[selectedLevelIndex] = level;
            MarkDatabaseDirty();
            return level;
        }

        private void ValidateGridCodes(LevelDefinition level)
        {
            level.EnsureGridSize();
            for (int y = 0; y < LevelDatabase.GridHeight; y++)
            for (int x = 0; x < LevelDatabase.GridWidth; x++)
            {
                int code = level.GetGridCode(x, y);
                if (SpecialBlockCode.TryDecode(code, out _, out BlockColor specialColor))
                {
                    if ((int)specialColor > level.availableColorCount) level.SetGridCode(x, y, 0);
                }
                else if (code != RocketCode && !BoardObstacle.TryGetType(code, out _) &&
                         (code < 0 || code > level.availableColorCount)) level.SetGridCode(x, y, 0);
            }

            for (int x = 0; x < level.boardWidth; x++)
            {
                bool rocketFound = false;
                for (int y = 0; y < level.boardHeight; y++)
                {
                    if (level.GetGridCode(x, y) != RocketCode) continue;
                    level.SetGridCode(x, y, 0);
                    rocketFound = true;
                }
                if (rocketFound) level.SetGridCode(x, level.boardHeight - 1, RocketCode);
            }
        }

        private static void ValidateSpawnLayers(LevelDefinition level)
        {
            level.EnsureSpawnLayers();
            for (int layerIndex = 0; layerIndex < level.spawnLayers.Count; layerIndex++)
            {
                SpawnLayerDefinition layer = level.spawnLayers[layerIndex];
                for (int column = 0; column < LevelDatabase.GridWidth; column++)
                {
                    int code = layer.GetCode(column);
                    bool special = SpecialBlockCode.TryDecode(code, out _, out BlockColor specialColor);
                    if (special ? (int)specialColor > level.availableColorCount : code < 0 || code > level.availableColorCount)
                        layer.SetCode(column, 0);
                }
            }
        }

        private static List<SpawnLayerDefinition> CloneSpawnLayers(List<SpawnLayerDefinition> source)
        {
            List<SpawnLayerDefinition> copy = new List<SpawnLayerDefinition>();
            if (source == null) return copy;
            for (int i = 0; i < source.Count; i++)
            {
                SpawnLayerDefinition layer = source[i];
                if (layer == null)
                {
                    copy.Add(new SpawnLayerDefinition());
                    continue;
                }

                layer.EnsureSize();
                copy.Add(new SpawnLayerDefinition { blockCodes = (int[])layer.blockCodes.Clone() });
            }
            return copy;
        }

        private void EnsureDatabase()
        {
            if (database.levels != null) return;
            Record("Khởi tạo level database");
            database.levels = new List<LevelDefinition>();
            MarkDatabaseDirty();
        }

        private void Record(string action) => Undo.RecordObject(database, action);
        private void MarkDatabaseDirty() => EditorUtility.SetDirty(database);

        private static Color GetColor(int code)
        {
            if (code == 0) return AutoColor;
            if (SpecialBlockCode.TryDecode(code, out SpecialBlockType specialType, out _))
            {
                switch (specialType)
                {
                    case SpecialBlockType.StripedHorizontal: return new Color(1f, 0.84f, 0.35f);
                    case SpecialBlockType.StripedVertical: return new Color(1f, 0.69f, 0.24f);
                    case SpecialBlockType.Wrapped: return new Color(0.13f, 0.76f, 0.82f);
                    case SpecialBlockType.ColorBomb: return new Color(0.40f, 0.20f, 0.12f);
                }
            }
            if (code == RocketCode) return RocketColor;
            if (code == WoodenCrateCode) return WoodenCrateColor;
            if (code == VineLockCode) return VineLockColor;
            if (code == HoneyCode) return HoneyColor;
            if (code == FrozenIceCode) return FrozenIceColor;
            if (code == CorrosiveThornVineCode) return CorrosiveThornVineColor;
            if (code == PinkJellyCode) return PinkJellyColor;
            if (code == MossCode) return MossColor;
            if (code == LicoriceSwirlCode) return LicoriceSwirlColor;
            return code > 0 && code < BlockColors.Length ? BlockColors[code] : Color.magenta;
        }

        private static string ShortSpecialName(SpecialBlockType type)
        {
            switch (type)
            {
                case SpecialBlockType.StripedHorizontal: return "Sọc ngang";
                case SpecialBlockType.StripedVertical: return "Sọc dọc";
                case SpecialBlockType.Wrapped: return "Kẹo bọc";
                case SpecialBlockType.ColorBomb: return "Bom màu";
                default: return type.ToString();
            }
        }

        private static LevelDatabase FindDatabase()
        {
            string[] guids = AssetDatabase.FindAssets("t:LevelDatabase");
            return guids.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<LevelDatabase>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private void CreateDatabase()
        {
            const string directory = "Assets/Data";
            if (!AssetDatabase.IsValidFolder(directory)) AssetDatabase.CreateFolder("Assets", "Data");
            string path = AssetDatabase.GenerateUniqueAssetPath($"{directory}/BlockBlastLevelDatabase.asset");
            LevelDatabase created = CreateInstance<LevelDatabase>();
            AssetDatabase.CreateAsset(created, path);
            AssetDatabase.SaveAssets();
            database = created;
            Selection.activeObject = created;
        }
    }
}
