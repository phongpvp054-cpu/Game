# Giải thích code Rocket Fun từ số 0

Phân tích ngày 14/10/2026 từ file đang lưu tại D:/UnityProject/Game. Đọc cùng [kịch bản trình bày](./KichBanTrinhBayGame.md). Phiên này đọc source, scene và dữ liệu; chưa chạy Play Mode hay build. Ví dụ minh họa không phải lời giải đã kiểm thử của màn 1.

## 1. Năm vai trò cần nhớ

| Thành phần | Trách nhiệm | Câu hỏi nó trả lời |
|---|---|---|
| GameManager | Trạng thái toàn màn, kết quả | Còn lượt không? Thu đủ Rocket chưa? |
| GridManager | Điều phối bàn cờ | Ô nào ở đâu? Match nào cần xóa? |
| Block | Một quân cụ thể | Tôi thuộc loại nào? Vuốt hướng gì? |
| LevelDatabase | Dữ liệu thiết kế | Màn này kích thước, lượt, layout thế nào? |
| UIManager | Hiển thị và nút bấm | Người chơi thấy gì, bấm gì? |

**Luồng chính: Người chơi → Block → GridManager → GameManager → UIManager.** Âm thanh/VFX phản hồi những bước này; điều kiện thắng thua thuộc GameManager.

```mermaid
flowchart TD
  DATA[LevelDatabase: dữ liệu màn] --> GM[GameManager: lượt, điểm, Rocket, kết quả]
  GM --> GRID[GridManager: xử lý bàn cờ]
  PLAYER[Người chơi vuốt hoặc chạm] --> BLOCK[Block: input và chuyển động]
  BLOCK --> GRID
  GRID --> BLOCK
  GRID -->|UseMove / AddScore / OnRocketCollected| GM
  GM -->|OnGameStateChanged / OnWin / OnLose| UI[UIManager: Canvas và nút bấm]
  UI -->|Booster| GRID
  UI -->|Next / Retry / Pause| GM
  GRID --> FX[GameAudio và GameFeelVFX]
  GM --> FX
```

## 2. Thuật ngữ Unity/C# bằng ngôn ngữ thường

| Thuật ngữ | Ý nghĩa | Ví dụ |
|---|---|---|
| Scene | Bố cục gồm đối tượng và cấu hình | SampleScene |
| GameObject | Một đối tượng trong Unity | GameSystems, Canvas, một Block |
| Component | Bộ chức năng gắn lên đối tượng | GridManager, Collider2D |
| MonoBehaviour | Class có thể làm component, nhận lifecycle Unity | GameManager : MonoBehaviour |
| Class / instance | Bản định nghĩa / một đối tượng cụ thể | Block / Block ở ô (1,2) |
| Prefab | Mẫu dùng tạo nhiều bản sao | Block prefab |
| Instantiate / Destroy | Tạo bản sao / yêu cầu xóa đối tượng | Sinh ô / phá trái cây |
| Transform | Vị trí, góc quay, tỉ lệ | transform.position |
| SpriteRenderer | Hiển thị hình 2D | Trái cây và obstacle |
| Collider2D | Vùng hình học nhận tương tác | Block nhận MouseDown/MouseUp |
| Inspector | Bảng xem/chỉnh component | Gán database và prefab |
| SerializeField | Cho Unity lưu và chỉnh field private | levelDatabase |
| ScriptableObject | Asset dữ liệu độc lập với đối tượng scene | LevelDatabase |
| Enum | Các lựa chọn có tên | RocketState, BoosterType |
| Property | Cách đọc/ghi giá trị có kiểm soát | MovesRemaining |
| Event | Thông báo cho bên lắng nghe | OnWin |
| Coroutine | Quy trình chờ rồi tiếp tục qua nhiều frame | SwapAndCheckRoutine |
| Frame | Một khung cập nhật/vẽ | yield return null chờ frame sau |
| Singleton | Instance chính truy cập qua một điểm chung | GameManager.Instance |
| Namespace | Nhóm tên tránh xung đột | BlockBlast.Block |
| null | Không có tham chiếu đối tượng | Ô trống trong grid |

Dấu ?. chỉ gọi nếu đối tượng tồn tại. += với event là đăng ký; -= là hủy đăng ký. return kết thúc hàm; yield return nhường coroutine để tiếp tục sau. Coroutine không tự tạo thread nền.

Ví dụ thật:

```csharp
public int MovesRemaining { get; private set; }
```

Script khác được đọc lượt nhưng không tùy tiện gán lại. Muốn đổi lượt, gọi UseMove hoặc AddMoves để cả dữ liệu và event cập nhật UI được xử lý.

## 3. Thư mục, môi trường và scene

