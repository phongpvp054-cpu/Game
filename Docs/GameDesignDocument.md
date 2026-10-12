# Rocket Fun — Tài liệu mô tả game

## 1. Tổng quan

Rocket Fun là game match-3 dạng dọc cho mobile, đặt trong bối cảnh rừng nhiệt đới. Người chơi vuốt các block trái cây để tạo chuỗi từ ba block cùng màu trở lên, phá chướng ngại vật và đưa các Rocket/Monkey vượt qua Vạch Đỏ để thu thập.

Mục tiêu chính của một màn là thu đủ số Rocket yêu cầu trước khi hết lượt. Điểm số, xu, hiệu ứng chiến đấu và hiệu ứng hình ảnh hỗ trợ cảm giác chơi, nhưng điều kiện thắng/thua thực tế do mục tiêu Rocket và số lượt của bàn cờ quyết định.

Các hệ thống runtime chính:

- GameManager: trạng thái màn, lượt, điểm, xu, mục tiêu Rocket, thắng/thua.
- GridManager: lưới block, swap, match, cascade, gravity, refill, obstacle và Rocket.
- Block: dữ liệu, hiển thị, di chuyển của từng ô block và input vuốt.
- BoardObstacle: trạng thái và quy tắc obstacle.
- PortraitGameHUD: HUD dọc, booster tray, pause và end card.
- LevelDatabase: cấu trúc dữ liệu cho level authored và các lớp spawn authored.

## 2. Vòng chơi cốt lõi

Một lượt chơi đi theo chuỗi:

1. Người chơi chạm vào block và vuốt sang một ô kề cạnh.
2. Nếu ô đích ngoài bàn, rỗng, bị obstacle khóa hoặc chứa Rocket thì swap bị từ chối.
3. Nếu swap hợp lệ, hai block đổi vị trí và người chơi mất một lượt. Swap không tạo match vẫn được giữ lại; game không tự hoàn tác.
4. Game quét toàn bộ bàn theo chiều ngang và dọc để tìm các chuỗi từ ba block cùng màu.
5. Các block trong match bị phá hủy, cộng điểm và gây sát thương cho obstacle lân cận.
6. Các block còn lại rơi xuống theo gravity, sau đó các ô thiếu được refill từ phía trên.
7. Game kiểm tra Rocket và có thể kích hoạt phóng Rocket.
8. Game quét lại match mới. Nếu có, cascade tiếp tục mà không trừ thêm lượt.
9. Sau khi cascade kết thúc, obstacle dạng dây leo có thể lan sang một block thường lân cận.
10. Nếu đủ Rocket thì thắng ngay; nếu hết lượt mà chưa đủ Rocket thì thua.

Swap hợp lệ nhưng không tạo match vẫn là một lượt chơi. Khi đó game không chạy cascade, nhưng vẫn xử lý bước lan obstacle và kiểm tra điều kiện hết lượt.

## 3. Bàn cờ và tọa độ

- Bàn chuẩn tối đa: 7 cột × 8 hàng.
- Tọa độ logic dùng x từ trái sang phải và y từ dưới lên trên; hàng đáy là y = 0.
- Khoảng cách giữa hai ô do GridManager.spacing quyết định.
- gridOrigin được dịch để bàn luôn nằm giữa màn hình theo kích thước hiện tại.
- Kích thước runtime nằm trong khoảng 3..7 cột và 3..8 hàng.

Mỗi ô có thể chứa một block, một obstacle overlay, hoặc đang rỗng trong giai đoạn gravity/refill. Obstacle là vật thể riêng nhưng gắn với tọa độ ô tương ứng.

## 4. Các loại block

Block thường được nhận diện bằng BlockColor:

| Mã | Loại |
|---:|---|
| 1 | Yellow |
| 2 | Red |
| 3 | Purple |
| 4 | Silver |
| 5 | Blue |
| 6 | Green |
| 7 | Orange |
| 8 | Pink |
| 9 | Rocket |

Số màu được bật trong từng màn nằm trong AvailableColorCount. Generator chỉ lấy các màu thường đầu danh sách cấu hình, không lấy Rocket làm màu match.

Rocket không tham gia match-3 và không thể bị swap thủ công. Rocket có state machine riêng: Idle → Ignited → Launched.

## 5. Khởi tạo một màn

