using UnityEngine;

namespace BlockBlast
{
    /// <summary>Serialized identity used to register an editor-built board or hide its spawn preview at runtime.</summary>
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
