# Giải thích từng dòng luồng chơi chính

Tài liệu này đọc cùng với source hiện tại. Mỗi đoạn code bên dưới là code thật trong project; số dòng nằm ở tiêu đề. Phần `// =>` là giải thích ngay cho dòng phía trên.

## Cách đọc nhanh C#

- `public`: hàm có thể được gọi từ script khác hoặc gắn với Unity.
- `private`: chỉ dùng bên trong class hiện tại.
- `void`: hàm không trả về kết quả.
- `bool`: kết quả đúng/sai (`true`/`false`).
- `return`: dừng hàm ngay lập tức; `return false` vừa dừng vừa trả về sai.
- `?.`: chỉ gọi hàm nếu đối tượng bên trái không phải `null`.
- `yield return`: tạm dừng coroutine, để Unity tiếp tục chạy animation/frame rồi quay lại.
- `new`: tạo một object hoặc collection mới.

## 1. Bắt đầu game — `GameManager.StartNewGame()`

Source: [GameManager.cs:312](../Assets/Scripts/GameManager.cs:312)

```csharp
public void StartNewGame()
// => Hàm công khai để nút Start hoặc code khác bắt đầu lại toàn bộ game.
{
    SetPaused(false);
    // => Bỏ trạng thái tạm dừng, cho phép board tiếp tục chạy.

    Score = 0;
    // => Điểm của một lượt chơi mới bắt đầu từ 0.

    Coins = PlayerPrefs.GetInt("Coins", 0);
    // => Đọc số xu đã lưu trên máy; nếu chưa có key Coins thì dùng 0.

    HighScore = PlayerPrefs.GetInt("HighScore", 0);
    // => Đọc kỷ lục điểm; tham số 0 là giá trị mặc định.

    CurrentRound = 1;
    // => Bắt đầu từ màn 1.

    IsGameOver = false;
    // => Game chưa kết thúc.

    DidWin = false;
    // => Kết quả thắng được xoá để không mang từ ván trước sang.

    SetupRound(CurrentRound);
    // => Nạp thông số màn 1 và phát event cập nhật trạng thái.

    battleSystem?.Begin(CurrentRound);
    // => Nếu BattleSystem tồn tại thì cho nó bắt đầu encounter của màn 1.

    GameAudio.Instance?.PlayLevelStart();
    // => Nếu có Audio singleton thì phát âm thanh bắt đầu màn.
}
```

Điểm cần nhớ: hàm này reset `Score` và `CurrentRound`, nhưng `SetupRound` không reset điểm. Vì vậy nút “chơi lại màn hiện tại” gọi hàm khác, không gọi `StartNewGame`.

## 2. Nạp một màn — `SetupRound()` và `ApplySettings()`

Source: [GameManager.cs:332](../Assets/Scripts/GameManager.cs:332)

```csharp
private void SetupRound(int round)
// => `round` là số màn mà người chơi nhìn thấy, bắt đầu từ 1.
{
    if (levelDatabase != null &&
        levelDatabase.TryGetLevel(round - 1, out LevelDefinition authoredLevel))
    // => Database dùng index bắt đầu từ 0 nên màn 1 phải đọc index 0.
    // => `out authoredLevel` nhận dữ liệu level nếu tìm thấy.
    {
        CurrentLevel = authoredLevel;
        // => Lưu level thiết kế để GridManager biết layout/queue/obstacle.

        ApplySettings(authoredLevel);
        // => Gọi overload nhận LevelDefinition.
    }
    else
    // => Nếu database không có màn này thì dùng cấu hình fallback trong code.
    {
        int levelIndex = Mathf.Clamp(
            round - 1, 0, BuiltInCampaignSettings.Length - 1);
        // => Đổi số màn thành index và ép index không vượt mảng.

        CurrentLevel = null;
        // => Đánh dấu rằng màn hiện tại không lấy từ database.

        ApplySettings(BuiltInCampaignSettings[levelIndex]);
        // => Gọi overload nhận LevelSettings fallback.
    }

    CollectedRockets = 0;
    // => Rocket đã thu trong màn mới bắt đầu từ 0.

    IsGameOver = false;
    // => Cho phép người chơi thao tác lại.

    DidWin = false;
    // => Xoá cờ thắng của màn trước.

    OnGameStateChanged?.Invoke();
    // => Báo cho UI và script đang lắng nghe rằng dữ liệu đã đổi.
}
```