```text
Game/
├── Assets/
│   ├── Scripts/      runtime hiện tại
│   ├── Editor/       công cụ thiết kế
│   ├── Data/         LevelDatabase asset
│   ├── Scenes/       SampleScene
│   ├── Resources/    tài nguyên tải theo tên
│   ├── DragonBones/  thư viện animation
│   └── Plugins/FMOD/ thư viện âm thanh
├── Packages/         package Unity
├── ProjectSettings/  phiên bản, input, render, build...
├── Docs/             tài liệu, JSON, mã test
└── Library, obj...   dữ liệu cache/sinh tự động
```

Unity 2022.3.62f2. GraphicsSettings dùng Built-in, manifest không có URP/HDRP. activeInputHandler = 0 và Block dùng Input.mousePosition/Input.GetTouch: Input Manager cũ. Có package Visual Scripting không đồng nghĩa gameplay này viết bằng graph; các cơ chế đã đọc nằm trong C#.

Không có asmdef riêng của game trong Assets/Scripts và Assets/Editor. Unity gom chúng vào Assembly-CSharp và Assembly-CSharp-Editor. FMOD có assembly riêng. Code gameplay hiện tại dùng namespace BlockBlast; các script prototype cũ đã được loại bỏ.

Build Settings chỉ bật SampleScene. Chuyển level là đổi dữ liệu/tạo lại bàn trong scene, không phải 50 scene khác nhau.

| Nhóm trong scene đã lưu | Vai trò |
|---|---|
| Main Camera | Nhìn thế giới game |
| GameSystems | GameManager và GridManager |
| LevelBoard | Bàn authored với metadata |
| SpawnPreview | Preview queue, ẩn khi Play |
| Environment/Jungle Background | Nền rừng |
| Environment/Background Dimmer | Lớp chỉnh sáng nền |
| Environment/Ignition Line | Vạch đỏ |
| Canvas/TopHUD | Thông tin lượt, điểm, mục tiêu |
| Canvas/BoosterPanel | Booster và kho |
| Canvas/BottomMessage | Thông báo |
| Canvas/WinModal, LoseModal | Kết quả |
| Canvas/SettingsPanel | Pause, âm lượng, tiếp tục, restart |
| EventSystem | Input UI |

Canvas lưu ở Screen Space - Overlay, UIManager có reference đến TMP text/nút/modal. Nhiều ô là prefab instance nên không thể chỉ đếm khai báo Block trực tiếp trong YAML scene. Scene trên đĩa có thể khác thay đổi chưa Save trong Editor.

## 4. Khởi động khi bấm Play

1. GameManager có hàm trước khi tải scene để ép Portrait.
2. GameManager.Awake đặt Instance, thêm GameFeelVFX/GameAudio nếu thiếu, thêm BattleSystem rồi StartNewGame.
3. StartNewGame đọc Coins/HighScore từ PlayerPrefs, đặt Score = 0, CurrentRound = 1 rồi SetupRound.
4. SetupRound ưu tiên LevelDatabase entry; thiếu thì dùng BuiltInCampaignSettings.
5. GridManager.Awake chuẩn bị Instance/màu/profile obstacle. GridManager.Start đăng ký OnWin rồi GenerateGrid.
6. GenerateGrid dừng routine cũ, khóa input, chuẩn bị bàn, bắt đầu ResolveInitialMatchesRoutine.
7. UIManager.Start nối event và nút, refresh text, ẩn modal và chuẩn bị settings.
8. Routine đầu màn đợi một frame, giải quyết match/cascade đầu màn nếu có, không gọi UseMove, rồi mở input.

Awake chạy trước Start, nhưng không mặc định Awake của GameManager luôn trước GridManager. Code đăng ký event lại tại Start để xử lý chuyện này. GameAudio/VFX được AddComponent, Awake có thể chạy ngay lúc thêm.

## 5. Nguồn dữ liệu nào đang được dùng?

| Nguồn | Đường dùng |
|---|---|
| LevelDatabase asset | Thông số màn, layout/queue từ CurrentLevel |
| LevelBoard trong scene | Có thể đăng ký làm bàn mở đầu và giữ visual |
| BuiltInCampaignSettings/Obstacles | Cấu hình dự phòng; GetInitialGridCode có nhánh fallback riêng |
| Docs/CampaignJson | Authoring/mirror, không thấy runtime đọc trực tiếp |

GameManager của SampleScene trỏ đúng GUID **Assets/Data/BlockBlastLevelDatabase.asset**. Asset có **50 entry**. Màn 1 hiện là **4×5, 5 lượt, mục tiêu 2 Rocket, 3 màu, 2 Rocket hiển thị**, bật authored grid/spawn và deterministic refill.

**Đã xác minh có dữ liệu lệch:** level_01.json ghi 14 lượt; asset ghi 5; fallback viết trong GameManager ghi 22 lượt và bàn 5×5. Một số layout/spawn cũng khác. Khi trình bày trạng thái hiện tại, dùng asset đang gán; HUD khi Play là điểm kiểm tra trực tiếp runtime.

