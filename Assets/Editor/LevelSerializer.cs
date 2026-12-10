using System;
using System.Collections.Generic;
using System.IO;
using MiniJSON;
using UnityEditor;
using UnityEngine;

namespace BlockBlast.Editor
{
                                                                                                                                    
    public static class LevelSerializer
    {
        public static bool Save(LevelDatabase database, int levelIndex)
        {
            if (Application.isPlaying || database == null || !database.TryGetLevel(levelIndex, out LevelDefinition level))
                return false;

            LevelPreviewRoot preview = LevelPreviewBuilder.FindPreview(database, levelIndex);
            GridManager grid = UnityEngine.Object.FindObjectOfType<GridManager>();
            if (preview == null || grid == null)
            {
                EditorUtility.DisplayDialog("Save Level", "Không tìm thấy LevelPreview tương ứng hoặc GridManager trong Scene.", "Đóng");
                return false;
            }

            Undo.RecordObject(database, "Save Level Preview");
            level.EnsureGridSize();
            Array.Clear(level.gridCodes, 0, level.gridCodes.Length);
            Array.Clear(level.underlyingFruitCodes, 0, level.underlyingFruitCodes.Length);

            int savedCells = SaveCells(preview, level, grid);
            int savedRockets = SaveRockets(preview, level, grid);
            SaveSpawnLayers(LevelPreviewBuilder.FindSpawnPreview(database, levelIndex), level);
            level.useAuthoredGrid = true;

            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            bool exportedJson = ExportCampaignJson(level, levelIndex);
            EditorUtility.DisplayDialog(
                "Save Level",
                $"Đã lưu {savedCells} ô và {savedRockets} Rocket vào LevelDatabase" +
                (exportedJson ? " và Docs/CampaignJson." : ". Không tìm thấy JSON mirror để cập nhật."),
                "Đóng");
            return true;
        }

        private static int SaveCells(LevelPreviewRoot preview, LevelDefinition level, GridManager grid)
        {
            int saved = 0;
            HashSet<Vector2Int> occupied = new HashSet<Vector2Int>();
            foreach (LevelCell cell in preview.GetComponentsInChildren<LevelCell>(true))
            {
                int x = cell.GridX;
                int y = cell.GridY;
                if (x < 0 || x >= level.boardWidth || y < 0 || y >= level.boardHeight) continue;

                Vector2Int coordinate = new Vector2Int(x, y);
                if (!occupied.Add(coordinate))
                {
                    Debug.LogWarning($"Level Preview has multiple cells at ({x}, {y}); only the first is saved.", cell);
                    continue;
                }

                int fruitCode = 0;
                int obstacleCode = 0;
                foreach (LevelPreviewNode content in cell.GetComponentsInChildren<LevelPreviewNode>(true))
                {
                    if (content.transform == cell.transform) continue;
                    if (content.Kind == LevelPreviewNodeKind.Fruit && IsFruitCode(content.Code)) fruitCode = content.Code;
                    if (content.Kind == LevelPreviewNodeKind.Obstacle && BoardObstacle.TryGetType(content.Code, out _)) obstacleCode = content.Code;
                }

                level.SetGridCode(x, y, obstacleCode != 0 ? obstacleCode : fruitCode);
                if (obstacleCode != 0) level.SetUnderlyingFruitCode(x, y, fruitCode);
                saved++;
            }
            return saved;
        }

        private static int SaveRockets(LevelPreviewRoot preview, LevelDefinition level, GridManager grid)
        {
            int saved = 0;
            foreach (LevelPreviewNode node in preview.GetComponentsInChildren<LevelPreviewNode>(true))
            {
                if (node.Kind != LevelPreviewNodeKind.Rocket ||
                    !LevelPreviewBuilder.TryGetPreviewCoordinates(level, grid, node.transform.position, out int x, out int y))
                    continue;

                level.SetGridCode(x, y, (int)BlockColor.Rocket);
                saved++;
            }
            return saved;
        }

        private static void SaveSpawnLayers(LevelPreviewRoot preview, LevelDefinition level)
        {
            if (preview == null) return;
            int highestLayer = -1;
            foreach (LevelPreviewNode node in preview.GetComponentsInChildren<LevelPreviewNode>(true))
                if ((node.Kind == LevelPreviewNodeKind.SpawnLayer || node.Kind == LevelPreviewNodeKind.Generator) &&
                    node.Column >= 0 && node.Column < level.boardWidth && node.Layer >= 0)
                    highestLayer = Mathf.Max(highestLayer, node.Layer);

            if (highestLayer < 0) return;
            level.spawnLayers = new List<SpawnLayerDefinition>();
            for (int layer = 0; layer <= highestLayer; layer++) level.spawnLayers.Add(new SpawnLayerDefinition());

            foreach (LevelPreviewNode node in preview.GetComponentsInChildren<LevelPreviewNode>(true))
            {
                if ((node.Kind != LevelPreviewNodeKind.SpawnLayer && node.Kind != LevelPreviewNodeKind.Generator) ||
                    node.Column < 0 || node.Column >= level.boardWidth || node.Layer < 0 || node.Layer >= level.spawnLayers.Count)
                    continue;
                level.spawnLayers[node.Layer].SetCode(node.Column, IsFruitCode(node.Code) ? node.Code : 0);
            }
            level.useAuthoredSpawnLayers = true;
        }

