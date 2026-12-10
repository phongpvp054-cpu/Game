using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BlockBlast;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class MainMenuSmoke
{
    private const string Active = "MainMenuSmoke.Active";
    private const string ExitCode = "MainMenuSmoke.ExitCode";
    private static int stage;
    private static double started;
    private static GameManager manager;
    private static GridManager grid;
    private static MainMenuController menu;
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;

    static MainMenuSmoke()
    {
        int exit = SessionState.GetInt(ExitCode,-1);
        if (exit >= 0)
        {
            SessionState.SetInt(ExitCode,-1);
            EditorApplication.delayCall += () => EditorApplication.Exit(exit);
        }
        else if (SessionState.GetBool(Active,false))
        {
            started = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
        }
    }

    public static void Run()
    {
        BlockBlast.Editor.MainMenuAssetBuilder.BuildAndRenderPreview();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),"Assets/MenuSmoke.unity");
        SessionState.SetBool(Active,true);
        EditorApplication.isPlaying = true;
    }

    private static void Check(bool condition,string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Property(string name,object value) => typeof(GameManager).GetProperty(name).SetValue(manager,value);

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        try
        {
            Check(EditorApplication.timeSinceStartup-started < 35d,"Menu flow timed out.");
            if (stage == 0)
            {
                var gameObject = new GameObject("Game Manager"); gameObject.SetActive(false);
                manager = gameObject.AddComponent<GameManager>();
                typeof(GameManager).GetProperty("Instance").SetValue(null,manager);
                Property("IsAtMainMenu",true); manager.SetPaused(true);
                var database = ScriptableObject.CreateInstance<LevelDatabase>();
                database.levels = new List<LevelDefinition>
                {
                    new LevelDefinition { boardWidth=3,boardHeight=3,targetRockets=0,rocketsVisibleAtOnce=0,moves=10,availableColorCount=4 },
                    new LevelDefinition { boardWidth=3,boardHeight=3,targetRockets=0,rocketsVisibleAtOnce=0,moves=12,availableColorCount=4 }
                };
                typeof(GameManager).GetField("levelDatabase",Flags).SetValue(manager,database);
                var gridObject = new GameObject("Grid"); grid = gridObject.AddComponent<GridManager>(); grid.enabled=false;
                var prefab = new GameObject("Fruit prefab",typeof(SpriteRenderer),typeof(BoxCollider2D),typeof(BlockBlast.Block));
                prefab.transform.position = Vector3.one*100f;
                typeof(GridManager).GetField("blockPrefab",Flags).SetValue(grid,prefab);
                var hud = new GameObject("Gameplay canvas",typeof(Canvas),typeof(GraphicRaycaster));
                CampaignProgress.RecordWin(1,2);
                menu = MainMenuController.Open(manager);
                Check(menu.startButton.image.sprite != null && menu.progressButton.image.sprite != null,"Menu art did not import as sprites.");
                Check(!hud.GetComponent<Canvas>().enabled,"Gameplay HUD remained visible under menu.");
                Check(!grid.IsProcessing() && manager.IsPaused && Time.timeScale==0f,"Gameplay started behind the menu.");
                menu.settingsButton.onClick.Invoke();
                Check(menu.settingsPanel.activeSelf && manager.IsAtMainMenu,"Settings did not open on menu.");
                menu.closeSettingsButton.onClick.Invoke();
                Check(!menu.settingsPanel.activeSelf && manager.IsPaused,"Closing settings unpaused the board.");
                menu.progressButton.onClick.Invoke();
                Check(menu.progressPanel.activeSelf && menu.levelGrid.GetComponentsInChildren<Button>().Length==2,"Progress did not list two unlocked levels.");
                Check(menu.progressSummary.text.Contains("1 / 2"),"Saved progress not displayed.");
                menu.closeProgressButton.onClick.Invoke();
                menu.startButton.onClick.Invoke();
                Check(!manager.IsAtMainMenu && !manager.IsPaused,"Start did not release menu pause.");
                Check(hud.GetComponent<Canvas>().enabled && hud.GetComponent<GraphicRaycaster>().enabled,"Gameplay HUD was not restored.");
                Check(manager.CurrentRound==2 && manager.MovesRemaining==12,"Start did not load the latest unlocked level.");
                stage=1;
            }
            else if (!grid.IsProcessing())
            {
                Check(menu==null,"Menu remained after entering gameplay.");
                Check(Time.timeScale==1f,"Game stayed paused.");
                File.WriteAllText("menu-smoke-results.txt","PASS: sprites, initial pause, hidden HUD, settings open/close, progress list, persisted unlock, start button, level setup, HUD restore, grid settles, menu destroyed.\n");
                Finish(0);
            }
        }
        catch(Exception exception)
        {
            File.WriteAllText("menu-smoke-results.txt","FAIL: "+exception);
            Debug.LogException(exception); Finish(1);
        }
    }

    private static void Finish(int code)
    {
        EditorApplication.update -= Tick;
        SessionState.SetBool(Active,false); SessionState.SetInt(ExitCode,code);
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.Exit(code);
        };
        EditorApplication.isPlaying=false;
    }
}
