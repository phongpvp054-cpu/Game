using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BlockBlast;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using GameBlock = BlockBlast.Block;

public class Match3ResolutionTests
{
    private GridManager board;
    private GameManager game;
    private GameObject root;
    private GameObject prefab;
    private readonly List<GameObject> owned = new List<GameObject>();
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;

    private static void Set(object target, string field, object value) => target.GetType().GetField(field, Flags).SetValue(target, value);
    private static void Property(object target, string name, object value) => target.GetType().GetProperty(name).SetValue(target, value);
    private static List<Vector2Int> Matches(GridManager grid) => (List<Vector2Int>)typeof(GridManager).GetMethod("FindAllMatches", Flags).Invoke(grid, new object[] { null });
    private static BlockBlast.Block[,] Cells(GridManager grid) => (BlockBlast.Block[,])typeof(GridManager).GetField("grid", Flags).GetValue(grid);

    [SetUp]
    public void Setup()
    {
        var gameObject = new GameObject("TestGameManager");
        gameObject.SetActive(false); // Avoid HUD, audio, preferences and scene startup.
        owned.Add(gameObject);
        game = gameObject.AddComponent<GameManager>();
        typeof(GameManager).GetProperty("Instance").SetValue(null, game);
        Property(game, "CurrentRound", 1);
        Property(game, "BoardWidth", 3);
        Property(game, "BoardHeight", 3);
        Property(game, "MovesRemaining", 10);
        var gridObject = new GameObject("TestGrid");
        owned.Add(gridObject);
        board = gridObject.AddComponent<GridManager>();
        board.enabled = false; // Coroutines run; Start must not generate a second board.
        prefab = new GameObject("TestBlockPrefab", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(GameBlock));
        owned.Add(prefab);
        prefab.transform.position = new Vector3(100,100,0);
        Set(board, "blockPrefab", prefab);
        Set(board, "minimumColumnHeight", 1);
        Set(board, "maximumColumnHeight", 1);
        Set(board, "rocketsVisibleAtOnce", 0);
        root = new GameObject("LevelBoard");
        owned.Add(root);
        root.AddComponent<LevelPreviewRoot>().Configure(null, 0);
    }

    private GameBlock[,] Authored(int[,] colors)
    {
        var blocks = new GameBlock[3,3];
        for (int y=0; y<3; y++) for (int x=0; x<3; x++)
        {
            var cell = new GameObject("Cell");
            cell.transform.SetParent(root.transform);
            cell.AddComponent<LevelCell>().Configure(x,y,colors[y,x],0);
            var visual = Object.Instantiate(prefab, cell.transform);
            visual.transform.position = board.GetWorldPos(x,y);
            blocks[x,y] = visual.GetComponent<GameBlock>();
        }
        return blocks;
    }

    private IEnumerator Settled()
    {
        float deadline = Time.realtimeSinceStartup + 12f;
        while (board.IsProcessing() && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsFalse(board.IsProcessing(), "Resolution did not release the board lock.");
    }

    [UnityTest]
    public IEnumerator AuthoredOpeningHorizontalMatchPopsWithoutSpendingMove()
    {
        var original = Authored(new int[,] {{1,1,1},{2,3,4},{3,4,2}});
        board.GenerateGrid();
        yield return Settled();
        for (int x=0;x<3;x++) Assert.IsTrue(original[x,0] == null, "Authored opening triple remained alive.");
        Assert.AreEqual(10,game.MovesRemaining);
        Assert.IsEmpty(Matches(board));
    }

    [UnityTest]
    public IEnumerator AuthoredOpeningVerticalMatchPops()
    {
        var original = Authored(new int[,] {{1,2,3},{1,3,4},{1,4,2}});
        board.GenerateGrid();
        yield return Settled();
        for (int y=0;y<3;y++) Assert.IsTrue(original[0,y] == null);
        Assert.IsEmpty(Matches(board));
    }

    [UnityTest]
    public IEnumerator OpeningLocksInputBeforeFirstFrame()
    {
        Authored(new int[,] {{1,1,1},{2,3,4},{3,4,2}});
        board.GenerateGrid();
        Assert.IsTrue(board.IsProcessing(), "Input remained enabled while opening resolution was pending.");
        board.TrySwapBlocks(0,1,Vector2Int.right);
        Assert.AreEqual(BlockColor.Red, Cells(board)[0,1].colorType);
        yield return Settled();
        Assert.AreEqual(10,game.MovesRemaining);
    }

    [UnityTest]
    public IEnumerator HorizontalSwapMatchPopsAndCostsOneMove()
    {
        var original = Authored(new int[,] {{1,2,1},{2,1,3},{3,4,2}});
        board.GenerateGrid();
        yield return Settled();
        board.TrySwapBlocks(1,0,Vector2Int.up);
        yield return Settled();
        Assert.IsTrue(original[0,0] == null && original[1,1] == null && original[2,0] == null);
        Assert.AreEqual(9,game.MovesRemaining);
        Assert.IsEmpty(Matches(board));
    }

    [UnityTest]
    public IEnumerator RestartReplacesPendingOpeningRoutine()
    {
        var original = Authored(new int[,] {{1,1,1},{2,3,4},{3,4,2}});
        board.GenerateGrid();
        board.GenerateGrid();
        yield return Settled();
        for (int x=0;x<3;x++) Assert.IsTrue(original[x,0] == null);
        Assert.AreEqual(10,game.MovesRemaining);
        Assert.IsEmpty(Matches(board));
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        if(board != null) board.StopAllCoroutines();
        foreach (var block in Object.FindObjectsOfType<GameBlock>()) Object.Destroy(block.gameObject);
        foreach (var obj in owned) if(obj != null) Object.Destroy(obj);
        owned.Clear();
        yield return null;
        typeof(GameManager).GetProperty("Instance").SetValue(null, null);
        typeof(GridManager).GetProperty("Instance").SetValue(null, null);
    }
}