        private static bool ExportCampaignJson(LevelDefinition level, int levelIndex)
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Docs", "CampaignJson", $"level_{levelIndex + 1:00}.json");
            if (!File.Exists(path)) return false;

            Dictionary<string, object> json = Json.Deserialize(File.ReadAllText(path)) as Dictionary<string, object>;
            if (json == null) return false;

            json["boardWidth"] = level.boardWidth;
            json["boardHeight"] = level.boardHeight;
            json["moves"] = level.moves;
            json["targetRockets"] = level.targetRockets;
            json["rocketsVisibleAtOnce"] = level.rocketsVisibleAtOnce;
            json["availableColorCount"] = level.availableColorCount;
            json["useAuthoredGrid"] = level.useAuthoredGrid;
            json["useAuthoredSpawnLayers"] = level.useAuthoredSpawnLayers;
            json["loopAuthoredSpawnLayers"] = level.loopAuthoredSpawnLayers;
            json["useDeterministicRefill"] = level.useDeterministicRefill;
            json["gridCodes56BottomUp"] = ToJsonList(level.gridCodes);
            json["underlyingFruitCodes56BottomUp"] = ToJsonList(level.underlyingFruitCodes);
            json["gridRowsTopToBottomActiveWidth"] = CreateActiveGridRows(level);
            json["rocketColumns0Based"] = CreateRocketColumns(level);
            json["obstacles"] = CreateObstacles(level);
            json["spawnLayersBlockCodes7"] = CreateSpawnLayers(level, LevelDatabase.GridWidth);
            json["spawnLayersActiveWidth"] = CreateSpawnLayers(level, level.boardWidth);

            File.WriteAllText(path, Json.Serialize(json));
            AssetDatabase.Refresh();
            return true;
        }

        private static List<object> ToJsonList(int[] codes)
        {
            List<object> result = new List<object>();
            if (codes != null) foreach (int code in codes) result.Add(code);
            return result;
        }

        private static List<object> CreateActiveGridRows(LevelDefinition level)
        {
            List<object> rows = new List<object>();
            for (int y = level.boardHeight - 1; y >= 0; y--)
            {
                List<object> row = new List<object>();
                for (int x = 0; x < level.boardWidth; x++) row.Add(level.GetGridCode(x, y));
                rows.Add(row);
            }
            return rows;
        }

        private static List<object> CreateRocketColumns(LevelDefinition level)
        {
            List<object> columns = new List<object>();
            for (int x = 0; x < level.boardWidth; x++)
            for (int y = 0; y < level.boardHeight; y++)
                if (level.GetGridCode(x, y) == (int)BlockColor.Rocket)
                {
                    columns.Add(x);
                    break;
                }
            return columns;
        }

        private static List<object> CreateObstacles(LevelDefinition level)
        {
            List<object> obstacles = new List<object>();
            for (int y = 0; y < level.boardHeight; y++)
            for (int x = 0; x < level.boardWidth; x++)
            {
                int code = level.GetGridCode(x, y);
                if (!BoardObstacle.TryGetType(code, out ObstacleType type)) continue;
                obstacles.Add(new Dictionary<string, object>
                {
                    ["x"] = x,
                    ["y"] = y,
                    ["code"] = code,
                    ["name"] = type.ToString(),
                    ["hits"] = GetObstacleHits(type)
                });
            }
            return obstacles;
        }

        private static List<object> CreateSpawnLayers(LevelDefinition level, int width)
        {
            List<object> layers = new List<object>();
            level.EnsureSpawnLayers();
            for (int layer = 0; layer < level.spawnLayers.Count; layer++)
            {
                List<object> row = new List<object>();
                for (int x = 0; x < width; x++) row.Add(level.GetSpawnLayerCode(layer, x));
                layers.Add(row);
            }
            return layers;
        }

        private static int GetObstacleHits(ObstacleType type) => type switch
        {
            ObstacleType.WoodenCrate => 3,
            ObstacleType.CorrosiveThornVine => 2,
            ObstacleType.PinkJelly => 2,
            ObstacleType.Moss => 2,
            _ => 1
        };

        private static bool IsFruitCode(int code) => (code >= 1 && code <= 8) ||
            SpecialBlockCode.TryDecode(code, out _, out _);
    }
}
