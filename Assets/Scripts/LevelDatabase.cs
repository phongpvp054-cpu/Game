using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockBlast
{
    [CreateAssetMenu(fileName = "BlockBlastLevelDatabase", menuName = "Block Blast/Level Database")]
    public class LevelDatabase : ScriptableObject
    {
        public const int GridWidth = 7;
        public const int GridHeight = 8;

        public List<LevelDefinition> levels = new List<LevelDefinition>();

        public int Count => levels == null ? 0 : levels.Count;

        public bool TryGetLevel(int index, out LevelDefinition level)
        {
            level = null;
            if (index < 0 || index >= Count) return false;
            level = levels[index];
            return level != null;
        }
    }

    [Serializable]
    public class LevelDefinition
    {
        public string levelName = "Level";
        [Range(3, LevelDatabase.GridWidth)] public int boardWidth = LevelDatabase.GridWidth;
        [Range(3, LevelDatabase.GridHeight)] public int boardHeight = LevelDatabase.GridHeight;
        [Min(1)] public int moves = 20;
        [Min(2)] public int targetRockets = 2;
        [Range(3, 8)] public int availableColorCount = 4;
        [Min(2)] public int rocketsVisibleAtOnce = 2;

        [Tooltip("Bật khi level này cần dùng layout block được vẽ tay bên dưới.")]
        public bool useAuthoredGrid;

        [Tooltip("Mã ô xếp theo hàng từ dưới lên: 0=ngẫu nhiên, 1-8=màu thường, 9=Rocket, 10=thùng, 11=dây leo, 12=mật ong, 13=băng, 14=dây leo gai, 15=jelly, 16=rêu, 17=licorice. Obstacle sinh một block ngẫu nhiên bên dưới.")]
        [HideInInspector] public int[] gridCodes = new int[LevelDatabase.GridWidth * LevelDatabase.GridHeight];

        [Tooltip("Màu block nằm dưới obstacle theo cùng chỉ số với gridCodes. 0 giữ hành vi generator ngẫu nhiên cũ.")]
        [HideInInspector] public int[] underlyingFruitCodes = new int[LevelDatabase.GridWidth * LevelDatabase.GridHeight];

        [Tooltip("Bật để dùng các lớp block được xếp sẵn mỗi khi board sinh block mới.")]
        public bool useAuthoredSpawnLayers;

        [Tooltip("Khi hết lớp spawn đã xếp, quay lại lớp đầu thay vì dùng generator ngẫu nhiên.")]
        public bool loopAuthoredSpawnLayers;

        [Tooltip("Luôn refill đầy các cột theo layout hiện tại, không lấy chiều cao ngẫu nhiên.")]
        public bool useDeterministicRefill;

        [Tooltip("Mỗi lớp là block kế tiếp của từng cột: 0=generator, 1-8=màu thường. Rocket không dùng trong lớp spawn.")]
        [HideInInspector] public List<SpawnLayerDefinition> spawnLayers = new List<SpawnLayerDefinition>();

        public int GetGridCode(int x, int y)
        {
            if (x < 0 || x >= LevelDatabase.GridWidth || y < 0 || y >= LevelDatabase.GridHeight || gridCodes == null) return 0;
            int index = y * LevelDatabase.GridWidth + x;
            return index < gridCodes.Length ? gridCodes[index] : 0;
        }

        public void SetGridCode(int x, int y, int code)
        {
            EnsureGridSize();
            if (x < 0 || x >= LevelDatabase.GridWidth || y < 0 || y >= LevelDatabase.GridHeight) return;
            gridCodes[y * LevelDatabase.GridWidth + x] = code;
            if (!BoardObstacle.TryGetType(code, out _))
                underlyingFruitCodes[y * LevelDatabase.GridWidth + x] = 0;
        }

        public int GetUnderlyingFruitCode(int x, int y)
        {
            if (x < 0 || x >= LevelDatabase.GridWidth || y < 0 || y >= LevelDatabase.GridHeight || underlyingFruitCodes == null)
                return 0;
            int index = y * LevelDatabase.GridWidth + x;
            return index < underlyingFruitCodes.Length ? underlyingFruitCodes[index] : 0;
        }

        public void SetUnderlyingFruitCode(int x, int y, int code)
        {
            EnsureGridSize();
            if (x < 0 || x >= LevelDatabase.GridWidth || y < 0 || y >= LevelDatabase.GridHeight) return;
            underlyingFruitCodes[y * LevelDatabase.GridWidth + x] = code;
        }

        public void EnsureGridSize()
        {
            EnsureGridArray(ref gridCodes);
            EnsureGridArray(ref underlyingFruitCodes);
        }

        private static void EnsureGridArray(ref int[] codes)
        {
            if (codes != null && codes.Length == LevelDatabase.GridWidth * LevelDatabase.GridHeight) return;
            // Existing projects stored 6 × 8 layouts. Preserve every authored
            // cell in its original row and leave the new seventh column for the
            // normal generator, rather than shifting rows into the wrong places.
            const int legacyWidth = 6;
            int newLength = LevelDatabase.GridWidth * LevelDatabase.GridHeight;
            if (codes != null && codes.Length == legacyWidth * LevelDatabase.GridHeight)
            {
                int[] expandedGrid = new int[newLength];
                for (int y = 0; y < LevelDatabase.GridHeight; y++)
                    Array.Copy(codes, y * legacyWidth, expandedGrid, y * LevelDatabase.GridWidth, legacyWidth);
                codes = expandedGrid;
                return;
            }

            Array.Resize(ref codes, newLength);
        }

        public bool HasPlacedBlocks()
        {
            if (!useAuthoredGrid || gridCodes == null) return false;
            for (int i = 0; i < gridCodes.Length; i++)
                if (gridCodes[i] != 0) return true;
            return false;
        }

        public bool HasAuthoredSpawnLayers()
        {
            return useAuthoredSpawnLayers && spawnLayers != null && spawnLayers.Count > 0;
        }

        public int GetSpawnLayerCode(int layerIndex, int column)
        {
            if (!HasAuthoredSpawnLayers() || layerIndex < 0) return 0;
            if (layerIndex >= spawnLayers.Count)
            {
                if (!loopAuthoredSpawnLayers) return 0;
                layerIndex %= spawnLayers.Count;
            }
            SpawnLayerDefinition layer = spawnLayers[layerIndex];
            return layer == null ? 0 : layer.GetCode(column);
        }

        public void EnsureSpawnLayers()
        {
            if (spawnLayers == null) spawnLayers = new List<SpawnLayerDefinition>();
            for (int i = 0; i < spawnLayers.Count; i++)
            {
                if (spawnLayers[i] == null) spawnLayers[i] = new SpawnLayerDefinition();
                spawnLayers[i].EnsureSize();
            }
        }
    }

    [Serializable]
    public class SpawnLayerDefinition
    {
        [HideInInspector] public int[] blockCodes = new int[LevelDatabase.GridWidth];

        public int GetCode(int column)
        {
            if (column < 0 || column >= LevelDatabase.GridWidth || blockCodes == null || column >= blockCodes.Length) return 0;
            return blockCodes[column];
        }

        public void SetCode(int column, int code)
        {
            EnsureSize();
            if (column < 0 || column >= LevelDatabase.GridWidth) return;
            blockCodes[column] = code;
        }

        public void EnsureSize()
        {
            if (blockCodes != null && blockCodes.Length == LevelDatabase.GridWidth) return;
            Array.Resize(ref blockCodes, LevelDatabase.GridWidth);
        }
    }
}