Hai overload cùng tên:

```csharp
private void ApplySettings(LevelSettings settings)
{
    MovesRemaining = settings.moves;
    // => Số lượt được phép vuốt.
    TargetRockets = settings.rockets;
    // => Số Rocket cần thu để thắng.
    AvailableColorCount = settings.colorCount;
    // => Số màu block có thể xuất hiện.
    RocketsVisibleAtOnce = settings.rockets;
    // => Số Rocket mục tiêu hiển thị trong cấu hình fallback.
    BoardWidth = settings.boardWidth;
    // => Chiều rộng bàn.
    BoardHeight = settings.boardHeight;
    // => Chiều cao bàn.
}
```

```csharp
private void ApplySettings(LevelDefinition settings)
{
    MovesRemaining = settings.moves;
    // => Lấy lượt từ asset database.
    TargetRockets = settings.targetRockets;
    // => Tên field của database khác fallback nhưng ý nghĩa giống nhau.
    AvailableColorCount = settings.availableColorCount;
    // => Số màu của level được thiết kế.
    RocketsVisibleAtOnce = settings.rocketsVisibleAtOnce;
    // => Số Rocket sinh đồng thời.
    BoardWidth = settings.boardWidth;
    BoardHeight = settings.boardHeight;
    // => Kích thước lưới.
}
```

## 3. Tạo board — `GenerateGrid()`

Source: [GridManager.cs:205](../Assets/Scripts/GridManager.cs:205)

```csharp
public void GenerateGrid()
{
    StopAllCoroutines();
    // => Dừng swap/cascade/refill cũ khi restart hoặc sang màn.

    initialMatchResolveRoutine = null;
    // => Xoá reference coroutine khởi tạo cũ.

    isProcessing = true;
    // => Khoá input trong lúc dựng board.

    GenerateGridContents();
    // => Đọc board có sẵn trong scene hoặc tạo block mới.

    initialMatchResolveRoutine = StartCoroutine(ResolveInitialMatchesRoutine());
    // => Chạy coroutine xử lý match vô tình có ngay khi board vừa tạo.
}
```

Trong `GenerateGridContents()`:

```csharp
ApplyCurrentLevelBoardSize();
// => Đồng bộ width/height theo level hiện tại.

HideSpawnPreview();
// => Ẩn preview chỉ dùng cho editor, tránh hiện chồng lên board thật.

RefreshIgnitionLineVisual();
// => Cập nhật vạch đỏ mà Rocket dùng làm mốc.

if (RegisterExistingBoard()) return;
// => Nếu scene đã có LevelBoard được thiết kế, đăng ký các block đó rồi thoát.

ClearObstacles();
// => Dọn danh sách obstacle cũ.

grid = new Block[width, height];
// => Tạo mảng 2 chiều; `grid[x,y]` giữ block tại một ô.

obstacles = new BoardObstacle[width, height];
// => Mảng song song để biết ô nào có vật cản.

activeRockets.Clear();
// => Không giữ Rocket của màn trước.

targetColumnHeights = new int[width];
spawnLayerCursors = new int[width];
// => Mỗi cột có chiều cao mục tiêu và con trỏ đọc queue riêng.

isGeneratingInitialGrid = true;
// => Báo cho hàm spawn rằng đây là lần tạo đầu, chưa phải refill.
```

`grid` là dữ liệu logic. Game không dùng physics để quyết định block nằm ở đâu; code tự đổi `grid[x,y]`, rồi gọi `SetGridPosition` để animate sprite đến vị trí đó.

## 4. Người chơi vuốt — `Block.OnMouseUp()`

Source: [Block.cs:587](../Assets/Scripts/Block.cs:587)

