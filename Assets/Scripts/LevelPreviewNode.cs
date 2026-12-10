using UnityEngine;

namespace BlockBlast
{
                                                                                                                  
    [DisallowMultipleComponent]
    public sealed class LevelPreviewNode : MonoBehaviour
    {
        [SerializeField] private LevelPreviewNodeKind kind;
        [SerializeField] private int code;
        [SerializeField] private int column = -1;
        [SerializeField] private int row = -1;
        [SerializeField] private int layer = -1;

        public LevelPreviewNodeKind Kind => kind;
        public int Code => code;
        public int Column => column;
        public int Row => row;
        public int Layer => layer;

        public void Configure(LevelPreviewNodeKind nodeKind, int nodeCode, int x = -1, int y = -1, int layerIndex = -1)
        {
            kind = nodeKind;
            code = nodeCode;
            column = x;
            row = y;
            layer = layerIndex;
        }
    }
}
