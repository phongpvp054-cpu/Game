using UnityEngine;

namespace BlockBlast
{
                 
                                                                                
                                                                              
                                                
                  
    [DisallowMultipleComponent]
    public sealed class LevelCell : MonoBehaviour
    {
        [SerializeField] private int gridX;
        [SerializeField] private int gridY;
        [SerializeField] private int blockCode;
        [SerializeField] private int obstacleCode;

        public int GridX => gridX;
        public int GridY => gridY;
        public int BlockCode => blockCode;
        public int ObstacleCode => obstacleCode;

        public void Configure(int x, int y, int code, int obstacle)
        {
            gridX = x;
            gridY = y;
            blockCode = code;
            obstacleCode = obstacle;
        }
    }
}