```csharp
if (!isDragging) return;
// => Nếu lần nhả chuột không bắt đầu từ một lần kéo hợp lệ thì bỏ qua.

isDragging = false;
// => Kết thúc trạng thái đang kéo.

if (GridManager.Instance == null || GridManager.Instance.IsProcessing()) return;
// => Không xử lý nếu chưa có board hoặc board đang cascade/animation.

if (GridManager.Instance.TryUseSelectedBooster(gridX, gridY)) return;
// => Nếu người chơi đã chọn búa/bom, cú chạm này dùng booster và kết thúc.

Vector2 dragEnd = GetInputPosition();
// => Lấy vị trí con trỏ/touch lúc nhả.

Vector2 delta = dragEnd - swipeDragStart;
// => Tính vector từ lúc bắt đầu kéo đến lúc kết thúc.

if (delta.magnitude < SWIPE_MIN_DISTANCE) return;
// => Kéo quá ngắn chỉ là tap, không đổi block.

Vector2Int direction;
// => Biến hướng chỉ nhận một trong bốn hướng trên/lên/xuống/trái/phải.

if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
    direction = delta.x > 0 ? Vector2Int.right : Vector2Int.left;
// => Nếu kéo ngang mạnh hơn, chọn phải hoặc trái.
else
    direction = delta.y > 0 ? Vector2Int.up : Vector2Int.down;
// => Nếu kéo dọc mạnh hơn, chọn lên hoặc xuống.

GridManager.Instance.TrySwapBlocks(gridX, gridY, direction);
// => Gửi ô nguồn và hướng cho GridManager kiểm tra swap.
```

Ví dụ `delta = (80, 12)`: vì `abs(80) >= abs(12)`, hướng là phải. Game không cho kéo chéo hai ô; nó luôn chọn một trục.

## 5. Kiểm tra và thực hiện swap — `TrySwapBlocks()`

Source: [GridManager.cs:1276](../Assets/Scripts/GridManager.cs:1276)

```csharp
if (isProcessing) return;
// => Đang xử lý lượt trước thì không nhận input mới.

if (GameManager.Instance != null &&
    (GameManager.Instance.MovesRemaining <= 0 ||
     GameManager.Instance.IsGameOver ||
     GameManager.Instance.IsPaused)) return;
// => Chặn khi hết lượt, thắng/thua, hoặc đang pause.

int targetX = originX + direction.x;
int targetY = originY + direction.y;
// => Tính tọa độ ô hàng xóm từ ô nguồn + hướng.

if (targetX < 0 || targetX >= width ||
    targetY < 0 || targetY >= height) return;
// => Không cho đi ra ngoài biên mảng.

Block blockA = grid[originX, originY];
Block blockB = grid[targetX, targetY];
// => Lấy hai object block từ dữ liệu board.

if (blockA == null || blockB == null) return;
// => Không swap ô trống.

if (BlocksSwapAt(originX, originY) || BlocksSwapAt(targetX, targetY)) return;
// => Obstacle khóa swap thì cả hai ô đều bị từ chối.

if (blockA.colorType == BlockColor.Rocket ||
    blockB.colorType == BlockColor.Rocket) return;
// => Rocket không được đổi chỗ bằng thao tác vuốt.

GameAudio.Instance?.PlayFruitSwap();
// => Phát âm thanh swap nếu hệ thống audio tồn tại.

bool swipeWasBelowIgnitionLine =
    originY < ignitionLineRow || targetY < ignitionLineRow;
// => Ghi lại việc cú vuốt chạm vùng dưới vạch đỏ.

StartCoroutine(SwapAndCheckRoutine(
    blockA, blockB, originX, originY, targetX, targetY,
    swipeWasBelowIgnitionLine));
// => Chạy phần swap/kiểm tra theo nhiều frame.
```

## 6. Sau swap — `SwapAndCheckRoutine()`

Source: [GridManager.cs:1307](../Assets/Scripts/GridManager.cs:1307)

