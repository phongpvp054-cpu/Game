using System;
using System.Collections.Generic;
using System.IO;
using BlockBlast;
using MiniJSON;
using UnityEditor;
using UnityEngine;

namespace BlockBlast.Editor
{
                                                                                                                       
    public static class Campaign50LevelImporter
    {
        private const string SourcePath = "Docs/CampaignJson";
        private const string DatabasePath = "Assets/Data/BlockBlastLevelDatabase.asset";
        private const int CampaignLevelCount = 100;

        [Serializable]
        private sealed class CampaignFile
        {
            public CampaignLevel[] levels;
        }

        [Serializable]
        private sealed class CampaignLevel
        {
            public int level;
            public string levelName;
            public int boardWidth;
            public int boardHeight;
            public int moves;
            public int targetRockets;
            public int rocketsVisibleAtOnce;
            public int availableColorCount;
            public bool useAuthoredGrid;
            public bool useAuthoredSpawnLayers;
            public bool loopAuthoredSpawnLayers;
            public bool useDeterministicRefill;
            public int[] rocketColumns0Based;
            public int[] gridCodes56BottomUp;
            public int[] underlyingFruitCodes56BottomUp;
            public int[][] spawnLayersBlockCodes7;
        }

        [MenuItem("Block Blast/Import 100 Level Campaign")]
        public static void ImportCampaign()
        {
            if (!Directory.Exists(SourcePath))
            {
                Debug.LogError($"Campaign import failed: source folder was not found at '{SourcePath}'.");
                return;
            }

            CampaignFile campaign;
            try
            {
                campaign = ReadCampaign();
            }
            catch (Exception exception)
            {
                Debug.LogError($"Campaign import failed while reading JSON: {exception}");
                return;
            }

            List<string> errors = new List<string>();
            List<string> warnings = new List<string>();
            if (!ValidateCampaign(campaign, errors, warnings))
            {
                LogImportSummary(null, errors, warnings);
                return;
            }

            LevelDatabase database = LoadOrCreateDatabase();
            if (database == null)
            {
                errors.Add($"Could not create or load '{DatabasePath}'.");
                LogImportSummary(null, errors, warnings);
                return;
            }

            Undo.RecordObject(database, "Import 100 Level Campaign");
            database.levels.Clear();
            foreach (CampaignLevel source in campaign.levels)
                database.levels.Add(CreateLevel(source));

            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = database;
            LogImportSummary(database, errors, warnings);
        }

        [MenuItem("Block Blast/Debug/Log Campaign Spawn Preview")]
        private static void LogCampaignSpawnPreview()
        {
            LevelDatabase database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabasePath);
            if (database == null || database.Count == 0)
            {
                Debug.LogWarning("No imported campaign database is available for spawn preview.");
                return;
            }

            for (int levelIndex = 0; levelIndex < database.Count; levelIndex++)
            {
                LevelDefinition level = database.levels[levelIndex];
                if (level == null || !level.HasAuthoredSpawnLayers()) continue;

                for (int column = 0; column < level.boardWidth; column++)
                {
                    for (int layer = 0; layer < level.spawnLayers.Count; layer++)
                    {
                        int code = level.GetSpawnLayerCode(layer, column);
                        string outcome = code == 0 ? "generator (0)" : $"authored color {code}";
                        Debug.Log($"Level {levelIndex + 1:00} | C{column} Spawn {layer + 1}: {outcome}");
                    }
                }
            }
        }

        private static LevelDatabase LoadOrCreateDatabase()
        {
            LevelDatabase database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabasePath);
            if (database != null) return database;

            const string directory = "Assets/Data";
            if (!AssetDatabase.IsValidFolder(directory))
                AssetDatabase.CreateFolder("Assets", "Data");