RegisterExistingBoard chỉ dùng LevelBoard nếu có LevelPreviewRoot, đúng LevelIndex và đủ width×height ô đăng ký. Nó đọc LevelCell, lấy Block/obstacle con. Block thường dùng InitializeSceneMetadata giữ visual authored; Rocket dùng Initialize để tạo visual khỉ. Nếu sai màn, thiếu metadata hoặc thiếu ô, preview bị tắt và game tạo bàn mới.

Vì vậy thông số màn đến từ database nhưng bố trí mở đầu có thể đến từ scene. Sau retry, các Block cũ đã bị xóa có thể khiến preview không đủ, phải tạo lại. Đừng khẳng định mọi lần mở bàn đều chỉ lấy layout từ asset.

## 6. Grid và tọa độ

```csharp
private Block[,] grid;
private BoardObstacle[,] obstacles;
```

grid chứa tham chiếu component, không chứa pixel. Block tự giữ gridX, gridY, colorType. x từ trái sang phải; y từ dưới lên, đáy là 0. Với bàn 4×5: x = 0..3, y = 0..4. ignitionLineRow = 2 là hàng thứ ba tính từ đáy.

GetWorldPos chuyển (x,y) thành gridOrigin.position + (x×spacing,y×spacing,0). spacing trong scene là 0,74; ApplyCurrentLevelBoardSize căn origin để bàn giữa màn. Tọa độ logic khác vị trí hình ảnh, nên đổi cỡ sprite không đổi luật grid.

Layout phẳng dùng stride cố định **7**, dù boardWidth = 4:

```csharp
int index = y * LevelDatabase.GridWidth + x;
```

Ô (2,1) là index 9. Không nhân y với chiều rộng active khi đọc gridCodes. Mảng 7×8 có 56 phần tử, chỉ vùng active được dùng. Mã 0 là generator, **không phải ô trống** trong nhánh tạo grid. 1..8 là màu thường, 9 Rocket, 10..17 obstacle. underlyingFruitCodes có thể ép màu trái cây dưới obstacle.

## 7. Lần theo một lần vuốt

Block.OnMouseDown nhớ vị trí bắt đầu. OnMouseUp tính độ lệch; nếu có booster mục tiêu thì thử dùng trước. Vuốt dưới 15 pixel bị bỏ qua. Trục lệch nhiều hơn quyết định hướng. Block gửi:

```csharp
GridManager.Instance.TrySwapBlocks(gridX, gridY, direction);
```

TrySwapBlocks chặn khi đang xử lý, hết lượt, pause/game over, ra ngoài bàn, ô trống, obstacle khóa hoặc một ô là Rocket. Qua kiểm tra thì SwapAndCheckRoutine khóa isProcessing và PerformSwap.

PerformSwap đổi tham chiếu trong grid, đổi tọa độ Block và gọi SetGridPosition để chạy animation. Đợi 0,2 giây, tăng validMoveId, gọi UseMove rồi FindAllMatches.

- Không match: giữ swap, vẫn mất lượt, phát feedback, có thể lan vine, FinalizePlayerMove, mở khóa.
- Có match: xử lý cascade, có thể lan vine, FinalizePlayerMove, mở khóa.

Comment của UseMove nói chỉ swap tạo match mất lượt, nhưng caller thực tế trừ trước kiểm tra match. **Đọc nơi gọi hàm thay vì chỉ tin comment.**

Ví dụ minh họa:

```text
Trước: y=1   X A X
       y=0   A B A
Đổi ô (1,0) với (1,1):
Sau:   y=1   X B X
       y=0   A A A
```

A là cùng loại, X chọn không tạo match khác. Ba A đáy bị xóa, cộng 30 điểm, mất đúng một lượt. Các ô trên rơi; Rocket được kiểm tra; refill rồi quét lại. Nếu match mới xuất hiện: cộng 50 thưởng cascade rồi cộng điểm các ô vòng mới. Ví dụ này không phải bàn màn 1 đã lưu.

## 8. Thuật toán match và cascade

FindAllMatches quét **toàn bộ bàn**, không chỉ hai ô vừa đổi. Ngang xét (x,y), (x+1,y), (x+2,y); dọc xét (x,y), (x,y+1), (x,y+2). Ba ô phải cùng colorType, không null, không Rocket, không khóa match và không thuộc excludedBlocks nếu có. Không xét đường chéo.

HashSet<Vector2Int> gộp tọa độ trùng. Với A A A A, hai bộ ba chồng lên nhau tạo kết quả bốn ô, không sáu. Giao điểm match ngang/dọc cũng chỉ tính một lần. Bàn tối đa 56 ô nên quét đơn giản phù hợp quy mô này.

ProcessMatchesAndCascade lặp khi còn match:

