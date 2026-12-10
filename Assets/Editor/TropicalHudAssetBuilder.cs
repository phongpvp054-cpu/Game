using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBlast.Editor
{
    internal sealed class TropicalHudTextureImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/UI/TropicalHUD/") || !assetPath.EndsWith(".png")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
        }
    }

    [InitializeOnLoad]
    public static class TropicalHudAssetBuilder
    {
        public const string PrefabPath = "Assets/Resources/UI/TropicalHUD/TropicalTopHUD.prefab";
        static TropicalHudAssetBuilder() => EditorApplication.delayCall += EnsurePrefab;

        private static void EnsurePrefab()
        {
            if (Application.isPlaying || AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) return;
            if (Resources.Load<Texture2D>("UI/TropicalHUD/01_Frame_Green") != null) BuildPrefab();
        }

        [MenuItem("Block Blast/Top HUD/Create Editable Prefab If Missing")]
        public static void BuildPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) return;
            PortraitGameHUD hud = TropicalHudViewFactory.Create(null);
            try { PrefabUtility.SaveAsPrefabAsset(hud.gameObject, PrefabPath); AssetDatabase.SaveAssets(); }
            finally { Object.DestroyImmediate(hud.gameObject); }
        }

        [MenuItem("Block Blast/Top HUD/Edit Prefab")]
        private static void EditPrefab()
        {
            BuildPrefab();
            AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
        }

        [MenuItem("Block Blast/Top HUD/Render Artwork Preview")]
        public static void RenderPreview()
        {
            BuildPrefab();
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            RenderTexture target = null;
            Texture2D image = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                var cameraObject = new GameObject("HUD Preview Camera", typeof(Camera));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, scene);
                Camera camera = cameraObject.GetComponent<Camera>(); camera.scene = scene;
                camera.orthographic = true; camera.orthographicSize = 1.8f;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.12f, .50f, .64f);
                camera.transform.position = new Vector3(0, 0, -20);
                target = new RenderTexture(1080, 360, 24); camera.targetTexture = target;
                var canvasObject = new GameObject("Preview Canvas", typeof(RectTransform), typeof(Canvas));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvasObject, scene);
                Canvas canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = camera;
                var rect = (RectTransform)canvas.transform; rect.sizeDelta = new Vector2(1080, 360); rect.localScale = Vector3.one * .01f;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), canvas.transform);
                var hud = instance.GetComponent<PortraitGameHUD>();
                var hudRect = (RectTransform)hud.transform;
                hudRect.sizeDelta = new Vector2(1056, 308); hudRect.anchoredPosition = new Vector2(0, -20);
                // Illustration values only; never saved to the game prefab.
                hud.scoreValue.text = "12,430"; hud.monkeyValue.text = "18"; hud.movesValue.text = "25";
                hud.levelValue.text = "MÀN 1/50"; hud.walletValue.text = "XU 24,910  ·  KỶ LỤC 30,150";
                hud.progressFill.anchorMax = new Vector2(.67f, 1);
                for (int i = 0; i < hud.filledStars.Length; i++) hud.filledStars[i].enabled = i < 2;
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect); Canvas.ForceUpdateCanvases();
                camera.Render(); RenderTexture.active = target;
                image = new Texture2D(1080, 360, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1080, 360), 0, 0); image.Apply();
                System.IO.Directory.CreateDirectory("Docs/Previews");
                System.IO.File.WriteAllBytes("Docs/Previews/TropicalTopHUD.png", image.EncodeToPNG());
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