Khi GameManager khởi tạo:

1. Đọc xu và high score từ PlayerPrefs.
2. Đặt màn hiện tại về màn 1.
3. Áp dụng cấu hình campaign: lượt, số Rocket cần thu, số màu, chiều rộng và chiều cao bàn.
4. Tạo HUD, âm thanh, VFX và lớp battle phụ trợ.
5. GridManager.Start() gọi GenerateGrid().

GenerateGrid() thực hiện:

1. Cập nhật kích thước bàn và căn giữa gridOrigin.
2. Tạo lại mảng grid và obstacles.
3. Xóa block/obstacle runtime cũ.
4. Sinh từng cột theo layout authored hoặc skyline procedural.
5. Tạo obstacle tại các ô được cấu hình.
6. Chuẩn hóa Rocket authored về đầu segment phù hợp.
7. Bảo đảm block bên dưới Rocket tồn tại.
8. Bổ sung số Rocket hiển thị cần thiết.
9. Với bàn procedural, loại các match có sẵn ngay từ đầu.

### 5.1. Skyline procedural ban đầu

Nếu màn không dùng layout cố định, mỗi cột không nhất thiết đầy toàn bộ chiều cao. Chiều cao mục tiêu được chọn trong khoảng:

- minimumColumnHeight: mặc định 3.
- maximumColumnHeight: mặc định 6.
- maximumNeighbourHeightDifference: mặc định chênh lệch tối đa 2 ô giữa hai cột kề nhau.

Generator dùng trung bình của hai lần random để ưu tiên chiều cao trung bình, sau đó giới hạn theo cột lân cận. Block được tạo từ đáy lên đến chiều cao mục tiêu.

## 6. Swap và phát hiện match

Block nhận input từ chuột hoặc touch. Vuốt phải, trái, lên hoặc xuống chỉ đi một ô. Ngưỡng vuốt tối thiểu là 15 pixel.

Swap bị chặn khi:

- Game đang xử lý cascade.
- Game đang pause hoặc đã kết thúc.
- Hết lượt.
- Ô đích nằm ngoài biên.
- Một trong hai ô là null.
- Một trong hai ô nằm trên obstacle khóa swap.
- Một trong hai block là Rocket.

Sau khi swap, FindAllMatches() quét từng đoạn ngang và dọc đủ ba ô liên tiếp. Các ô bị obstacle khóa không được tham gia match. Rocket cũng bị loại khỏi match. HashSet được dùng để gộp các match giao nhau, vì vậy chuỗi dài hoặc giao điểm chữ T được tính như một nhóm duy nhất.

## 7. Phá match và cascade

Mỗi vòng cascade:

1. Cộng matches.Count × 10 điểm.
2. Xóa các block match khỏi grid và phát VFX pop.
3. Gây hit cho obstacle tại ô match hoặc bốn ô kề cạnh.
4. Chạy gravity và refill.
5. Đánh giá state của Rocket.
6. Quét match mới.

Nếu cascade tiếp tục, mỗi vòng mới cộng thêm 50 điểm combo. Cascade không mất thêm lượt. Các block được giải phóng khi obstacle bị phá trong cùng cascade được đánh dấu để không bị ăn ngay bởi chính cascade đó; chúng chỉ tham gia match ở lượt tiếp theo.

## 8. Gravity, segment và obstacle

Gravity không xử lý cả cột như một khối liền nếu có obstacle. Cột được chia thành các free segment bởi các ô obstacle khóa:

- Block thường chỉ được nén trong segment mà nó bắt đầu.
- Block bên dưới obstacle khóa được giữ nguyên tại ô của nó.
- Block không được xuyên qua obstacle.
- Rocket được đặt ở đầu segment chứa nó, phía trên các block thường trong segment đó.

Mỗi obstacle hiện tại có LocksUnderlyingBlock = true, nên obstacle luôn bảo vệ một block bên dưới. Block đó không được swap, match hoặc di chuyển khỏi ô cho đến khi obstacle bị phá.

## 9. Sinh các lớp block tiếp theo sau match

Đây là quy trình refill chi tiết, áp dụng sau mỗi lần phá match hoặc cascade.

### 9.1. Xác định mục tiêu của từng cột

Sau gravity, game đếm số block thường còn lại trong cột bằng GetNormalStackHeight().