```csharp
isProcessing = true;
// => Khóa các thao tác khác cho đến khi lượt này hoàn tất.

PerformSwap(blockA, blockB, ax, ay, bx, by);
// => Đổi reference trong mảng và đổi vị trí hiển thị.

yield return new WaitForSeconds(0.2f);
// => Đợi animation swap khoảng 0.2 giây.

validMoveId++;
// => Tạo mã lượt mới, dùng để liên kết Rocket với cú vuốt.

GameManager.Instance?.UseMove();
// => Trừ đúng một lượt; cascade phía sau không trừ thêm.

List<Vector2Int> matches = FindAllMatches();
// => Quét toàn board để tìm các nhóm 3 block cùng màu trở lên.

if (matches.Count == 0)
// => Swap không tạo match.
{
    GameAudio.Instance?.PlayInvalidSwap();
    // => Âm thanh báo không có match.

    GameFeelVFX.Instance?.PlaySoftMove(
        (blockA.transform.position + blockB.transform.position) * 0.5f);
    // => Hiệu ứng nhẹ ở trung điểm hai block.

    AdvanceCorrosiveObstacles();
    // => Cho obstacle dạng vine tiến hành lan sau một lượt.

    GameManager.Instance?.FinalizePlayerMove();
    // => Nếu đây là lượt cuối, xét thắng/thua.

    isProcessing = false;
    // => Mở khóa input.

    yield break;
    // => Kết thúc coroutine ngay; swap vẫn được giữ, không hoàn tác.
}

yield return StartCoroutine(
    ProcessMatchesAndCascade(matches, validMoveId, swipeWasBelowIgnitionLine));
// => Nếu có match, xóa → rơi → refill → tìm cascade tiếp theo.

AdvanceCorrosiveObstacles();
// => Xử lý vine sau khi toàn bộ cascade của lượt đã xong.

GameManager.Instance?.FinalizePlayerMove();
// => Kiểm tra điều kiện kết thúc sau cùng.

isProcessing = false;
// => Cho phép người chơi vuốt lượt kế.
```

## 7. Tìm Match-3 — `FindAllMatches()`

Source: [GridManager.cs:1365](../Assets/Scripts/GridManager.cs:1365)

```csharp
HashSet<Vector2Int> matchSet = new HashSet<Vector2Int>();
// => Tập tọa độ không trùng; giao giữa match ngang/dọc chỉ tính một lần.

for (int y = 0; y < height; y++)
// => Duyệt từng hàng từ đáy lên.
{
    for (int x = 0; x < width - 2; x++)
    // => Chỉ duyệt đến cột còn đủ 3 ô liên tiếp.
    {
        if (!CanParticipateInMatch(x, y, excludedBlocks) ||
            !CanParticipateInMatch(x + 1, y, excludedBlocks) ||
            !CanParticipateInMatch(x + 2, y, excludedBlocks)) continue;
        // => Nếu một trong ba ô là null, Rocket, obstacle khóa hoặc bị loại tạm,
        //    bỏ qua bộ ba này.

        Block a = grid[x, y];
        Block b = grid[x + 1, y];
        Block c = grid[x + 2, y];
        // => Lấy ba block tại ba tọa độ liền nhau.

        if (a.colorType == b.colorType && b.colorType == c.colorType)
        // => Cả ba có cùng màu thì là match.
        {
            matchSet.Add(new Vector2Int(x, y));
            matchSet.Add(new Vector2Int(x + 1, y));
            matchSet.Add(new Vector2Int(x + 2, y));
            // => Đưa ba ô vào tập cần phá; Add tự bỏ bản sao.
        }
    }
}
```

Phần dọc làm cùng việc nhưng giữ `x` cố định và tăng `y`. Cuối hàm:

```csharp
return new List<Vector2Int>(matchSet);
// => Đổi HashSet thành List vì các hàm cascade cần danh sách tọa độ để foreach.
```

## 8. Xóa và cascade — `ProcessMatchesAndCascade()`

Source: [GridManager.cs:1438](../Assets/Scripts/GridManager.cs:1438)

