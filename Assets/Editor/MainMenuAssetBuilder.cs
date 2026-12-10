using UnityEditor;
using UnityEngine;

namespace BlockBlast.Editor
{
    internal sealed class MainMenuSpriteImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/UI/MainMenu/") || !assetPath.EndsWith(".png")) return;
            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
        }
    }

    [InitializeOnLoad]
    public static class MainMenuAssetBuilder
    {
        public const string PrefabPath = "Assets/Resources/UI/MainMenu/MainMenu.prefab";

        static MainMenuAssetBuilder() => EditorApplication.delayCall += EnsurePrefab;

        private static void EnsurePrefab()
        {
            if (Application.isPlaying || AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) return;
            if (Resources.Load<Sprite>("UI/MainMenu/background") == null) return;
            BuildPrefab();
        }

        [MenuItem("Block Blast/Main Menu/Create Editable Prefab If Missing")]
        public static void BuildPrefab()
        {
            foreach (string name in new[] { "background", "logo", "start", "progress", "settings" })
            {
                string path = "Assets/Resources/UI/MainMenu/"+name+".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && (importer.textureShape != TextureImporterShape.Texture2D ||
                    importer.textureType != TextureImporterType.Sprite))
                {
                    importer.textureShape = TextureImporterShape.Texture2D;
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.SaveAndReimport();
                }
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
            {
                GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
                try
                {
                    bool repaired = false;
                    foreach (var image in contents.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                    {
                        string name = image.name == "Tropical Background" ? "background" :
                            image.name == "Monkey Crush Logo" ? "logo" : image.name == "Start Button" ? "start" :
                            image.name == "Progress Button" ? "progress" : image.name == "Settings Button" ? "settings" : null;
                        if (name == null || image.sprite != null) continue;
                        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/MainMenu/"+name+".png");
                        repaired |= image.sprite != null;
                    }
                    if (repaired) PrefabUtility.SaveAsPrefabAsset(contents,PrefabPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(contents); }
                return;
            }
            MainMenuController menu = MainMenuViewFactory.Create(false);
            try
            {
                PrefabUtility.SaveAsPrefabAsset(menu.gameObject,PrefabPath);
                AssetDatabase.SaveAssets();
            }
            finally { Object.DestroyImmediate(menu.gameObject); }
        }

        [MenuItem("Block Blast/Main Menu/Edit Main Menu Prefab")]
        private static void SelectPrefab()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) return;
            Selection.activeObject = prefab;
            AssetDatabase.OpenAsset(prefab);
        }

        [MenuItem("Block Blast/Main Menu/Render Preview")]
        public static void BuildAndRenderPreview()
        {
            BuildPrefab();
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            RenderTexture target = null;
            Texture2D image = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                GameObject cameraObject = new GameObject("Preview Camera",typeof(Camera));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject,scene);
                Camera camera = cameraObject.GetComponent<Camera>();
                camera.scene = scene;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
                camera.orthographic = true; camera.orthographicSize = 9.6f;
                camera.transform.position = new Vector3(0f,0f,-20f);
                target = new RenderTexture(1080,1920,24); camera.targetTexture = target;
                GameObject menu = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath),scene);
                Canvas canvas = menu.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = camera;
                menu.GetComponent<UnityEngine.UI.CanvasScaler>().enabled = false;
                RectTransform root = (RectTransform)canvas.transform;
                root.sizeDelta = new Vector2(1080f,1920f);
                root.position = Vector3.zero; root.localScale = Vector3.one * .01f;
                canvas.scaleFactor = 1f;
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(root);
                Canvas.ForceUpdateCanvases();
                camera.Render(); RenderTexture.active = target;
                image = new Texture2D(1080,1920,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,1080,1920),0,0); image.Apply();
                System.IO.Directory.CreateDirectory("Docs/Previews");
                System.IO.File.WriteAllBytes("Docs/Previews/MainMenu.png",image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                if (target != null) { target.Release(); Object.DestroyImmediate(target); }
                if (image != null) Object.DestroyImmediate(image);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
