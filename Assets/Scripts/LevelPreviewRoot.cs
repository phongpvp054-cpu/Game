using UnityEngine;

namespace BlockBlast
{
                                                                                                                           
    [DisallowMultipleComponent]
    public sealed class LevelPreviewRoot : MonoBehaviour
    {
        [SerializeField] private LevelDatabase database;
        [SerializeField] private int levelIndex;

        public LevelDatabase Database => database;
        public int LevelIndex => levelIndex;

        public void Configure(LevelDatabase source, int index)
        {
            database = source;
            levelIndex = index;
        }
    }
}
