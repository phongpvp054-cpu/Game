using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BlockBlast;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Block = BlockBlast.Block;

// Run in an isolated PlayMode test assembly with the game assembly referenced.
public sealed class SpecialBlockRulesTests
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    private GridManager board;
    private Block[,] cells;
    private readonly List<GameObject> owned = new List<GameObject>();
    private object Call(string method, params object[] args) => typeof(GridManager).GetMethod(method, Private).Invoke(board,args);
    private void Set(string field, object value) => typeof(GridManager).GetField(field,Private).SetValue(board,value);
    private static Vector2Int P(int x,int y) => new Vector2Int(x,y);

    [SetUp]
    public void Setup()
    {
        typeof(GridManager).GetProperty("Instance").SetValue(null,null);
        typeof(GameManager).GetProperty("Instance").SetValue(null,null);
        var obj = new GameObject("Special rule test board"); owned.Add(obj);
        board = obj.AddComponent<GridManager>(); board.enabled = false;
        board.width = board.height = 7;
        cells = new Block[7,7];
        Set("grid",cells); Set("obstacles",new BoardObstacle[7,7]);
        Set("minimumColumnHeight",7); Set("maximumColumnHeight",7); Set("rocketsVisibleAtOnce",0);
        var prefab = new GameObject("Test fruit",typeof(SpriteRenderer),typeof(BoxCollider2D),typeof(Block));
        prefab.transform.position = Vector3.one * 100f; owned.Add(prefab); Set("blockPrefab",prefab);
    }

    private Block Fruit(int x,int y,BlockColor color = BlockColor.Red,SpecialBlockType type = SpecialBlockType.None)
    {
        if (cells[x,y] != null) Object.DestroyImmediate(cells[x,y].gameObject);
        var obj = new GameObject("Test fruit",typeof(SpriteRenderer),typeof(BoxCollider2D),typeof(Block));
        owned.Add(obj); obj.transform.position = board.GetWorldPos(x,y);
        Block block = obj.GetComponent<Block>();
        // Targeting tests need monkey metadata, without loading its animation art in the isolated project.
        if (color == BlockColor.Rocket) block.InitializeSceneMetadata(x,y,color);
        else block.Initialize(x,y,color,null,Color.white);
        block.SetSpecialBlock(type,null); cells[x,y] = block; return block;
    }

    private void Fill()
    {
        for(int x=0;x<7;x++)for(int y=0;y<7;y++) Fruit(x,y,(BlockColor)((x+2*y)%6+1));
    }

    private List<Vector2Int> Matches() => (List<Vector2Int>)Call("FindAllMatches",new object[] { null });
    private HashSet<Vector2Int> Create(Vector2Int? destination=null,Vector2Int? origin=null) =>
        (HashSet<Vector2Int>)Call("CreateMatchedSpecials",Matches(),destination,origin);
    private HashSet<Vector2Int> Combo(SpecialBlockType a,SpecialBlockType b,Vector2Int center) =>
        (HashSet<Vector2Int>)Call("GetComboTargets",a,b,center);

    [Test]
    public void HorizontalSwipeCreatesHorizontalStripeEvenForVerticalFour()
    {
        for(int y=0;y<4;y++)Fruit(2,y);
        var created=Create(P(2,2),P(1,2));
        CollectionAssert.AreEquivalent(new[] { P(2,2) },created);
        Assert.AreEqual(SpecialBlockType.StripedHorizontal,cells[2,2].specialType);
    }

    [Test]
    public void VerticalSwipeCreatesVerticalStripeEvenForHorizontalFour()
    {
        for(int x=0;x<4;x++)Fruit(x,2);
        Create(P(2,2),P(2,1));
        Assert.AreEqual(SpecialBlockType.StripedVertical,cells[2,2].specialType);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void LAndTCreateWrapped(bool tShape)
    {
        Fruit(1,1);Fruit(2,1);Fruit(3,1);
        int column=tShape?2:1; Fruit(column,2);Fruit(column,3);
        var created=Create(); Assert.AreEqual(1,created.Count);
        foreach(var p in created)Assert.AreEqual(SpecialBlockType.Wrapped,cells[p.x,p.y].specialType);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void FiveStraightCreatesBomb(bool vertical)
    {
        for(int i=0;i<5;i++)Fruit(vertical?2:i,vertical?i:2);
        var created=Create(); Assert.AreEqual(1,created.Count);
        foreach(var p in created)Assert.AreEqual(SpecialBlockType.ColorBomb,cells[p.x,p.y].specialType);
    }

    [Test]
    public void IndependentMatchesEachCreateTheirOwnSpecial()
    {
        for(int x=0;x<4;x++){Fruit(x,0,BlockColor.Red);Fruit(x,4,BlockColor.Blue);}
        Assert.AreEqual(2,Create().Count);
    }

    [Test]
    public void BombDoesNotMatchItsStoredFruitColor()
    {
        Fruit(0,0);Fruit(1,0);Fruit(2,0,BlockColor.Red,SpecialBlockType.ColorBomb);
        Assert.IsEmpty(Matches());
    }

    [TestCase(SpecialBlockType.StripedHorizontal)]
    [TestCase(SpecialBlockType.StripedVertical)]
    [TestCase(SpecialBlockType.Wrapped)]
    public void SpecialWithOrdinaryFruitRequiresAMatch(SpecialBlockType type)
    {
        var method=typeof(GridManager).GetMethod("IsSpecialSwap",BindingFlags.Static|BindingFlags.NonPublic);
        Assert.IsFalse((bool)method.Invoke(null,new object[]{type,SpecialBlockType.None}));
        Assert.IsTrue((bool)method.Invoke(null,new object[]{SpecialBlockType.ColorBomb,SpecialBlockType.None}));
    }

    [TestCase(SpecialBlockType.StripedHorizontal,SpecialBlockType.StripedHorizontal)]
    [TestCase(SpecialBlockType.StripedHorizontal,SpecialBlockType.StripedVertical)]
    [TestCase(SpecialBlockType.StripedVertical,SpecialBlockType.StripedVertical)]
    public void StripePairAlwaysClearsCrossAtDestination(SpecialBlockType a,SpecialBlockType b)
    {
        Fill(); var result=Combo(a,b,P(3,3)); Assert.AreEqual(13,result.Count);
        foreach(var p in result)Assert.IsTrue(p.x==3||p.y==3);
    }

    [TestCase(SpecialBlockType.StripedHorizontal)]
    [TestCase(SpecialBlockType.StripedVertical)]
    public void StripeWrappedClearsThreeRowsAndThreeColumns(SpecialBlockType stripe)
    {
        Fill(); var result=Combo(stripe,SpecialBlockType.Wrapped,P(3,3)); Assert.AreEqual(33,result.Count);
        for(int x=0;x<7;x++)for(int y=0;y<7;y++)
            Assert.AreEqual(Mathf.Abs(x-3)<=1||Mathf.Abs(y-3)<=1,result.Contains(P(x,y)));
        CollectionAssert.AreEquivalent(result,Combo(SpecialBlockType.Wrapped,stripe,P(3,3)));
    }

    [TestCase(3,25)]
    [TestCase(0,9)]
    public void WrappedPairClearsFiveSquareAndClipsAtBoardEdge(int center,int count)
    {
        Fill(); Assert.AreEqual(count,Combo(SpecialBlockType.Wrapped,SpecialBlockType.Wrapped,P(center,center)).Count);
    }

    [Test]
    public void TwoBombsClearWholeBoardExceptMonkey()
    {
        Fill();Fruit(6,6,BlockColor.Rocket);
        Assert.AreEqual(48,Combo(SpecialBlockType.ColorBomb,SpecialBlockType.ColorBomb,P(3,3)).Count);
    }

    [TestCase(SpecialBlockType.StripedHorizontal,7)]
    [TestCase(SpecialBlockType.StripedVertical,7)]
    [TestCase(SpecialBlockType.Wrapped,9)]
    public void MatchedSpecialUsesItsOwnBlastShape(SpecialBlockType type,int expected)
    {
        Fill();Fruit(3,3,BlockColor.Red,type);
        var result=(HashSet<Vector2Int>)Call("ExpandSpecialMatches",new[]{P(3,3)},null,null);
        Assert.AreEqual(expected,result.Count);
    }

    [Test]
    public void AuthoredRefillKeepsSpecialTypeAndBaseColor()
    {
        var obj=new GameObject("Inactive test manager");obj.SetActive(false);owned.Add(obj);
        GameManager manager=obj.AddComponent<GameManager>();
        var level=new LevelDefinition { useAuthoredSpawnLayers=true };
        level.EnsureSpawnLayers();level.spawnLayers.Add(new SpawnLayerDefinition());
        level.spawnLayers[0].SetCode(0,SpecialBlockCode.Encode(SpecialBlockType.Wrapped,BlockColor.Green));
        typeof(GameManager).GetProperty("Instance").SetValue(null,manager);
        typeof(GameManager).GetProperty("CurrentLevel").SetValue(manager,level);
        Set("spawnLayerCursors",new int[7]);
        Block block=(Block)Call("SpawnNormalBlockAt",0,0,-1);
        Assert.AreEqual(SpecialBlockType.Wrapped,block.specialType);
        Assert.AreEqual(BlockColor.Green,block.colorType);
    }

    [Test]
    public void ChainExplosionsExcludeMonkeyAndDoNotFireConsumedPairAgain()
    {
        Fill();Fruit(3,3,BlockColor.Red,SpecialBlockType.StripedHorizontal);
        Fruit(2,3,BlockColor.Blue,SpecialBlockType.StripedVertical);
        Fruit(6,3,BlockColor.Rocket);
        var pair=new HashSet<Vector2Int>{P(3,3),P(2,3)};
        var targets=Combo(SpecialBlockType.StripedHorizontal,SpecialBlockType.StripedVertical,P(3,3));
        var expanded=(HashSet<Vector2Int>)Call("ExpandSpecialMatches",targets,null,pair);
        CollectionAssert.AreEquivalent(targets,expanded);
        Assert.IsFalse(expanded.Contains(P(2,0)),"Consumed partner fired a second column.");
        var chain=(HashSet<Vector2Int>)Call("ExpandSpecialMatches",new[]{P(3,3)},null,null);
        Assert.IsTrue(chain.Contains(P(2,0)));Assert.IsFalse(chain.Contains(P(6,3)));
    }

    [UnityTest]
    public IEnumerator StripeBombConvertsWithoutImmediatelyFiringConvertedFruit()
    {
        for(int x=0;x<7;x++)for(int y=0;y<7;y++)Fruit(x,y,BlockColor.Green);
        Block bomb=Fruit(3,3,BlockColor.Purple,SpecialBlockType.ColorBomb);
        Block stripe=Fruit(2,3,BlockColor.Green,SpecialBlockType.StripedVertical);
        var converted=new List<Block>();
        foreach(var block in cells)if(block!=bomb&&block!=stripe)converted.Add(block);
        var routine=(IEnumerator)Call("ResolveSpecialSwap",bomb,stripe,P(3,3),1,false);
        Assert.IsTrue(routine.MoveNext()); yield return routine.Current;
        Assert.IsFalse(routine.MoveNext(),"Deferred stripes caused an immediate match cascade.");
        foreach(var block in converted){Assert.IsTrue(block!=null);Assert.AreEqual(SpecialBlockType.StripedVertical,block.specialType);}
        Assert.IsTrue(bomb==null&&stripe==null);
    }

    [UnityTest]
    public IEnumerator BombWithOrdinaryFruitConsumesPairAndOnlyTargetsPartnersColor()
    {
        Fill();Block bomb=Fruit(3,3,BlockColor.Purple,SpecialBlockType.ColorBomb);
        Block partner=Fruit(2,3,BlockColor.Red);
        var red=new List<Block>();var otherColors=new List<Block>();
        foreach(var block in cells)
            if(block!=bomb){if(block.colorType==BlockColor.Red)red.Add(block);else otherColors.Add(block);}
        var routine=(IEnumerator)Call("ResolveSpecialSwap",bomb,partner,P(3,3),1,false);
        Assert.IsTrue(routine.MoveNext());yield return routine.Current;
        Assert.IsTrue(bomb==null&&partner==null);
        foreach(var block in red)Assert.IsTrue(block==null);
        foreach(var block in otherColors)Assert.IsTrue(block!=null);
    }

    [UnityTest]
    public IEnumerator WrappedBombChoosesDifferentColorAfterRefill()
    {
        Fill();Block bomb=Fruit(3,3,BlockColor.Purple,SpecialBlockType.ColorBomb);
        Block wrapped=Fruit(2,3,BlockColor.Red,SpecialBlockType.Wrapped);
        var firstWave=new List<Block>();foreach(var block in cells)if(block.colorType==BlockColor.Red)firstWave.Add(block);
        var routine=(IEnumerator)Call("ResolveSpecialSwap",bomb,wrapped,P(3,3),1,false);
        Assert.IsTrue(routine.MoveNext());yield return routine.Current;
        foreach(var block in firstWave)Assert.IsTrue(block==null);
        // Control the just-refilled board: Yellow is the only color other than first-wave Red.
        var secondWave=new List<Block>();var redSurvivors=new List<Block>();
        for(int x=0;x<7;x++)for(int y=0;y<7;y++)
        {
            Block block=Fruit(x,y,(x+y)%2==0?BlockColor.Red:BlockColor.Yellow);
            if(block.colorType==BlockColor.Yellow)secondWave.Add(block);else redSurvivors.Add(block);
        }
        Assert.IsTrue(routine.MoveNext(),"Missing second wave after refill.");yield return routine.Current;
        foreach(var block in secondWave)Assert.IsTrue(block==null,"Second color was not cleared.");
        foreach(var block in redSurvivors)Assert.IsTrue(block!=null,"Second wave reused the first color.");
    }

    private GameManager ManagerForMoves()
    {
        var obj=new GameObject("Inactive test manager");obj.SetActive(false);owned.Add(obj);
        GameManager manager=obj.AddComponent<GameManager>();
        typeof(GameManager).GetProperty("Instance").SetValue(null,manager);
        typeof(GameManager).GetProperty("MovesRemaining").SetValue(manager,10);
        typeof(GameManager).GetProperty("AvailableColorCount").SetValue(manager,6);
        return manager;
    }

    private IEnumerator WaitForMove()
    {
        float deadline=Time.realtimeSinceStartup+12f;
        while(board.IsProcessing()&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.IsFalse(board.IsProcessing(),"Board input remained locked after resolving the swap.");
    }

    [UnityTest]
    public IEnumerator ActualHorizontalSwipeCreatesHorizontalStripeFromVerticalFour()
    {
        GameManager manager=ManagerForMoves();
        Fruit(3,0);Fruit(3,1);Fruit(3,3);Fruit(3,2,BlockColor.Blue);
        Block moved=Fruit(2,2);
        board.TrySwapBlocks(2,2,Vector2Int.right);
        yield return WaitForMove();
        Assert.IsTrue(moved!=null);Assert.AreEqual(SpecialBlockType.StripedHorizontal,moved.specialType);
        Assert.AreEqual(9,manager.MovesRemaining);
    }

    [UnityTest]
    public IEnumerator ActualUnmatchedStripeSwapDoesNotExplode()
    {
        GameManager manager=ManagerForMoves();Fill();
        Block stripe=Fruit(2,3,BlockColor.Red,SpecialBlockType.StripedHorizontal);
        Block ordinary=Fruit(3,3,BlockColor.Blue);
        board.TrySwapBlocks(2,3,Vector2Int.right);
        yield return WaitForMove();
        Assert.IsTrue(stripe!=null&&ordinary!=null);
        Assert.AreEqual(SpecialBlockType.StripedHorizontal,stripe.specialType);
        Assert.AreEqual(9,manager.MovesRemaining);
    }

    [UnityTest]
    public IEnumerator ActualComboConsumesOneMoveAndReleasesInput()
    {
        GameManager manager=ManagerForMoves();Fill();
        Block stripe=Fruit(2,3,BlockColor.Red,SpecialBlockType.StripedVertical);
        Block wrapped=Fruit(3,3,BlockColor.Blue,SpecialBlockType.Wrapped);
        board.TrySwapBlocks(2,3,Vector2Int.right);
        yield return WaitForMove();
        Assert.IsTrue(stripe==null&&wrapped==null);
        Assert.AreEqual(9,manager.MovesRemaining);
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        board.StopAllCoroutines();
        foreach(var block in Object.FindObjectsOfType<Block>())Object.Destroy(block.gameObject);
        foreach(var obj in owned)if(obj!=null)Object.Destroy(obj);
        owned.Clear();yield return null;
        typeof(GridManager).GetProperty("Instance").SetValue(null,null);
        typeof(GameManager).GetProperty("Instance").SetValue(null,null);
    }
}
