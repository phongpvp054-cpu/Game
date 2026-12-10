using System;
using System.IO;
using BlockBlast;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class MenuLayoutValidation
{
    public static void Run()
    {
        Validate("iPhone12",1170,2532,new Rect(0,102,1170,2289));
        Validate("Portrait16x9",1080,1920,new Rect(0,0,1080,1920));
        Validate("Tablet",1536,2048,new Rect(0,24,1536,2000));
        File.WriteAllText("layout-results.txt","PASS: iPhone12 1170x2532, 9:16 1080x1920, tablet 1536x2048. Background covers display; buttons stay within safe area; no content aspect fitter.\n");
    }

    private static void Validate(string name,int width,int height,Rect safe)
    {
        var scene=EditorSceneManager.NewPreviewScene();
        RenderTexture previous=RenderTexture.active,target=null;
        Texture2D image=null;
        try
        {
            var cameraObject=new GameObject("Layout Camera",typeof(Camera));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject,scene);
            Camera camera=cameraObject.GetComponent<Camera>();camera.scene=scene;
            float logicalHeight=1080f*height/width;
            camera.orthographic=true;camera.orthographicSize=logicalHeight*.005f;
            camera.transform.position=new Vector3(0,0,-20);
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            target=new RenderTexture(width,height,24);camera.targetTexture=target;
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(BlockBlast.Editor.MainMenuAssetBuilder.PrefabPath);
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(asset,scene);
            var menu=obj.GetComponent<MainMenuController>();
            var canvas=obj.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;
            if(obj.GetComponent<CanvasScaler>().matchWidthOrHeight!=0f)throw new Exception("Canvas still scales by height.");
            obj.GetComponent<CanvasScaler>().enabled=false;
            var root=(RectTransform)obj.transform;root.pivot=Vector2.one*.5f;
            root.sizeDelta=new Vector2(1080f,logicalHeight);root.position=Vector3.zero;root.localScale=Vector3.one*.01f;
            menu.safeArea.anchorMin=new Vector2(safe.xMin/width,safe.yMin/height);
            menu.safeArea.anchorMax=new Vector2(safe.xMax/width,safe.yMax/height);
            menu.safeArea.offsetMin=menu.safeArea.offsetMax=Vector2.zero;
            Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(root);Canvas.ForceUpdateCanvases();
            RectTransform background=(RectTransform)obj.transform.Find("Tropical Background");
            if(background==null||background.parent!=root)throw new Exception("Background remains inside safe area.");
            if(menu.safeArea.Find("Portrait Layout").GetComponent<AspectRatioFitter>()!=null)throw new Exception("Content still locked to 9:16.");
            AssertContains(root,background,false,name+" background");
            foreach(var button in new[]{menu.startButton,menu.progressButton,menu.settingsButton})
                AssertContains(menu.safeArea,(RectTransform)button.transform,true,name+" "+button.name);
            camera.Render();RenderTexture.active=target;
            image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
            Color top=image.GetPixel(width/2,height-3),bottom=image.GetPixel(width/2,3);
            if(top.maxColorComponent<.05f||bottom.maxColorComponent<.05f)throw new Exception(name+" has a black band.");
            Directory.CreateDirectory("Previews");File.WriteAllBytes("Previews/"+name+".png",image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=previous;
            if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}
            if(image!=null)UnityEngine.Object.DestroyImmediate(image);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private static void AssertContains(RectTransform outer,RectTransform inner,bool innerMustFit,string message)
    {
        var a=new Vector3[4];var b=new Vector3[4];outer.GetWorldCorners(a);inner.GetWorldCorners(b);
        if(!innerMustFit){var temp=a;a=b;b=temp;}
        if(b[0].x<a[0].x-.001f||b[0].y<a[0].y-.001f||b[2].x>a[2].x+.001f||b[2].y>a[2].y+.001f)
            throw new Exception(message+" has invalid bounds.");
    }
}
