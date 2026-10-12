using UnityEditor;
using UnityEngine;

namespace BlockBlast.Editor
{
    [CustomEditor(typeof(LevelPreviewRoot))]
    public sealed class LevelPreviewEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            LevelPreviewRoot preview = (LevelPreviewRoot)target;
            EditorGUILayout.LabelField("Level Preview", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Database", preview.Database != null ? preview.Database.name : "Missing");
            EditorGUILayout.LabelField("Level", (preview.LevelIndex + 1).ToString());
            EditorGUILayout.HelpBox("Các child có thể chỉnh trực tiếp. Save Level sẽ đọc lại hierarchy và ghi về data.", MessageType.Info);

            using (new EditorGUI.DisabledScope(preview.Database == null || Application.isPlaying))
            {
                if (GUILayout.Button("Build Visual Scene"))
                    SceneVisualBuilder.BuildVisualScene();
                if (GUILayout.Button("Build Level Preview"))
                    LevelPreviewBuilder.Build(preview.Database, preview.LevelIndex);
                if (GUILayout.Button("Save Level"))
                    LevelSerializer.Save(preview.Database, preview.LevelIndex);
            }
            if (GUILayout.Button("Clear Preview") && !Application.isPlaying)
                LevelPreviewBuilder.ClearAllPreviews();
        }
    }
}
