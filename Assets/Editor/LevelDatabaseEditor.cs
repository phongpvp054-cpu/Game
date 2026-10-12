using UnityEditor;
using UnityEngine;

namespace BlockBlast.Editor
{
    [CustomEditor(typeof(LevelDatabase))]
    public class LevelDatabaseEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            LevelDatabase database = (LevelDatabase)target;
            EditorGUILayout.LabelField("Block Blast Level Database", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"{database.Count} level đã cấu hình", EditorStyles.miniLabel);
            EditorGUILayout.Space(6f);
            if (GUILayout.Button("Mở Level Editor", GUILayout.Height(30)))
                BlockBlastLevelEditorWindow.Open(database);
            EditorGUILayout.HelpBox(
                "Level Editor ghi trực tiếp các trường LevelDefinition mà GameManager và GridManager đang dùng. Ô Auto (0) luôn để generator hiện tại sinh block.",
                MessageType.Info);
        }
    }
}
