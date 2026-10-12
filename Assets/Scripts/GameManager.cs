using UnityEngine;
using System;

namespace BlockBlast
{
    /// <summary>
    /// GameManager: Quản lý toàn bộ trạng thái vĩ mô của game.
    /// - Điểm số, Xu, Lượt đi, Mục tiêu Rocket của màn.
    /// - Điều kiện Thắng / Thua.
    /// - Phát sự kiện OnGameStateChanged để UI cập nhật.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ForcePortraitBeforeSceneLoad()
        {
            ForceUprightPortrait();
        }

        private const int TotalLevelCount = 50;

        // Campaign cố định 50 màn. Mỗi hàng được viết tay, không dùng công thức
        // tăng độ khó hoặc generator để tạo tham số level.
        private static readonly LevelSettings[] BuiltInCampaignSettings =
        {
            // 01-18: Normal — dạy từng obstacle, tăng dần nhưng vẫn dư lượt.
            new LevelSettings(22, 2, 3, 5, 5), new LevelSettings(22, 2, 3, 5, 5),
            new LevelSettings(21, 2, 3, 5, 5), new LevelSettings(21, 2, 3, 5, 5),
            new LevelSettings(21, 2, 3, 5, 5), new LevelSettings(21, 2, 3, 5, 6),
            new LevelSettings(20, 2, 3, 5, 6), new LevelSettings(20, 2, 4, 5, 6),
            new LevelSettings(20, 2, 4, 6, 6), new LevelSettings(20, 3, 4, 6, 6),
            new LevelSettings(20, 3, 4, 6, 6), new LevelSettings(20, 3, 4, 6, 6),
            new LevelSettings(20, 3, 4, 6, 7), new LevelSettings(19, 3, 4, 6, 7),
            new LevelSettings(19, 3, 5, 6, 7), new LevelSettings(19, 3, 5, 6, 7),
            new LevelSettings(19, 4, 5, 7, 7), new LevelSettings(19, 4, 5, 7, 7),
            // 19: Hard.
            new LevelSettings(16, 5, 5, 7, 8),
            // 20-24: Normal.
            new LevelSettings(20, 3, 5, 7, 7), new LevelSettings(20, 4, 5, 7, 7),
            new LevelSettings(19, 4, 5, 7, 7), new LevelSettings(19, 4, 5, 7, 8),
            new LevelSettings(19, 4, 5, 7, 8),
            // 25: Hard.
            new LevelSettings(16, 5, 5, 7, 8),
            // 26-28: Normal.
            new LevelSettings(19, 4, 5, 7, 8), new LevelSettings(18, 4, 5, 7, 8),
            new LevelSettings(18, 4, 5, 7, 8),
            // 29: Hard.
            new LevelSettings(16, 5, 6, 7, 8),
            // 30-33: Normal.
            new LevelSettings(19, 4, 5, 7, 8), new LevelSettings(18, 4, 5, 7, 8),
            new LevelSettings(18, 5, 5, 7, 8), new LevelSettings(18, 5, 5, 7, 8),
            // 34: Hard.
            new LevelSettings(16, 6, 6, 7, 8),
            // 35-38: Normal.
            new LevelSettings(18, 4, 5, 7, 8), new LevelSettings(18, 5, 5, 7, 8),
            new LevelSettings(18, 5, 5, 7, 8), new LevelSettings(17, 5, 5, 7, 8),
            // 39: Hard.
            new LevelSettings(15, 6, 6, 7, 8),
            // 40-43: Normal.
            new LevelSettings(18, 5, 5, 7, 8), new LevelSettings(17, 5, 5, 7, 8),
            new LevelSettings(17, 5, 5, 7, 8), new LevelSettings(17, 5, 6, 7, 8),
            // 44: Hard.
            new LevelSettings(15, 6, 6, 7, 8),
            // 45-48: Normal.
            new LevelSettings(17, 5, 5, 7, 8), new LevelSettings(17, 5, 6, 7, 8),
            new LevelSettings(17, 5, 6, 7, 8), new LevelSettings(17, 5, 6, 7, 8),
            // 49: Super hard. 50: normal khó để trở lại nhịp campaign.
            new LevelSettings(14, 7, 6, 7, 8), new LevelSettings(16, 5, 6, 7, 8)
        };

