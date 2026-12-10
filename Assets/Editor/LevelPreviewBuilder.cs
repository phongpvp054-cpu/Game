using UnityEditor;
using UnityEngine;

namespace BlockBlast.Editor
{
                                                                                                      
    public static class LevelPreviewBuilder
    {
        private const string PreviewRootName = "LevelBoard";

        public static bool Build(LevelDatabase database, int levelIndex)
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Level Preview", "Hãy thoát Play Mode trước khi build preview.", "Đóng");
                return false;
            }

            if (database == null || !database.TryGetLevel(levelIndex, out LevelDefinition level))
                return false;

            GridManager grid = UnityEngine.Object.FindObjectOfType<GridManager>();
            if (grid == null || grid.PreviewBlockPrefab == null)
            {
                EditorUtility.DisplayDialog("Level Preview", "Scene cần có GridManager với Block Prefab để build preview.", "Đóng");
                return false;
            }

            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build Level Preview");
            ClearAllPreviews();

            GameObject rootObject = CreateGameObject(PreviewRootName, null);
            LevelPreviewRoot root = rootObject.AddComponent<LevelPreviewRoot>();
            root.Configure(database, levelIndex);

            BuildBoard(level, grid, rootObject.transform);

                                                                           
                                                                             
                                         
            RemoveEditorDragonBonesClock();

            GameObject spawnPreview = CreateGameObject("SpawnPreview", null);
            LevelPreviewRoot spawnRoot = spawnPreview.AddComponent<LevelPreviewRoot>();
            spawnRoot.Configure(database, levelIndex);
            SpawnPreviewBuilder.Build(level, grid, spawnPreview.transform, CreateSpawnLayerVisual);
                                                                             
                                                                              
            spawnPreview.SetActive(false);

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(rootObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(rootObject.scene);
            Selection.activeGameObject = rootObject;
            Undo.CollapseUndoOperations(undoGroup);
            return true;
        }

        public static bool ClearAllPreviews()
        {
            LevelPreviewRoot[] previews = UnityEngine.Object.FindObjectsOfType<LevelPreviewRoot>(true);
            if (previews.Length == 0) return false;

            foreach (LevelPreviewRoot preview in previews)
                Undo.DestroyObjectImmediate(preview.gameObject);
            return true;
        }

        public static LevelPreviewRoot FindPreview(LevelDatabase database, int levelIndex)
        {
            foreach (LevelPreviewRoot preview in UnityEngine.Object.FindObjectsOfType<LevelPreviewRoot>(true))
                if (preview.Database == database && preview.LevelIndex == levelIndex && preview.name == PreviewRootName)
                    return preview;
            return null;
        }

        public static LevelPreviewRoot FindSpawnPreview(LevelDatabase database, int levelIndex)
        {
            foreach (LevelPreviewRoot preview in UnityEngine.Object.FindObjectsOfType<LevelPreviewRoot>(true))
                if (preview.Database == database && preview.LevelIndex == levelIndex && preview.name == "SpawnPreview")
                    return preview;
            return null;
        }

        public static Vector3 GetPreviewPosition(LevelDefinition level, GridManager grid, int x, int y)
        {
            Vector3 origin = grid.gridOrigin != null ? grid.gridOrigin.position : Vector3.zero;
            origin.x = -((level.boardWidth - 1) * grid.spacing) * 0.5f;
            origin.y = -((level.boardHeight - 1) * grid.spacing) * 0.5f;
            return origin + new Vector3(x * grid.spacing, y * grid.spacing, 0f);
        }

        public static bool TryGetPreviewCoordinates(LevelDefinition level, GridManager grid, Vector3 position, out int x, out int y)
        {
            Vector3 origin = GetPreviewPosition(level, grid, 0, 0);
            x = Mathf.RoundToInt((position.x - origin.x) / grid.spacing);
            y = Mathf.RoundToInt((position.y - origin.y) / grid.spacing);
            return x >= 0 && x < level.boardWidth && y >= 0 && y < level.boardHeight;
        }

