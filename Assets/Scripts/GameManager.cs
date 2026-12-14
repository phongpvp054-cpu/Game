using UnityEngine;
using System;

namespace BlockBlast
{
                 
                                                               
                                                        
                                 
                                                         
                  
    public class GameManager : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ForcePortraitBeforeSceneLoad()
        {
            ForceUprightPortrait();
        }

        private const int TotalLevelCount = 50;

                                                                                
                                                           
        private static readonly LevelSettings[] BuiltInCampaignSettings =
        {
                                                                             
            new LevelSettings(22, 2, 3, 5, 5), new LevelSettings(22, 2, 3, 5, 5),
            new LevelSettings(21, 2, 3, 5, 5), new LevelSettings(21, 2, 3, 5, 5),
            new LevelSettings(21, 2, 3, 5, 5), new LevelSettings(21, 2, 3, 5, 6),
            new LevelSettings(20, 2, 3, 5, 6), new LevelSettings(20, 2, 4, 5, 6),
            new LevelSettings(20, 2, 4, 6, 6), new LevelSettings(20, 3, 4, 6, 6),
            new LevelSettings(20, 3, 4, 6, 6), new LevelSettings(20, 3, 4, 6, 6),
            new LevelSettings(20, 3, 4, 6, 7), new LevelSettings(19, 3, 4, 6, 7),
            new LevelSettings(19, 3, 5, 6, 7), new LevelSettings(19, 3, 5, 6, 7),
            new LevelSettings(19, 4, 5, 7, 7), new LevelSettings(19, 4, 5, 7, 7),
                        
            new LevelSettings(16, 5, 5, 7, 8),
                             
            new LevelSettings(20, 3, 5, 7, 7), new LevelSettings(20, 4, 5, 7, 7),
            new LevelSettings(19, 4, 5, 7, 7), new LevelSettings(19, 4, 5, 7, 8),
            new LevelSettings(19, 4, 5, 7, 8),
                        
            new LevelSettings(16, 5, 5, 7, 8),
                             
            new LevelSettings(19, 4, 5, 7, 8), new LevelSettings(18, 4, 5, 7, 8),
            new LevelSettings(18, 4, 5, 7, 8),
                        
            new LevelSettings(16, 5, 6, 7, 8),
                             
            new LevelSettings(19, 4, 5, 7, 8), new LevelSettings(18, 4, 5, 7, 8),
            new LevelSettings(18, 5, 5, 7, 8), new LevelSettings(18, 5, 5, 7, 8),
                        
            new LevelSettings(16, 6, 6, 7, 8),
                             
            new LevelSettings(18, 4, 5, 7, 8), new LevelSettings(18, 5, 5, 7, 8),
            new LevelSettings(18, 5, 5, 7, 8), new LevelSettings(17, 5, 5, 7, 8),
                        
            new LevelSettings(15, 6, 6, 7, 8),
                             
            new LevelSettings(18, 5, 5, 7, 8), new LevelSettings(17, 5, 5, 7, 8),
            new LevelSettings(17, 5, 5, 7, 8), new LevelSettings(17, 5, 6, 7, 8),
                        
            new LevelSettings(15, 6, 6, 7, 8),
                             
            new LevelSettings(17, 5, 5, 7, 8), new LevelSettings(17, 5, 6, 7, 8),
            new LevelSettings(17, 5, 6, 7, 8), new LevelSettings(17, 5, 6, 7, 8),
                                                                       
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
                        
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 2, ObstacleType.FrozenIce), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce), new ObstaclePlacement(3, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(5, 5, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 1, ObstacleType.PinkJelly), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(2, 5, ObstacleType.Moss), new ObstaclePlacement(4, 5, ObstacleType.LicoriceSwirl), new ObstaclePlacement(3, 6, ObstacleType.VineLock) },
                             
            new[] { new ObstaclePlacement(2, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(4, 2, ObstacleType.FrozenIce), new ObstaclePlacement(3, 4, ObstacleType.Honey) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.PinkJelly), new ObstaclePlacement(3, 4, ObstacleType.Moss), new ObstaclePlacement(2, 5, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(3, 3, ObstacleType.VineLock), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce) },
            new[] { new ObstaclePlacement(1, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 3, ObstacleType.FrozenIce), new ObstaclePlacement(3, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.PinkJelly), new ObstaclePlacement(3, 5, ObstacleType.Moss), new ObstaclePlacement(2, 4, ObstacleType.FrozenIce), new ObstaclePlacement(4, 4, ObstacleType.VineLock) },
                        
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 3, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(5, 5, ObstacleType.FrozenIce), new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(2, 5, ObstacleType.Moss), new ObstaclePlacement(4, 5, ObstacleType.LicoriceSwirl), new ObstaclePlacement(3, 6, ObstacleType.VineLock) },
                             
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(3, 3, ObstacleType.FrozenIce), new ObstaclePlacement(1, 5, ObstacleType.Moss) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.FrozenIce), new ObstaclePlacement(3, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.LicoriceSwirl), new ObstaclePlacement(4, 5, ObstacleType.VineLock) },
            new[] { new ObstaclePlacement(2, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(4, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 4, ObstacleType.PinkJelly), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce), new ObstaclePlacement(5, 5, ObstacleType.Moss) },
                        
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 2, ObstacleType.FrozenIce), new ObstaclePlacement(2, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(4, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.Moss), new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(3, 6, ObstacleType.LicoriceSwirl), new ObstaclePlacement(1, 6, ObstacleType.VineLock) },
                             
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(3, 3, ObstacleType.FrozenIce), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.FrozenIce), new ObstaclePlacement(3, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.PinkJelly), new ObstaclePlacement(4, 5, ObstacleType.VineLock) },
            new[] { new ObstaclePlacement(2, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(4, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 4, ObstacleType.Moss), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce), new ObstaclePlacement(5, 5, ObstacleType.PinkJelly), new ObstaclePlacement(3, 6, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 3, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.Moss), new ObstaclePlacement(4, 5, ObstacleType.FrozenIce), new ObstaclePlacement(3, 6, ObstacleType.VineLock) },
                        
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(2, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(4, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce), new ObstaclePlacement(5, 5, ObstacleType.FrozenIce), new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(3, 6, ObstacleType.Moss), new ObstaclePlacement(1, 6, ObstacleType.LicoriceSwirl), new ObstaclePlacement(5, 6, ObstacleType.VineLock) },
                             
            new[] { new ObstaclePlacement(2, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(4, 2, ObstacleType.FrozenIce), new ObstaclePlacement(3, 4, ObstacleType.PinkJelly), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.FrozenIce), new ObstaclePlacement(3, 3, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.PinkJelly), new ObstaclePlacement(4, 5, ObstacleType.VineLock), new ObstaclePlacement(3, 6, ObstacleType.Moss) },
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(1, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 5, ObstacleType.FrozenIce), new ObstaclePlacement(2, 6, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.FrozenIce), new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly) },
                        
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(2, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(4, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.Moss), new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(3, 6, ObstacleType.FrozenIce), new ObstaclePlacement(1, 6, ObstacleType.LicoriceSwirl), new ObstaclePlacement(5, 6, ObstacleType.VineLock), new ObstaclePlacement(3, 7, ObstacleType.CorrosiveThornVine) },
                             
            new[] { new ObstaclePlacement(2, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(4, 2, ObstacleType.FrozenIce), new ObstaclePlacement(3, 4, ObstacleType.PinkJelly), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.LicoriceSwirl), new ObstaclePlacement(3, 6, ObstacleType.VineLock) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 3, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.PinkJelly), new ObstaclePlacement(4, 5, ObstacleType.FrozenIce), new ObstaclePlacement(3, 6, ObstacleType.Moss) },
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(1, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 5, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 6, ObstacleType.Moss), new ObstaclePlacement(4, 6, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(2, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(4, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce), new ObstaclePlacement(5, 5, ObstacleType.PinkJelly), new ObstaclePlacement(3, 6, ObstacleType.VineLock) },
                        
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(2, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(4, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.Moss), new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(3, 6, ObstacleType.FrozenIce), new ObstaclePlacement(1, 6, ObstacleType.LicoriceSwirl), new ObstaclePlacement(5, 6, ObstacleType.VineLock), new ObstaclePlacement(3, 7, ObstacleType.CorrosiveThornVine) },
                             
            new[] { new ObstaclePlacement(2, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(4, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 4, ObstacleType.PinkJelly), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce), new ObstaclePlacement(5, 5, ObstacleType.Moss), new ObstaclePlacement(3, 6, ObstacleType.LicoriceSwirl) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 3, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.PinkJelly), new ObstaclePlacement(4, 5, ObstacleType.FrozenIce), new ObstaclePlacement(3, 6, ObstacleType.Moss), new ObstaclePlacement(1, 6, ObstacleType.VineLock) },
            new[] { new ObstaclePlacement(2, 1, ObstacleType.Honey), new ObstaclePlacement(4, 1, ObstacleType.PinkJelly), new ObstaclePlacement(1, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 5, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 6, ObstacleType.Moss), new ObstaclePlacement(4, 6, ObstacleType.LicoriceSwirl), new ObstaclePlacement(3, 7, ObstacleType.FrozenIce) },
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(2, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(4, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.FrozenIce), new ObstaclePlacement(5, 5, ObstacleType.PinkJelly), new ObstaclePlacement(3, 6, ObstacleType.Moss), new ObstaclePlacement(3, 7, ObstacleType.VineLock) },
                              
            new[] { new ObstaclePlacement(1, 1, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 1, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 1, ObstacleType.WoodenCrate), new ObstaclePlacement(1, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 3, ObstacleType.WoodenCrate), new ObstaclePlacement(2, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(4, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(3, 5, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(1, 5, ObstacleType.Moss), new ObstaclePlacement(5, 5, ObstacleType.Moss), new ObstaclePlacement(2, 2, ObstacleType.Honey), new ObstaclePlacement(4, 2, ObstacleType.PinkJelly), new ObstaclePlacement(1, 6, ObstacleType.FrozenIce), new ObstaclePlacement(5, 6, ObstacleType.FrozenIce), new ObstaclePlacement(2, 6, ObstacleType.LicoriceSwirl), new ObstaclePlacement(4, 6, ObstacleType.VineLock), new ObstaclePlacement(3, 7, ObstacleType.CorrosiveThornVine) },
                              
            new[] { new ObstaclePlacement(1, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(5, 2, ObstacleType.WoodenCrate), new ObstaclePlacement(3, 4, ObstacleType.CorrosiveThornVine), new ObstaclePlacement(2, 5, ObstacleType.PinkJelly), new ObstaclePlacement(4, 5, ObstacleType.FrozenIce), new ObstaclePlacement(1, 6, ObstacleType.Moss), new ObstaclePlacement(5, 6, ObstacleType.LicoriceSwirl), new ObstaclePlacement(3, 7, ObstacleType.VineLock) }
        };

        public static GameManager Instance { get; private set; }

        [Header("Level Configuration")]
        [SerializeField] private LevelDatabase levelDatabase;
        private BattleSystem battleSystem;

        [Header("Startup")]
        [SerializeField] private bool showMainMenuOnLaunch = true;
        public bool IsAtMainMenu { get; private set; }

                                                                        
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

                                                                              
        public int TargetRockets      { get; private set; }

                                                                             
        public int CollectedRockets   { get; private set; }
        public bool IsGameOver         { get; private set; }
        public bool DidWin             { get; private set; }
        public bool IsPaused           { get; private set; }
        public LevelDefinition CurrentLevel { get; private set; }
        public bool HasConfiguredGrid => CurrentLevel != null
            ? CurrentLevel.useAuthoredGrid
            : IsBuiltInCampaignRound;
        private bool IsBuiltInCampaignRound => CurrentRound > 0 && CurrentRound <= BuiltInCampaignSettings.Length;

                                                                         
                                                                                             
        public event Action OnGameStateChanged;

                                                                         
        public event Action OnWin;

                                                                                   
        public event Action OnLose;

                                                                         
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
                                                                            
                                                                          
                                                                                 
                if (showMainMenuOnLaunch)
                {
                    Coins = PlayerPrefs.GetInt("Coins",0);
                    HighScore = PlayerPrefs.GetInt("HighScore",0);
                    IsAtMainMenu = true;
                    SetPaused(true);
                    MainMenuController.Open(this);
                }
                else StartNewGame();
                if (GetComponent<DebugCheatMenu>() == null)
                    gameObject.AddComponent<DebugCheatMenu>();
            }
            else Destroy(gameObject);
        }

        private static void ForceUprightPortrait()
        {
                                                                                
                                                                               
                                                       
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

        private void Update()
        {
            if (!IsPaused && Application.isFocused) LevelStudy.Tick(Time.unscaledDeltaTime);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                LevelStudy.Finish(this,"exit");
                Time.timeScale = 1f;
                Instance = null;
            }
        }

                                                                          
                                
                                                                          

                                                                     
        public void StartNewGame()
        {
            IsAtMainMenu = false;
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

                                                                                         
        private void SetupRound(int round)
        {
            LevelStudy.Finish(this,"restart");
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
            LevelStudy.Begin(this);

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

                                                                                                                  
        private void ApplySettings(LevelDefinition settings)
        {
            MovesRemaining = settings.moves;
            TargetRockets = settings.targetRockets;
            AvailableColorCount = settings.availableColorCount;
            RocketsVisibleAtOnce = settings.rocketsVisibleAtOnce;
            BoardWidth = settings.boardWidth;
            BoardHeight = settings.boardHeight;
        }

                                                                          
                                
                                                                          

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

                                                                          
                                         
                                                                          

                     
                                                                  
                      
        public void UseMove()
        {
            if (MovesRemaining <= 0) return;

            MovesRemaining--;
            LevelStudy.Move();
            battleSystem?.SpendAction();
            OnGameStateChanged?.Invoke();
        }

                                                                                              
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

                                                                          
                                     
                                                                          

                     
                                                                    
                      
        public AmmoType GetNextAmmoType() => battleSystem != null ? battleSystem.NextAmmo() : AmmoType.ArmorPiercing;

        public void OnRocketCollected(AmmoType ammo = AmmoType.ArmorPiercing)
        {
            GameAudio.Instance?.PlayRocketReward();
            GameAudio.Instance?.PlayMonkeyHappy();
            CollectedRockets++;
            AddScore(500);                                       
            AddCoins(1);
            OnGameStateChanged?.Invoke();

                                                                           
                                                                                 
            battleSystem?.Fire(ammo);

                                                                          
            if (CollectedRockets >= TargetRockets)
            {
                Win();
            }
        }

                                                                          
                                 
                                                                          

        private void EvaluateGameEnd()
        {
            if (CollectedRockets >= TargetRockets)
                Win();
            else
                Lose();
        }

        private void Win()
        {
                                                                           
                                                                        
            if (IsGameOver || CollectedRockets < TargetRockets) return;
            IsGameOver = true;
            DidWin = true;
            LevelStudy.Finish(this,"win");
            CampaignProgress.RecordWin(CurrentRound,TotalLevels);
            AddCoins(50);                                

                                                                           
                                                                             
                                                                           
                                                           
            SetPaused(true);
            OnWin?.Invoke();
        }

        private void Lose()
        {
            if (IsGameOver) return;
            IsGameOver = true;
            DidWin = false;
            LevelStudy.Finish(this,"loss");
            OnLose?.Invoke();
        }

                                                                          
                                    
                                                                          

        public bool AdvanceToNextRound()
        {
            if (CurrentRound >= TotalLevels)
                return false;

            SetPaused(false);
            CurrentRound++;
            SetupRound(CurrentRound);
            battleSystem?.Begin(CurrentRound);

                                       
            if (GridManager.Instance != null)
                GridManager.Instance.GenerateGrid();

            return true;
        }

                                                                              
        public void RestartCurrentLevel()
        {
            SetPaused(false);
            SetupRound(CurrentRound);
            battleSystem?.Begin(CurrentRound);
            if (GridManager.Instance != null)
                GridManager.Instance.GenerateGrid();
        }

        /// <summary>Starts a one-based campaign level. Used by the in-game debug menu.</summary>
        public bool StartLevel(int levelNumber)
        {
            if (levelNumber < 1 || levelNumber > TotalLevels)
                return false;

            SetPaused(false);
            Score = 0;
            Coins = PlayerPrefs.GetInt("Coins", 0);
            HighScore = PlayerPrefs.GetInt("HighScore", 0);
            CurrentRound = levelNumber;
            SetupRound(CurrentRound);
            battleSystem?.Begin(CurrentRound);
            GridManager.Instance?.GenerateGrid();
            GameAudio.Instance?.PlayLevelStart();
            return true;
        }

        public void BeginFromMainMenu(int levelNumber)
        {
            if (levelNumber < 1 || levelNumber > TotalLevels) return;
            IsAtMainMenu = false;
            StartLevel(levelNumber);
        }

        /// <summary>Ends the current level as a win for debug testing.</summary>
        public void DebugForceWin()
        {
            LevelStudy.Finish(this,"debug");
            if (IsGameOver) return;
            CollectedRockets = TargetRockets;
            OnGameStateChanged?.Invoke();
            Win();
        }

        /// <summary>Ends the current level as a loss for debug testing.</summary>
        public void DebugForceLose()
        {
            LevelStudy.Finish(this,"debug");
            Lose();
        }

                                                                                                    
        public int GetInitialGridCode(int x, int y)
        {
                                                                             
                                                                              
                                                              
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

                                                                                                                               
        public int GetUnderlyingFruitCode(int x, int y)
        {
            return CurrentLevel != null && CurrentLevel.useAuthoredGrid
                ? CurrentLevel.GetUnderlyingFruitCode(x, y)
                : 0;
        }

                                                                                                  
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
