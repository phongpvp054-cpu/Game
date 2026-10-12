using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlockBlast.Editor
{
    /// <summary>
    /// One-time safety net for projects upgraded from the runtime-only layout.
    /// When SampleScene is opened in Edit Mode without its serialized visual
    /// hierarchy, build Level 1 and save the actual scene asset immediately.
    /// </summary>
    [InitializeOnLoad]
    internal static class SampleSceneVisualBootstrap
    {
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private static bool isBuilding;

        static SampleSceneVisualBootstrap()
        {
            // Run once after a script reload/open. This only materializes the
            // missing SettingsPanel; it does not regenerate gameplay objects.
            EditorApplication.delayCall += EnsureSettingsHierarchy;
        }

        private static void EnsureSettingsHierarchy()
        {
            if (isBuilding || Application.isPlaying) return;
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != SampleScenePath) return;
            bool needsSettings = FindRoot(scene, "SettingsPanel") == null;
            bool needsHighScore = FindRoot(scene, "Canvas")?.Find("TopHUD/ScoreBoard/HighScorePanel") == null;
            if (!needsSettings && !needsHighScore) return;
            if (FindRoot(scene, "Canvas") == null || Object.FindObjectOfType<UIManager>() == null) return;

            isBuilding = true;
            try
            {
                if (needsSettings)
                    SceneVisualBuilder.BuildSettingsPanelOnly();
                if (needsHighScore)
                    SceneVisualBuilder.BuildHighScorePanelOnly();
            }
            finally
            {
                isBuilding = false;
            }
        }

        private static void EnsureScene(Scene scene)
        {
            if (isBuilding || Application.isPlaying || scene.path != SampleScenePath) return;

            LevelDatabase database = FindDatabase();
            if (database == null || Object.FindObjectOfType<GridManager>() == null) return;
            if (!database.TryGetLevel(0, out LevelDefinition level)) return;

            bool boardIsValid = HasCompleteBoard(scene, level);
            bool spawnIsValid = HasCompleteSpawnPreview(scene, level);
            bool previewNeedsRebuild = !boardIsValid || !spawnIsValid || FindRoot(scene, "DragonBones Object") != null;
            bool layoutNeedsRepair = NeedsVisualLayoutRepair(scene);
            if (!previewNeedsRebuild && !layoutNeedsRepair) return;

            isBuilding = true;
            try
            {
                SceneVisualBuilder.BuildVisualScene();
                if (previewNeedsRebuild)
                    LevelPreviewBuilder.Build(database, 0);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                isBuilding = false;
            }
        }

        private static bool HasCompleteBoard(Scene scene, LevelDefinition level)
        {
            Transform root = FindRoot(scene, "LevelBoard");
            if (root == null) return false;

            LevelCell[] cells = root.GetComponentsInChildren<LevelCell>(true);
            int expected = level.boardWidth * level.boardHeight;
            if (cells.Length != expected) return false;

            bool[,] occupied = new bool[level.boardWidth, level.boardHeight];
            foreach (LevelCell cell in cells)
            {
                int x = cell.GridX;
                int y = cell.GridY;
                if (x < 0 || x >= level.boardWidth || y < 0 || y >= level.boardHeight || occupied[x, y])
                    return false;
                occupied[x, y] = true;
            }
            return true;
        }

        private static bool HasCompleteSpawnPreview(Scene scene, LevelDefinition level)
        {
            Transform root = FindRoot(scene, "SpawnPreview");
            if (root == null) return false;

            level.EnsureSpawnLayers();
            if (root.childCount != level.boardWidth) return false;
            for (int x = 0; x < level.boardWidth; x++)
            {
                Transform column = root.Find($"Column_{x}");
                if (column == null || column.childCount != level.spawnLayers.Count) return false;
            }
            return true;
        }

        private static bool NeedsVisualLayoutRepair(Scene scene)
        {
            Transform canvas = FindRoot(scene, "Canvas");
            if (canvas == null) return true;

            foreach (RectTransform rect in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                if (Quaternion.Angle(rect.localRotation, Quaternion.identity) > 0.01f ||
                    rect.localScale.x < 0f || rect.localScale.y < 0f || rect.localScale.z < 0f)
                    return true;
            }

            Transform win = canvas.Find("WinModal");
            Transform lose = canvas.Find("LoseModal");
            if (win == null || lose == null || win.gameObject.activeSelf || lose.gameObject.activeSelf)
                return true;

            return !HasRectLayout(canvas.Find("TopHUD"), new Vector2(0f, 1f), new Vector2(1f, 1f), 200f) ||
                   !HasRectLayout(canvas.Find("BottomMessage"), new Vector2(0.05f, 0f), new Vector2(0.95f, 0f), 152f, 194f) ||
                   !HasRectLayout(canvas.Find("BoosterPanel"), new Vector2(0f, 0f), new Vector2(1f, 0f), 18f, 138f);
        }

        private static bool HasRectLayout(Transform target, Vector2 anchorMin, Vector2 anchorMax, float minY, float maxY = 0f)
        {
            RectTransform rect = target as RectTransform;
            if (rect == null || Quaternion.Angle(rect.localRotation, Quaternion.identity) > 0.01f || rect.localScale != Vector3.one)
                return false;

            if (Vector2.Distance(rect.anchorMin, anchorMin) > 0.001f || Vector2.Distance(rect.anchorMax, anchorMax) > 0.001f)
                return false;

            if (maxY <= 0f)
                return Mathf.Abs(rect.offsetMin.y + minY) < 0.01f && Mathf.Abs(rect.offsetMax.y) < 0.01f;

            return Mathf.Abs(rect.offsetMin.y - minY) < 0.01f && Mathf.Abs(rect.offsetMax.y - maxY) < 0.01f;
        }

        private static Transform FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name) return root.transform;
            return null;
        }

        private static LevelDatabase FindDatabase()
        {
            string[] guids = AssetDatabase.FindAssets("t:LevelDatabase");
            return guids.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<LevelDatabase>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
    }
}