        private static void BuildBoard(LevelDefinition level, GridManager grid, Transform board)
        {
            level.EnsureGridSize();
            for (int y = level.boardHeight - 1; y >= 0; y--)
            {
                GameObject row = CreateGameObject($"Row_{y}", board);
                for (int x = 0; x < level.boardWidth; x++)
                {
                    GameObject cell = CreateGameObject($"Cell_{x}_{y}", row.transform);
                    cell.transform.position = GetPreviewPosition(level, grid, x, y);
                    cell.AddComponent<LevelPreviewNode>().Configure(LevelPreviewNodeKind.Cell, level.GetGridCode(x, y), x, y);

                    int code = level.GetGridCode(x, y);
                    int obstacleCode = BoardObstacle.TryGetType(code, out _) ? code : 0;
                    int runtimeBlockCode = obstacleCode != 0
                        ? Mathf.Max((int)BlockColor.Yellow, level.GetUnderlyingFruitCode(x, y))
                        : code == 0 ? (int)BlockColor.Yellow : code;
                    cell.AddComponent<LevelCell>().Configure(x, y, runtimeBlockCode, obstacleCode);
                    if (code == (int)BlockColor.Rocket)
                    {
                        CreateRocketVisual(cell.transform, grid, x, y);
                        continue;
                    }

                    if (BoardObstacle.TryGetType(code, out ObstacleType obstacleType))
                    {
                        CreateFruitVisual(cell.transform, grid, level.GetUnderlyingFruitCode(x, y), x, y);
                        CreateObstacleVisual(cell.transform, grid, obstacleType, x, y);
                    }
                    else
                    {
                        CreateFruitVisual(cell.transform, grid, code, x, y);
                    }
                }
            }
        }

        private static void CreateRocketVisual(Transform parent, GridManager grid, int x, int y)
        {
            GameObject rocket = InstantiateExistingPrefab(grid.PreviewBlockPrefab, "Rocket", parent);
            rocket.transform.localPosition = Vector3.zero;
            rocket.transform.localRotation = Quaternion.identity;
            rocket.transform.localScale = Vector3.one;
            rocket.AddComponent<LevelPreviewNode>().Configure(LevelPreviewNodeKind.Rocket, (int)BlockColor.Rocket, x, y);
            if (grid.TryGetPreviewBlockData((int)BlockColor.Rocket, out BlockData data))
            {
                ApplyStaticPreviewSprite(rocket, data, 5, true);
            }
        }

        private static void CreateFruitVisual(Transform parent, GridManager grid, int code, int x, int y)
        {
            bool isGenerator = code == 0;
            GameObject fruit = InstantiateExistingPrefab(
                grid.PreviewBlockPrefab,
                isGenerator ? "Fruit_Auto" : $"Fruit_{code}",
                parent);
            fruit.transform.localPosition = Vector3.zero;
            fruit.transform.localRotation = Quaternion.identity;
            fruit.transform.localScale = Vector3.one;
            fruit.AddComponent<LevelPreviewNode>().Configure(
                isGenerator ? LevelPreviewNodeKind.Generator : LevelPreviewNodeKind.Fruit,
                code, x, y);

            SpriteRenderer renderer = fruit.GetComponent<SpriteRenderer>();
            if (isGenerator)
            {
                if (renderer != null) renderer.color = new Color(0.35f, 0.38f, 0.44f, 0.9f);
                ApplyRuntimeVisualScale(fruit, renderer != null ? renderer.sprite : null);
                return;
            }

            if (grid.TryGetPreviewBlockData(code, out BlockData data))
            {
                ApplyStaticPreviewSprite(fruit, data, 0, true);
                if (SpecialBlockCode.TryDecode(code, out SpecialBlockType specialType, out _))
                    grid.ApplyPreviewSpecialVisual(fruit, specialType);
            }
            else if (renderer != null)
            {
                renderer.color = Color.magenta;
            }
        }

        private static void CreateObstacleVisual(Transform parent, GridManager grid, ObstacleType type, int x, int y)
        {
            GameObject obstacle = CreateGameObject($"Obstacle_{(int)type}", parent);
            obstacle.transform.localPosition = Vector3.zero;
            obstacle.AddComponent<LevelPreviewNode>().Configure(LevelPreviewNodeKind.Obstacle, (int)type, x, y);
            BoardObstacle component = obstacle.AddComponent<BoardObstacle>();
            component.Initialize(type, grid.GetPreviewObstacleSprites(type), grid.GetPreviewObstacleVisualProfile(type));
        }