1. Cộng matches.Count × 10 điểm.
2. Gỡ Block khỏi grid, phát pop và DestroyBlock.
3. Thu tập obstacle kề bốn hướng và gây hit.
4. ResolveBoardAfterRemoval chạy rơi, Rocket, refill.
5. Tìm match mới, loại tạm Block được obstacle mở khóa trong cascade này.
6. Có match mới: cộng 50, tăng cascade, chờ 0,06 giây rồi lặp.

Một obstacle cạnh nhiều ô match trong cùng vòng chỉ nhận một hit vì targets là HashSet. Vòng cascade tiếp theo có thể gây hit mới. Các Block vừa được giải phóng khỏi vật cản không bị cascade đang chạy ăn ngay; lượt sau mới tham gia match.

Coroutine cho phép chờ animation qua nhiều frame. yield return null đợi frame tiếp; WaitForSeconds đợi thời gian game. isProcessing chặn swap giữa lúc board đang xóa/rơi để tránh dữ liệu và visual lệch nhau.

## 9. Trọng lực và refill

Thứ tự source hiện tại: **collapse tất cả cột → đợi rơi → EvaluateRocketStates → refill → đợi ô mới ổn định.** Không mô tả refill trước rồi mới kiểm tra Rocket.

Gravity là thuật toán grid, không phải Rigidbody làm nguồn quyết định vị trí. CollapseColumn thu Block thường di chuyển được, Block bị khóa và Rocket. Ô khóa ở hàng cũ là ranh giới; PackColumnSegment nén Block thường từ đáy trong mỗi đoạn. Rocket ở phía trên số Block thường trong đoạn chứa nó.

Ví dụ vật cản tại y=3 chia cột thành đoạn 0..2 và 4..height-1. Ô phía trên không xuyên vật cản.

RegenerateColumnsToTargetHeight tính mức refill. Nếu level bật useDeterministicRefill **và có authored spawn layers đang dùng**, mục tiêu là mức tối đa của cột. Nếu không thì GenerateTargetHeight dùng chiều cao ngẫu nhiên có giới hạn và độ chênh với cột trái.

SpawnMissingNormalBlocks lấp gap thật, không ghi đè ô đã có Block. Cột có Rocket chỉ refill hàng dưới Rocket, không sinh trên nó. Vì thế deterministic không có nghĩa mọi ô trên Rocket đều đầy. Ô mới sinh phía trên bàn rồi animate về đích.

### Spawn queue theo từng cột

spawnLayerCursors[x] tăng mỗi khi cột x nhận Block mới. Cột 0 cần ba ô sẽ dùng ba phần tử; cột 1 cần một sẽ dùng một. Không phải tất cả cột đọc cùng một hàng mới đồng bộ.

- 1..8 ép loại màu. 0 hoặc mã không hợp lệ quay về generator.
- Queue hết, loop tắt: generator; loop bật: quay vòng.
- Nhánh tạo grid ban đầu không tiêu thụ queue refill.
- PickSafeNormalBlockData lọc màu không hoàn thành match ở ô đang sinh; nếu thiếu ứng viên, có fallback về danh sách thường. Không khẳng định mọi cấu hình đều tuyệt đối không phát sinh match.

## 10. Rocket state machine

| State/điều kiện | Hành vi |
|---|---|
| Idle | Chưa châm ngòi |
| Idle, y = ignitionLineRow | SetIgnited, feedback và chờ |
| Idle, y < ignitionLineRow | SetIgnited rồi có thể phóng cùng lần kiểm tra |
| Ignited, y < ignitionLineRow | Xóa khỏi grid, TriggerLaunch, OnRocketCollected |
| Launched | Collider tắt, animation bay rồi Destroy |

Block còn có CanLaunchFromMove xét lượt sau và thao tác dưới vạch, nhưng **EvaluateRocketStates không gọi nó**. Vì thế sự tồn tại của hàm đó không chứng minh luật phải chờ lượt sau đang hoạt động.

Nằm đúng vạch rồi swap không match ở chỗ khác không tự phóng vì nhánh không match không chạy vòng rơi/kiểm tra Rocket. Búa/bom có thể phóng trực tiếp Rocket mục tiêu.

OnRocketCollected cập nhật bộ đếm ngay sau TriggerLaunch, không chờ animation kết thúc. Thu đủ thì Win đặt trạng thái, thưởng, pause và phát OnWin. GridManager nghe OnWin và dừng routine board, tránh refill/cascade sau thắng. Animation bay Block dùng Time.deltaTime, nên pause có thể ảnh hưởng phần bay còn lại; hình ảnh cuối cần xem Play Mode.

## 11. Chướng ngại vật

| Code | Loại | Hit | Lan |
|---:|---|---:|---|
| 10 | WoodenCrate — thùng gỗ | 3 | Không |
| 11 | VineLock — dây leo | 1 | Có |
| 12 | Honey — mật ong | 1 | Không |
| 13 | FrozenIce — băng | 1 | Không |
| 14 | CorrosiveThornVine — dây leo gai | 2 | Có |
| 15 | PinkJelly — jelly hồng | 2 | Không |
| 16 | Moss — rêu | 2 | Không |
| 17 | LicoriceSwirl | 1 | Không |