```csharp
int cascade = 1;
// => Lần nổ đầu tiên có số cascade 1.

HashSet<Block> blocksReleasedThisCascade = new HashSet<Block>();
// => Giữ block vừa được mở khỏi obstacle để không bị ăn ngay trong cùng cascade.

while (matches.Count > 0)
// => Lặp cho đến khi board không còn match tự phát.
{
    GameManager.Instance?.AddScore(matches.Count * 10);
    // => Mỗi block bị match cộng 10 điểm.

    Vector3 matchCenter = Vector3.zero;
    int visibleMatchCount = 0;
    // => Chuẩn bị tính tâm hiệu ứng và số block thật sự tồn tại.

    foreach (var pos in matches)
    // => Xử lý từng tọa độ match.
    {
        Block b = grid[pos.x, pos.y];
        // => Lấy block tại tọa độ đó.

        if (b != null)
        {
            matchCenter += b.transform.position;
            // => Cộng vị trí để tính trung tâm hiệu ứng.

            visibleMatchCount++;
            // => Đếm block thực tế.

            GameFeelVFX.Instance?.PlayBlockPop(
                b.transform.position, b.colorType);
            // => Phát hiệu ứng nổ theo màu.

            grid[pos.x, pos.y] = null;
            // => Xóa reference trước khi Destroy để ô trở thành khoảng trống logic.

            b.DestroyBlock();
            // => Hủy object/animation hiển thị của block.
        }
    }

    DamageObstaclesAdjacentTo(matches, blocksReleasedThisCascade);
    // => Match cũng gây damage cho obstacle ở cùng ô hoặc bốn ô kề.

    yield return StartCoroutine(
        ResolveBoardAfterRemoval(moveId, swipeWasBelowIgnitionLine));
    // => Gravity, chờ block rơi, xử lý Rocket, rồi refill.

    matches = FindAllMatches(blocksReleasedThisCascade);
    // => Quét lại board sau khi rơi; đây là cascade tiếp theo nếu có.

    if (matches.Count > 0)
    {
        GameManager.Instance?.AddScore(50);
        // => Thưởng combo cố định cho cascade tiếp theo.

        cascade++;
        // => Tăng số cascade để audio/VFX biết cấp combo.

        yield return new WaitForSeconds(CascadeContinuationDelay);
        // => Tạo nhịp nghỉ ngắn trước lần nổ kế.
    }
}
```

## 9. Gravity và refill — `ResolveBoardAfterRemoval()`

Source: [GridManager.cs:1613](../Assets/Scripts/GridManager.cs:1613)

```csharp
for (int x = 0; x < width; x++)
    CollapseColumn(x);
// => Với mỗi cột, dồn block xuống các khoảng trống.

yield return StartCoroutine(WaitForBlocksToSettle());
// => Đợi animation rơi xong, không đoán bằng một delay cố định.

yield return StartCoroutine(
    EvaluateRocketStates(moveId, swipeWasBelowIgnitionLine));
// => Rocket ở dưới vạch có thể được châm ngòi/phóng.

RegenerateColumnsToTargetHeight();
// => Tạo block mới ở phía trên để cột đủ chiều cao.

yield return StartCoroutine(WaitForBlocksToSettle());
// => Đợi block mới rơi vào vị trí.

GameAudio.Instance?.PlayFruitLand();
// => Phát tiếng block chạm nền.
```

## 10. Rocket — `EvaluateRocketStates()`

Source: [GridManager.cs:1889](../Assets/Scripts/GridManager.cs:1889)

```csharp
List<Block> toRemove = new List<Block>();
// => Danh sách Rocket cần xóa khỏi board sau khi phóng.

foreach (Block rocket in new List<Block>(activeRockets))
// => Duyệt bản sao vì danh sách gốc có thể thay đổi trong coroutine.
{
    if (rocket == null || !activeRockets.Contains(rocket))
    {
        toRemove.Add(rocket);
        continue;
        // => Rocket đã bị hủy hoặc bị gỡ thì bỏ qua phần còn lại.
    }

    int ry = rocket.gridY;
    // => Lấy hàng hiện tại; y càng nhỏ càng gần đáy.

    if (rocket.rocketState == RocketState.Idle)
    {
        if (ry == ignitionLineRow)
        {
            rocket.SetIgnited(moveId);
            // => Rocket đúng vạch chuyển từ Idle sang Ignited.

            GameAudio.Instance?.StartMonkeyOnLineLoop(rocket);
            // => Phát âm thanh chờ tại vạch.

            continue;
            // => Chưa phóng ở đúng vạch.
        }

        if (ry < ignitionLineRow)
            rocket.SetIgnited(moveId);
        // => Nếu đã thấp hơn vạch thì châm ngòi ngay.
    }

    if (rocket.rocketState == RocketState.Ignited &&
        ry < ignitionLineRow)
    {
        grid[rocket.gridX, rocket.gridY] = null;
        // => Bỏ Rocket khỏi mảng board.

        toRemove.Add(rocket);
        // => Đánh dấu để xóa khỏi activeRockets sau vòng lặp.

        rocket.TriggerLaunch();
        // => Chạy animation Rocket bay.

        GameManager.Instance?.OnRocketCollected(rocket.ammoType);
        // => Cộng tiến độ mục tiêu, điểm và xu.

        yield return new WaitForSeconds(0.1f);
        // => Giãn cách nếu có nhiều Rocket phóng liên tiếp.
    }
}

foreach (var r in toRemove)
    activeRockets.Remove(r);
// => Xóa các Rocket đã phóng khỏi danh sách đang hoạt động.

if (toRemove.Count > 0)
    SpawnNextRocketIfNeeded();
// => Nếu level còn cần Rocket, đưa Rocket mới vào từ phía trên.
```