RegenerateColumnsToTargetHeight() xác định targetHeight cho từng cột:

- Nếu có Rocket, số block thường tối đa là height - 1 để dành vị trí cho Rocket.
- Nếu không có Rocket, giới hạn tối đa là toàn bộ height.
- Với refill procedural, GenerateTargetHeight(column, currentHeight) chọn chiều cao mới theo profile skyline và không thấp hơn số block đang còn.
- Với refill deterministic authored, target được nâng lên mức tối đa của segment/cột hiện tại.

targetColumnHeights được cập nhật sau mỗi lần refill, nên các lượt sau sử dụng trạng thái chiều cao mới thay vì quay lại layout ban đầu.

### 9.2. Xác định ô cần lấp

SpawnMissingNormalBlocks() quét các hàng từ đáy đến targetHeight và chỉ lấy các ô:

- grid[column, row] == null.
- Không phải ô đang chứa block Rocket.
- Nếu cột có Rocket, chỉ lấp các hàng bên dưới Rocket; không tạo block phía trên Rocket vì sẽ phá quy tắc Rocket đứng đầu free segment.

Các ô rỗng dưới obstacle được coi là gap thật và được refill bình thường. Ô obstacle không bị ghi đè. Quy tắc này bảo đảm cột không bị đứt sau khi match phá các block bên dưới obstacle, kể cả khi cột đó có Rocket.

### 9.3. Vị trí sinh và animation rơi

Block mới không xuất hiện trực tiếp tại ô đích:

1. Chọn targetRow là hàng trống cần lấp.
2. Tính spawnRow = height + refillSpawnOffset + phần bù theo thứ tự gap.
3. Spawn block tại vị trí phía trên bàn.
4. Gọi SetGridPosition() để block rơi về targetRow.
5. Chờ toàn bộ block hoàn tất animation trước khi kiểm tra cascade tiếp theo.

refillSpawnOffset mặc định là 2, tạo vùng đệm phía trên bàn để block mới rơi vào tự nhiên. Các gap được xử lý từ thấp lên cao, giúp các ô bên dưới được lấp trước.

## 10. Authored spawn layers

LevelDefinition hỗ trợ danh sách spawnLayers. Mỗi lớp chứa một mã block cho từng cột, tức là một hàng đợi vật liệu sẽ được dùng khi cột cần sinh block mới.

### 10.1. Mã trong spawn layer

- 0: không ép màu; dùng generator an toàn ngẫu nhiên.
- 1..8: ép loại màu thường tương ứng.
- 9: không dùng cho spawn layer; Rocket được hệ thống Rocket quản lý riêng.
- Mã obstacle không dùng trong spawn layer; obstacle được đặt từ layout và cơ chế hit/lan riêng.

### 10.2. Cách đọc lớp

Mỗi cột có một spawnLayerCursor riêng. Mỗi lần cột đó tạo một block thường mới:

1. Lấy lớp tại index cursor của cột.
2. Tăng cursor của cột đó.
3. Nếu mã khác 0 và là màu hợp lệ, dùng đúng màu authored.
4. Nếu mã là 0 hoặc không hợp lệ, quay về generator màu an toàn.

Do cursor nằm theo cột, hai cột có thể đang dùng hai lớp khác nhau tùy số lần mỗi cột bị phá. Đây là hàng đợi theo cột, không phải một hàng ngang đồng bộ tuyệt đối.

### 10.3. Hết lớp và loop

- loopAuthoredSpawnLayers = false: vượt quá số lớp thì các lần spawn sau chuyển về generator procedural.
- loopAuthoredSpawnLayers = true: cursor quay vòng về lớp đầu.
- useAuthoredSpawnLayers = false: toàn bộ spawn normal dùng generator procedural.

### 10.4. Deterministic refill

useDeterministicRefill quyết định chiều cao refill, không quyết định trực tiếp màu. Khi bật cùng authored spawn layers, mỗi cột được refill đầy đến chiều cao segment cho phép, còn màu lấy tuần tự từ lớp authored.

Khi tắt, chiều cao mới vẫn chịu profile procedural (minimumColumnHeight, maximumColumnHeight, chênh lệch cột kề nhau), nhưng màu vẫn có thể lấy từ queue authored cho đến khi queue hết.

### 10.5. Thứ tự trong một cascade