BoardObstacle giữ Type/HitsRemaining. Các loại hiện có cùng LocksUnderlyingBlock = true, khóa swap/match và giữ trái cây tại chỗ. Tên Honey/Ice không chứng minh đã có cơ chế chuyển động riêng. Chúng khác hit, visual và khả năng lan.

Match kề bốn hướng gây hit, không kề chéo. AdvanceCorrosiveObstacles sau lượt vuốt, kể cả không match, chọn tối đa một ô toàn bàn để lan. Không lan lên Rocket hoặc ô đã có obstacle.

## 12. Booster và kho

| Loại | Cách dùng | Tác dụng | Kho ban đầu scene |
|---|---|---|---:|
| Hammer | Chọn rồi chạm | Một ô | 3 |
| Bomb | Chọn rồi chạm tâm | 3×3 cắt theo biên | 3 |
| ExtraMoves | Bấm là dùng | +5 lượt | 1 |
| Shuffle | Bấm là dùng | Hoán vị màu thường | 1 |

Bấm lại booster mục tiêu hủy chọn. Booster chặn khi pause/game over/đang xử lý, dùng kho riêng và không gọi UseMove.

Nếu có obstacle, HitObstacleAt gây một hit rồi bỏ qua trái cây bên dưới trong cùng lần. Búa lên thùng ba hit không xóa thùng ngay. Rocket không bị vật cản chặn có thể được châm ngòi/phóng trực tiếp. Sau xóa có gravity/refill và cascade.

Shuffle hoán vị màu bằng Fisher–Yates, giữ hình dạng bàn/vị trí Rocket, thử tối đa 24 lần tránh match ngay. Không tìm được thì trả màu gốc. Chưa có bảo đảm luôn có swap hữu ích sau shuffle. Danh sách shuffle không lọc riêng trái cây dưới obstacle, nên màu chúng cũng có thể đổi trong khi vị trí giữ nguyên.

Kho là field GridManager, chưa thấy save PlayerPrefs hoặc reset trong GenerateGrid. Retry/next trong cùng instance không mặc định cấp lại 3–3–1–1. RocketBooster.cs là API xóa cột riêng, **không được bốn nút UIManager hiện tại gọi**.

## 13. Điểm, thắng thua, retry và lưu dữ liệu

| Hoạt động | Phần thưởng |
|---|---|
| Match | 10 điểm/ô |
| Cascade tiếp theo | +50 trước vòng mới |
| Rocket | +500 điểm, +1 xu |
| Thắng | +50 xu |
| Búa/bom | Còn cộng cleared × 10 cho mục tiêu được xử lý |

UseMove chỉ giảm lượt và cập nhật battle/UI. FinalizePlayerMove xét hết lượt sau xử lý. Nhờ đó cascade ở lượt cuối vẫn có thể thu đủ Rocket để thắng.

Score = 0 ở StartNewGame, nhưng SetupRound không reset Score: điểm tích lũy qua level và giữ khi retry màn. CollectedRockets reset mỗi SetupRound. PlayerPrefs giữ Coins/HighScore/âm lượng, chưa có save CurrentRound, layout bàn hay kho booster trong code đã đọc. Phiên mới bắt đầu lại màn 1.

- Retry modal → RestartCurrentLevel: giữ số màn và Score, reset cấu hình/mục tiêu, tạo bàn.
- Restart settings → StartNewGame: về màn 1, Score = 0, tạo bàn.
- OnRestartClicked cũng StartNewGame, nhưng reference restartButton scene hiện là fileID 0.
- Next → AdvanceToNextRound: tăng màn nếu chưa cuối, đổi dữ liệu, tạo bàn.

## 14. Giao diện, âm thanh, animation và battle

UIManager.Start nối event/Button.onClick. RefreshUI đọc GameManager rồi ghi TMP text. OnWin/OnLose mở modal. PortraitGameHUD hiện rỗng để tương thích; UI chính ở Canvas/UIManager. Settings đã có reference scene, còn code có fallback dựng panel runtime nếu thiếu.

Pause đặt Time.timeScale = 0. Gameplay dùng deltaTime/WaitForSeconds dừng; VFX dùng unscaledDeltaTime vẫn có thể tiếp tục. Không hiểu pause là mọi hệ thống trên máy đều đứng.

GameAudio ưu tiên FMOD events, thử Resources/Audio/FMODPack khi bank/event chưa sẵn sàng hoặc lỗi; một số hàm còn dùng clip dự phòng. Nhạc nền dùng AudioSource riêng và loop. VfxVolume ở đây là âm lượng sound effects, **không phải độ mạnh visual VFX**. PlayFmod gọi PlayOneShot và chưa thấy áp field vfxVolume vào bus/event trong hàm đó, nên slider tác động mọi âm FMOD ra sao cần kiểm tra runtime.

