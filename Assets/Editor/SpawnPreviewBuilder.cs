using System;
using UnityEditor;
using UnityEngine;

namespace BlockBlast.Editor
{
                                                                                                                  
    public static class SpawnPreviewBuilder
    {
        public static void Build(LevelDefinition level, GridManager grid, Transform parent,
            Func<Transform, GridManager, int, int, int, GameObject> createLayerVisual)
        {
            level.EnsureSpawnLayers();
            for (int x = 0; x < level.boardWidth; x++)
            {
                GameObject column = new GameObject($"Column_{x}");
                Undo.RegisterCreatedObjectUndo(column, "Build Spawn Preview");
                Undo.SetTransformParent(column.transform, parent, "Build Spawn Preview");
                column.transform.position = LevelPreviewBuilder.GetPreviewPosition(level, grid, x, level.boardHeight + 1);
                column.AddComponent<LevelPreviewNode>().Configure(LevelPreviewNodeKind.SpawnColumn, 0, x);

                for (int layer = 0; layer < level.spawnLayers.Count; layer++)
                    createLayerVisual(column.transform, grid, level.GetSpawnLayerCode(layer, x), x, layer);
            }
        }
    }
}