Một match không đọc lớp spawn mới ngay sau từng block bị phá. Game chờ phá toàn bộ match hiện tại, collapse toàn bộ cột, sau đó refill các gap. Nếu refill tạo match mới, lớp tiếp theo được tiêu thụ khi các block mới của cascade đó được tạo. Cascade kế tiếp không trừ lượt nhưng vẫn tiêu thụ queue spawn.

## 11. Rocket và Vạch Đỏ

Vạch Đỏ nằm ở ignitionLineRow, mặc định hàng 2 tính từ đáy.

| State | Ý nghĩa |
|---|---|
| Idle | Rocket bình thường, chưa chạm điều kiện châm ngòi. |
| Ignited | Rocket đã chạm Vạch Đỏ và chờ một lần rơi/lượt tiếp theo. |
| Launched | Rocket được phóng lên và tính là thu thập thành công. |

Sau mỗi lần gravity, EvaluateRocketStates() kiểm tra Rocket:

- Rocket hạ đúng trên Vạch Đỏ thì chuyển sang Ignited.
- Rocket đã Ignited chỉ được phóng ở move sau, khi điều kiện swipe liên quan vùng bên dưới Vạch Đỏ được thỏa.
- Khi phóng, Rocket bay lên, phát animation/VFX, sau đó gọi GameManager.OnRocketCollected().

Mỗi Rocket thu được:

- Tăng CollectedRockets lên 1.
- Cộng 500 điểm.
- Cộng 1 xu.
- Gọi hiệu ứng battle phụ trợ.

Rocket mới được bổ sung cho đến khi đạt RocketsVisibleAtOnce, nhưng không vượt quá số Rocket còn thiếu và số cột có thể sử dụng.

## 12. Obstacle

| Mã | Loại | Số hit mặc định |
|---:|---|---:|
| 10 | Wooden Crate | 3 |
| 11 | Vine Lock | 1 |
| 12 | Honey | 1 |
| 13 | Frozen Ice | 1 |
| 14 | Corrosive Thorn Vine | 2 |
| 15 | Pink Jelly | 2 |
| 16 | Moss | 2 |
| 17 | Licorice Swirl | 1 |

Match vào chính ô hoặc bốn ô kế bên có thể gây hit obstacle. Khi HitsRemaining về 0, obstacle bị xóa và block được khóa bên dưới được giải phóng cho các lượt sau.

VineLock và CorrosiveThornVine có thể lan. Sau mỗi lượt hoàn tất, hệ thống thu thập các block thường kề dây leo rồi chọn tối đa một mục tiêu ngẫu nhiên để tạo obstacle mới. Obstacle mới không lan vào ô đã có obstacle và không lan vào Rocket.

## 13. Booster

- Hammer: chọn booster rồi chạm một block để xử lý mục tiêu đơn.
- Bomb: chọn booster rồi chạm một block để xử lý vùng/hiệu ứng bomb theo logic runtime.
- Extra Moves: cộng thêm 5 lượt, không tiêu tốn lượt.
- Shuffle: xáo trộn các block thường theo coroutine riêng.

Hammer và Bomb hoạt động theo cơ chế chọn trước rồi chạm ô. Extra Moves và Shuffle kích hoạt ngay trên HUD. Booster không được dùng khi game đang pause, game over hoặc board đang xử lý cascade.

## 14. Điểm số, lượt và kết thúc màn

Điểm:

- Match: số block bị phá × 10.
- Mỗi cascade tiếp theo: cộng thêm 50 điểm.
- Mỗi Rocket thu được: cộng 500 điểm.
- High score được lưu bằng PlayerPrefs.

Lượt:

- Mỗi swap hợp lệ mất đúng 1 lượt, kể cả swap không tạo match.
- Cascade không mất thêm lượt.
- Extra Moves cộng thêm 5 lượt.

Thắng xảy ra ngay khi CollectedRockets >= TargetRockets. Game cộng 50 xu thưởng và hiện end card. Thua xảy ra khi lượt về 0 mà chưa đủ Rocket. BattleSystem chỉ là lớp phụ trợ và không được phép thay thế điều kiện thắng/thua của bàn cờ.

## 15. Campaign hiện tại

Runtime hiện có campaign cố định 50 màn trong GameManager.BuiltInCampaignSettings. Mỗi entry được ghi tay, không dùng công thức tăng độ khó động.