GameFeelVFX tạo particle, vòng sáng, chữ nổi, flash, rung camera. Pool tạo trước 52 hạt, tối đa 160, tái dùng hạt hết vòng đời. Đây không phải pool mọi Block: gameplay Block vẫn Instantiate/Destroy. GameFeelVFXSettings chứa chữ, màu, cỡ, thời gian feedback.

MonkeyRocketAnimation tải skeleton/atlas DragonBones, dựng armature, chạy newAnimation và fit trong ô. PortraitBackdrop giữ reference nền/dimmer.

BattleSystem có enemy HP, station HP, AP, AmmoType. UseMove gọi SpendAction, thu Rocket gọi Fire. GameManager **không nối Won/Lost của battle để kết thúc level**. Đừng mô tả thắng bằng giết boss hoặc thua bởi AP trong bản match-3 hiện tại.

## 15. Toàn bộ script chính

| Runtime/data | Vai trò |
|---|---|
| GameManager.cs | State, chọn level, điểm/lượt/xu, kết quả, pause/retry/next |
| GridManager.cs | Grid, swap, match, cascade, gravity/refill, Rocket, booster |
| Block.cs | Loại/tọa độ, input, visual, chuyển động |
| BlockType.cs | Enum màu, RocketState, AmmoType và BlockData |
| BoardObstacle.cs | Hit, khóa, lan, profile visual |
| BoosterType.cs | Enum booster |
| LevelDatabase.cs | LevelDatabase, LevelDefinition, SpawnLayerDefinition |
| LevelCell.cs | Tọa độ/mã gameplay cell scene |
| LevelPreviewRoot.cs | Database/level mà preview thuộc về |
| LevelPreviewNode.cs | Metadata code, cột/hàng/layer cho editor |
| LevelPreviewMetadata.cs | Enum loại node |
| UIManager.cs | HUD, modal, nút, settings |
| PortraitGameHUD.cs | Component rỗng tương thích |
| PortraitBackdrop.cs | Reference nền |
| MonkeyRocketAnimation.cs | Animation khỉ DragonBones |
| GameAudio.cs | FMOD/AudioSource/preferences |
| GameFeelVFX.cs | Particle pool và feedback |
| GameFeelVFXSettings.cs | Dữ liệu text VFX |
| RocketBooster.cs | API animation/xóa cột riêng |

| Editor | Vai trò |
|---|---|
| BlockBlastLevelEditorWindow.cs | Cửa sổ Block Blast/Level Editor |
| LevelDatabaseEditor.cs | Custom Inspector database |
| LevelPreviewBuilder.cs | Dựng LevelBoard/SpawnPreview |
| SpawnPreviewBuilder.cs | Visual queue theo cột |
| LevelPreviewEditor.cs | Inspector preview |
| LevelSerializer.cs | Ghi preview về database và JSON mirror nếu có |
| Campaign50LevelImporter.cs | Import campaign JSON; nguồn cố định D:/level_data_50_detailed.json |
| SceneVisualBuilder.cs | Dựng visual/Canvas bằng menu editor |
| SampleSceneVisualBootstrap.cs | Bootstrap visual trong Editor |
| GameFeelVFXSettingsBootstrapper.cs | Chuẩn bị/select cấu hình text VFX |

Authoring: chọn level → dựng preview → chỉnh ô/visual → lưu qua serializer để ghi database. Chỉ kéo hình trong Hierarchy rồi quên lưu dữ liệu có thể khiến lần tạo bàn sau khác preview. Import JSON là công cụ Editor, không phải runtime đọc file ngoài ổ D.

## 16. Muốn sửa gì thì tìm ở đâu?

| Muốn đổi | Nguồn cần đọc |
|---|---|
| Lượt/mục tiêu/màu/kích thước | LevelDatabase asset đang gán |
| Layout và obstacle | Level Editor, LevelDefinition, serializer |
| Màu sinh tiếp | spawnLayers, TryGetAuthoredSpawnBlockData |
| Swap không match có mất lượt | SwapAndCheckRoutine |
| Luật match | FindAllMatches/CanParticipateInMatch |
| Điểm match/cascade | ProcessMatchesAndCascade |
| Điều kiện phóng Rocket | ignitionLineRow/EvaluateRocketStates |
| Thưởng Rocket/thắng | OnRocketCollected/Win |
| Rơi/refill | CollapseColumn/SpawnMissingNormalBlocks |
| Cỡ trái cây/nền ô | Block prefab, field visual trong Block |
| Kho/phạm vi booster | Inventory field/UseTargetedBoosterRoutine |
| Text/nút/modal | Canvas/UIManager |
| Chữ/màu feedback | GameFeelVFXSettings asset |
| Âm thanh | GameAudio/Resources/Audio/FMOD assets |
| Lưu tiến độ | Cần bổ sung save/load; GameManager hiện chưa có |