            database = ScriptableObject.CreateInstance<LevelDatabase>();
            AssetDatabase.CreateAsset(database, DatabasePath);
            return database;
        }

                                                                           
                                                                               
                                                                             
                                                   
        private static CampaignFile ReadCampaign()
        {
            CampaignFile campaign = new CampaignFile { levels = new CampaignLevel[CampaignLevelCount] };
            for (int index = 0; index < CampaignLevelCount; index++)
            {
                string path = Path.Combine(SourcePath, $"level_{index + 1:00}.json");
                if (!(Json.Deserialize(File.ReadAllText(path)) is Dictionary<string, object> source))
                    throw new InvalidDataException($"Invalid level file {path}.");
                campaign.levels[index] = new CampaignLevel
                {
                    level = ReadInt(source, "level"),
                    levelName = ReadString(source, "levelName"),
                    boardWidth = ReadInt(source, "boardWidth"),
                    boardHeight = ReadInt(source, "boardHeight"),
                    moves = ReadInt(source, "moves"),
                    targetRockets = ReadInt(source, "targetRockets"),
                    rocketsVisibleAtOnce = ReadInt(source, "rocketsVisibleAtOnce"),
                    availableColorCount = ReadInt(source, "availableColorCount"),
                    useAuthoredGrid = ReadBool(source, "useAuthoredGrid"),
                    useAuthoredSpawnLayers = ReadBool(source, "useAuthoredSpawnLayers"),
                    loopAuthoredSpawnLayers = ReadBool(source, "loopAuthoredSpawnLayers"),
                    useDeterministicRefill = ReadBool(source, "useDeterministicRefill"),
                    rocketColumns0Based = ReadIntArray(source, "rocketColumns0Based"),
                    gridCodes56BottomUp = ReadIntArray(source, "gridCodes56BottomUp"),
                    underlyingFruitCodes56BottomUp = ReadIntArray(source, "underlyingFruitCodes56BottomUp"),
                    spawnLayersBlockCodes7 = ReadIntMatrix(source, "spawnLayersBlockCodes7")
                };
            }

            return campaign;
        }

        private static int ReadInt(Dictionary<string, object> source, string key)
        {
            if (!source.TryGetValue(key, out object value)) throw new InvalidDataException($"Missing '{key}'.");
            return Convert.ToInt32(value);
        }

        private static bool ReadBool(Dictionary<string, object> source, string key)
        {
            if (!source.TryGetValue(key, out object value) || !(value is bool result))
                throw new InvalidDataException($"Missing or invalid '{key}'.");
            return result;
        }

        private static string ReadString(Dictionary<string, object> source, string key)
        {
            if (!source.TryGetValue(key, out object value) || !(value is string result))
                throw new InvalidDataException($"Missing or invalid '{key}'.");
            return result;
        }

        private static int[] ReadIntArray(Dictionary<string, object> source, string key)
        {
            if (!source.TryGetValue(key, out object value) || !(value is List<object> values))
                throw new InvalidDataException($"Missing or invalid '{key}'.");

            int[] result = new int[values.Count];
            for (int index = 0; index < values.Count; index++) result[index] = Convert.ToInt32(values[index]);
            return result;
        }

        private static int[][] ReadIntMatrix(Dictionary<string, object> source, string key)
        {
            if (!source.TryGetValue(key, out object value) || !(value is List<object> rows))
                throw new InvalidDataException($"Missing or invalid '{key}'.");

            int[][] result = new int[rows.Count][];
            for (int index = 0; index < rows.Count; index++)
            {
                if (!(rows[index] is List<object> row))
                    throw new InvalidDataException($"'{key}' row {index + 1} is not an array.");
                result[index] = new int[row.Count];
                for (int column = 0; column < row.Count; column++) result[index][column] = Convert.ToInt32(row[column]);
            }
            return result;
        }

        private static LevelDefinition CreateLevel(CampaignLevel source)
        {
            LevelDefinition level = new LevelDefinition
            {
                levelName = source.levelName,
                boardWidth = source.boardWidth,
                boardHeight = source.boardHeight,
                moves = source.moves,
                targetRockets = source.targetRockets,
                rocketsVisibleAtOnce = source.rocketsVisibleAtOnce,
                availableColorCount = source.availableColorCount,
                useAuthoredGrid = source.useAuthoredGrid,
                useAuthoredSpawnLayers = source.useAuthoredSpawnLayers,
                loopAuthoredSpawnLayers = source.loopAuthoredSpawnLayers,
                useDeterministicRefill = source.useDeterministicRefill,
                gridCodes = (int[])source.gridCodes56BottomUp.Clone(),
                underlyingFruitCodes = (int[])source.underlyingFruitCodes56BottomUp.Clone(),
                spawnLayers = new List<SpawnLayerDefinition>()
            };

            foreach (int[] sourceLayer in source.spawnLayersBlockCodes7)
                level.spawnLayers.Add(new SpawnLayerDefinition { blockCodes = (int[])sourceLayer.Clone() });
            return level;
        }

        private static bool ValidateCampaign(CampaignFile campaign, List<string> errors, List<string> warnings)
        {
            if (campaign == null || campaign.levels == null)
            {
                errors.Add("JSON does not contain a levels array.");
                return false;
            }

            if (campaign.levels.Length != CampaignLevelCount)
                errors.Add($"Expected {CampaignLevelCount} levels, found {campaign.levels.Length}.");

            for (int index = 0; index < campaign.levels.Length; index++)
                ValidateLevel(campaign.levels[index], index, errors, warnings);
            return errors.Count == 0;
        }

        private static void ValidateLevel(CampaignLevel level, int index, List<string> errors, List<string> warnings)
        {
            string label = $"Level {index + 1:00}";
            if (level == null)
            {
                errors.Add($"{label}: entry is null.");
                return;
            }

            if (level.level != index + 1) errors.Add($"{label}: JSON level id is {level.level}.");
            if (level.boardWidth < 1 || level.boardWidth > LevelDatabase.GridWidth) errors.Add($"{label}: invalid board width {level.boardWidth}.");
            if (level.boardHeight < 3 || level.boardHeight > LevelDatabase.GridHeight) errors.Add($"{label}: invalid board height {level.boardHeight}.");
            if (level.moves <= 0) errors.Add($"{label}: moves must be positive.");
            if (level.targetRockets <= 0) errors.Add($"{label}: targetRockets must be positive.");
            if (level.rocketsVisibleAtOnce <= 0 || level.rocketsVisibleAtOnce > level.targetRockets) errors.Add($"{label}: invalid rocketsVisibleAtOnce {level.rocketsVisibleAtOnce}.");
            if (level.availableColorCount < 3 || level.availableColorCount > 8) errors.Add($"{label}: invalid availableColorCount {level.availableColorCount}.");
            if (!level.useAuthoredGrid || !level.useAuthoredSpawnLayers || level.loopAuthoredSpawnLayers || !level.useDeterministicRefill)
                errors.Add($"{label}: authored campaign flags do not match the source contract.");

            if (level.underlyingFruitCodes56BottomUp.Length != LevelDatabase.GridWidth * LevelDatabase.GridHeight || level.gridCodes56BottomUp == null || level.gridCodes56BottomUp.Length != LevelDatabase.GridWidth * LevelDatabase.GridHeight)
            {
                errors.Add($"{label}: gridCodes56BottomUp must contain 56 values.");
                return;
            }

            int rocketCount = 0;
            for (int y = 0; y < LevelDatabase.GridHeight; y++)
            for (int x = 0; x < LevelDatabase.GridWidth; x++)
            {
                int code = level.gridCodes56BottomUp[y * LevelDatabase.GridWidth + x];
                bool activeCell = x < level.boardWidth && y < level.boardHeight;
                if (!activeCell && code != 0) errors.Add($"{label}: code {code} exists outside the active board at ({x},{y}).");
                if ((code < 0 || code > (int)ObstacleType.LicoriceSwirl) && !SpecialBlockCode.TryDecode(code, out _, out _)) errors.Add($"{label}: invalid grid code {code} at ({x},{y}).");
                if (code >= 1 && code <= 8 && code > level.availableColorCount) errors.Add($"{label}: color {code} exceeds color count at ({x},{y}).");
                if (activeCell && code == (int)BlockColor.Rocket) rocketCount++;
            }

            if (level.rocketColumns0Based == null || rocketCount != level.rocketColumns0Based.Length)
                errors.Add($"{label}: initial Rocket count {rocketCount} does not match rocketColumns0Based.");
            else
                foreach (int column in level.rocketColumns0Based)
                {
                    if (column < 0 || column >= level.boardWidth ||
                        level.gridCodes56BottomUp[(level.boardHeight - 1) * LevelDatabase.GridWidth + column] != (int)BlockColor.Rocket)
                        errors.Add($"{label}: expected a Rocket at the top of column {column}.");
                }

            if (level.spawnLayersBlockCodes7 == null || level.spawnLayersBlockCodes7.Length == 0)
                errors.Add($"{label}: authored spawn layers are missing.");
            else
                for (int layer = 0; layer < level.spawnLayersBlockCodes7.Length; layer++)
                {
                    int[] codes = level.spawnLayersBlockCodes7[layer];
                    if (codes == null || codes.Length != LevelDatabase.GridWidth)
                    {
                        errors.Add($"{label}: spawn layer {layer + 1} must contain 7 values.");
                        continue;
                    }

                    for (int column = 0; column < LevelDatabase.GridWidth; column++)
                    {
                        int code = codes[column];
                        if (code != 0 && (code < 1 || code > level.availableColorCount))
                            errors.Add($"{label}: invalid spawn code {code} at layer {layer + 1}, column {column}.");
                    }
                }

            if (HasStaticInitialMatch(level))
                warnings.Add($"{label}: static initial grid contains a normal Match-3.");
        }

        private static bool HasStaticInitialMatch(CampaignLevel level)
        {
            int CodeAt(int x, int y)
            {
                int code = level.gridCodes56BottomUp[y * LevelDatabase.GridWidth + x];
                if (!SpecialBlockCode.TryDecode(code, out var type, out var color)) return code;
                return type == SpecialBlockType.ColorBomb ? 0 : (int)color;
            }
            bool IsMatchable(int code) => code >= 1 && code <= level.availableColorCount;
            for (int y = 0; y < level.boardHeight; y++)
            for (int x = 0; x < level.boardWidth; x++)
            {
                int code = CodeAt(x, y);
                if (!IsMatchable(code)) continue;
                if (x + 2 < level.boardWidth && CodeAt(x + 1, y) == code && CodeAt(x + 2, y) == code) return true;
                if (y + 2 < level.boardHeight && CodeAt(x, y + 1) == code && CodeAt(x, y + 2) == code) return true;
            }
            return false;
        }

        private static void LogImportSummary(LevelDatabase database, List<string> errors, List<string> warnings)
        {
            Debug.Log("==============================\nCAMPAIGN IMPORT COMPLETE\n==============================");
            Debug.Log($"Imported: {(database == null ? 0 : database.Count)} levels");
            if (database != null)
            {
                for (int index = 0; index < database.Count; index++)
                {
                    LevelDefinition level = database.levels[index];
                    int rockets = 0;
                    int obstacles = 0;
                    for (int y = 0; y < level.boardHeight; y++)
                    for (int x = 0; x < level.boardWidth; x++)
                    {
                        int code = level.GetGridCode(x, y);
                        if (code == (int)BlockColor.Rocket) rockets++;
                        if (BoardObstacle.TryGetType(code, out _)) obstacles++;
                    }
                    Debug.Log($"Level {index + 1:00}\nBoard: {level.boardWidth}x{level.boardHeight}\nMoves: {level.moves}\nTarget Rockets: {level.targetRockets}\nVisible Rockets: {level.rocketsVisibleAtOnce}\nColors: {level.availableColorCount}\nInitial Rockets: {rockets}\nObstacles: {obstacles}\nSpawn Layers: {level.spawnLayers.Count}\nValidation: PASS");
                }
            }

            foreach (string warning in warnings) Debug.LogWarning(warning);
            foreach (string error in errors) Debug.LogError(error);
            Debug.Log($"Total Errors: {errors.Count}\nTotal Warnings: {warnings.Count}\nDatabase: {DatabasePath}");
        }
    }
}