        private readonly struct LevelSettings
        {
            public readonly int moves;
            public readonly int rockets;
            public readonly int colorCount;
            public readonly int boardWidth;
            public readonly int boardHeight;

            public LevelSettings(int moves, int rockets, int colorCount, int boardWidth, int boardHeight)
            {
                this.moves = moves;
                this.rockets = rockets;
                this.colorCount = colorCount;
                this.boardWidth = boardWidth;
                this.boardHeight = boardHeight;
            }
        }

        private readonly struct ObstaclePlacement
        {
            public readonly int x;
            public readonly int y;
            public readonly int code;

            public ObstaclePlacement(int x, int y, ObstacleType type)
            {
                this.x = x;
                this.y = y;
                code = (int)type;
            }
        }

        private static readonly ObstaclePlacement[][] BuiltInCampaignObstacles =
        {
            // 01-18: Normal.
            new ObstaclePlacement[0],
            new[] { new ObstaclePlacement(2, 2, ObstacleType.WoodenCrate) },
            new[] { new ObstaclePlacement(2, 2, ObstacleType.VineLock) },
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey) },
            new[] { new ObstaclePlacement(2, 2, ObstacleType.FrozenIce) },
            new[] { new ObstaclePlacement(2, 3, ObstacleType.CorrosiveThornVine) },
            new[] { new ObstaclePlacement(2, 1, ObstacleType.PinkJelly) },
            new[] { new ObstaclePlacement(2, 3, ObstacleType.Moss) },
            new[] { new ObstaclePlacement(3, 3, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(4, 2, ObstacleType.FrozenIce) },
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(3, 3, ObstacleType.PinkJelly) },
            new[] { new ObstaclePlacement(1, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(4, 3, ObstacleType.VineLock) },
            new[] { new ObstaclePlacement(2, 2, ObstacleType.Moss), new ObstaclePlacement(4, 4, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(3, 3, ObstacleType.FrozenIce), new ObstaclePlacement(4, 5, ObstacleType.PinkJelly) },
            new[] { new ObstaclePlacement(1, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(4, 3, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.Moss) },
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(3, 4, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 3, ObstacleType.FrozenIce), new ObstaclePlacement(3, 5, ObstacleType.VineLock) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.FrozenIce), new ObstaclePlacement(3, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.Moss) },
            // 19: Hard.
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 2, ObstacleType.FrozenIce), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce), new ObstaclePlacement(3, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(5, 5, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 1, ObstacleType.PinkJelly), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(2, 5, ObstacleType.Moss), new ObstaclePlacement(4, 5, ObstacleType.LicoriceSwirl), new ObstaclePlacement(3, 6, ObstacleType.VineLock) },
            // 20-24: Normal.
            new[] { new ObstaclePlacement(2, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(4, 2, ObstacleType.FrozenIce), new ObstaclePlacement(3, 4, ObstacleType.Honey) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.PinkJelly), new ObstaclePlacement(3, 4, ObstacleType.Moss), new ObstaclePlacement(2, 5, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(3, 3, ObstacleType.VineLock), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce) },
            new[] { new ObstaclePlacement(1, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 3, ObstacleType.FrozenIce), new ObstaclePlacement(3, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.PinkJelly), new ObstaclePlacement(3, 5, ObstacleType.Moss), new ObstaclePlacement(2, 4, ObstacleType.FrozenIce), new ObstaclePlacement(4, 4, ObstacleType.VineLock) },
            // 25: Hard.
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 3, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(5, 5, ObstacleType.FrozenIce), new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(2, 5, ObstacleType.Moss), new ObstaclePlacement(4, 5, ObstacleType.LicoriceSwirl), new ObstaclePlacement(3, 6, ObstacleType.VineLock) },
            // 26-28: Normal.
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(3, 3, ObstacleType.FrozenIce), new ObstaclePlacement(1, 5, ObstacleType.Moss) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.FrozenIce), new ObstaclePlacement(3, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.LicoriceSwirl), new ObstaclePlacement(4, 5, ObstacleType.VineLock) },
            new[] { new ObstaclePlacement(2, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(4, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 4, ObstacleType.PinkJelly), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce), new ObstaclePlacement(5, 5, ObstacleType.Moss) },
            // 29: Hard.
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 2, ObstacleType.FrozenIce), new ObstaclePlacement(2, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(4, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.Moss), new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(3, 6, ObstacleType.LicoriceSwirl), new ObstaclePlacement(1, 6, ObstacleType.VineLock) },
            // 30-33: Normal.
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(3, 3, ObstacleType.FrozenIce), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.FrozenIce), new ObstaclePlacement(3, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.PinkJelly), new ObstaclePlacement(4, 5, ObstacleType.VineLock) },
            new[] { new ObstaclePlacement(2, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(4, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 4, ObstacleType.Moss), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce), new ObstaclePlacement(5, 5, ObstacleType.PinkJelly), new ObstaclePlacement(3, 6, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 3, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.Moss), new ObstaclePlacement(4, 5, ObstacleType.FrozenIce), new ObstaclePlacement(3, 6, ObstacleType.VineLock) },
            // 34: Hard.
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(2, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(4, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce), new ObstaclePlacement(5, 5, ObstacleType.FrozenIce), new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(3, 6, ObstacleType.Moss), new ObstaclePlacement(1, 6, ObstacleType.LicoriceSwirl), new ObstaclePlacement(5, 6, ObstacleType.VineLock) },
            // 35-38: Normal.
            new[] { new ObstaclePlacement(2, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(4, 2, ObstacleType.FrozenIce), new ObstaclePlacement(3, 4, ObstacleType.PinkJelly), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.FrozenIce), new ObstaclePlacement(3, 3, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.PinkJelly), new ObstaclePlacement(4, 5, ObstacleType.VineLock), new ObstaclePlacement(3, 6, ObstacleType.Moss) },
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(1, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 5, ObstacleType.FrozenIce), new ObstaclePlacement(2, 6, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.FrozenIce), new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly) },
            // 39: Hard.
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(2, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(4, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.Moss), new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(3, 6, ObstacleType.FrozenIce), new ObstaclePlacement(1, 6, ObstacleType.LicoriceSwirl), new ObstaclePlacement(5, 6, ObstacleType.VineLock), new ObstaclePlacement(3, 7, ObstacleType.CorrosiveThornVine) },
            // 40-43: Normal.
            new[] { new ObstaclePlacement(2, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(4, 2, ObstacleType.FrozenIce), new ObstaclePlacement(3, 4, ObstacleType.PinkJelly), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.LicoriceSwirl), new ObstaclePlacement(3, 6, ObstacleType.VineLock) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 3, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.PinkJelly), new ObstaclePlacement(4, 5, ObstacleType.FrozenIce), new ObstaclePlacement(3, 6, ObstacleType.Moss) },
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(1, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 5, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 6, ObstacleType.Moss), new ObstaclePlacement(4, 6, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(2, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(4, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce), new ObstaclePlacement(5, 5, ObstacleType.PinkJelly), new ObstaclePlacement(3, 6, ObstacleType.VineLock) },
            // 44: Hard.
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(2, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(4, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.Moss), new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(3, 6, ObstacleType.FrozenIce), new ObstaclePlacement(1, 6, ObstacleType.LicoriceSwirl), new ObstaclePlacement(5, 6, ObstacleType.VineLock), new ObstaclePlacement(3, 7, ObstacleType.CorrosiveThornVine) },
            // 45-48: Normal.
            new[] { new ObstaclePlacement(2, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(4, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 4, ObstacleType.PinkJelly), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce), new ObstaclePlacement(5, 5, ObstacleType.Moss), new ObstaclePlacement(3, 6, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 3, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.PinkJelly), new ObstaclePlacement(4, 5, ObstacleType.FrozenIce), new ObstaclePlacement(3, 6, ObstacleType.Moss), new ObstaclePlacement(1, 6, ObstacleType.VineLock) },
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(1, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 5, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 6, ObstacleType.Moss), new ObstaclePlacement(4, 6, ObstacleType.LicoriceSwirl), new ObstaclePlacement(3, 7, ObstacleType.FrozenIce) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(2, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(4, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce), new ObstaclePlacement(5, 5, ObstacleType.PinkJelly), new ObstaclePlacement(3, 6, ObstacleType.Moss), new ObstaclePlacement(3, 7, ObstacleType.VineLock) },
            // 49: Super hard.
            new[] { new ObstaclePlacement(1, 1, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 1, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 1, ObstacleType.WoodenCrate), new ObstaclePlacement(1, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(2, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(4, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(3, 5, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.Moss), new ObstaclePlacement(2, 2, ObstacleType.Honey), new ObstaclePlacement(4, 2, ObstacleType.PinkJelly), new ObstaclePlacement(1, 6, ObstacleType.FrozenIce), new ObstaclePlacement(5, 6, ObstacleType.FrozenIce), new ObstaclePlacement(2, 6, ObstacleType.LicoriceSwirl), new ObstaclePlacement(4, 6, ObstacleType.VineLock), new ObstaclePlacement(3, 7, ObstacleType.CorrosiveThornVine) },
            // 50: Normal khó.
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.PinkJelly), new ObstaclePlacement(4, 5, ObstacleType.FrozenIce), new ObstaclePlacement(1, 6, ObstacleType.Moss), new ObstaclePlacement(5, 6, ObstacleType.LicoriceSwirl), new ObstaclePlacement(3, 7, ObstacleType.VineLock) }
        };

        public static GameManager Instance { get; private set; }

        [Header("Level Configuration")]
        [SerializeField] private LevelDatabase levelDatabase;
        private BattleSystem battleSystem;

        // ─── Chỉ số đọc ngoài (readonly Properties) ──────────────────
        public int Score              { get; private set; }
        public int HighScore          { get; private set; }
        public int Coins              { get; private set; }
        public int MovesRemaining     { get; private set; }
        public int CurrentRound       { get; private set; }
        public int TotalLevels        => levelDatabase != null && levelDatabase.Count > 0
            ? levelDatabase.Count
            : TotalLevelCount;
        public int AvailableColorCount { get; private set; }
        public int BoardWidth { get; private set; } = LevelDatabase.GridWidth;
        public int BoardHeight { get; private set; } = LevelDatabase.GridHeight;
        public int RocketsVisibleAtOnce { get; private set; } = 2;
        public int RemainingRockets   => Mathf.Max(0, TargetRockets - CollectedRockets);
        public bool IsFinalLevel       => CurrentRound >= TotalLevels;

        /// <summary>Số Rocket cần thu thập trong màn chơi hiện tại.</summary>
        public int TargetRockets      { get; private set; }

        /// <summary>Số Rocket đã thu thập được trong màn hiện tại.</summary>
        public int CollectedRockets   { get; private set; }
        public bool IsGameOver         { get; private set; }
        public bool DidWin             { get; private set; }
        public bool IsPaused           { get; private set; }
        public LevelDefinition CurrentLevel { get; private set; }
        public bool HasConfiguredGrid => CurrentLevel != null
            ? CurrentLevel.useAuthoredGrid
            : IsBuiltInCampaignRound;
        private bool IsBuiltInCampaignRound => CurrentRound > 0 && CurrentRound <= BuiltInCampaignSettings.Length;

        // ─── Events ───────────────────────────────────────────────────
        /// <summary>Phát khi bất kỳ chỉ số nào thay đổi → UI lắng nghe để refresh.</summary>
        public event Action OnGameStateChanged;

        /// <summary>Phát khi người chơi Thắng màn (đủ Rocket).</summary>
        public event Action OnWin;

        /// <summary>Phát khi người chơi Thua (hết lượt, chưa đủ Rocket).</summary>
        public event Action OnLose;

        // ─── Unity Lifecycle ──────────────────────────────────────────
        private void Awake()
        {
            ForceUprightPortrait();
            if (Instance == null)
            {
                Instance = this;
                if (GetComponent<GameFeelVFX>() == null)
                    gameObject.AddComponent<GameFeelVFX>();
                if (GetComponent<GameAudio>() == null)
                    gameObject.AddComponent<GameAudio>();
                battleSystem = gameObject.AddComponent<BattleSystem>();
                // Battle is a visual/secondary layer. Its AP and station HP
                // must not end a Rocket Fun level: the authoritative loss
                // condition is running out of board moves in FinalizePlayerMove.
                StartNewGame();
            }
            else Destroy(gameObject);
        }

        private static void ForceUprightPortrait()
        {
            // The game is authored exclusively for upright portrait. The Device
            // Simulator can retain an upside-down orientation between runs, so
            // set it explicitly when a session starts.
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.orientation = ScreenOrientation.Portrait;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) ForceUprightPortrait();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        // ═══════════════════════════════════════════════════════════════
        // Khởi tạo / Reset game
        // ═══════════════════════════════════════════════════════════════

        /// <summary>Bắt đầu phiên chơi mới (hoặc restart).</summary>
        public void StartNewGame()
        {
            SetPaused(false);
            Score             = 0;
            Coins             = PlayerPrefs.GetInt("Coins", 0);
            HighScore         = PlayerPrefs.GetInt("HighScore", 0);
            CurrentRound      = 1;
            IsGameOver        = false;
            DidWin            = false;

            SetupRound(CurrentRound);
            battleSystem?.Begin(CurrentRound);
            GameAudio.Instance?.PlayLevelStart();
        }

        /// <summary>Áp dụng một entry đã được thiết kế trong campaign cố định.</summary>
        private void SetupRound(int round)
        {
            if (levelDatabase != null && levelDatabase.TryGetLevel(round - 1, out LevelDefinition authoredLevel))
            {
                CurrentLevel = authoredLevel;
                ApplySettings(authoredLevel);
            }
            else
            {
                int levelIndex = Mathf.Clamp(round - 1, 0, BuiltInCampaignSettings.Length - 1);
                CurrentLevel = null;
                ApplySettings(BuiltInCampaignSettings[levelIndex]);
            }
            CollectedRockets = 0;
            IsGameOver = false;
            DidWin = false;

            OnGameStateChanged?.Invoke();
        }

        private void ApplySettings(LevelSettings settings)
        {
            MovesRemaining = settings.moves;
            TargetRockets = settings.rockets;
            AvailableColorCount = settings.colorCount;
            RocketsVisibleAtOnce = settings.rockets;
            BoardWidth = settings.boardWidth;
            BoardHeight = settings.boardHeight;
        }

        /// <summary>Applies the exact authored data when the LevelDatabase has an entry for this round.</summary>
        private void ApplySettings(LevelDefinition settings)
        {
            MovesRemaining = settings.moves;
            TargetRockets = settings.targetRockets;
            AvailableColorCount = settings.availableColorCount;
            RocketsVisibleAtOnce = settings.rocketsVisibleAtOnce;
            BoardWidth = settings.boardWidth;
            BoardHeight = settings.boardHeight;
        }

        // ═══════════════════════════════════════════════════════════════
        // Cập nhật điểm số & Xu
        // ═══════════════════════════════════════════════════════════════

        public void AddScore(int points)
        {
            Score += points;
            if (Score > HighScore)
            {
                HighScore = Score;
                PlayerPrefs.SetInt("HighScore", HighScore);
                PlayerPrefs.Save();
            }
            OnGameStateChanged?.Invoke();
        }

        public void AddCoins(int count)
        {
            Coins += count;
            PlayerPrefs.SetInt("Coins", Coins);
            OnGameStateChanged?.Invoke();
        }

        // ═══════════════════════════════════════════════════════════════
        // Quản lý Lượt đi (Move Economy)
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Trừ 1 lượt đi. Chỉ gọi khi Swap tạo ra Match-3 hợp lệ.
        /// </summary>
        public void UseMove()
        {
            if (MovesRemaining <= 0) return;

            MovesRemaining--;
            battleSystem?.SpendAction();
            OnGameStateChanged?.Invoke();
        }

        /// <summary>Granted by a booster and deliberately does not spend an action.</summary>
        public void AddMoves(int amount)
        {
            if (amount <= 0 || IsGameOver) return;
            MovesRemaining += amount;
            OnGameStateChanged?.Invoke();
        }

        public void FinalizePlayerMove()
        {
            if (IsGameOver || MovesRemaining > 0) return;
            EvaluateGameEnd();
        }

        // ═══════════════════════════════════════════════════════════════
        // Quản lý Rocket Target Goal
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Gọi bởi GridManager khi 1 Rocket đã Launched thành công.
        /// </summary>
        public AmmoType GetNextAmmoType() => battleSystem != null ? battleSystem.NextAmmo() : AmmoType.ArmorPiercing;

        public void OnRocketCollected(AmmoType ammo = AmmoType.ArmorPiercing)
        {
            GameAudio.Instance?.PlayRocketReward();
            GameAudio.Instance?.PlayMonkeyHappy();
            CollectedRockets++;
            AddScore(500); // Thưởng điểm cho mỗi Rocket thu thập
            AddCoins(1);
            OnGameStateChanged?.Invoke();

            // Combat is a side effect of launching a rocket. It must never
            // determine level completion: the rocket objective is authoritative.
            battleSystem?.Fire(ammo);

            // Kiểm tra thắng ngay khi đủ Rocket (kể cả khi vẫn còn lượt).
            if (CollectedRockets >= TargetRockets)
            {
                Win();
            }
        }

        // ═══════════════════════════════════════════════════════════════
        // Điều kiện Thắng / Thua
        // ═══════════════════════════════════════════════════════════════

        private void EvaluateGameEnd()
        {
            if (CollectedRockets >= TargetRockets)
                Win();
            else
                Lose();
        }

        private void Win()
        {
            // BattleSystem may finish its own encounter before the match-3
            // objective. Never allow that to end the level prematurely.
            if (IsGameOver || CollectedRockets < TargetRockets) return;
            IsGameOver = true;
            DidWin = true;
            AddCoins(50); // Thưởng xu khi hoàn thành màn

            // A rocket can complete the objective while a cascade is still
            // resolving. Pause before notifying presentation so that cascade
            // coroutines cannot refill the board, spawn another rocket, or
            // create additional matches behind the win UI.
            SetPaused(true);
            OnWin?.Invoke();
        }

        private void Lose()
        {
            if (IsGameOver) return;
            IsGameOver = true;
            DidWin = false;
            OnLose?.Invoke();
        }

        // ═══════════════════════════════════════════════════════════════
        // Chuyển sang màn tiếp theo
        // ═══════════════════════════════════════════════════════════════

        public bool AdvanceToNextRound()
        {
            if (CurrentRound >= TotalLevels)
                return false;

            SetPaused(false);
            CurrentRound++;
            SetupRound(CurrentRound);
            battleSystem?.Begin(CurrentRound);

            // Tái tạo lưới cho màn mới
            if (GridManager.Instance != null)
                GridManager.Instance.GenerateGrid();

            return true;
        }

        /// <summary>Chơi lại màn hiện tại mà không quay về level 1.</summary>
        public void RestartCurrentLevel()
        {
            SetPaused(false);
            SetupRound(CurrentRound);
            battleSystem?.Begin(CurrentRound);
            if (GridManager.Instance != null)
                GridManager.Instance.GenerateGrid();
        }

        /// <summary>Trả về mã block được tool level đặt tại ô, hoặc 0 để sinh ngẫu nhiên.</summary>
        public int GetInitialGridCode(int x, int y)
        {
            // Authored database data owns the active campaign whenever it is
            // available. The older hard-coded placements remain as a fallback
            // for projects without a populated LevelDatabase.
            if (CurrentLevel != null && CurrentLevel.useAuthoredGrid)
                return CurrentLevel.GetGridCode(x, y);

            if (IsBuiltInCampaignRound)
            {
                ObstaclePlacement[] placements = BuiltInCampaignObstacles[CurrentRound - 1];
                for (int i = 0; i < placements.Length; i++)
                    if (placements[i].x == x && placements[i].y == y)
                        return placements[i].code;
                return 0;
            }

            return 0;
        }

        /// <summary>Returns an explicitly authored fruit under an obstacle, or 0 for the legacy generator behaviour.</summary>
        public int GetUnderlyingFruitCode(int x, int y)
        {
            return CurrentLevel != null && CurrentLevel.useAuthoredGrid
                ? CurrentLevel.GetUnderlyingFruitCode(x, y)
                : 0;
        }

        /// <summary>Pauses only the board simulation; the UI keeps using unscaled time.</summary>
        public void SetPaused(bool paused)
        {
            if (IsPaused == paused)
            {
                OnGameStateChanged?.Invoke();
                return;
            }
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (paused) GameAudio.Instance?.PlayPause();
            else GameAudio.Instance?.PlayResume();
            OnGameStateChanged?.Invoke();
        }

    }
}
