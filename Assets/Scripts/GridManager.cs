using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockBlast
{
                 
                                                        
                                            
                                                                    
                                                                           
                                              
                  
    public class GridManager : MonoBehaviour
    {
        public static GridManager Instance { get; private set; }

                                                                         
        [Header("Grid Config")]
        public int width  = 7;
        public int height = 8;
        public float spacing = 1.1f;
        public Transform gridOrigin;

        [Header("Ignition Line (Vạch Đỏ)")]
        [Tooltip("Hàng nào (tính từ đáy, 0-indexed) sẽ là Vạch Đỏ châm ngòi Rocket.")]
        public int ignitionLineRow = 2;                     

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
        [SerializeField] private GameObject ignitionLineVisualPrefab;                  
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

        [Header("Special Block Visuals")]
        [Tooltip("Assign each special sprite and adjust its size, offset, rotation, tint and draw order here.")]
        [SerializeField] private List<SpecialBlockAppearance> specialBlockAppearances = new List<SpecialBlockAppearance>();

        [Header("Booster Inventory")]
        [SerializeField, Min(0)] private int hammerBoosterCount = 3;
        [SerializeField, Min(0)] private int bombBoosterCount = 3;
        [SerializeField, Min(0)] private int extraMovesBoosterCount = 1;
        [SerializeField, Min(0)] private int shuffleBoosterCount = 1;

                                                                         
        private Block[,] grid;
        private bool isProcessing = false;
        private bool useLevelLayout = false;
        private bool isGeneratingInitialGrid = false;
        private int validMoveId = 0;
        private GameObject ignitionLineVisualInstance;
        private GameObject runtimeSceneBoard;
        private Transform runtimeObjectsRoot;
        private int[] targetColumnHeights;
        private int[] spawnLayerCursors;
        private BoardObstacle[,] obstacles;
        private Coroutine initialMatchResolveRoutine;
        private BoosterType selectedBooster = BoosterType.None;
        private SwipeTutorial tutorial;
        private static Sprite fallbackLineSprite;
        private static readonly Dictionary<string, Sprite> obstacleSpriteCache = new Dictionary<string, Sprite>();
                                                                                              
        private const float CascadeContinuationDelay = 0.06f;
        private static readonly BlockData DefaultRocketData = new BlockData
        {
            colorType = BlockColor.Rocket,
            glowColor = Color.white
        };

                                                       
        private List<Block> activeRockets = new List<Block>();

                                                                         
        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
            EnsureColorDatasInitialized();
            EnsureObstacleVisualProfiles();
            EnsureSpecialBlockAppearances();
        }

        private void OnValidate()
        {
            EnsureObstacleVisualProfiles();
            EnsureSpecialBlockAppearances();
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
                                                                                
                                                                             
            SubscribeToGameManager();
            if (GameManager.Instance == null || !GameManager.Instance.IsAtMainMenu)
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

                                                                                                       
        private void StopBoardAfterWin()
        {
            tutorial?.Dismiss();
            selectedBooster = BoosterType.None;
            StopAllCoroutines();
            initialMatchResolveRoutine = null;
            isProcessing = false;
        }

                                                                          
                             
                                                                          

        public void GenerateGrid()
        {
            tutorial?.Dismiss();
            selectedBooster = BoosterType.None;
                                                                              
            StopAllCoroutines();
            initialMatchResolveRoutine = null;
            isProcessing = true;
            GenerateGridContents();
                                                                             
                                                            
            initialMatchResolveRoutine = StartCoroutine(ResolveInitialMatchesRoutine());
        }

        private void GenerateGridContents()
        {
            ResetRuntimeBoardObjects();
            ApplyCurrentLevelBoardSize();
                                                                             
                                                                            
                                                                          
            HideSpawnPreview();
            RefreshIgnitionLineVisual();

                                                                              
                                                                                
                                                        
            if (RegisterExistingBoard()) return;

            ClearObstacles();

                                 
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
                        SpecialBlockCode.TryDecode(configuredCode, out SpecialBlockType specialType, out _);
                        Block configuredBlock = SpawnBlockAt(x, y, configuredData, null, specialType);
                        if (configuredBlock.colorType == BlockColor.Rocket)
                            activeRockets.Add(configuredBlock);
                    }
                    else if (underlyingFruitCode != 0 && TryGetBlockData(underlyingFruitCode, out BlockData underlyingFruitData) &&
                             underlyingFruitData.colorType != BlockColor.Rocket)
                    {
                        SpecialBlockCode.TryDecode(underlyingFruitCode, out SpecialBlockType underlyingSpecial, out _);
                        SpawnBlockAt(x, y, underlyingFruitData, null, underlyingSpecial);
                    }
                    else
                    {
                        SpawnNormalBlockAt(x, y);
                    }

                    if (hasObstacle)
                        SpawnObstacleAt(x, y, obstacleType);
                }
            }

                                                                              
            if (useLevelLayout)
                NormalizeConfiguredRockets();
            EnsureRocketSupportBlocks();
            SpawnRocketBlocks();

                                                   
            if (!useLevelLayout)
                ClearInitialMatches();

                                                                          
                                                                            
                                                                             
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

            LevelPreviewRoot templateRoot = sceneBoard.GetComponent<LevelPreviewRoot>();
            LevelPreviewRoot boardRoot = templateRoot;
            if (templateRoot == null)
            {
                                                                         
                                                      
                sceneBoard.SetActive(false);
                return false;
            }

                                                                               
                                                                          
                                                                             
                                                                               
                                                  
            if (GameManager.Instance == null || width == 1 ||
                templateRoot.LevelIndex != GameManager.Instance.CurrentRound - 1)
            {
                boardRoot.gameObject.SetActive(false);
                return false;
            }

            // Keep the authored scene board as an untouched template. Gameplay can
            // move or destroy its blocks, so every restart needs a fresh instance.
            runtimeSceneBoard = Instantiate(sceneBoard);
            runtimeSceneBoard.name = "LevelBoard_Runtime";
            runtimeSceneBoard.SetActive(true);
            sceneBoard.SetActive(false);
            boardRoot = runtimeSceneBoard.GetComponent<LevelPreviewRoot>();
            if (boardRoot == null)
            {
                runtimeSceneBoard.SetActive(false);
                Destroy(runtimeSceneBoard);
                runtimeSceneBoard = null;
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
                    if (SpecialBlockCode.TryDecode(code, out SpecialBlockType specialType, out _))
                        block.SetSpecialBlock(specialType, GetSpecialBlockAppearance(specialType));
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

                                                                              
                                                                            
                                                                           
            if (registeredCells != width * height)
            {
                boardRoot.gameObject.SetActive(false);
                Destroy(boardRoot.gameObject);
                runtimeSceneBoard = null;
                grid = null;
                obstacles = null;
                activeRockets.Clear();
                return false;
            }

            return true;
        }

        private void ResetRuntimeBoardObjects()
        {
            if (runtimeSceneBoard != null)
            {
                runtimeSceneBoard.SetActive(false);
                Destroy(runtimeSceneBoard);
                runtimeSceneBoard = null;
            }

            if (runtimeObjectsRoot != null)
            {
                for (int i = runtimeObjectsRoot.childCount - 1; i >= 0; i--)
                {
                    Transform child = runtimeObjectsRoot.GetChild(i);
                    child.gameObject.SetActive(false);
                    child.SetParent(null);
                    Destroy(child.gameObject);
                }
            }

            grid = null;
            obstacles = null;
            activeRockets.Clear();
            targetColumnHeights = null;
            spawnLayerCursors = null;
        }

        private Transform GetRuntimeObjectsRoot()
        {
            if (runtimeObjectsRoot == null)
            {
                GameObject root = new GameObject("RuntimeBoardObjects");
                root.transform.SetParent(transform, false);
                runtimeObjectsRoot = root.transform;
            }
            return runtimeObjectsRoot;
        }

        private static void HideSpawnPreview()
        {
                                                                           
                                                                        
            foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == "SpawnPreview")
                    root.SetActive(false);
        }

                                                                                                          
        private IEnumerator ResolveInitialMatchesRoutine()
        {
                                                                              
                                                                              
                                              
            yield return null;

            if (grid != null && (GameManager.Instance == null || !GameManager.Instance.IsGameOver))
            {
                List<Vector2Int> matches = FindAllMatches();
                if (matches.Count > 0)
                    yield return StartCoroutine(ProcessMatchesAndCascade(matches, -1, false));
            }

            isProcessing = false;
            initialMatchResolveRoutine = null;
            var game = GameManager.Instance;
            if (game != null && game.CurrentLevel != null && !game.IsGameOver)
            {
                if (tutorial == null) tutorial = gameObject.AddComponent<SwipeTutorial>();
                tutorial.Begin(this, game);
            }
        }

        private void ApplyCurrentLevelBoardSize()
        {
            if (GameManager.Instance != null)
            {
                width = Mathf.Clamp(GameManager.Instance.BoardWidth, 1, LevelDatabase.GridWidth);
                height = Mathf.Clamp(GameManager.Instance.BoardHeight, 3, LevelDatabase.GridHeight);
            }

                                                                        
            if (gridOrigin != null)
            {
                Vector3 position = gridOrigin.position;
                position.x = -((width - 1) * spacing) * 0.5f;
                position.y = -((height - 1) * spacing) * 0.5f;
                gridOrigin.position = position;
            }
        }

                                                                                 
                                                                                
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
            BlockData data = TryGetAuthoredSpawnBlockData(x, out BlockData authoredData, out SpecialBlockType specialType)
                ? authoredData
                : PickSafeNormalBlockData(x, y);
            if (data == null) return null;

            Vector3? spawnPosition = spawnRow >= 0 ? GetWorldPos(x, spawnRow) : (Vector3?)null;
            Block block = SpawnBlockAt(x, y, data, spawnPosition, specialType);
            if (spawnRow >= 0)
                block.SetGridPosition(x, y, GetWorldPos(x, y));
            return block;
        }

                     
                                                                              
                                                                              
                                                     
                      
        private bool TryGetAuthoredSpawnBlockData(int column, out BlockData data, out SpecialBlockType specialType)
        {
            data = null;
            specialType = SpecialBlockType.None;
            if (isGeneratingInitialGrid || GameManager.Instance == null ||
                GameManager.Instance.CurrentLevel == null || spawnLayerCursors == null ||
                column < 0 || column >= spawnLayerCursors.Length)
                return false;

            LevelDefinition level = GameManager.Instance.CurrentLevel;
            if (!level.HasAuthoredSpawnLayers()) return false;

            int layerIndex = spawnLayerCursors[column]++;
            int code = level.GetSpawnLayerCode(layerIndex, column);
            SpecialBlockCode.TryDecode(code, out specialType, out _);
            return code != 0 && code != (int)BlockColor.Rocket && TryGetBlockData(code, out data) &&
                data.colorType != BlockColor.Rocket;
        }

        private int GenerateTargetHeight(int column, int currentHeight)
        {
            int minimum = Mathf.Clamp(minimumColumnHeight, 1, height);
            int maximum = Mathf.Clamp(maximumColumnHeight, minimum, height);

                                                                           
                                                                           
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

                     
                                                                              
                                                                              
                                                           
                      
        private BlockData PickSafeNormalBlockData(int x, int y)
        {
            List<BlockData> normalData = GetAvailableNormalData();
            if (normalData.Count == 0) return null;

            List<BlockData> safeCandidates = normalData.FindAll(data =>
                !WouldCreateMatchAt(x, y, data.colorType));

                                                                             
                                                                              
                                      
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
            if (SpecialBlockCode.TryDecode(editorCode, out _, out BlockColor fruitColor))
                editorCode = (int)fruitColor;
            data = colorDatas.Find(blockData => blockData.EditorCode == editorCode);
                                                                               
                                                                                     
            if (data == null && editorCode == (int)BlockColor.Rocket)
                data = GetRocketData();
            return data != null;
        }

                                                                                                                         
        public GameObject PreviewBlockPrefab => blockPrefab;

        public bool TryGetPreviewBlockData(int editorCode, out BlockData data) => TryGetBlockData(editorCode, out data);

        public SpecialBlockAppearance GetSpecialBlockAppearance(SpecialBlockType type)
        {
            return specialBlockAppearances.Find(entry => entry != null && entry.type == type);
        }

        public void ApplyPreviewSpecialVisual(GameObject target, SpecialBlockType type)
        {
            SpecialBlockAppearance appearance = GetSpecialBlockAppearance(type);
            if (target == null || appearance == null || appearance.sprite == null) return;

            SpriteRenderer baseRenderer = target.GetComponent<SpriteRenderer>();
            if (appearance.replaceFruitSprite && baseRenderer != null)
                baseRenderer.enabled = false;

            Transform child = target.transform.Find("Special Block Visual");
            GameObject visual = child != null ? child.gameObject : new GameObject("Special Block Visual");
            if (child == null) visual.transform.SetParent(target.transform, false);
            SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = appearance.sprite;
            renderer.color = appearance.tint;
            renderer.sortingLayerID = baseRenderer != null ? baseRenderer.sortingLayerID : 0;
            renderer.sortingOrder = appearance.sortingOrder;
            visual.transform.localPosition = new Vector3(appearance.localOffset.x, appearance.localOffset.y, -0.01f);
            visual.transform.localRotation = Quaternion.Euler(0f, 0f, appearance.rotation);
            // Preview roots already use the base fruit's world scale. Convert the special
            // sprite's target world scale back into local space so it occupies one cell.
            Block block = target.GetComponent<Block>();
            float targetScale = block != null ? block.GetVisualScaleForSprite(appearance.sprite) : 0.084f;
            float rootScale = Mathf.Max(0.0001f, Mathf.Abs(target.transform.localScale.x));
            visual.transform.localScale = Vector3.one *
                (targetScale / rootScale * Mathf.Max(0.1f, appearance.scale));
        }

        private void EnsureSpecialBlockAppearances()
        {
            if (specialBlockAppearances == null)
                specialBlockAppearances = new List<SpecialBlockAppearance>();

            foreach (SpecialBlockType type in new[]
            {
                SpecialBlockType.StripedHorizontal, SpecialBlockType.StripedVertical,
                SpecialBlockType.Wrapped, SpecialBlockType.ColorBomb
            })
            {
                SpecialBlockAppearance appearance = GetSpecialBlockAppearance(type);
                if (appearance == null)
                {
                    appearance = new SpecialBlockAppearance { type = type };
                    specialBlockAppearances.Add(appearance);
                }

                if (appearance.sprite == null)
                    appearance.sprite = Resources.Load<Sprite>(GetSpecialBlockResourcePath(type));
                if (type == SpecialBlockType.ColorBomb)
                    appearance.replaceFruitSprite = true;
                else if (type == SpecialBlockType.Wrapped && appearance.scale == 1f)
                    appearance.scale = 1.2f;
            }
        }

        private static string GetSpecialBlockResourcePath(SpecialBlockType type)
        {
            switch (type)
            {
                case SpecialBlockType.StripedHorizontal: return "SpecialBlocks/stripe_horizontal";
                case SpecialBlockType.StripedVertical: return "SpecialBlocks/stripe_vertical";
                case SpecialBlockType.Wrapped: return "SpecialBlocks/wrapped_overlay";
                case SpecialBlockType.ColorBomb: return "SpecialBlocks/color_bomb_cacao";
                default: return string.Empty;
            }
        }

        public Sprite[] GetPreviewObstacleSprites(ObstacleType type) => GetObstacleSprites(type);

        public ObstacleVisualProfile GetPreviewObstacleVisualProfile(ObstacleType type) => GetObstacleVisualProfile(type);

        private BlockData GetRocketData()
        {
            return colorDatas.Find(data => data.colorType == BlockColor.Rocket) ?? DefaultRocketData;
        }

        private void SpawnRocketBlocks()
        {
                                                                                 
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

        private Block SpawnBlockAt(int x, int y, BlockData data, Vector3? initialPosition = null,
            SpecialBlockType specialType = SpecialBlockType.None)
        {
            Vector3 spawnPos = initialPosition ?? GetWorldPos(x, y);
                                                                             
                                                                               
            GameObject obj = Instantiate(blockPrefab, spawnPos, Quaternion.identity, GetRuntimeObjectsRoot());
            obj.name = $"{data.colorType} ({x}, {y})";
            Block block = obj.GetComponent<Block>();
            AmmoType ammo = data.colorType == BlockColor.Rocket && GameManager.Instance != null
                ? GameManager.Instance.GetNextAmmoType() : data.ammoType;
            Sprite sprite = data.blockSprite != null ? data.blockSprite : GetFruitSpriteForColor(data.colorType);
            block.Initialize(x, y, data.colorType, sprite, data.glowColor, ammo);
            if (specialType != SpecialBlockType.None)
                block.SetSpecialBlock(specialType, GetSpecialBlockAppearance(specialType));
            grid[x, y] = block;
            return block;
        }

        private void SpawnObstacleAt(int x, int y, ObstacleType type)
        {
            if (obstacles == null || x < 0 || x >= width || y < 0 || y >= height) return;

            GameObject obstacleObject = new GameObject($"{type} ({x}, {y})");
            obstacleObject.transform.position = GetWorldPos(x, y);
            obstacleObject.transform.SetParent(GetRuntimeObjectsRoot(), true);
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

                                                        
                        if (x >= 2 &&
                            CanParticipateInMatch(x - 1, y) && grid[x - 1, y].colorType == grid[x, y].colorType &&
                            CanParticipateInMatch(x - 2, y) && grid[x - 2, y].colorType == grid[x, y].colorType)
                        {
                            ReplaceWithNonMatchingBlock(x, y);
                            changed = true;
                        }

                              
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
                                                                            
                                                                              
                                                                                
                                                       
            renderer.sortingOrder = 10;
            line.AddComponent<IgnitionLinePulse>();
        }

        private void RefreshIgnitionLineVisual()
        {
            if (ignitionLineVisualInstance != null && ignitionLineVisualInstance != sceneIgnitionLineVisual)
                Destroy(ignitionLineVisualInstance);

            SpawnIgnitionLineVisual();
        }

                                                                                                         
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
        internal bool IsTutorialMatch(Vector2Int from, Vector2Int to)
        {
            if (!CanParticipateInMatch(from.x, from.y) || !CanParticipateInMatch(to.x, to.y)) return false;
            // Preview only the logical exchange. No animation or move consumption.
            ref Block first = ref grid[from.x, from.y];
            ref Block second = ref grid[to.x, to.y];
            (first, second) = (second, first);
            try
            {
                var matches = FindAllMatches();
                return matches.Contains(from) || matches.Contains(to);
            }
            finally
            {
                (first, second) = (second, first);
            }
        }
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

                                                                                                      
        public bool SelectBooster(BoosterType type)
        {
            if (isProcessing || GameManager.Instance == null || GameManager.Instance.IsGameOver ||
                GameManager.Instance.IsPaused ||
                (type != BoosterType.Hammer && type != BoosterType.Bomb) || GetBoosterCount(type) <= 0)
                return false;

            selectedBooster = selectedBooster == type ? BoosterType.None : type;
            tutorial?.Dismiss();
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
                tutorial?.Dismiss();
                extraMovesBoosterCount--;
                LevelStudy.Booster();
                GameAudio.Instance?.PlayExtraMovesActivate();
                GameAudio.Instance?.PlayExtraMove();
                GameManager.Instance.AddMoves(5);
                GameFeelVFX.Instance?.PlayInstantBooster(BoosterType.ExtraMoves);
                return true;
            }

            if (type == BoosterType.Shuffle)
            {
                tutorial?.Dismiss();
                shuffleBoosterCount--;
                LevelStudy.Booster();
                GameAudio.Instance?.PlayShuffleStart();
                GameFeelVFX.Instance?.PlayInstantBooster(BoosterType.Shuffle);
                StartCoroutine(ShuffleBoardRoutine());
                return true;
            }

            return false;
        }

                                                                                            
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
                LevelStudy.Booster();
                GameAudio.Instance?.PlayHammerSwing();
                StartCoroutine(UseTargetedBoosterRoutine(booster, x, y));
                return true;
            }

            if (booster == BoosterType.Bomb && bombBoosterCount > 0)
            {
                bombBoosterCount--;
                LevelStudy.Booster();
                GameAudio.Instance?.PlayBombFuse();
                GameAudio.Instance?.PlayBomb();
                StartCoroutine(UseTargetedBoosterRoutine(booster, x, y));
                return true;
            }
            return false;
        }

                                                                          
                                                                           
                                                                          

                     
                                                     
                                                                
                      
        public void TrySwapBlocks(int originX, int originY, Vector2Int direction)
        {
            if (isProcessing) return;
            if (GameManager.Instance != null &&
                (GameManager.Instance.MovesRemaining <= 0 || GameManager.Instance.IsGameOver || GameManager.Instance.IsPaused)) return;

            int targetX = originX + direction.x;
            int targetY = originY + direction.y;

                            
            if (targetX < 0 || targetX >= width || targetY < 0 || targetY >= height) return;

            Block blockA = grid[originX, originY];
            Block blockB = grid[targetX, targetY];

            if (blockA == null || blockB == null) return;
            if (BlocksSwapAt(originX, originY) || BlocksSwapAt(targetX, targetY)) return;

                                                   
            if (blockA.colorType == BlockColor.Rocket || blockB.colorType == BlockColor.Rocket) return;

            if (tutorial != null && !tutorial.AcceptSwap(new Vector2Int(originX, originY), direction)) return;
            GameAudio.Instance?.PlayFruitSwap();
            bool swipeWasBelowIgnitionLine = originY < ignitionLineRow || targetY < ignitionLineRow;
            StartCoroutine(SwapAndCheckRoutine(
                blockA, blockB, originX, originY, targetX, targetY, swipeWasBelowIgnitionLine));
        }

        private IEnumerator SwapAndCheckRoutine(
            Block blockA, Block blockB, int ax, int ay, int bx, int by, bool swipeWasBelowIgnitionLine)
        {
            isProcessing = true;

                                        
            PerformSwap(blockA, blockB, ax, ay, bx, by);

                                           
            yield return new WaitForSeconds(0.2f);

                                                                                   
                                                                  
            validMoveId++;
            GameManager.Instance?.UseMove();
            if (IsSpecialSwap(blockA.specialType, blockB.specialType))
            {
                yield return StartCoroutine(ResolveSpecialSwap(blockA, blockB, new Vector2Int(bx, by),
                    validMoveId, swipeWasBelowIgnitionLine));
                AdvanceCorrosiveObstacles();
                GameManager.Instance?.FinalizePlayerMove();
                isProcessing = false;
                yield break;
            }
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

                                                                               
            yield return StartCoroutine(ProcessMatchesAndCascade(matches, validMoveId, swipeWasBelowIgnitionLine,
                new Vector2Int(bx, by), new Vector2Int(ax, ay)));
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

                                                                          
                                       
                                                                          

                     
                                                                              
                                                          
                      
        private List<Vector2Int> FindAllMatches(HashSet<Block> excludedBlocks = null)
        {
            HashSet<Vector2Int> matchSet = new HashSet<Vector2Int>();

                              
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
                grid[x, y].specialType != SpecialBlockType.ColorBomb &&
                (excludedBlocks == null || !excludedBlocks.Contains(grid[x, y]));
        }

        private bool BlocksSwapAt(int x, int y) => HasObstacleAt(x, y) && obstacles[x, y].BlocksSwap;
        private bool BlocksMatchAt(int x, int y) => HasObstacleAt(x, y) && obstacles[x, y].BlocksMatch;

                                                                          
                                   
                                                                          

                     
                                                                                       
                                        
                      
        private IEnumerator ProcessMatchesAndCascade(
            List<Vector2Int> matches, int moveId, bool swipeWasBelowIgnitionLine,
            Vector2Int? swapDestination = null, Vector2Int? swapOrigin = null, HashSet<Block> excludedBlocks = null)
        {
            int cascade = 1;
                                                                              
                                                                             
                                                                            
                                              
            HashSet<Block> blocksReleasedThisCascade = new HashSet<Block>();
            while (matches.Count > 0)
            {
                HashSet<Vector2Int> created = CreateMatchedSpecials(matches, swapDestination, swapOrigin);
                if (excludedBlocks != null)
                    foreach (Block deferred in excludedBlocks)
                        if (deferred != null) created.Add(new Vector2Int(deferred.gridX,deferred.gridY));
                HashSet<Vector2Int> clear = ExpandSpecialMatches(matches, created);
                if (specialBlastPlayed && GameFeelVFX.Instance != null)
                    yield return new WaitForSeconds(GameFeelVFX.Instance.SpecialBlockImpactDelay);
                GameManager.Instance?.AddScore(clear.Count * 10);

                Vector3 matchCenter = Vector3.zero;
                int visibleMatchCount = 0;

                                                     
                foreach (var pos in clear)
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

                                                                      
                matches = FindAllMatches(excludedBlocks);
                // Cascades have no new swipe direction; their stripes follow the matched run.
                swapDestination = null;
                swapOrigin = null;

                if (matches.Count > 0)
                {
                                        
                    GameManager.Instance?.AddScore(50);
                    cascade++;
                    yield return new WaitForSeconds(CascadeContinuationDelay);
                }
            }
        }

        private bool specialBlastPlayed;

        private sealed class MatchRun
        {
            public readonly List<Vector2Int> cells = new List<Vector2Int>();
            public bool horizontal;
        }

        private List<MatchRun> FindMatchRuns(HashSet<Vector2Int> matched)
        {
            List<MatchRun> runs = new List<MatchRun>();
            for (int axis = 0; axis < 2; axis++)
            {
                bool horizontal = axis == 0;
                int lines = horizontal ? height : width;
                int length = horizontal ? width : height;
                for (int line = 0; line < lines; line++)
                {
                    int index = 0;
                    while (index < length)
                    {
                        Vector2Int start = horizontal ? new Vector2Int(index, line) : new Vector2Int(line, index);
                        if (!matched.Contains(start) || !CanParticipateInMatch(start.x, start.y)) { index++; continue; }
                        BlockColor color = grid[start.x,start.y].colorType;
                        MatchRun run = new MatchRun { horizontal = horizontal };
                        while (index < length)
                        {
                            Vector2Int p = horizontal ? new Vector2Int(index, line) : new Vector2Int(line, index);
                            if (!matched.Contains(p) || !CanParticipateInMatch(p.x,p.y) || grid[p.x,p.y].colorType != color) break;
                            run.cells.Add(p);
                            index++;
                        }
                        if (run.cells.Count >= 3) runs.Add(run);
                    }
                }
            }
            return runs;
        }

        private HashSet<Vector2Int> CreateMatchedSpecials(List<Vector2Int> matches,
            Vector2Int? destination, Vector2Int? origin)
        {
            List<MatchRun> remaining = FindMatchRuns(new HashSet<Vector2Int>(matches));
            HashSet<Vector2Int> created = new HashSet<Vector2Int>();
            while (remaining.Count > 0)
            {
                List<MatchRun> group = new List<MatchRun> { remaining[0] };
                HashSet<Vector2Int> cells = new HashSet<Vector2Int>(remaining[0].cells);
                remaining.RemoveAt(0);
                // Join intersecting runs only. Adjacent matches of another color stay separate.
                bool joined;
                do
                {
                    joined = false;
                    for (int i = remaining.Count - 1; i >= 0; i--)
                    {
                        if (!remaining[i].cells.Exists(cells.Contains)) continue;
                        group.Add(remaining[i]); cells.UnionWith(remaining[i].cells);
                        remaining.RemoveAt(i); joined = true;
                    }
                } while (joined);

                MatchRun longRun = group.Find(r => r.cells.Count >= 5);
                MatchRun fourRun = group.Find(r => r.cells.Count >= 4);
                bool hasHorizontal = group.Exists(r => r.horizontal);
                bool hasVertical = group.Exists(r => !r.horizontal);
                SpecialBlockType type;
                HashSet<Vector2Int> candidates;
                if (longRun != null)
                {
                    type = SpecialBlockType.ColorBomb;
                    candidates = new HashSet<Vector2Int>(longRun.cells);
                }
                else if (hasHorizontal && hasVertical)
                {
                    type = SpecialBlockType.Wrapped;
                    candidates = cells;
                }
                else if (fourRun != null)
                {
                    bool horizontalSwipe = destination.HasValue && origin.HasValue
                        ? destination.Value.x != origin.Value.x : fourRun.horizontal;
                    type = horizontalSwipe ? SpecialBlockType.StripedHorizontal : SpecialBlockType.StripedVertical;
                    candidates = new HashSet<Vector2Int>(fourRun.cells);
                }
                else continue;

                List<Vector2Int> eligible = new List<Vector2Int>(candidates);
                eligible.RemoveAll(p => grid[p.x,p.y].specialType != SpecialBlockType.None);
                if (eligible.Count == 0) continue;
                eligible.Sort((a,b) => a.y == b.y ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
                Vector2Int at = eligible[eligible.Count / 2];
                if (destination.HasValue && eligible.Contains(destination.Value)) at = destination.Value;
                else if (origin.HasValue && eligible.Contains(origin.Value)) at = origin.Value;
                grid[at.x,at.y].SetSpecialBlock(type, GetSpecialBlockAppearance(type));
                created.Add(at);
            }
            return created;
        }

        private bool CanBeSpecialTarget(Vector2Int p) => p.x >= 0 && p.x < width && p.y >= 0 && p.y < height &&
            grid[p.x,p.y] != null && grid[p.x,p.y].colorType != BlockColor.Rocket && !BlocksMatchAt(p.x,p.y);

        private HashSet<Vector2Int> ExpandSpecialMatches(IEnumerable<Vector2Int> matches,
            HashSet<Vector2Int> preserved = null, HashSet<Vector2Int> consumed = null)
        {
            specialBlastPlayed = false;
            HashSet<Vector2Int> clear = new HashSet<Vector2Int>(matches);
            clear.RemoveWhere(p => !CanBeSpecialTarget(p) || (preserved != null && preserved.Contains(p)));
            Queue<Vector2Int> queue = new Queue<Vector2Int>(); HashSet<Vector2Int> fired = new HashSet<Vector2Int>();
            foreach (var p in clear)
                if (grid[p.x,p.y].specialType != SpecialBlockType.None && (consumed == null || !consumed.Contains(p))) queue.Enqueue(p);
            while(queue.Count>0)
            {
                Vector2Int p=queue.Dequeue(); if(!fired.Add(p)) continue;
                Block b=grid[p.x,p.y]; if(b==null) continue;
                List<Vector2Int> blast = new List<Vector2Int>(SpecialBlast(p,b.specialType,b.colorType));
                PlaySpecialBlastVfx(b.specialType, p, blast);
                foreach(var q in blast)
                {
                    if (!CanBeSpecialTarget(q) || (preserved != null && preserved.Contains(q))) continue;
                    Block hit=grid[q.x,q.y];
                    if(clear.Add(q) && hit.specialType != SpecialBlockType.None && (consumed == null || !consumed.Contains(q))) queue.Enqueue(q);
                }
            }
            return clear;
        }

        private void PlaySpecialBlastVfx(SpecialBlockType type, Vector2Int origin, IEnumerable<Vector2Int> cells)
        {
            if (GameFeelVFX.Instance == null || type == SpecialBlockType.None) return;
            List<Vector3> targets = new List<Vector3>();
            foreach (Vector2Int p in cells)
            {
                if (p.x < 0 || p.x >= width || p.y < 0 || p.y >= height || BlocksMatchAt(p.x,p.y)) continue;
                Block block = grid[p.x,p.y];
                if (block == null || block.colorType == BlockColor.Rocket) continue;
                targets.Add(GetWorldPos(p.x,p.y));
            }
            if (targets.Count == 0) return;
            GameFeelVFX.Instance.PlaySpecialBlockBlast(type, GetWorldPos(origin.x,origin.y), targets, spacing);
            specialBlastPlayed = true;
        }

        private void PlaySpecialComboVfx(SpecialBlockType first, SpecialBlockType second,
            Vector2Int center, HashSet<Vector2Int> cells)
        {
            if (first == SpecialBlockType.ColorBomb || second == SpecialBlockType.ColorBomb)
                PlaySpecialBlastVfx(SpecialBlockType.ColorBomb, center, cells);
            else if (first == SpecialBlockType.Wrapped && second == SpecialBlockType.Wrapped)
                PlaySpecialBlastVfx(SpecialBlockType.Wrapped, center, cells);
            else
            {
                // Draw each affected row/column so wider combinations show their actual reach.
                int radius = first == SpecialBlockType.Wrapped || second == SpecialBlockType.Wrapped ? 1 : 0;
                for (int offset = -radius; offset <= radius; offset++)
                {
                    {
                        var row = new List<Vector2Int>(cells).FindAll(p => p.y == center.y + offset);
                        PlaySpecialBlastVfx(SpecialBlockType.StripedHorizontal, center + Vector2Int.up * offset, row);
                    }
                    {
                        var column = new List<Vector2Int>(cells).FindAll(p => p.x == center.x + offset);
                        PlaySpecialBlastVfx(SpecialBlockType.StripedVertical, center + Vector2Int.right * offset, column);
                    }
                }
            }
        }

        private IEnumerable<Vector2Int> SpecialBlast(Vector2Int p, SpecialBlockType type, BlockColor color)
        {
            if (type == SpecialBlockType.StripedHorizontal)
            {
                for (int x = 0; x < width; x++) yield return new Vector2Int(x,p.y);
            }
            else if (type == SpecialBlockType.StripedVertical)
            {
                for (int y = 0; y < height; y++) yield return new Vector2Int(p.x,y);
            }
            else if (type == SpecialBlockType.Wrapped)
            {
                for (int x = p.x - 1; x <= p.x + 1; x++)
                    for (int y = p.y - 1; y <= p.y + 1; y++) yield return new Vector2Int(x,y);
            }
            else if (type == SpecialBlockType.ColorBomb)
            {
                foreach (Vector2Int target in GetColorTargets(color)) yield return target;
            }
        }

        private static bool IsStripe(SpecialBlockType type) =>
            type == SpecialBlockType.StripedHorizontal || type == SpecialBlockType.StripedVertical;

        private static bool IsSpecialSwap(SpecialBlockType first, SpecialBlockType second) =>
            first == SpecialBlockType.ColorBomb || second == SpecialBlockType.ColorBomb ||
            (first != SpecialBlockType.None && second != SpecialBlockType.None);

        private HashSet<Vector2Int> GetColorTargets(BlockColor color)
        {
            HashSet<Vector2Int> cells = new HashSet<Vector2Int>();
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                {
                    Vector2Int p = new Vector2Int(x,y);
                    if (CanBeSpecialTarget(p) && grid[x,y].specialType != SpecialBlockType.ColorBomb && grid[x,y].colorType == color)
                        cells.Add(p);
                }
            return cells;
        }

        private HashSet<Vector2Int> GetComboTargets(SpecialBlockType first, SpecialBlockType second, Vector2Int center)
        {
            HashSet<Vector2Int> cells = new HashSet<Vector2Int>();
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                {
                    Vector2Int p = new Vector2Int(x,y);
                    if (!CanBeSpecialTarget(p)) continue;
                    int dx = Mathf.Abs(x - center.x), dy = Mathf.Abs(y - center.y);
                    bool hit;
                    if (first == SpecialBlockType.ColorBomb && second == SpecialBlockType.ColorBomb) hit = true;
                    else if (first == SpecialBlockType.Wrapped && second == SpecialBlockType.Wrapped) hit = dx <= 2 && dy <= 2;
                    else if (IsStripe(first) && IsStripe(second)) hit = dx == 0 || dy == 0;
                    else hit = dx <= 1 || dy <= 1; // Stripe + wrapped: all three rows AND columns.
                    if (hit) cells.Add(p);
                }
            return cells;
        }

        private bool TryPickDifferentFruitColor(BlockColor firstColor, out BlockColor nextColor)
        {
            List<BlockColor> choices = new List<BlockColor>();
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                {
                    if (!CanBeSpecialTarget(new Vector2Int(x,y))) continue;
                    Block block = grid[x,y];
                    if (block.specialType != SpecialBlockType.ColorBomb && block.colorType != firstColor && !choices.Contains(block.colorType))
                        choices.Add(block.colorType);
                }
            nextColor = choices.Count > 0 ? choices[Random.Range(0,choices.Count)] : firstColor;
            return choices.Count > 0;
        }

        private IEnumerator ResolveSpecialSwap(Block a, Block b, Vector2Int center, int moveId, bool belowLine)
        {
            SpecialBlockType first = a.specialType, second = b.specialType;
            HashSet<Vector2Int> consumed = new HashSet<Vector2Int>
            {
                new Vector2Int(a.gridX,a.gridY), new Vector2Int(b.gridX,b.gridY)
            };
            bool hasBomb = first == SpecialBlockType.ColorBomb || second == SpecialBlockType.ColorBomb;
            bool twoBombs = first == SpecialBlockType.ColorBomb && second == SpecialBlockType.ColorBomb;
            Block other = first == SpecialBlockType.ColorBomb ? b : a;
            BlockColor targetColor = other.colorType;
            bool twoColorWaves = hasBomb && other.specialType == SpecialBlockType.Wrapped;
            Vector2Int bombOrigin = first == SpecialBlockType.ColorBomb
                ? new Vector2Int(a.gridX,a.gridY) : new Vector2Int(b.gridX,b.gridY);

            HashSet<Block> deferredStripes = null;
            HashSet<Vector2Int> targets;
            if (hasBomb && !twoBombs && IsStripe(other.specialType))
            {
                // The two swapped items are consumed; converted fruits remain for later turns.
                HashSet<Vector2Int> converted = GetColorTargets(targetColor);
                converted.ExceptWith(consumed);
                PlaySpecialBlastVfx(SpecialBlockType.ColorBomb,bombOrigin,converted);
                deferredStripes = new HashSet<Block>();
                foreach (Vector2Int p in converted)
                {
                    Block block = grid[p.x,p.y];
                    block.SetSpecialBlock(other.specialType,GetSpecialBlockAppearance(other.specialType));
                    deferredStripes.Add(block);
                }
                targets = new HashSet<Vector2Int>(consumed);
            }
            else
            {
                targets = hasBomb && !twoBombs ? GetColorTargets(targetColor) : GetComboTargets(first,second,center);
                targets.UnionWith(consumed);
                // The pair has one combined effect; don't fire its two ordinary effects again.
                PlaySpecialComboVfx(first,second,hasBomb ? bombOrigin : center,targets);
                targets = ExpandSpecialMatches(targets, null, consumed);
            }

            yield return StartCoroutine(ClearSpecialCellsAndRefill(targets,moveId,belowLine));
            if (twoColorWaves && TryPickDifferentFruitColor(targetColor,out BlockColor secondColor))
            {
                // Choose only after the first refill. Normal cascades wait until both waves finish.
                HashSet<Vector2Int> secondWave = GetColorTargets(secondColor);
                PlaySpecialBlastVfx(SpecialBlockType.ColorBomb,bombOrigin,secondWave);
                secondWave = ExpandSpecialMatches(secondWave);
                yield return StartCoroutine(ClearSpecialCellsAndRefill(secondWave,moveId,belowLine));
            }
            List<Vector2Int> matches = FindAllMatches(deferredStripes);
            if (matches.Count > 0)
                yield return StartCoroutine(ProcessMatchesAndCascade(matches,moveId,belowLine,null,null,deferredStripes));
        }

        private IEnumerator ClearSpecialCellsAndRefill(HashSet<Vector2Int> cells, int moveId, bool belowLine)
        {
            if (GameFeelVFX.Instance != null)
                yield return new WaitForSeconds(GameFeelVFX.Instance.SpecialBlockImpactDelay);
            int count = 0;
            Vector3 center = Vector3.zero;
            foreach (Vector2Int p in cells)
            {
                if (!CanBeSpecialTarget(p)) continue;
                Block block = grid[p.x,p.y];
                grid[p.x,p.y] = null;
                center += block.transform.position;
                count++;
                GameFeelVFX.Instance?.PlayBlockPop(block.transform.position,block.colorType);
                block.DestroyBlock();
            }
            GameManager.Instance?.AddScore(count * 10);
            if (count > 0)
            {
                GameAudio.Instance?.PlayMatch(count,1);
                GameFeelVFX.Instance?.PlayMatchComplete(center / count,count,1);
            }
            yield return StartCoroutine(ResolveBoardAfterRemoval(moveId,belowLine));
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
            // Authored boards pick the first available target in column and row order.
            // This makes a published solution replayable while preserving spread in the campaign.
            int targetIndex = GameManager.Instance?.CurrentLevel?.useDeterministicRefill == true
                ? 0
                : Random.Range(0, spreadTargets.Count);
            VineSpreadTarget target = spreadTargets[targetIndex];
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

                                                                          
                                                 
                                                                          

                     
                                                                              
                                                                           
                      
        private readonly HashSet<Vector2Int> studyRefill = new HashSet<Vector2Int>();

        private IEnumerator ResolveBoardAfterRemoval(int moveId, bool swipeWasBelowIgnitionLine)
        {
            for (int x = 0; x < width; x++)
                CollapseColumn(x);

            yield return StartCoroutine(WaitForBlocksToSettle());
            yield return StartCoroutine(EvaluateRocketStates(moveId, swipeWasBelowIgnitionLine));
            studyRefill.Clear();
            RegenerateColumnsToTargetHeight();
            if (LevelStudy.Active && studyRefill.Count > 0 && GameManager.Instance.RemainingRockets > 0)
            {
                var next = FindAllMatches();
                bool fresh = false, below = false;
                foreach (var cell in next)
                {
                    fresh |= studyRefill.Contains(cell);
                    var monkey = FindRocketInColumn(cell.x);
                    below |= monkey != null && monkey.gridY > cell.y;
                }
                LevelStudy.Refill(fresh, next.Count > 0, below);
            }
            yield return StartCoroutine(WaitForBlocksToSettle());
            GameAudio.Instance?.PlayFruitLand();
        }

                     
                                                                                 
                                                                                 
                                                      
                      
        private void CollapseColumn(int column)
        {
            List<ColumnBlock> movableNormalBlocks = new List<ColumnBlock>();
            List<ColumnBlock> lockedBlocks = new List<ColumnBlock>();
            ColumnBlock? rocket = null;

                                                                               
                                                                              
                                               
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

                                                                                 
                                                                                
                                                                  
            List<int> emptyRows = new List<int>();
            for (int row = 0; row < targetHeight; row++)
            {
                                                                              
                                                                            
                                                                              
                if (grid[column, row] == null && (rocket == null || row < rocket.gridY))
                    emptyRows.Add(row);
            }

            for (int i = 0; i < emptyRows.Count; i++)
            {
                int targetRow = emptyRows[i];
                int spawnRow = height + refillSpawnOffset + emptyRows.Count - 1 - i;
                SpawnNormalBlockAt(column, targetRow, spawnRow);
                if (LevelStudy.Active) studyRefill.Add(new Vector2Int(column, targetRow));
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

                                                                          
                                                               
                                                                          

        private IEnumerator EvaluateRocketStates(int moveId, bool swipeWasBelowIgnitionLine)
        {
            List<Block> toRemove = new List<Block>();

                                                                               
                                                                                
            foreach (Block rocket in new List<Block>(activeRockets))
            {
                if (rocket == null || !activeRockets.Contains(rocket))
                {
                    toRemove.Add(rocket);
                    continue;
                }

                int ry = rocket.gridY;                        

                if (rocket.rocketState == RocketState.Idle)
                {
                                                                            
                                                                             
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
                                                                        
                                                                            
                    if (ry < ignitionLineRow)
                    {
                                        
                        grid[rocket.gridX, rocket.gridY] = null;
                        toRemove.Add(rocket);

                                                                                
                        rocket.TriggerLaunch();
                        GameManager.Instance?.OnRocketCollected(rocket.ammoType);

                        yield return new WaitForSeconds(0.1f);                             
                    }
                }
            }

            foreach (var r in toRemove)
                activeRockets.Remove(r);

                                                                                  
                                                                                 
            if (toRemove.Count > 0)
                SpawnNextRocketIfNeeded();
        }

                                                                          
                             
                                                                          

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
            else                                                                 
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

                                               
            List<Vector2Int> cascadeMatches = FindAllMatches();
            if (cascadeMatches.Count > 0)
                yield return StartCoroutine(ProcessMatchesAndCascade(cascadeMatches, -1, false));

            isProcessing = false;
        }
    }
}