Xu hướng thiết kế:

- Màn 1 bắt đầu với 22 lượt, 2 Rocket, 3 màu, bàn 5×5.
- Màn 1–18 chủ yếu giới thiệu từng obstacle và tăng dần kích thước/màu.
- Màn 19 là mốc Hard: 16 lượt, 5 Rocket, 5 màu, bàn 7×8.
- Màn 20–24 trở lại nhịp Normal.
- Màn 25, 29, 34, 39 và 44 là các mốc Hard với ít lượt hơn và nhiều Rocket/obstacle hơn.
- Màn 49 là Super Hard: 14 lượt, 7 Rocket, 6 màu, bàn 7×8.
- Màn 50 quay về nhịp khó vừa để kết thúc campaign.

Obstacle layout của campaign cũng được viết tay theo từng màn bằng BuiltInCampaignObstacles. Mỗi placement gồm cột, hàng và mã obstacle. Khi chạy campaign, GameManager trả về placement này qua GetInitialGridCode().

## 16. LevelDatabase và trạng thái hỗ trợ

LevelDatabase đã định nghĩa dữ liệu cho level tùy biến:

- Tên level.
- Kích thước bàn.
- Lượt và mục tiêu Rocket.
- Số màu và số Rocket hiển thị.
- Layout grid authored.
- Authored spawn layers.
- Loop spawn layers.
- Deterministic refill.

Tuy nhiên trong đường chạy hiện tại, GameManager.SetupRound() luôn chọn BuiltInCampaignSettings và đặt CurrentLevel = null. Vì vậy LevelDatabase và level authored là hạ tầng sẵn sàng cho editor/tích hợp tương lai, còn runtime campaign đang dùng cấu hình 50 màn viết tay.

## 17. Quy trình thiết kế level mới

1. Chọn kích thước bàn và số lượt.
2. Chọn số màu để kiểm soát độ khó match.
3. Đặt obstacle; nhớ mỗi obstacle khóa block bên dưới.
4. Đặt Rocket ở các cột mong muốn; hệ thống sẽ chuẩn hóa Rocket về đầu segment khi cần.
5. Kiểm tra cột có obstacle cao, bảo đảm có đủ block bên dưới để gravity và Rocket có đường di chuyển.
6. Tạo spawn layers theo từng cột nếu cần kiểm soát pattern sau match.
7. Bật useDeterministicRefill nếu muốn cột luôn đầy theo layout.
8. Bật loopAuthoredSpawnLayers nếu pattern cần lặp vô hạn.
9. Kiểm tra cascade liên tiếp, obstacle bị hit nhiều lần và Rocket xuất hiện cùng cột obstacle.
10. Chạy lại màn từ đầu để kiểm tra không có match tự phát và không có cột bị kẹt.

## 18. Quy tắc bất biến khi chỉnh sửa

- Không spawn block thường phía trên Rocket trong cùng free segment.
- Không ghi đè ô obstacle hoặc block bị obstacle khóa.
- Không cho Rocket tham gia match thường.
- Không để cascade hiện tại ăn block vừa được obstacle giải phóng.
- Refill phải lấp gap thật dưới obstacle, kể cả khi cột có Rocket.
- Spawn layer chỉ điều khiển block thường; Rocket do state machine riêng điều khiển.
- Mọi thay đổi layout phải kiểm tra tọa độ y tính từ đáy.
- Điều kiện thắng/thua phải nằm ở GameManager, không suy ra từ animation hoặc BattleSystem.

## 19. Tệp mã nguồn tham chiếu

- Assets/Scripts/GameManager.cs: state màn, campaign, điểm, lượt, thắng/thua.
- Assets/Scripts/GridManager.cs: board, match, gravity, refill và Rocket.
- Assets/Scripts/Block.cs: block visual, input, chuyển động và Rocket animation.
- Assets/Scripts/BoardObstacle.cs: obstacle state, hit và lan.
- Assets/Scripts/LevelDatabase.cs: level authored và spawn layers.
- Assets/Scripts/PortraitGameHUD.cs: HUD và booster UI.
- Assets/Scripts/BlockType.cs: enum màu, Rocket state và BlockData.
- Assets/Scripts/BoosterType.cs: danh sách booster.