Đây là bản đồ để hiểu, không phải các thay đổi đã làm trong phiên này.

## 17. Câu hỏi thường gặp khi bảo vệ

**Vì sao tách GameManager/GridManager?** Một bên giữ state/kết quả toàn màn, một bên sở hữu board và các phép xử lý ô.

**Mỗi level một scene?** Không. Một scene build, thay data và tạo lại board.

**Rocket là booster?** Mã 9 là mục tiêu. RocketBooster là script riêng, không thuộc bốn nút hiện tại.

**Match 4/5 sinh bom đặc biệt?** Chưa thấy luật đó trong FindAllMatches/ProcessMatchesAndCascade; ô match được xóa và cộng điểm.

**Điểm cao có thắng? Battle hết AP có thua?** Không. Đủ Rocket thắng; hết board moves chưa đủ Rocket thua.

**Vuốt không match trả về?** Không; swap hợp lệ giữ lại, mất một lượt.

**Cascade mất thêm lượt?** Không. UseMove nằm ở routine swap, không ở vòng cascade.

**Gravity dùng Physics2D?** Quyết định tọa độ bằng thuật toán grid, visual animate theo.

**Vì sao HashSet?** Gộp ô giao nhiều match và obstacle nhận nhiều mục tiêu trong một vòng.

**Singleton nghĩa gì?** Instance chính của hệ thống; tiện cho dự án nhỏ nhưng vẫn tạo phụ thuộc, không phải kiến trúc tách biệt hoàn toàn.

**Event để làm gì?** Một OnWin có thể được UI, audio, VFX và board cùng nghe; GameManager không phải viết tất cả phản ứng hiển thị.

**Generator đảm bảo luôn có lời giải?** Chưa có bằng chứng. Tránh match tự phát không đồng nghĩa bảo đảm thắng trong số lượt.

**Màn 1 bao nhiêu lượt?** Asset 5, JSON 14, fallback 22. Phân biệt nguồn, kiểm tra HUD runtime.

**Dùng AI viết code thì hiểu đến đâu?** Có thể trả lời trung thực: “Em dùng AI hỗ trợ triển khai. Em giải thích được trách nhiệm script và luồng swap, match, cascade, gravity, Rocket, kết quả. Những phần chưa kiểm chứng em không khẳng định.”

## 18. Kiểm thử và giới hạn

Docs/Tests/Match3ResolutionTests.cs có năm UnityTest: match ngang đầu màn không mất lượt, match dọc đầu màn, khóa input ngay, swap tạo match mất một lượt, restart thay routine đang chờ.

Mã test nằm ở Docs, không có nghĩa Test Runner tự nhận nó như test assembly dưới Assets. Tài liệu lần sửa ghi đã chạy ở Unity project tạm riêng với source gameplay compile. XML fixed-results.xml lưu **12/10/2026: 5 đạt, 0 lỗi**. Phiên soạn ngày 14/10 không chạy lại test/build.

Phân biệt: đọc source; test từng trường hợp; kiểm tra trực quan trên thiết bị. Bản này cung cấp đọc source và kết quả test cũ, chưa chứng minh cả 50 level, mọi âm FMOD, UI mọi tỉ lệ, Android/iOS performance hay animation sau thắng đều đúng.

Docs/GameDesignDocument.md và context cũ có mô tả lỗi thời. Không ghép số liệu fallback với database hiện hành.

## 19. Lộ trình tự học bằng chính dự án

1. GameManager: StartNewGame → SetupRound → UseMove → OnRocketCollected → Win/Lose. Tự trả lời ai giữ lượt/mục tiêu.
2. Block.OnMouseDown/OnMouseUp → TrySwapBlocks/SwapAndCheckRoutine. Lần theo một vuốt.
3. FindAllMatches: vẽ A A A A, tính tập tọa độ.
4. ProcessMatchesAndCascade → ResolveBoardAfterRemoval: viết lại thứ tự xóa/rơi/Rocket/refill.
5. EvaluateRocketStates so với CanLaunchFromMove: phân biệt hàm có mặt với hàm được gọi.
6. UIManager.Start/RefreshUI: lần event thành text.
7. LevelDefinition và asset màn 1: stride 7, queue mỗi cột, scene/database/JSON.

Nếu tự trả lời được “ai gọi ai, dữ liệu ở đâu, điều kiện nào chặn, khi nào UI đổi” cho một lượt chơi, bạn đã hiểu lõi game thay vì chỉ thuộc lời thoại.

## 20. Thông số 50 màn trong asset đang gán

Mục tiêu là tổng Rocket cần thu; hiển thị là rocketsVisibleAtOnce. Độ khó còn phụ thuộc layout/queue, không suy ra chỉ từ bảng này.