## 11. Cộng Rocket và thắng — `OnRocketCollected()`

Source: [GameManager.cs:466](../Assets/Scripts/GameManager.cs:466)

```csharp
CollectedRockets++;
// => Tăng số Rocket đã thu.

AddScore(500);
// => Thưởng 500 điểm.

AddCoins(1);
// => Thưởng 1 xu.

battleSystem?.Fire(ammoType);
// => Gửi loại đạn sang BattleSystem nếu có.

OnGameStateChanged?.Invoke();
// => Cập nhật UI tiến độ Rocket.

if (CollectedRockets >= TargetRockets)
    Win();
// => Đủ mục tiêu thì kết thúc thắng ngay.
```

`Win()` sau đó đặt `IsGameOver = true`, `DidWin = true`, cộng 50 xu, pause board và phát `OnWin`. `Lose()` làm tương tự nhưng đặt `DidWin = false` và phát `OnLose`.

## 12. UI đọc dữ liệu — `UIManager.RefreshUI()`

Source: [UIManager.cs:160](../Assets/Scripts/UIManager.cs:160)

```csharp
if (GameManager.Instance == null) return;
// => Không có GameManager thì không có dữ liệu để vẽ.

var gm = GameManager.Instance;
// => Viết ngắn một biến trỏ tới GameManager.

if (scoreText != null)
    scoreText.text = gm.Score.ToString("N0");
// => Nếu Text tồn tại, hiển thị điểm có dấu phân cách hàng nghìn.

if (roundText != null)
    roundText.text = $"MÀN {gm.CurrentRound}/{gm.TotalLevels}";
// => `$"..."` là nội suy chuỗi, chèn giá trị vào text.

if (movesText != null)
{
    movesText.text = $"LƯỢT: {gm.MovesRemaining}";
    // => Hiển thị số lượt còn lại.

    movesText.color = gm.MovesRemaining <= 3
        ? new Color(1f, 0.3f, 0.2f)
        : Color.white;
    // => Toán tử `? :`: còn <=3 thì đỏ, ngược lại trắng.
}

if (rocketGoalText != null)
    rocketGoalText.text = $"🚀 {gm.CollectedRockets} / {gm.TargetRockets}";
// => Hiển thị tiến độ Rocket.

if (coinsText != null)
    coinsText.text = gm.Coins.ToString("N0");
// => Hiển thị số xu.
```

Luồng hoàn chỉnh cần ghi nhớ:

```text
StartNewGame
  -> SetupRound -> GenerateGrid
  -> Block.OnMouseUp
  -> TrySwapBlocks -> SwapAndCheckRoutine
  -> FindAllMatches
  -> ProcessMatchesAndCascade
  -> ResolveBoardAfterRemoval
  -> EvaluateRocketStates
  -> OnRocketCollected
  -> Win hoặc FinalizePlayerMove -> Lose
  -> OnGameStateChanged -> UIManager.RefreshUI
```

Khi đọc source, hãy đọc theo luồng này thay vì mở ngẫu nhiên từng file. Các file đã có comment `HỌC CODE` trước mọi hàm; tài liệu này giải thích sâu từng dòng của những hàm tạo thành gameplay chính.