        private static GameObject CreateSpawnLayerVisual(Transform column, GridManager grid, int code, int x, int layer)
        {
            GameObject visual = InstantiateExistingPrefab(grid.PreviewBlockPrefab, $"Layer_{layer}", column);
            visual.transform.localPosition = new Vector3(0f, layer * grid.spacing, 0f);
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            visual.AddComponent<LevelPreviewNode>().Configure(
                code == 0 ? LevelPreviewNodeKind.Generator : LevelPreviewNodeKind.SpawnLayer,
                code, x, -1, layer);

            SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
            if (code == 0)
            {
                if (renderer != null) renderer.color = new Color(0.35f, 0.38f, 0.44f, 0.9f);
                return visual;
            }

            if (grid.TryGetPreviewBlockData(code, out BlockData data))
            {
                ApplyStaticPreviewSprite(visual, data, 0, true);
                if (SpecialBlockCode.TryDecode(code, out SpecialBlockType specialType, out _))
                    grid.ApplyPreviewSpecialVisual(visual, specialType);
            }
            return visual;
        }

        private static void ApplyStaticPreviewSprite(GameObject visual, BlockData data, int sortingOrder,
            bool matchRuntimeVisualScale = false)
        {
            SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
            if (renderer == null) return;

            Sprite sprite = data.blockSprite != null ? data.blockSprite : GridManager.GetFruitSpriteForColor(data.colorType);
            renderer.enabled = true;
            renderer.sprite = sprite;
            renderer.color = sprite != null ? Color.white : data.glowColor;
            renderer.sortingOrder = sortingOrder;
            if (matchRuntimeVisualScale) ApplyRuntimeVisualScale(visual, sprite);
        }

        private static void ApplyRuntimeVisualScale(GameObject visual, Sprite sprite)
        {
            Block block = visual.GetComponent<Block>();
            float scale = block != null ? block.GetVisualScaleForSprite(sprite) : 1f;
            SpriteRenderer rootRenderer = visual.GetComponent<SpriteRenderer>();
            if (rootRenderer == null || sprite == null)
            {
                visual.transform.localScale = Vector3.one;
                return;
            }

            Transform fruitTransform = visual.transform.Find("Fruit Visual");
            if (fruitTransform == null)
            {
                GameObject fruitObject = new GameObject("Fruit Visual");
                fruitTransform = fruitObject.transform;
                fruitTransform.SetParent(visual.transform, false);
            }

            SpriteRenderer fruitRenderer = fruitTransform.GetComponent<SpriteRenderer>();
            if (fruitRenderer == null) fruitRenderer = fruitTransform.gameObject.AddComponent<SpriteRenderer>();
            fruitRenderer.sprite = sprite;
            fruitRenderer.color = Color.white;
            fruitRenderer.sortingLayerID = rootRenderer.sortingLayerID;
            fruitRenderer.sortingOrder = rootRenderer.sortingOrder + 1;
            fruitTransform.localScale = Vector3.one * scale;
            rootRenderer.enabled = false;
            visual.transform.localScale = Vector3.one;
        }

        private static void RemoveEditorDragonBonesClock()
        {
            foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == "DragonBones Object")
                {
                    Undo.DestroyObjectImmediate(root);
                    return;
                }
            }
        }

        private static GameObject InstantiateExistingPrefab(GameObject prefab, string name, Transform parent)
        {
            GameObject result;
            if (prefab != null)
                result = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
            else
                result = new GameObject();

            Undo.RegisterCreatedObjectUndo(result, "Build Level Preview");
            result.name = name;
            Undo.SetTransformParent(result.transform, parent, "Build Level Preview");
            return result;
        }

        private static GameObject CreateGameObject(string name, Transform parent)
        {
            GameObject result = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(result, "Build Level Preview");
            if (parent != null) Undo.SetTransformParent(result.transform, parent, "Build Level Preview");
            return result;
        }
    }
}
