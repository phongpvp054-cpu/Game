using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockBlast
{
    /// <summary>
    /// GridManager: Trung tâm xử lý toàn bộ logic lưới.
    /// - Sinh và quản lý mảng 2D các Block.
    /// - Xử lý Swipe Swap → Match-3+ kiểm tra → Nổ → Cascade Combo.
    /// - Quản lý Vạch Đỏ (Ignition Line) và cập nhật Rocket State Machine.
    /// - Áp dụng Trọng lực & lấp đầy ô trống.
    /// </summary>
    public class GridManager : MonoBehaviour
    {
        public static GridManager Instance { get; private set; }

        // ─── Inspector Config ─────────────────────────────────────────
        [Header("Grid Config")]
        public int width  = 7;
        public int height = 8;
        public float spacing = 1.1f;
        public Transform gridOrigin;

        [Header("Ignition Line (Vạch Đỏ)")]
        [Tooltip("Hàng nào (tính từ đáy, 0-indexed) sẽ là Vạch Đỏ châm ngòi Rocket.")]
        public int ignitionLineRow = 2; // Hàng cách đáy 2 ô

        [Header("Column Refill Profile")]
        [Tooltip("Chiều cao tối thiểu của một chồng block thường.")]
        [SerializeField, Range(1, 8)] private int minimumColumnHeight = 3;
        [Tooltip("Chiều cao mục tiêu tối đa của một chồng block thường.")]
        [SerializeField, Range(1, 8)] private int maximumColumnHeight = 6;
        [Tooltip("Chênh lệch chiều cao tối đa giữa hai cột kề nhau.")]
        [SerializeField, Range(0, 8)] private int maximumNeighbourHeightDifference = 2;
        [Tooltip("Số ô phía trên bàn cờ dùng làm vùng block mới xuất hiện.")]
        [SerializeField, Range(1, 8)] private int refillSpawnOffset = 2;

        [Header("Prefabs")]
        [SerializeField] private GameObject blockPrefab;
        [SerializeField] private GameObject ignitionLineVisualPrefab; // Visual Vạch Đỏ
        [Tooltip("Ignition Line đã đặt sẵn trong Scene. Khi có reference này, runtime chỉ cập nhật vị trí/kích thước thay vì tạo visual mới.")]
        [SerializeField] private GameObject sceneIgnitionLineVisual;
        [SerializeField] private List<BlockData> colorDatas;
        [SerializeField] private int rocketsVisibleAtOnce = 2;

        [Header("Obstacle Visuals (Optional)")]
        [Tooltip("Thùng gỗ/jelly - trạng thái nguyên vẹn, còn 3 hit.")]
        [SerializeField] private Sprite woodenCrateSprite;
        [Tooltip("Thùng gỗ/jelly - trạng thái sau lần nổ đầu, còn 2 hit.")]
        [SerializeField] private Sprite woodenCrateTwoHitsSprite;
        [Tooltip("Thùng gỗ/jelly - trạng thái sau lần nổ thứ hai, còn 1 hit.")]
        [SerializeField] private Sprite woodenCrateOneHitSprite;
        [SerializeField] private Sprite vineLockSprite;
        [SerializeField] private Sprite honeySprite;
        [SerializeField] private Sprite frozenIceSprite;
        [SerializeField] private Sprite corrosiveThornVineSprite;
        [SerializeField] private Sprite pinkJellySprite;
        [SerializeField] private Sprite mossSprite;
        [SerializeField] private Sprite licoriceSwirlSprite;

        [Header("Obstacle Visual Profiles")]
        [Tooltip("Tune each obstacle's tint, opacity, size and hit/break feedback directly in the Inspector.")]
        [SerializeField] private List<ObstacleVisualProfile> obstacleVisualProfiles = ObstacleVisualProfile.CreateDefaultProfiles();

        [Header("Booster Inventory")]
        [SerializeField, Min(0)] private int hammerBoosterCount = 3;
        [SerializeField, Min(0)] private int bombBoosterCount = 3;
        [SerializeField, Min(0)] private int extraMovesBoosterCount = 1;
        [SerializeField, Min(0)] private int shuffleBoosterCount = 1;

        // ─── Runtime State ────────────────────────────────────────────
        private Block[,] grid;
        private bool isProcessing = false;
        private bool useLevelLayout = false;
        private bool isGeneratingInitialGrid = false;
        private int validMoveId = 0;
        private GameObject ignitionLineVisualInstance;
        private int[] targetColumnHeights;
        private int[] spawnLayerCursors;
        private BoardObstacle[,] obstacles;
        private Coroutine initialMatchResolveRoutine;
        private BoosterType selectedBooster = BoosterType.None;
        private static Sprite fallbackLineSprite;
        private static readonly Dictionary<string, Sprite> obstacleSpriteCache = new Dictionary<string, Sprite>();
        // A short beat keeps cascades readable without making consecutive pops feel sluggish.
        private const float CascadeContinuationDelay = 0.06f;
        private static readonly BlockData DefaultRocketData = new BlockData
        {
            colorType = BlockColor.Rocket,
            glowColor = Color.white
        };

        // Danh sách Rocket Blocks đang còn trên bàn cờ
        private List<Block> activeRockets = new List<Block>();

        // ─── Unity Lifecycle ──────────────────────────────────────────
        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
            EnsureColorDatasInitialized();
            EnsureObstacleVisualProfiles();
        }

        private void OnValidate()
        {
            EnsureObstacleVisualProfiles();
        }

        private void OnDestroy()
        {
            UnsubscribeFromGameManager();
        }

        private void OnEnable()
        {
            SubscribeToGameManager();
        }

        private void OnDisable()
        {
            UnsubscribeFromGameManager();
        }

        private void Start()
        {
            // GameManager's Awake is complete before Start, including when this
            // component was enabled before the manager during scene loading.
            SubscribeToGameManager();
            GenerateGrid();
        }

        private void SubscribeToGameManager()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.OnWin -= StopBoardAfterWin;
            GameManager.Instance.OnWin += StopBoardAfterWin;
        }

        private void UnsubscribeFromGameManager()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnWin -= StopBoardAfterWin;
        }

        /// <summary>Stops every active board-resolution routine as soon as the level is won.</summary>
        private void StopBoardAfterWin()
        {
            selectedBooster = BoosterType.None;
            StopAllCoroutines();
            initialMatchResolveRoutine = null;
            isProcessing = false;
        }

        // ═══════════════════════════════════════════════════════════════
        // Tạo & Quản lý Lưới
        // ═══════════════════════════════════════════════════════════════

        public void GenerateGrid()
        {
            // A restart replaces the board owned by any pending swap/cascade.
            StopAllCoroutines();
            initialMatchResolveRoutine = null;
            isProcessing = true;
            GenerateGridContents();
            // Both scene registration and runtime generation must settle the
            // opening board before player input is enabled.
            initialMatchResolveRoutine = StartCoroutine(ResolveInitialMatchesRoutine());
        }

        private void GenerateGridContents()
        {
            ApplyCurrentLevelBoardSize();
            // SpawnPreview is editor-only content. Hide it before attempting
            // to register the authored board so a registration fallback can
            // never leave a second oversized fruit stack visible in Play.
            HideSpawnPreview();
            RefreshIgnitionLineVisual();

            // The authored LevelBoard is the default board.  It is registered
            // instead of destroyed/re-instantiated, preserving all scene visual
            // overrides made by a designer before Play.
            if (RegisterExistingBoard()) return;

            ClearObstacles();

            // Xóa grid cũ nếu có
            if (grid != null)
            {
                for (int x = 0; x < grid.GetLength(0); x++)
                    for (int y = 0; y < grid.GetLength(1); y++)
                        if (grid[x, y] != null) Destroy(grid[x, y].gameObject);
            }

            grid = new Block[width, height];
            obstacles = new BoardObstacle[width, height];
            activeRockets.Clear();
            useLevelLayout = GameManager.Instance != null && GameManager.Instance.HasConfiguredGrid;
            targetColumnHeights = new int[width];
            spawnLayerCursors = new int[width];
            isGeneratingInitialGrid = true;

            // Authored levels keep their exact layout. Procedural levels begin
            // with a constrained skyline instead of a full rectangle.
            for (int x = 0; x < width; x++)
            {
                int targetHeight = useLevelLayout ? height : GenerateTargetHeight(x, 0);
                targetColumnHeights[x] = targetHeight;
                for (int y = 0; y < height; y++)
                {
                    if (!useLevelLayout && y >= targetHeight) continue;

                    int configuredCode = GameManager.Instance != null
                        ? GameManager.Instance.GetInitialGridCode(x, y)
                        : 0;
                    bool hasObstacle = BoardObstacle.TryGetType(configuredCode, out ObstacleType obstacleType);
                    int underlyingFruitCode = hasObstacle && GameManager.Instance != null
                        ? GameManager.Instance.GetUnderlyingFruitCode(x, y)
                        : 0;

                    if (configuredCode != 0 && TryGetBlockData(configuredCode, out BlockData configuredData))
                    {
                        Block configuredBlock = SpawnBlockAt(x, y, configuredData);
                        if (configuredBlock.colorType == BlockColor.Rocket)
                            activeRockets.Add(configuredBlock);
                    }
                    else if (underlyingFruitCode != 0 && TryGetBlockData(underlyingFruitCode, out BlockData underlyingFruitData) &&
                             underlyingFruitData.colorType != BlockColor.Rocket)
                    {
                        SpawnBlockAt(x, y, underlyingFruitData);
                    }
                    else
                    {
                        SpawnNormalBlockAt(x, y);
                    }

                    if (hasObstacle)
                        SpawnObstacleAt(x, y, obstacleType);
                }
            }

            // Chèn Rocket Blocks vào các vị trí hàng trên (phía trên Vạch Đỏ)
            if (useLevelLayout)
                NormalizeConfiguredRockets();
            EnsureRocketSupportBlocks();
            SpawnRocketBlocks();

            // Đảm bảo không có match-3 ngay từ đầu
            if (!useLevelLayout)
                ClearInitialMatches();

            // Initial board generation has always been random (except the
            // authored opening grid). The author-defined spawn queue begins
            // only after this point, when regular refill creates new blocks.
            isGeneratingInitialGrid = false;
        }

        private bool RegisterExistingBoard()
        {
            GameObject sceneBoard = null;
            foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == "LevelBoard")
                {
                    sceneBoard = root;
                    break;
                }

            if (sceneBoard == null) return false;

            LevelPreviewRoot boardRoot = sceneBoard.GetComponent<LevelPreviewRoot>();
            if (boardRoot == null)
            {
                // A broken preview must not remain as a non-interactable
                // sprite layer behind runtime blocks.
                sceneBoard.SetActive(false);
                return false;
            }

            // The serialized scene preview belongs to one authored level only.
            // Reusing Level 1's visual hierarchy after a retry or a level
            // advance leaves stale, non-interactable fruit under new runtime
            // blocks. Fall back to the current level data whenever the preview
            // does not describe the active round.
            if (GameManager.Instance == null || boardRoot.LevelIndex != GameManager.Instance.CurrentRound - 1)
            {
                boardRoot.gameObject.SetActive(false);
                return false;
            }

            grid = new Block[width, height];
            obstacles = new BoardObstacle[width, height];
            activeRockets.Clear();
            targetColumnHeights = new int[width];
            spawnLayerCursors = new int[width];
            useLevelLayout = true;

            int registeredCells = 0;
            foreach (LevelCell cell in boardRoot.GetComponentsInChildren<LevelCell>(true))
            {
                int x = cell.GridX;
                int y = cell.GridY;
                if (x < 0 || x >= width || y < 0 || y >= height || grid[x, y] != null) continue;

                Block block = cell.GetComponentInChildren<Block>(true);
                int code = cell.BlockCode;
                if (block == null || !TryGetBlockData(code == 0 ? (int)BlockColor.Yellow : code, out BlockData data))
                {
                    Debug.LogWarning($"LevelBoard cell ({x}, {y}) has no playable Block visual.", cell);
                    continue;
                }

                block.gameObject.SetActive(true);
                AmmoType ammo = data.colorType == BlockColor.Rocket && GameManager.Instance != null
                    ? GameManager.Instance.GetNextAmmoType() : data.ammoType;
                // Authored normal blocks keep their edit-mode visual exactly;
                // rockets need the runtime DragonBones monkey armature, which
                // is created by Block.Initialize rather than metadata binding.
                if (data.colorType == BlockColor.Rocket)
                {
                    Sprite rocketSprite = data.blockSprite != null
                        ? data.blockSprite
                        : GetFruitSpriteForColor(data.colorType);
                    block.Initialize(x, y, data.colorType, rocketSprite, data.glowColor, ammo);
                }
                else
                {
                    block.InitializeSceneMetadata(x, y, data.colorType, ammo);
                }
                grid[x, y] = block;
                if (data.colorType == BlockColor.Rocket) activeRockets.Add(block);

                BoardObstacle obstacle = cell.GetComponentInChildren<BoardObstacle>(true);
                if (obstacle != null && BoardObstacle.TryGetType(cell.ObstacleCode, out ObstacleType obstacleType))
                {
                    obstacle.gameObject.SetActive(true);
                    obstacle.InitializeSceneMetadata(obstacleType, GetObstacleSprites(obstacleType), GetObstacleVisualProfile(obstacleType));
                    obstacles[x, y] = obstacle;
                }
                registeredCells++;
            }

            // An authored board can be used only as a complete opening board.
            // Once blocks have been removed in a retry/session, disable the
            // stale visual hierarchy and regenerate a fresh playable grid.
            if (registeredCells != width * height)
            {
                boardRoot.gameObject.SetActive(false);
                grid = null;
                obstacles = null;
                activeRockets.Clear();
                return false;
            }

            return true;
        }

        private static void HideSpawnPreview()
        {
            // Name lookup is intentional: a stale/missing preview metadata
            // component must never keep the visual spawn queue visible.
            foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == "SpawnPreview")
                    root.SetActive(false);
        }

        /// <summary>Clears authored opening matches after all initial blocks have been created.</summary>
        private IEnumerator ResolveInitialMatchesRoutine()
        {
            // Let every spawned block finish Initialize before inspecting the
            // grid. This also keeps Start(), restart, and next-level creation
            // on the same deterministic path.
            yield return null;

            if (grid != null && (GameManager.Instance == null || !GameManager.Instance.IsGameOver))
            {
                List<Vector2Int> matches = FindAllMatches();
                if (matches.Count > 0)
                    yield return StartCoroutine(ProcessMatchesAndCascade(matches, -1, false));
            }

            isProcessing = false;
            initialMatchResolveRoutine = null;
        }

        private void ApplyCurrentLevelBoardSize()
        {
            if (GameManager.Instance != null)
            {
                width = Mathf.Clamp(GameManager.Instance.BoardWidth, 3, LevelDatabase.GridWidth);
                height = Mathf.Clamp(GameManager.Instance.BoardHeight, 3, LevelDatabase.GridHeight);
            }

            // Keep every variable-sized board centred on the playfield.
            if (gridOrigin != null)
            {
                Vector3 position = gridOrigin.position;
                position.x = -((width - 1) * spacing) * 0.5f;
                position.y = -((height - 1) * spacing) * 0.5f;
                gridOrigin.position = position;
            }
        }

        // Code 9 can be painted on any cell in the editor tool. It is normalized
        // to the top of its column before play, preserving the rocket-top rule.
        private void NormalizeConfiguredRockets()
        {
            HashSet<int> rocketColumns = new HashSet<int>();
            for (int i = activeRockets.Count - 1; i >= 0; i--)
            {
                Block rocket = activeRockets[i];
                if (rocket == null || !rocketColumns.Add(rocket.gridX))
                {
                    activeRockets.RemoveAt(i);
                    if (rocket != null)
                    {
                        grid[rocket.gridX, rocket.gridY] = null;
                        rocket.DestroyBlock();
                    }
                    continue;
                }

                if (rocket.gridY == height - 1) continue;

                int column = rocket.gridX;
                int previousY = rocket.gridY;
                if (grid[column, height - 1] != null)
                    grid[column, height - 1].DestroyBlock();

                grid[column, previousY] = null;
                grid[column, height - 1] = rocket;
                rocket.SetGridPosition(column, height - 1, GetWorldPos(column, height - 1));
                SpawnNormalBlockAt(column, previousY);
            }
        }

        private Block SpawnNormalBlockAt(int x, int y, int spawnRow = -1)
        {
            BlockData data = TryGetAuthoredSpawnBlockData(x, out BlockData authoredData)
                ? authoredData
                : PickSafeNormalBlockData(x, y);
            if (data == null) return null;

            Vector3? spawnPosition = spawnRow >= 0 ? GetWorldPos(x, spawnRow) : (Vector3?)null;
            Block block = SpawnBlockAt(x, y, data, spawnPosition);
            if (spawnRow >= 0)
                block.SetGridPosition(x, y, GetWorldPos(x, y));
            return block;
        }

        /// <summary>
        /// A spawn layer is a per-column queue. Its slot is consumed whenever
        /// that column receives a new normal block; code 0 keeps the existing
        /// random generator for that specific spawn.
        /// </summary>
        private bool TryGetAuthoredSpawnBlockData(int column, out BlockData data)
        {
            data = null;
            if (isGeneratingInitialGrid || GameManager.Instance == null ||
                GameManager.Instance.CurrentLevel == null || spawnLayerCursors == null ||
                column < 0 || column >= spawnLayerCursors.Length)
                return false;

            LevelDefinition level = GameManager.Instance.CurrentLevel;
            if (!level.HasAuthoredSpawnLayers()) return false;

            int layerIndex = spawnLayerCursors[column]++;
            int code = level.GetSpawnLayerCode(layerIndex, column);
            return code != 0 && code != (int)BlockColor.Rocket && TryGetBlockData(code, out data) &&
                data.colorType != BlockColor.Rocket;
        }

        private int GenerateTargetHeight(int column, int currentHeight)
        {
            int minimum = Mathf.Clamp(minimumColumnHeight, 1, height);
            int maximum = Mathf.Clamp(maximumColumnHeight, minimum, height);

            // The average of two rolls gives a lightweight weighted random
            // distribution: middle heights occur more often than extremes.
            int sampled = (Random.Range(minimum, maximum + 1) +
                Random.Range(minimum, maximum + 1)) / 2;
            int target = Mathf.Max(currentHeight, sampled);

            if (column > 0 && targetColumnHeights != null && column - 1 < targetColumnHeights.Length)
            {
                int neighbour = targetColumnHeights[column - 1];
                int difference = Mathf.Max(0, maximumNeighbourHeightDifference);
                target = Mathf.Clamp(target, neighbour - difference, neighbour + difference);
                target = Mathf.Max(target, currentHeight);
            }

            return Mathf.Clamp(target, currentHeight, height);
        }

        /// <summary>
        /// Chooses a normal colour that does not complete a match at the cell
        /// being filled. Refill is still varied, but it is never an unchecked
        /// random colour that starts a cascade on its own.
        /// </summary>
        private BlockData PickSafeNormalBlockData(int x, int y)
        {
            List<BlockData> normalData = GetAvailableNormalData();
            if (normalData.Count == 0) return null;

            List<BlockData> safeCandidates = normalData.FindAll(data =>
                !WouldCreateMatchAt(x, y, data.colorType));

            // With the minimum of three available colours this should not be
            // needed, but keep the board playable if an invalid configuration
            // supplies fewer colours.
            List<BlockData> candidates = safeCandidates.Count > 0 ? safeCandidates : normalData;
            return candidates[Random.Range(0, candidates.Count)];
        }

        private bool WouldCreateMatchAt(int x, int y, BlockColor color)
        {
            return
                (HasColor(x - 1, y, color) && HasColor(x - 2, y, color)) ||
                (HasColor(x - 1, y, color) && HasColor(x + 1, y, color)) ||
                (HasColor(x + 1, y, color) && HasColor(x + 2, y, color)) ||
                (HasColor(x, y - 1, color) && HasColor(x, y - 2, color)) ||
                (HasColor(x, y - 1, color) && HasColor(x, y + 1, color)) ||
                (HasColor(x, y + 1, color) && HasColor(x, y + 2, color));
        }

        private bool HasColor(int x, int y, BlockColor color)
        {
            return x >= 0 && x < width && y >= 0 && y < height &&
                grid[x, y] != null && grid[x, y].colorType == color;
        }

        private List<BlockData> GetAvailableNormalData()
        {
            List<BlockData> normalData = colorDatas.FindAll(data => data.colorType != BlockColor.Rocket);
            if (GameManager.Instance == null) return normalData;

            int count = Mathf.Min(normalData.Count, GameManager.Instance.AvailableColorCount);
            return normalData.GetRange(0, count);
        }

        private bool TryGetBlockData(int editorCode, out BlockData data)
        {
            data = colorDatas.Find(blockData => blockData.EditorCode == editorCode);
            // Rocket là objective bắt buộc của level: không phụ thuộc vào việc
            // Inspector có vô tình thiếu entry Rocket trong danh sách màu hay không.
            if (data == null && editorCode == (int)BlockColor.Rocket)
                data = GetRocketData();
            return data != null;
        }

        /// <summary>Read-only bridge used by the editor preview builder; gameplay still owns runtime spawning.</summary>
        public GameObject PreviewBlockPrefab => blockPrefab;

        public bool TryGetPreviewBlockData(int editorCode, out BlockData data) => TryGetBlockData(editorCode, out data);

        public Sprite[] GetPreviewObstacleSprites(ObstacleType type) => GetObstacleSprites(type);

        public ObstacleVisualProfile GetPreviewObstacleVisualProfile(ObstacleType type) => GetObstacleVisualProfile(type);

        private BlockData GetRocketData()
        {
            return colorDatas.Find(data => data.colorType == BlockColor.Rocket) ?? DefaultRocketData;
        }

        private void SpawnRocketBlocks()
        {
            // Every level begins with at least two rockets on different columns.
            SpawnNextRocketIfNeeded(GetRocketData());
        }

        private void SpawnNextRocketIfNeeded(BlockData rocketData = null)
        {
            if (GameManager.Instance != null &&
                (GameManager.Instance.IsGameOver || GameManager.Instance.RemainingRockets <= 0)) return;

            rocketData ??= GetRocketData();
            if (grid == null) return;

            activeRockets.RemoveAll(rocket => rocket == null);
            int remaining = GameManager.Instance != null
                ? GameManager.Instance.RemainingRockets
                : rocketsVisibleAtOnce;
            int visibleAtOnce = GameManager.Instance != null
                ? GameManager.Instance.RocketsVisibleAtOnce
                : rocketsVisibleAtOnce;
            int desiredRocketCount = Mathf.Min(visibleAtOnce, remaining, width);

            while (activeRockets.Count < desiredRocketCount)
            {
                List<int> availableColumns = new List<int>();
                for (int x = 0; x < width; x++)
                {
                    bool columnHasRocket = activeRockets.Exists(rocket => rocket != null && rocket.gridX == x);
                    // Chỉ giữ chỗ cho rocket được thiết kế sẵn (mã 9). Ô màu
                    // thường ở hàng trên vẫn phải được phép thay bằng rocket mới;
                    // nếu không level có mục tiêu > 2 sẽ kẹt ở 2/3, 2/4...
                    bool designerReservedTopCell = useLevelLayout &&
                        GameManager.Instance != null &&
                        GameManager.Instance.GetInitialGridCode(x, height - 1) == (int)BlockColor.Rocket;
                    if (!columnHasRocket && !designerReservedTopCell)
                        availableColumns.Add(x);
                }

                if (availableColumns.Count == 0) break;

                int col = availableColumns[Random.Range(0, availableColumns.Count)];
                int currentHeight = GetNormalStackHeight(col);
                int targetHeight = Mathf.Min(GenerateTargetHeight(col, currentHeight), height - 1);
                targetColumnHeights[col] = targetHeight;
                SpawnMissingNormalBlocks(col, targetHeight);

                int row = GetNormalStackHeight(col);
                if (row >= height)
                {
                    Block topBlock = grid[col, height - 1];
                    if (topBlock != null) Destroy(topBlock.gameObject);
                    row = height - 1;
                }

                Block rocket = SpawnBlockAt(col, row, rocketData);
                activeRockets.Add(rocket);
            }
        }

        private void EnsureRocketSupportBlocks()
        {
            if (grid == null || height < 2) return;

            for (int x = 0; x < width; x++)
            {
                for (int y = height - 1; y > 0; y--)
                {
                    if (grid[x, y] == null || grid[x, y].colorType != BlockColor.Rocket)
                        continue;

                    if (grid[x, y - 1] == null)
                        SpawnNormalBlockAt(x, y - 1);
                    break;
                }
            }
        }

        private Block SpawnBlockAt(int x, int y, BlockData data, Vector3? initialPosition = null)
        {
            Vector3 spawnPos = initialPosition ?? GetWorldPos(x, y);
            // Keep runtime board pieces at the scene root so every block and
            // rocket is visible directly in the Unity Hierarchy while playing.
            GameObject obj = Instantiate(blockPrefab, spawnPos, Quaternion.identity);
            obj.name = $"{data.colorType} ({x}, {y})";
            Block block = obj.GetComponent<Block>();
            AmmoType ammo = data.colorType == BlockColor.Rocket && GameManager.Instance != null
                ? GameManager.Instance.GetNextAmmoType() : data.ammoType;
            Sprite sprite = data.blockSprite != null ? data.blockSprite : GetFruitSpriteForColor(data.colorType);
            block.Initialize(x, y, data.colorType, sprite, data.glowColor, ammo);
            grid[x, y] = block;
            return block;
        }

        private void SpawnObstacleAt(int x, int y, ObstacleType type)
        {
            if (obstacles == null || x < 0 || x >= width || y < 0 || y >= height) return;

            GameObject obstacleObject = new GameObject($"{type} ({x}, {y})");
            obstacleObject.transform.position = GetWorldPos(x, y);
            BoardObstacle obstacle = obstacleObject.AddComponent<BoardObstacle>();
            obstacle.Initialize(type, GetObstacleSprites(type), GetObstacleVisualProfile(type));
            obstacles[x, y] = obstacle;
        }

        private Sprite[] GetObstacleSprites(ObstacleType type)
        {
            if (type == ObstacleType.WoodenCrate)
            {
                return new[]
                {
                    GetWoodenCrateStateSprite(0),
                    GetWoodenCrateStateSprite(1),
                    GetWoodenCrateStateSprite(2)
                };
            }

            return new[] { GetObstacleSprite(type) };
        }

        private void EnsureObstacleVisualProfiles()
        {
            if (obstacleVisualProfiles == null)
                obstacleVisualProfiles = new List<ObstacleVisualProfile>();

            foreach (ObstacleType type in new[]
            {
                ObstacleType.WoodenCrate, ObstacleType.VineLock, ObstacleType.Honey,
                ObstacleType.FrozenIce, ObstacleType.CorrosiveThornVine, ObstacleType.PinkJelly,
                ObstacleType.Moss, ObstacleType.LicoriceSwirl
            })
            {
                if (obstacleVisualProfiles.Find(profile => profile != null && profile.obstacleType == type) == null)
                    obstacleVisualProfiles.Add(ObstacleVisualProfile.CreateDefault(type));
            }
        }

        private ObstacleVisualProfile GetObstacleVisualProfile(ObstacleType type)
        {
            EnsureObstacleVisualProfiles();
            return obstacleVisualProfiles.Find(profile => profile != null && profile.obstacleType == type) ??
                ObstacleVisualProfile.CreateDefault(type);
        }


        private Sprite GetWoodenCrateStateSprite(int damageStage)
        {
            return damageStage switch
            {
                0 => woodenCrateSprite != null ? woodenCrateSprite : LoadObstacleSprite("wooden_crate_3_hits"),
                1 => woodenCrateTwoHitsSprite != null ? woodenCrateTwoHitsSprite : LoadObstacleSprite("wooden_crate_2_hits"),
                _ => woodenCrateOneHitSprite != null ? woodenCrateOneHitSprite : LoadObstacleSprite("wooden_crate_1_hit")
            };
        }

        private Sprite GetObstacleSprite(ObstacleType type) => type switch
        {
            ObstacleType.WoodenCrate => GetWoodenCrateStateSprite(0),
            ObstacleType.VineLock => vineLockSprite != null ? vineLockSprite : LoadObstacleSprite("moss"),
            ObstacleType.Honey => honeySprite != null ? honeySprite : LoadObstacleSprite("honey"),
            ObstacleType.FrozenIce => frozenIceSprite != null ? frozenIceSprite : LoadObstacleSprite("ice"),
            ObstacleType.CorrosiveThornVine => corrosiveThornVineSprite != null ? corrosiveThornVineSprite : LoadObstacleSprite("thorn_vine"),
            ObstacleType.PinkJelly => pinkJellySprite != null ? pinkJellySprite : LoadObstacleSprite("jelly"),
            ObstacleType.Moss => mossSprite != null ? mossSprite : LoadObstacleSprite("moss"),
            ObstacleType.LicoriceSwirl => licoriceSwirlSprite != null ? licoriceSwirlSprite : LoadObstacleSprite("licorice_swirl"),
            _ => null
        };

        private static Sprite LoadObstacleSprite(string name)
        {
            if (obstacleSpriteCache.TryGetValue(name, out Sprite cached) && cached != null)
                return cached;

            Sprite sprite = Resources.Load<Sprite>($"Obstacles/{name}");
            if (sprite == null)
            {
                Texture2D texture = Resources.Load<Texture2D>($"Obstacles/{name}");
                if (texture != null)
                    sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            }

            if (sprite != null) obstacleSpriteCache[name] = sprite;
            return sprite;
        }

        private void ClearObstacles()
        {
            if (obstacles == null) return;
            for (int x = 0; x < obstacles.GetLength(0); x++)
                for (int y = 0; y < obstacles.GetLength(1); y++)
                    if (obstacles[x, y] != null)
                        Destroy(obstacles[x, y].gameObject);
            obstacles = null;
        }

        private bool HasObstacleAt(int x, int y)
        {
            return obstacles != null && x >= 0 && x < width && y >= 0 && y < height && obstacles[x, y] != null;
        }

        private static string AudioObstacleName(ObstacleType type)
        {
            switch (type)
            {
                case ObstacleType.WoodenCrate: return "Crate";
                case ObstacleType.FrozenIce: return "Ice";
                case ObstacleType.Honey: return "Honey";
                case ObstacleType.PinkJelly: return "Jelly";
                case ObstacleType.Moss: return "Moss";
                case ObstacleType.VineLock:
                case ObstacleType.CorrosiveThornVine: return "Vine";
                case ObstacleType.LicoriceSwirl: return "Licorice";
                default: return "Crate";
            }
        }

        /// <summary>Applies one hit to an obstacle. A booster stops at the obstacle even if that hit clears it.</summary>
        private bool HitObstacleAt(int x, int y, HashSet<Block> releasedBlocks = null)
        {
            if (!HasObstacleAt(x, y)) return false;

            BoardObstacle obstacle = obstacles[x, y];
            Block coveredBlock = grid[x, y];
            ObstacleVisualProfile visualProfile = obstacle.VisualProfile;
            bool cleared = obstacle.AbsorbHit();
            GameAudio.Instance?.PlayObstacleHit(AudioObstacleName(obstacle.Type), cleared);
            if (cleared)
            {
                obstacles[x, y] = null;
                if (coveredBlock != null)
                    releasedBlocks?.Add(coveredBlock);
                GameFeelVFX.Instance?.PlayObstacleBreak(GetWorldPos(x, y), visualProfile);
            }
            return true;
        }

        private static Dictionary<BlockColor, Sprite> fruitSpriteCache = new Dictionary<BlockColor, Sprite>();

        public static Sprite GetFruitSpriteForColor(BlockColor color)
        {
            if (color == BlockColor.Rocket) return null;
            if (fruitSpriteCache.TryGetValue(color, out Sprite cached) && cached != null)
                return cached;

            int index = (int)color;
            Sprite fruit = Resources.Load<Sprite>($"Fruits/fruit_{index}");
            if (fruit == null)
            {
                Sprite[] allFruits = Resources.LoadAll<Sprite>("Fruits");
                if (allFruits != null && allFruits.Length > 0)
                {
                    int idx = Mathf.Abs((index - 1) % allFruits.Length);
                    fruit = allFruits[idx];
                }
            }

            if (fruit != null)
            {
                fruitSpriteCache[color] = fruit;
            }
            return fruit;
        }

        private void EnsureColorDatasInitialized()
        {
            if (colorDatas == null) colorDatas = new List<BlockData>();

            BlockColor[] colors = new BlockColor[]
            {
                BlockColor.Yellow, BlockColor.Red, BlockColor.Purple, BlockColor.Silver,
                BlockColor.Blue, BlockColor.Green, BlockColor.Orange, BlockColor.Pink
            };

            Color[] defaultGlows = new Color[]
            {
                new Color(1f, 0.85f, 0.2f),
                new Color(0.95f, 0.25f, 0.25f),
                new Color(0.7f, 0.3f, 0.9f),
                new Color(0.8f, 0.85f, 0.9f),
                new Color(0.2f, 0.6f, 1f),
                new Color(0.25f, 0.85f, 0.4f),
                new Color(1f, 0.55f, 0.15f),
                new Color(1f, 0.4f, 0.7f)
            };

            AmmoType[] defaultAmmos = new AmmoType[]
            {
                AmmoType.ArmorPiercing, AmmoType.Incendiary, AmmoType.Frost, AmmoType.Recovery,
                AmmoType.Emp, AmmoType.Acid, AmmoType.Cluster, AmmoType.BlackHole
            };

            for (int i = 0; i < colors.Length; i++)
            {
                BlockColor c = colors[i];
                BlockData existing = colorDatas.Find(d => d.colorType == c);
                Sprite fruitSprite = GetFruitSpriteForColor(c);

                if (existing == null)
                {
                    existing = new BlockData
                    {
                        colorType = c,
                        ammoType = defaultAmmos[i],
                        glowColor = defaultGlows[i],
                        blockSprite = fruitSprite
                    };
                    colorDatas.Add(existing);
                }
                else if (existing.blockSprite == null && fruitSprite != null)
                {
                    existing.blockSprite = fruitSprite;
                }
            }
        }

        /// <summary>
        /// Sau khi sinh lưới, xóa bỏ các bộ Match-3 ngẫu nhiên xuất hiện sẵn
        /// bằng cách thay thế block bị conflict.
        /// </summary>
        private void ClearInitialMatches()
        {
            bool changed = true;
            while (changed)
            {
                changed = false;
                for (int x = 0; x < width; x++)
                {
                    for (int y = 0; y < height; y++)
                    {
                        if (!CanParticipateInMatch(x, y)) continue;

                        // Ngang: kiểm tra 3 ô liên tiếp
                        if (x >= 2 &&
                            CanParticipateInMatch(x - 1, y) && grid[x - 1, y].colorType == grid[x, y].colorType &&
                            CanParticipateInMatch(x - 2, y) && grid[x - 2, y].colorType == grid[x, y].colorType)
                        {
                            ReplaceWithNonMatchingBlock(x, y);
                            changed = true;
                        }

                        // Dọc
                        if (y >= 2 &&
                            CanParticipateInMatch(x, y - 1) && grid[x, y - 1].colorType == grid[x, y].colorType &&
                            CanParticipateInMatch(x, y - 2) && grid[x, y - 2].colorType == grid[x, y].colorType)
                        {
                            ReplaceWithNonMatchingBlock(x, y);
                            changed = true;
                        }
                    }
                }
            }
        }

        private void ReplaceWithNonMatchingBlock(int x, int y)
        {
            BlockData replacement = PickSafeNormalBlockData(x, y);
            if (replacement == null) return;
            Destroy(grid[x, y].gameObject);
            SpawnBlockAt(x, y, replacement);
        }

        private void SpawnIgnitionLineVisual()
        {
            int lineRow = Mathf.Clamp(ignitionLineRow, 0, height - 1);
            Vector3 linePos = GetWorldPos(width / 2, lineRow);
            linePos.x = GetWorldPos(0, 0).x + (width - 1) * spacing / 2f;

            if (sceneIgnitionLineVisual != null)
            {
                ignitionLineVisualInstance = sceneIgnitionLineVisual;
                ignitionLineVisualInstance.SetActive(true);
                ignitionLineVisualInstance.transform.position = linePos;
                ignitionLineVisualInstance.transform.localScale = new Vector3(width * spacing, 0.012f, 1f);
                if (ignitionLineVisualInstance.GetComponent<IgnitionLinePulse>() == null)
                    ignitionLineVisualInstance.AddComponent<IgnitionLinePulse>();
                return;
            }

            if (ignitionLineVisualPrefab != null)
            {
                ignitionLineVisualInstance = Instantiate(ignitionLineVisualPrefab, linePos, Quaternion.identity);
                if (ignitionLineVisualInstance.GetComponent<IgnitionLinePulse>() == null)
                    ignitionLineVisualInstance.AddComponent<IgnitionLinePulse>();
                return;
            }

            GameObject line = new GameObject("Ignition Line");
            ignitionLineVisualInstance = line;
            line.transform.position = linePos;
            line.transform.localScale = new Vector3(width * spacing, 0.012f, 1f);

            SpriteRenderer renderer = line.AddComponent<SpriteRenderer>();
            renderer.sprite = GetFallbackLineSprite();
            renderer.color = new Color(1f, 0.3f, 0.12f);
            // The ignition line is a board marker, not a foreground effect.
            // Blocks render their backgrounds at 0 and fruit at 1, so drawing
            // the line behind them keeps it visible through empty cells without
            // cutting across the fruit/rocket visuals.
            renderer.sortingOrder = 10;
            line.AddComponent<IgnitionLinePulse>();
        }

        private void RefreshIgnitionLineVisual()
        {
            if (ignitionLineVisualInstance != null && ignitionLineVisualInstance != sceneIgnitionLineVisual)
                Destroy(ignitionLineVisualInstance);

            SpawnIgnitionLineVisual();
        }

        /// <summary>Called by the Edit Mode scene builder to keep this visual inspector-owned.</summary>
        public void ConfigureSceneIgnitionLine(GameObject visual)
        {
            sceneIgnitionLineVisual = visual;
        }

        private static Sprite GetFallbackLineSprite()
        {
            if (fallbackLineSprite != null) return fallbackLineSprite;

            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            fallbackLineSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return fallbackLineSprite;
        }

        public Vector3 GetWorldPos(int x, int y)
        {
            Vector3 origin = gridOrigin != null ? gridOrigin.position : Vector3.zero;
            return origin + new Vector3(x * spacing, y * spacing, 0f);
        }

        public bool IsProcessing() => isProcessing;
        public BoosterType SelectedBooster => selectedBooster;

        public int GetBoosterCount(BoosterType type)
        {
            switch (type)
            {
                case BoosterType.Hammer: return hammerBoosterCount;
                case BoosterType.Bomb: return bombBoosterCount;
                case BoosterType.ExtraMoves: return extraMovesBoosterCount;
                case BoosterType.Shuffle: return shuffleBoosterCount;
                default: return 0;
            }
        }

        /// <summary>Selects Hammer/Bomb for the next block tap. Selecting it again cancels.</summary>
        public bool SelectBooster(BoosterType type)
        {
            if (isProcessing || GameManager.Instance == null || GameManager.Instance.IsGameOver ||
                GameManager.Instance.IsPaused ||
                (type != BoosterType.Hammer && type != BoosterType.Bomb) || GetBoosterCount(type) <= 0)
                return false;

            selectedBooster = selectedBooster == type ? BoosterType.None : type;
            GameAudio.Instance?.PlayBoosterSelect();
            return true;
        }

        public bool TryUseInstantBooster(BoosterType type)
        {
            if (isProcessing || GameManager.Instance == null || GameManager.Instance.IsGameOver ||
                GameManager.Instance.IsPaused || GetBoosterCount(type) <= 0)
                return false;

            selectedBooster = BoosterType.None;
            if (type == BoosterType.ExtraMoves)
            {
                extraMovesBoosterCount--;
                GameAudio.Instance?.PlayExtraMovesActivate();
                GameAudio.Instance?.PlayExtraMove();
                GameManager.Instance.AddMoves(5);
                GameFeelVFX.Instance?.PlayInstantBooster(BoosterType.ExtraMoves);
                return true;
            }

            if (type == BoosterType.Shuffle)
            {
                shuffleBoosterCount--;
                GameAudio.Instance?.PlayShuffleStart();
                GameFeelVFX.Instance?.PlayInstantBooster(BoosterType.Shuffle);
                StartCoroutine(ShuffleBoardRoutine());
                return true;
            }

            return false;
        }

        /// <summary>Called by Block after a tap while Hammer or Bomb is selected.</summary>
        public bool TryUseSelectedBooster(int x, int y)
        {
            if (selectedBooster == BoosterType.None || isProcessing || grid == null ||
                GameManager.Instance == null || GameManager.Instance.IsGameOver || GameManager.Instance.IsPaused ||
                x < 0 || x >= width || y < 0 || y >= height || grid[x, y] == null)
                return false;

            BoosterType booster = selectedBooster;
            selectedBooster = BoosterType.None;
            if (booster == BoosterType.Hammer && hammerBoosterCount > 0)
            {
                hammerBoosterCount--;
                GameAudio.Instance?.PlayHammerSwing();
                StartCoroutine(UseTargetedBoosterRoutine(booster, x, y));
                return true;
            }

            if (booster == BoosterType.Bomb && bombBoosterCount > 0)
            {
                bombBoosterCount--;
                GameAudio.Instance?.PlayBombFuse();
                GameAudio.Instance?.PlayBomb();
                StartCoroutine(UseTargetedBoosterRoutine(booster, x, y));
                return true;
            }
            return false;
        }

        // ═══════════════════════════════════════════════════════════════
        // Xử lý Swap + Match-3 (điểm vào từ Block.cs khi người chơi Swipe)
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Được gọi từ Block.cs khi người chơi vuốt.
        /// direction: Vector2Int.right / left / up / down (1 ô)
        /// </summary>
        public void TrySwapBlocks(int originX, int originY, Vector2Int direction)
        {
            if (isProcessing) return;
            if (GameManager.Instance != null &&
                (GameManager.Instance.MovesRemaining <= 0 || GameManager.Instance.IsGameOver || GameManager.Instance.IsPaused)) return;

            int targetX = originX + direction.x;
            int targetY = originY + direction.y;

            // Kiểm tra biên
            if (targetX < 0 || targetX >= width || targetY < 0 || targetY >= height) return;

            Block blockA = grid[originX, originY];
            Block blockB = grid[targetX, targetY];

            if (blockA == null || blockB == null) return;
            if (BlocksSwapAt(originX, originY) || BlocksSwapAt(targetX, targetY)) return;

            // Không cho swap Rocket Block bằng tay
            if (blockA.colorType == BlockColor.Rocket || blockB.colorType == BlockColor.Rocket) return;

            GameAudio.Instance?.PlayFruitSwap();
            bool swipeWasBelowIgnitionLine = originY < ignitionLineRow || targetY < ignitionLineRow;
            StartCoroutine(SwapAndCheckRoutine(
                blockA, blockB, originX, originY, targetX, targetY, swipeWasBelowIgnitionLine));
        }

        private IEnumerator SwapAndCheckRoutine(
            Block blockA, Block blockB, int ax, int ay, int bx, int by, bool swipeWasBelowIgnitionLine)
        {
            isProcessing = true;

            // 1. Hoán đổi trong dữ liệu
            PerformSwap(blockA, blockB, ax, ay, bx, by);

            // Đợi animation di chuyển xong
            yield return new WaitForSeconds(0.2f);

            // Every legal swap is kept so the player can freely arrange the board.
            // It costs one move whether or not it starts a match.
            validMoveId++;
            GameManager.Instance?.UseMove();
            List<Vector2Int> matches = FindAllMatches();

            if (matches.Count == 0)
            {
                GameAudio.Instance?.PlayInvalidSwap();
                GameFeelVFX.Instance?.PlaySoftMove((blockA.transform.position + blockB.transform.position) * 0.5f);
                AdvanceCorrosiveObstacles();
                GameManager.Instance?.FinalizePlayerMove();
                isProcessing = false;
                yield break;
            }

            // A match starts the cascade, without spending an additional move.
            yield return StartCoroutine(ProcessMatchesAndCascade(matches, validMoveId, swipeWasBelowIgnitionLine));
            AdvanceCorrosiveObstacles();
            GameManager.Instance?.FinalizePlayerMove();

            isProcessing = false;
        }

        private void PerformSwap(Block blockA, Block blockB, int ax, int ay, int bx, int by)
        {
            grid[bx, by] = blockA;
            grid[ax, ay] = blockB;
            blockA.SetGridPosition(bx, by, GetWorldPos(bx, by));
            blockB.SetGridPosition(ax, ay, GetWorldPos(ax, ay));
        }

        // ═══════════════════════════════════════════════════════════════
        // Thuật Toán Kiểm Tra Match-3+
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Quét toàn bộ lưới, trả về danh sách tọa độ các block thỏa Match-3+
        /// (cả ngang và dọc, không bao gồm Rocket Block).
        /// </summary>
        private List<Vector2Int> FindAllMatches(HashSet<Block> excludedBlocks = null)
        {
            HashSet<Vector2Int> matchSet = new HashSet<Vector2Int>();

            // Quét hàng ngang
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width - 2; x++)
                {
                    if (!CanParticipateInMatch(x, y, excludedBlocks) || !CanParticipateInMatch(x + 1, y, excludedBlocks) || !CanParticipateInMatch(x + 2, y, excludedBlocks)) continue;
                    Block a = grid[x, y];
                    Block b = grid[x + 1, y];
                    Block c = grid[x + 2, y];
                    if (a.colorType == b.colorType && b.colorType == c.colorType)
                    {
                        matchSet.Add(new Vector2Int(x, y));
                        matchSet.Add(new Vector2Int(x + 1, y));
                        matchSet.Add(new Vector2Int(x + 2, y));
                    }
                }
            }

            // Quét hàng dọc
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height - 2; y++)
                {
                    if (!CanParticipateInMatch(x, y, excludedBlocks) || !CanParticipateInMatch(x, y + 1, excludedBlocks) || !CanParticipateInMatch(x, y + 2, excludedBlocks)) continue;
                    Block a = grid[x, y];
                    Block b = grid[x, y + 1];
                    Block c = grid[x, y + 2];
                    if (a.colorType == b.colorType && b.colorType == c.colorType)
                    {
                        matchSet.Add(new Vector2Int(x, y));
                        matchSet.Add(new Vector2Int(x, y + 1));
                        matchSet.Add(new Vector2Int(x, y + 2));
                    }
                }
            }

            return new List<Vector2Int>(matchSet);
        }

        private bool CanParticipateInMatch(int x, int y, HashSet<Block> excludedBlocks = null)
        {
            return x >= 0 && x < width && y >= 0 && y < height &&
                !BlocksMatchAt(x, y) && grid[x, y] != null && grid[x, y].colorType != BlockColor.Rocket &&
                (excludedBlocks == null || !excludedBlocks.Contains(grid[x, y]));
        }

        private bool BlocksSwapAt(int x, int y) => HasObstacleAt(x, y) && obstacles[x, y].BlocksSwap;
        private bool BlocksMatchAt(int x, int y) => HasObstacleAt(x, y) && obstacles[x, y].BlocksMatch;

        // ═══════════════════════════════════════════════════════════════
        // Xử lý Nổ → Cascade Combo
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Vòng lặp: Nổ khối → Trọng lực rơi → Kiểm tra Match mới → Lặp lại (Cascade).
        /// Cascade không tốn thêm Move.
        /// </summary>
        private IEnumerator ProcessMatchesAndCascade(
            List<Vector2Int> matches, int moveId, bool swipeWasBelowIgnitionLine)
        {
            int cascade = 1;
            // An obstacle can be removed by a neighbouring match. Its covered
            // block is revealed at that point, but must not be consumed by a
            // cascade that was already in progress; it becomes matchable on
            // the player's next move instead.
            HashSet<Block> blocksReleasedThisCascade = new HashSet<Block>();
            while (matches.Count > 0)
            {
                // Tính điểm
                GameManager.Instance?.AddScore(matches.Count * 10);

                Vector3 matchCenter = Vector3.zero;
                int visibleMatchCount = 0;

                // Nổ các block trong danh sách match
                foreach (var pos in matches)
                {
                    Block b = grid[pos.x, pos.y];
                    if (b != null)
                    {
                        matchCenter += b.transform.position;
                        visibleMatchCount++;
                        GameFeelVFX.Instance?.PlayBlockPop(b.transform.position, b.colorType);
                        grid[pos.x, pos.y] = null;
                        b.DestroyBlock();
                    }
                }

                DamageObstaclesAdjacentTo(matches, blocksReleasedThisCascade);

                if (visibleMatchCount > 0)
                {
                    GameAudio.Instance?.PlayMatch(visibleMatchCount, cascade);
                    GameFeelVFX.Instance?.PlayMatchComplete(matchCenter / visibleMatchCount, visibleMatchCount, cascade);
                }

                yield return StartCoroutine(ResolveBoardAfterRemoval(moveId, swipeWasBelowIgnitionLine));

                // Kiểm tra Match mới (Cascade Combo – không tốn Move)
                matches = FindAllMatches(blocksReleasedThisCascade);

                if (matches.Count > 0)
                {
                    // Thưởng điểm combo
                    GameManager.Instance?.AddScore(50);
                    cascade++;
                    yield return new WaitForSeconds(CascadeContinuationDelay);
                }
            }
        }

        private void DamageObstaclesAdjacentTo(
            List<Vector2Int> matchedCells, HashSet<Block> blocksReleasedThisCascade)
        {
            HashSet<Vector2Int> targets = new HashSet<Vector2Int>();
            foreach (Vector2Int cell in matchedCells)
            {
                AddDirectMatchObstacleTarget(cell.x, cell.y, targets);
                AddObstacleTarget(cell.x - 1, cell.y, targets);
                AddObstacleTarget(cell.x + 1, cell.y, targets);
                AddObstacleTarget(cell.x, cell.y - 1, targets);
                AddObstacleTarget(cell.x, cell.y + 1, targets);
            }

            foreach (Vector2Int target in targets)
                HitObstacleAt(target.x, target.y, blocksReleasedThisCascade);
        }

        private void AddObstacleTarget(int x, int y, HashSet<Vector2Int> targets)
        {
            if (HasObstacleAt(x, y))
                targets.Add(new Vector2Int(x, y));
        }

        private void AddDirectMatchObstacleTarget(int x, int y, HashSet<Vector2Int> targets)
        {
            if (HasObstacleAt(x, y) && !obstacles[x, y].BlocksMatch)
                targets.Add(new Vector2Int(x, y));
        }

        /// <summary>
        /// Each completed player move lets one vine claim an adjacent ordinary block.
        /// At most one cell spreads globally, so several vines do not snowball in one turn.
        /// </summary>
        private void AdvanceCorrosiveObstacles()
        {
            if (obstacles == null) return;

            List<VineSpreadTarget> spreadTargets = new List<VineSpreadTarget>();
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    BoardObstacle vine = obstacles[x, y];
                    if (vine == null || !vine.SpreadsToNeighbour) continue;
                    AddVineSpreadTarget(x - 1, y, vine.Type, spreadTargets);
                    AddVineSpreadTarget(x + 1, y, vine.Type, spreadTargets);
                    AddVineSpreadTarget(x, y - 1, vine.Type, spreadTargets);
                    AddVineSpreadTarget(x, y + 1, vine.Type, spreadTargets);
                }
            }

            if (spreadTargets.Count == 0) return;
            VineSpreadTarget target = spreadTargets[Random.Range(0, spreadTargets.Count)];
            SpawnObstacleAt(target.position.x, target.position.y, target.type);
        }

        private void AddVineSpreadTarget(int x, int y, ObstacleType type, List<VineSpreadTarget> targets)
        {
            if (x < 0 || x >= width || y < 0 || y >= height || HasObstacleAt(x, y)) return;
            Block block = grid[x, y];
            if (block != null && block.colorType != BlockColor.Rocket)
                targets.Add(new VineSpreadTarget(new Vector2Int(x, y), type));
        }

        private readonly struct VineSpreadTarget
        {
            public readonly Vector2Int position;
            public readonly ObstacleType type;

            public VineSpreadTarget(Vector2Int position, ObstacleType type)
            {
                this.position = position;
                this.type = type;
            }
        }

        private readonly struct ColumnBlock
        {
            public readonly Block block;
            public readonly int row;

            public ColumnBlock(Block block, int row)
            {
                this.block = block;
                this.row = row;
            }
        }

        // ═══════════════════════════════════════════════════════════════
        // Trọng lực & Lấp đầy (Gravity & Refill)
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Rocket Fun board-resolution order: collapse survivors, resolve the
        /// rocket state, then regenerate each column to its target height.
        /// </summary>
        private IEnumerator ResolveBoardAfterRemoval(int moveId, bool swipeWasBelowIgnitionLine)
        {
            for (int x = 0; x < width; x++)
                CollapseColumn(x);

            yield return StartCoroutine(WaitForBlocksToSettle());
            yield return StartCoroutine(EvaluateRocketStates(moveId, swipeWasBelowIgnitionLine));
            RegenerateColumnsToTargetHeight();
            yield return StartCoroutine(WaitForBlocksToSettle());
            GameAudio.Instance?.PlayFruitLand();
        }

        /// <summary>
        /// Collapses each free segment of a column. An intact obstacle keeps its
        /// covered block at the authored cell, so gravity cannot pull that block
        /// away or let another block pass through it.
        /// </summary>
        private void CollapseColumn(int column)
        {
            List<ColumnBlock> movableNormalBlocks = new List<ColumnBlock>();
            List<ColumnBlock> lockedBlocks = new List<ColumnBlock>();
            ColumnBlock? rocket = null;

            // Read every live block before clearing the column. Obstacle cells
            // form fixed boundaries; all other blocks compact only inside the
            // free segment where they started.
            for (int y = 0; y < height; y++)
            {
                Block block = grid[column, y];
                if (block == null) continue;

                if (IsUnderlyingBlockLockedAt(column, y))
                {
                    lockedBlocks.Add(new ColumnBlock(block, y));
                    grid[column, y] = null;
                    continue;
                }

                if (block.colorType == BlockColor.Rocket)
                {
                    if (!rocket.HasValue || block.gridY > rocket.Value.row)
                    {
                        if (rocket.HasValue)
                        {
                            activeRockets.Remove(rocket.Value.block);
                            rocket.Value.block.DestroyBlock();
                        }
                        rocket = new ColumnBlock(block, y);
                    }
                    else
                    {
                        activeRockets.Remove(block);
                        block.DestroyBlock();
                    }
                }
                else
                {
                    movableNormalBlocks.Add(new ColumnBlock(block, y));
                }

                grid[column, y] = null;
            }

            foreach (ColumnBlock locked in lockedBlocks)
                PlaceExistingBlock(column, locked.row, locked.block);

            int segmentBottom = 0;
            foreach (ColumnBlock locked in lockedBlocks)
            {
                PackColumnSegment(column, segmentBottom, locked.row - 1, movableNormalBlocks);
                segmentBottom = locked.row + 1;
            }
            PackColumnSegment(column, segmentBottom, height - 1, movableNormalBlocks);

            if (rocket.HasValue)
            {
                GetColumnSegmentBounds(rocket.Value.row, lockedBlocks, out int segmentStart, out int segmentEnd);
                int normalCount = CountBlocksInSegment(movableNormalBlocks, segmentStart, segmentEnd);
                int rocketRow = Mathf.Clamp(segmentStart + normalCount, segmentStart, segmentEnd);
                PlaceExistingBlock(column, rocketRow, rocket.Value.block);
            }
        }

        private static int CountBlocksInSegment(List<ColumnBlock> blocks, int startRow, int endRow)
        {
            int count = 0;
            foreach (ColumnBlock entry in blocks)
            {
                if (entry.row >= startRow && entry.row <= endRow)
                    count++;
            }

            return count;
        }

        private void PackColumnSegment(int column, int startRow, int endRow, List<ColumnBlock> blocks)
        {
            if (startRow > endRow) return;

            int nextRow = startRow;
            foreach (ColumnBlock entry in blocks)
            {
                if (entry.row < startRow || entry.row > endRow) continue;
                PlaceExistingBlock(column, nextRow, entry.block);
                nextRow++;
            }
        }

        private void GetColumnSegmentBounds(
            int sourceRow, List<ColumnBlock> lockedBlocks, out int startRow, out int endRow)
        {
            startRow = 0;
            endRow = height - 1;
            foreach (ColumnBlock locked in lockedBlocks)
            {
                if (locked.row < sourceRow)
                    startRow = locked.row + 1;
                else if (locked.row > sourceRow)
                {
                    endRow = locked.row - 1;
                    break;
                }
            }
        }

        private bool IsUnderlyingBlockLockedAt(int x, int y)
        {
            return HasObstacleAt(x, y) && obstacles[x, y].LocksUnderlyingBlock;
        }

        /// <summary>
        /// Chooses a target skyline, then spawns only the missing part of each
        /// stack. New blocks start above the visible board and fall into their
        /// consecutive destination cells.
        /// </summary>
        private void RegenerateColumnsToTargetHeight()
        {
            if (targetColumnHeights == null || targetColumnHeights.Length != width)
                targetColumnHeights = new int[width];

            for (int x = 0; x < width; x++)
            {
                int normalHeight = GetNormalStackHeight(x);
                int maximumNormalHeight = FindRocketInColumn(x) == null ? height : height - 1;
                int targetHeight = GetRefillTargetHeight(x, normalHeight, maximumNormalHeight);
                targetColumnHeights[x] = targetHeight;
                SpawnMissingNormalBlocks(x, targetHeight);
            }
        }

        private int GetRefillTargetHeight(int column, int currentHeight, int maximumNormalHeight)
        {
            LevelDefinition level = GameManager.Instance != null ? GameManager.Instance.CurrentLevel : null;
            if (level != null && level.useDeterministicRefill && level.HasAuthoredSpawnLayers())
                return Mathf.Max(currentHeight, maximumNormalHeight);

            return Mathf.Min(GenerateTargetHeight(column, currentHeight), maximumNormalHeight);
        }

        private int GetNormalStackHeight(int column)
        {
            int count = 0;
            for (int y = 0; y < height; y++)
                if (grid[column, y] != null && grid[column, y].colorType != BlockColor.Rocket)
                    count++;
            return count;
        }

        private Block FindRocketInColumn(int column)
        {
            for (int y = 0; y < height; y++)
                if (grid[column, y] != null && grid[column, y].colorType == BlockColor.Rocket)
                    return grid[column, y];
            return null;
        }

        private void SpawnMissingNormalBlocks(int column, int targetHeight)
        {
            Block rocket = FindRocketInColumn(column);

            // Locked obstacle cells can leave an empty slot below a fixed block.
            // Refill those real gaps rather than using the total block count as
            // a row index, which would overwrite the locked cell.
            List<int> emptyRows = new List<int>();
            for (int row = 0; row < targetHeight; row++)
            {
                // A rocket owns the top of its free segment. Refill below it,
                // including gaps under locked obstacles, but never create a
                // normal block above the rocket and change its gravity state.
                if (grid[column, row] == null && (rocket == null || row < rocket.gridY))
                    emptyRows.Add(row);
            }

            for (int i = 0; i < emptyRows.Count; i++)
            {
                int targetRow = emptyRows[i];
                int spawnRow = height + refillSpawnOffset + emptyRows.Count - 1 - i;
                SpawnNormalBlockAt(column, targetRow, spawnRow);
            }
        }

        private void PlaceExistingBlock(int column, int row, Block block)
        {
            grid[column, row] = block;
            if (block.gridX != column || block.gridY != row)
                block.SetGridPosition(column, row, GetWorldPos(column, row));
        }

        private IEnumerator WaitForBlocksToSettle()
        {
            // SetGridPosition starts its coroutine on the following frame.
            yield return null;

            bool anyBlockMoving;
            do
            {
                anyBlockMoving = false;
                for (int x = 0; x < width && !anyBlockMoving; x++)
                {
                    for (int y = 0; y < height; y++)
                    {
                        if (grid[x, y] != null && grid[x, y].IsMoving())
                        {
                            anyBlockMoving = true;
                            break;
                        }
                    }
                }

                if (anyBlockMoving)
                    yield return null;
            }
            while (anyBlockMoving);
        }

        // ═══════════════════════════════════════════════════════════════
        // Rocket State Machine: Kiểm tra sau mỗi lần trọng lực
        // ═══════════════════════════════════════════════════════════════

        private IEnumerator EvaluateRocketStates(int moveId, bool swipeWasBelowIgnitionLine)
        {
            List<Block> toRemove = new List<Block>();

            // This routine yields between launches. Iterate a snapshot because
            // another board routine can change activeRockets before it resumes.
            foreach (Block rocket in new List<Block>(activeRockets))
            {
                if (rocket == null || !activeRockets.Contains(rocket))
                {
                    toRemove.Add(rocket);
                    continue;
                }

                int ry = rocket.gridY; // y hiện tại (0 = đáy)

                if (rocket.rocketState == RocketState.Idle)
                {
                    // Landing exactly on the line is a rest point. Crossing
                    // below it keeps the original immediate-launch mechanic.
                    if (ry == ignitionLineRow)
                    {
                        rocket.SetIgnited(moveId);
                        GameAudio.Instance?.StartMonkeyOnLineLoop(rocket);
                        continue;
                    }

                    if (ry < ignitionLineRow)
                        rocket.SetIgnited(moveId);
                }
                if (rocket.rocketState == RocketState.Ignited)
                {
                    // Once the rocket has crossed below the red line it
                    // launches immediately, matching the original mechanic.
                    if (ry < ignitionLineRow)
                    {
                        // Xóa khỏi grid
                        grid[rocket.gridX, rocket.gridY] = null;
                        toRemove.Add(rocket);

                        // Kích hoạt animation Launched và thông báo GameManager
                        rocket.TriggerLaunch();
                        GameManager.Instance?.OnRocketCollected(rocket.ammoType);

                        yield return new WaitForSeconds(0.1f); // Delay nhỏ giữa các rocket
                    }
                }
            }

            foreach (var r in toRemove)
                activeRockets.Remove(r);

            // Keep feeding the board with a fresh rocket until the player reaches
            // the current level target. A new rocket always enters from the top.
            if (toRemove.Count > 0)
                SpawnNextRocketIfNeeded();
        }

        // ═══════════════════════════════════════════════════════════════
        // Booster resolution
        // ═══════════════════════════════════════════════════════════════

        private IEnumerator UseTargetedBoosterRoutine(BoosterType booster, int centerX, int centerY)
        {
            isProcessing = true;
            if (booster == BoosterType.Hammer) GameAudio.Instance?.PlayHammerImpact();
            GameFeelVFX.Instance?.PlayBooster(booster, GetWorldPos(centerX, centerY));
            HashSet<Vector2Int> targets = new HashSet<Vector2Int>();
            bool rocketWasCleared = false;

            if (booster == BoosterType.Hammer)
            {
                targets.Add(new Vector2Int(centerX, centerY));
            }
            else // Bomb clears the selected cell and its surrounding 3 x 3 area.
            {
                for (int x = centerX - 1; x <= centerX + 1; x++)
                    for (int y = centerY - 1; y <= centerY + 1; y++)
                        if (x >= 0 && x < width && y >= 0 && y < height)
                            targets.Add(new Vector2Int(x, y));
            }

            int cleared = 0;
            foreach (Vector2Int position in targets)
            {
                if (HitObstacleAt(position.x, position.y))
                {
                    cleared++;
                    continue;
                }

                Block block = grid[position.x, position.y];
                if (block == null) continue;

                grid[position.x, position.y] = null;
                cleared++;
                if (block.colorType == BlockColor.Rocket)
                {
                    rocketWasCleared = true;
                    activeRockets.Remove(block);
                    // A booster may launch any visible rocket, including one
                    // waiting on the red line.
                    if (block.rocketState == RocketState.Idle)
                        block.SetIgnited(-1);
                    block.TriggerLaunch();
                    GameManager.Instance?.OnRocketCollected(block.ammoType);
                }
                else
                {
                    GameFeelVFX.Instance?.PlayBlockPop(block.transform.position, block.colorType);
                    block.DestroyBlock();
                }
            }

            if (cleared > 0)
                GameManager.Instance?.AddScore(cleared * 10);

            yield return StartCoroutine(ResolveBoardAfterRemoval(-1, false));
            if (rocketWasCleared)
                SpawnNextRocketIfNeeded();
            List<Vector2Int> cascadeMatches = FindAllMatches();
            if (cascadeMatches.Count > 0)
                yield return StartCoroutine(ProcessMatchesAndCascade(cascadeMatches, -1, false));

            isProcessing = false;
        }

        private IEnumerator ShuffleBoardRoutine()
        {
            isProcessing = true;
            List<Block> normalBlocks = new List<Block>();
            List<BlockColor> originalColours = new List<BlockColor>();
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Block block = grid[x, y];
                    if (block == null || block.colorType == BlockColor.Rocket) continue;
                    normalBlocks.Add(block);
                    originalColours.Add(block.colorType);
                }
            }

            // Preserve the exact board silhouette and rocket positions. Reroll
            // only colours, and reject a result that auto-matches instantly.
            List<BlockColor> candidate = new List<BlockColor>(originalColours);
            bool accepted = false;
            for (int attempt = 0; attempt < 24; attempt++)
            {
                ShuffleColours(candidate);
                ApplyColours(normalBlocks, candidate);
                GameAudio.Instance?.PlayShuffleMove();
                if (FindAllMatches().Count == 0)
                {
                    accepted = true;
                    break;
                }
            }

            if (!accepted)
                ApplyColours(normalBlocks, originalColours);

            GameAudio.Instance?.PlayShuffleFinish();

            yield return null;
            isProcessing = false;
        }

        private static void ShuffleColours(List<BlockColor> colours)
        {
            for (int i = colours.Count - 1; i > 0; i--)
            {
                int swapIndex = Random.Range(0, i + 1);
                BlockColor temporary = colours[i];
                colours[i] = colours[swapIndex];
                colours[swapIndex] = temporary;
            }
        }

        private void ApplyColours(List<Block> blocks, List<BlockColor> colours)
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                BlockData data = colorDatas.Find(entry => entry.colorType == colours[i]);
                if (data == null) continue;
                Sprite sprite = data.blockSprite != null ? data.blockSprite : GetFruitSpriteForColor(data.colorType);
                blocks[i].Initialize(blocks[i].gridX, blocks[i].gridY, data.colorType, sprite, data.glowColor, data.ammoType);
            }
        }

        // ═══════════════════════════════════════════════════════════════
        // Xóa Cột (dùng cho vật phẩm hoặc công năng đặc biệt khác)
        // ═══════════════════════════════════════════════════════════════

        public void ClearColumn(int colX)
        {
            if (colX < 0 || colX >= width) return;
            StartCoroutine(ExecuteColumnClear(colX));
        }

        private IEnumerator ExecuteColumnClear(int colX)
        {
            isProcessing = true;
            GameFeelVFX.Instance?.PlayColumnClear(GetWorldPos(colX, Mathf.Max(0, height / 2)));
            for (int y = 0; y < height; y++)
            {
                if (HitObstacleAt(colX, y)) continue;
                if (grid[colX, y] != null)
                {
                    Block b = grid[colX, y];
                    grid[colX, y] = null;
                    GameFeelVFX.Instance?.PlayBlockPop(b.transform.position, b.colorType);
                    b.DestroyBlock();
                }
            }

            yield return StartCoroutine(ResolveBoardAfterRemoval(-1, false));

            // Kiểm tra Cascade sau khi xóa cột
            List<Vector2Int> cascadeMatches = FindAllMatches();
            if (cascadeMatches.Count > 0)
                yield return StartCoroutine(ProcessMatchesAndCascade(cascadeMatches, -1, false));

            isProcessing = false;
        }
    }
}