| Màn | Bàn | Lượt | Mục tiêu Rocket | Màu | Hiển thị |
|---|---|---:|---:|---:|---:|
| 1 | 4×5 | 5 | 2 | 3 | 2 |
| 2 | 5×5 | 14 | 2 | 3 | 2 |
| 3 | 5×6 | 15 | 3 | 3 | 2 |
| 4 | 6×6 | 15 | 3 | 4 | 3 |
| 5 | 6×7 | 16 | 4 | 4 | 3 |
| 6 | 5×6 | 17 | 3 | 4 | 2 |
| 7 | 6×6 | 16 | 3 | 4 | 3 |
| 8 | 6×7 | 18 | 4 | 4 | 3 |
| 9 | 7×7 | 18 | 4 | 5 | 4 |
| 10 | 7×8 | 18 | 5 | 5 | 4 |
| 11 | 6×7 | 20 | 4 | 4 | 3 |
| 12 | 7×7 | 20 | 4 | 5 | 3 |
| 13 | 7×8 | 21 | 5 | 5 | 4 |
| 14 | 7×8 | 22 | 5 | 5 | 4 |
| 15 | 7×8 | 22 | 6 | 5 | 4 |
| 16 | 6×7 | 20 | 4 | 4 | 3 |
| 17 | 7×7 | 20 | 5 | 5 | 4 |
| 18 | 7×8 | 21 | 5 | 5 | 4 |
| 19 | 7×8 | 22 | 6 | 5 | 4 |
| 20 | 7×8 | 22 | 6 | 5 | 5 |
| 21 | 6×7 | 21 | 5 | 5 | 3 |
| 22 | 7×7 | 21 | 5 | 5 | 4 |
| 23 | 7×8 | 22 | 6 | 5 | 4 |
| 24 | 7×8 | 22 | 6 | 5 | 5 |
| 25 | 7×8 | 23 | 7 | 5 | 5 |
| 26 | 7×7 | 22 | 5 | 5 | 4 |
| 27 | 7×8 | 22 | 6 | 6 | 4 |
| 28 | 7×8 | 23 | 6 | 6 | 4 |
| 29 | 7×8 | 23 | 7 | 6 | 5 |
| 30 | 7×8 | 24 | 7 | 6 | 5 |
| 31 | 6×7 | 21 | 5 | 5 | 3 |
| 32 | 7×7 | 20 | 5 | 5 | 4 |
| 33 | 7×8 | 22 | 6 | 5 | 4 |
| 34 | 7×8 | 22 | 6 | 6 | 5 |
| 35 | 7×8 | 23 | 7 | 6 | 5 |
| 36 | 7×7 | 23 | 6 | 5 | 4 |
| 37 | 7×8 | 23 | 6 | 6 | 4 |
| 38 | 7×8 | 24 | 7 | 6 | 5 |
| 39 | 7×8 | 24 | 7 | 6 | 5 |
| 40 | 7×8 | 25 | 8 | 6 | 5 |
| 41 | 7×7 | 24 | 6 | 5 | 4 |
| 42 | 7×8 | 24 | 7 | 6 | 5 |
| 43 | 7×8 | 25 | 7 | 6 | 5 |
| 44 | 7×8 | 25 | 8 | 6 | 5 |
| 45 | 7×8 | 26 | 8 | 6 | 5 |
| 46 | 7×8 | 25 | 7 | 6 | 5 |
| 47 | 7×8 | 25 | 8 | 6 | 5 |
| 48 | 7×8 | 26 | 8 | 6 | 5 |
| 49 | 7×8 | 27 | 8 | 6 | 5 |
| 50 | 7×8 | 28 | 9 | 6 | 5 |

## 21. Mở file đối chiếu

- [GameManager.cs](D:/UnityProject/Game/Assets/Scripts/GameManager.cs:252)
- [GridManager.cs](D:/UnityProject/Game/Assets/Scripts/GridManager.cs:205)
- [Block.cs](D:/UnityProject/Game/Assets/Scripts/Block.cs:575)
- [UIManager.cs](D:/UnityProject/Game/Assets/Scripts/UIManager.cs:99)
- [BoardObstacle.cs](D:/UnityProject/Game/Assets/Scripts/BoardObstacle.cs:113)
- [GameAudio.cs](D:/UnityProject/Game/Assets/Scripts/GameAudio.cs:454)
- [GameFeelVFX.cs](D:/UnityProject/Game/Assets/Scripts/GameFeelVFX.cs:59)
- [LevelDatabase.cs](D:/UnityProject/Game/Assets/Scripts/LevelDatabase.cs)
- [Database đang gán](D:/UnityProject/Game/Assets/Data/BlockBlastLevelDatabase.asset)
- [SampleScene](D:/UnityProject/Game/Assets/Scenes/SampleScene.unity)
- [Kết quả test cũ](D:/UnityProject/Game/Logs/Match3Validation/fixed-results.xml)
