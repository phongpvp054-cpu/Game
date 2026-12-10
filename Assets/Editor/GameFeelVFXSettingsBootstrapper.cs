#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace BlockBlast.Editor
{
                                                                                                       
    [InitializeOnLoad]
    internal static class GameFeelVFXSettingsBootstrapper
    {
        private const string AssetPath = "Assets/Resources/GameFeelVFXSettings.asset";

        static GameFeelVFXSettingsBootstrapper()
        {
            EditorApplication.delayCall += EnsureAssetExists;
        }

        [MenuItem("Block Blast/Select Game Feel Text Settings")]
        [MenuItem("Block Blast/Select Special Block VFX Settings")]
        private static void SelectSettings()
        {
            EnsureAssetExists();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameFeelVFXSettings>(AssetPath);
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        private static void EnsureAssetExists()
        {
            if (AssetDatabase.LoadAssetAtPath<GameFeelVFXSettings>(AssetPath) != null) return;

            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");

            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameFeelVFXSettings>(), AssetPath);
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
