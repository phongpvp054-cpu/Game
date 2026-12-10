# Kịch bản trình bày Rocket Fun

Soạn ngày 14/10/2026 từ code và dữ liệu đang lưu tại D:/UnityProject/Game. Đây là lời thoại có thể đọc khi thuyết trình; các dòng “Thao tác” là hướng dẫn cho người trình bày. Thời lượng gợi ý 15–20 phút tùy tốc độ và phần demo. Bản giải thích kỹ thuật đi kèm: [GiaiThichCodeGame.md](./GiaiThichCodeGame.md).

## 1. Mở đầu: game của em là gì?

**Thao tác:** Mở Unity, mở SampleScene, cho người xem thấy màn chơi dọc.

“Em xin giới thiệu dự án Rocket Fun. Đây là game giải đố match-3 với các ô trái cây và nhân vật khỉ được quản lý trong code như một Rocket.

Người chơi vuốt để đổi chỗ hai ô trái cây liền nhau. Khi có ít nhất ba ô cùng loại nằm liên tiếp theo hàng ngang hoặc hàng dọc, các ô đó bị xóa. Những ô phía trên rơi xuống, tạo cơ hội cho Rocket hạ thấp và được thu thập.

Mục tiêu chính là thu đủ Rocket trước khi hết lượt. Điểm số và xu là phần thưởng; đạt điểm cao không tự động làm người chơi thắng màn.

Dự án sử dụng Unity 2022.3.62f2, C#, đồ họa 2D và giao diện theo chiều dọc. Em có sử dụng AI hỗ trợ tạo và chỉnh sửa code. Trong phần trình bày này, em sẽ giải thích cấu trúc hiện tại và cách các hệ thống phối hợp.”

## 2. Luật chơi và mục tiêu

**Thao tác:** Chỉ vào số lượt, mục tiêu Rocket, bàn cờ và vạch đỏ.

“Trên màn hình có các thông tin về màn hiện tại, điểm, điểm cao nhất, xu, lượt còn lại và số Rocket đã thu thập.

Bàn cờ có kích thước thay đổi theo từng màn. Code giới hạn tối đa bảy cột và tám hàng. Trong database đang được gán cho scene, màn đầu có bốn cột, năm hàng, năm lượt, ba màu thường và yêu cầu thu hai Rocket. Các con số này là cấu hình hiện tại; khi sửa database thì chúng thay đổi.

Một điểm đặc biệt của game là hai ô thường có thể đổi chỗ hợp lệ ngay cả khi không tạo match. Vị trí mới được giữ lại và người chơi vẫn mất một lượt. Vì vậy người chơi có thể dùng lượt để sắp xếp bàn cờ cho bước tiếp theo.

Ngược lại, nếu vuốt ra ngoài bàn, vuốt vào ô bị khóa, ô trống hoặc Rocket, thao tác bị từ chối và không trừ lượt.”

## 3. Một lượt chơi diễn ra như thế nào?

**Thao tác:** Thử một lượt vuốt; nếu đang có chuỗi rơi liên tiếp thì đợi bàn ổn định trước khi thao tác tiếp.

“Ở phía người chơi, em chỉ thực hiện một động tác vuốt. Nhưng trong code, game xử lý nhiều bước theo thứ tự.

Đầu tiên, từng Block nhận vị trí bắt đầu và kết thúc của thao tác. Từ độ lệch đó, nó xác định hướng trái, phải, lên hoặc xuống rồi gửi yêu cầu cho GridManager.

GridManager kiểm tra thao tác có hợp lệ không. Nếu hợp lệ, hệ thống khóa thao tác tiếp theo, đổi vị trí trong mảng dữ liệu và cho hai Block chạy animation di chuyển.

Sau đó GameManager trừ một lượt. GridManager quét bàn để tìm match. Nếu không có match, vị trí đổi vẫn được giữ và lượt kết thúc.

Nếu có match, hệ thống cộng điểm, xóa các ô phù hợp, tác động lên chướng ngại vật cạnh đó, cho các ô còn lại rơi xuống và kiểm tra Rocket. Tiếp theo hệ thống sinh ô mới vào chỗ thiếu và quét bàn lần nữa.

Nếu lần rơi hoặc sinh ô tạo ra match mới, game tiếp tục xử lý. Chuỗi phản ứng này gọi là cascade. Toàn bộ cascade của một lượt vuốt không trừ thêm lượt.”

## 4. Cấu trúc dự án: code nằm ở đâu?

**Thao tác:** Mở cửa sổ Project và chỉ vào Assets/Scripts, Assets/Editor, Assets/Data, Assets/Scenes.

“Code được chia theo trách nhiệm.

Assets/Scripts chứa code chạy trong game, như quản lý trạng thái, bàn cờ, từng Block, Rocket, giao diện, âm thanh và hiệu ứng.

Assets/Editor chứa các công cụ dành cho người phát triển. Chúng giúp vẽ level, tạo bản xem trước và lưu dữ liệu, nhưng không phải logic chạy trong bản game phát hành.

Assets/Data chứa asset LevelDatabase, tức bộ dữ liệu màn chơi. Assets/Scenes chứa SampleScene, là scene duy nhất được bật trong Build Settings hiện tại.

Assets/Resources chứa tài nguyên mà code có thể tải theo tên, như hình trái cây, tài nguyên animation khỉ, âm thanh và cấu hình hiệu ứng.

Dự án còn có thư viện DragonBones cho animation và FMOD cho âm thanh. Đây là code thư viện, khác với code gameplay em cần trình bày.

Thư mục Assets/Scripts là code gameplay hiện tại, dùng namespace BlockBlast. Bộ prototype cũ đã được loại bỏ khỏi project.”

## 5. Ba thành phần quan trọng nhất

**Thao tác:** Mở lần lượt GameManager.cs, GridManager.cs và Block.cs.

“Ba thành phần cần hiểu trước là GameManager, GridManager và Block.

GameManager quản lý trạng thái toàn màn: đang ở level nào, còn bao nhiêu lượt, có bao nhiêu điểm và xu, đã thu bao nhiêu Rocket, game đang tạm dừng hay đã kết thúc. Nó là nơi quyết định thắng hoặc thua.

GridManager quản lý bàn cờ. Nó biết mỗi tọa độ đang có Block nào, xử lý đổi chỗ, tìm match, xóa ô, trọng lực, sinh ô mới, chướng ngại vật và booster.

Block đại diện cho một ô cụ thể. Nó biết tọa độ, loại ô, trạng thái Rocket nếu có, hình ảnh và cách di chuyển. Block nhận thao tác vuốt nhưng không tự quyết định toàn bộ luật bàn cờ; nó gửi yêu cầu cho GridManager.

Có thể hình dung GameManager là người giữ luật và kết quả của màn, GridManager là người điều phối bàn cờ, còn Block là từng quân trên bàn.”

## 6. Game lưu bàn cờ như thế nào?

**Thao tác:** Chỉ vào khai báo Block[,] grid và BoardObstacle[,] obstacles trong GridManager.

“Bàn cờ được lưu bằng một mảng hai chiều. Mỗi vị trí grid[x, y] chứa tham chiếu đến một Block.

x là chỉ số cột từ trái sang phải. y là chỉ số hàng từ dưới lên trên. Hàng dưới cùng là y bằng không, nên vạch đỏ ở hàng hai là hàng thứ ba tính từ đáy.

Hình ảnh trên màn hình có tọa độ thế giới riêng. GridManager dùng gridOrigin và spacing để chuyển tọa độ ô thành vị trí hiển thị. Trong scene đang lưu, spacing là 0,74.

Điều này giúp logic độc lập với hình ảnh. Thay đổi kích thước hình trái cây không có nghĩa là thay đổi ô logic của nó.

Chướng ngại vật được lưu trong một mảng riêng ở cùng tọa độ. Vì vậy một ô có thể vừa có trái cây vừa có chướng ngại vật phủ lên. Trái cây bên dưới bị khóa cho đến khi vật cản bị phá.”

## 7. Thuật toán tìm match và cascade

**Thao tác:** Mở FindAllMatches và ProcessMatchesAndCascade.

“FindAllMatches quét các bộ ba ô liên tiếp theo hai hướng: ngang và dọc. Khi ba ô đều được phép tham gia match và có cùng loại, tọa độ của chúng được đưa vào tập kết quả.

Hệ thống dùng HashSet để không ghi cùng một tọa độ nhiều lần. Ví dụ, nếu một ô nằm tại giao điểm của match ngang và match dọc thì nó chỉ bị tính một lần. Với bốn ô cùng loại liên tiếp, các bộ ba chồng lên nhau giúp thu được cả bốn ô.

Rocket và Block đang bị chướng ngại vật khóa không được tham gia match thường.

Khi xử lý match, mỗi ô trong kết quả cho mười điểm. Nếu sau đó có thêm một vòng cascade thì game thưởng thêm năm mươi điểm, rồi cộng điểm của các ô bị xóa ở vòng tiếp theo.

Sau mỗi vòng xóa, game đợi animation rơi ổn định trước khi quét tiếp. Nó dùng coroutine để thực hiện chuỗi công việc qua nhiều khung hình. Khóa isProcessing giữ cho người chơi không đổi bàn giữa lúc hệ thống đang xử lý.”

## 8. Trọng lực, refill và Rocket

**Thao tác:** Chỉ vào CollapseColumn, ResolveBoardAfterRemoval và EvaluateRocketStates.

“Trọng lực trong game được xử lý bằng thuật toán bàn cờ. Code thu thập các ô còn lại rồi xếp chúng xuống vị trí trống thấp hơn. Animation chỉ làm cho thay đổi đó nhìn mượt; không phải các ô tự rơi nhờ mô phỏng Rigidbody.

Nếu trong cột có chướng ngại vật đang khóa trái cây, cột được chia thành các đoạn. Ô thường được nén trong đoạn của nó, không đi xuyên qua vật cản.

Rocket cũng rơi theo bố trí của cột và nằm phía trên các ô thường trong đoạn chứa nó. Người chơi cần xóa ô hoặc phá vật cản để nó có thể xuống thấp.

Rocket có ba trạng thái: Idle, Ignited và Launched. Khi xuống đúng hàng vạch đỏ, nó được châm ngòi và chờ. Khi xuống dưới vạch đỏ, code hiện tại cho nó phóng ngay. Nếu một lần rơi đi thẳng từ phía trên xuống dưới vạch, nó có thể châm ngòi và phóng trong cùng lần kiểm tra.

Khi phóng, Rocket được bỏ khỏi dữ liệu bàn, bắt đầu animation bay và GameManager tăng bộ đếm thu thập. Bộ đếm được cập nhật khi kích hoạt phóng, không cần đợi hình ảnh bay hết.

Mỗi Rocket cho năm trăm điểm và một xu. Đủ mục tiêu thì thắng màn.”

## 9. Ô mới đến từ đâu? Level được thiết kế ra sao?

**Thao tác:** Chọn Assets/Data/BlockBlastLevelDatabase.asset; mở Level Editor nếu cần giới thiệu công cụ, không thay dữ liệu khi demo.

“Game có năm mươi level trong LevelDatabase đang được gán cho GameManager. Mỗi level chứa kích thước bàn, lượt, mục tiêu Rocket, số màu, layout ban đầu và dữ liệu sinh ô tiếp theo.

LevelDatabase là ScriptableObject. Có thể hiểu nó là một file dữ liệu Unity mà người thiết kế chỉnh trong Editor. GameManager đọc dữ liệu này khi bắt đầu màn. Nếu không có dữ liệu cho màn tương ứng, code còn có cấu hình campaign viết sẵn làm phương án dự phòng.

Đối với refill, mỗi cột có một hàng đợi riêng. Ví dụ cột một có thể lần lượt sinh màu đỏ, vàng, rồi tím. Mỗi lần cột đó cần thêm một ô, nó lấy phần tử tiếp theo. Các cột không bắt buộc dùng cùng chỉ số hàng đợi vì chúng có thể bị xóa số ô khác nhau.

Mã không là yêu cầu sinh màu bằng generator. Mã từ một đến tám là màu thường. Rocket dùng mã chín, nhưng được hệ thống Rocket quản lý riêng thay vì lấy từ queue trái cây.

Khi không ép màu, generator ưu tiên các màu không tạo match ngay tại vị trí đang sinh. Điều đó giảm cascade do random vô tình tạo ra, nhưng vẫn có cascade từ trọng lực hoặc từ màu được tác giả ép trong queue.

Scene cũng có LevelBoard là bản xem trước có thể chỉnh trực tiếp. Khi vào Play, game thử sử dụng bản này nếu nó đúng màn và đầy đủ ô. Nếu không phù hợp, hệ thống tạo bàn theo dữ liệu. SpawnPreview chỉ dùng để nhìn queue trong Editor và bị ẩn khi chơi.”

## 10. Chướng ngại vật và booster

**Thao tác:** Chỉ vào các nút búa, bom, xáo trộn và thêm lượt. Có thể demo búa/bom trên một ô cụ thể.

“Game có tám loại chướng ngại vật: thùng gỗ, dây leo, mật ong, băng, dây leo gai, jelly, rêu và licorice.

Các loại hiện tại đều khóa trái cây bên dưới: không cho đổi chỗ, không cho match và giữ ô đó tại chỗ khi trọng lực chạy. Khi có match ở ô kề theo bốn hướng, vật cản bị một hit. Thùng gỗ cần ba hit; dây leo gai, jelly và rêu cần hai; các loại còn lại cần một.

Dây leo thường và dây leo gai có thể lan sang trái cây bên cạnh. Sau một lượt người chơi, toàn bàn chỉ chọn tối đa một ô để lan, giúp tránh nhiều dây leo cùng lan quá nhanh.

Bốn booster trên giao diện là búa, bom, thêm năm lượt và xáo trộn.

Búa tác động một ô. Bom tác động vùng ba nhân ba quanh ô được chọn. Nếu ô có vật cản, booster gây một hit vào vật cản trước, không xóa luôn trái cây dưới nó trong cùng lần tác động.

Nếu búa hoặc bom tác động một Rocket không bị vật cản chặn, Rocket có thể được phóng trực tiếp mà không cần xuống dưới vạch đỏ.

Thêm lượt cộng năm lượt ngay. Xáo trộn hoán vị màu của các Block thường, giữ hình dạng bàn và vị trí Rocket. Những booster này dùng số lượng trong kho riêng và không gọi hàm trừ lượt vuốt.”

## 11. Giao diện, âm thanh và hiệu ứng phối hợp thế nào?

**Thao tác:** Mở UIManager.cs và chỉ vào phần đăng ký OnGameStateChanged.

“Giao diện chính dùng Canvas, uGUI và TextMeshPro. UIManager giữ tham chiếu đến các ô chữ, nút bấm và cửa sổ thắng, thua, settings.

GameManager phát sự kiện khi trạng thái thay đổi. UIManager lắng nghe sự kiện đó rồi cập nhật số lượt, điểm, xu và tiến độ Rocket. Khi có OnWin hoặc OnLose, nó hiển thị cửa sổ tương ứng.

Nút bấm cũng đi ngược lại vào logic: chọn booster thì gọi GridManager, chơi tiếp thì gọi GameManager.AdvanceToNextRound, chơi lại màn thì gọi RestartCurrentLevel.

GameAudio phụ trách âm thanh thao tác, match, Rocket, booster, chiến thắng và thất bại. Nó ưu tiên event FMOD và có các đường phát AudioClip dự phòng. Nhạc nền và âm lượng được quản lý riêng.

GameFeelVFX tạo hạt, vòng sáng, chữ nổi và rung camera. Nó tái sử dụng các vật thể hiệu ứng bằng object pool: tạo trước một số hạt và dùng lại thay vì tạo, xóa liên tục. Giới hạn pool là một trăm sáu mươi hạt. DragonBones phụ trách animation khỉ.

Khi pause, GameManager đặt Time.timeScale bằng không. Các chuyển động gameplay dùng thời gian game sẽ dừng; một số hiệu ứng dùng thời gian độc lập nên vẫn có thể tiếp tục hiển thị.”

## 12. Thắng, thua, lưu dữ liệu và phần còn cần hoàn thiện

“GameManager là nơi quyết định kết quả cuối cùng. Thu đủ Rocket thì thắng ngay và thưởng năm mươi xu. Hết lượt mà chưa đủ Rocket thì thua sau khi lượt đó đã xử lý xong.

Việc chờ cascade cuối kết thúc rất cần thiết: dù số lượt đã về không, người chơi vẫn có thể thu đủ Rocket trong phản ứng dây chuyền của lượt cuối.

Code có một BattleSystem với máu, điểm hành động và loại đạn. Tuy nhiên hệ thống đó là lớp phụ trợ. Kết quả trận đánh không quyết định thắng thua của màn match-3 hiện tại.

Xu, high score và các tùy chọn âm lượng được lưu cục bộ bằng PlayerPrefs. Code đang đọc được chưa lưu tiến độ campaign để tự tiếp tục đúng màn sau khi đóng game. Khi bắt đầu phiên mới, CurrentRound được đặt lại về một.

Dự án có bộ test hồi quy cho match đầu màn, khóa input, swap tạo match và restart khi đang xử lý. Kết quả lưu của lần kiểm tra ngày mười hai tháng mười cho thấy năm test đó đều đạt. Đây là bằng chứng cho các trường hợp đã kiểm tra, chưa chứng minh toàn bộ năm mươi màn hay mọi thiết bị đều hoạt động đúng.

Các hướng hoàn thiện có thể là đồng bộ dữ liệu scene, database và JSON; lưu tiến độ màn; kiểm tra độ khó và khả năng hoàn thành từng level; kiểm thử giao diện, âm thanh và hiệu năng trên thiết bị thực.

Phần em đã giải thích là chuỗi xử lý từ thao tác vuốt đến match, trọng lực, Rocket, điểm và kết thúc màn, cùng cách code được chia theo trách nhiệm.”

## 13. Lời thoại demo ngắn khoảng 2 phút

1. “Đây là lượt còn lại và mục tiêu Rocket. Em cần thu đủ mục tiêu để thắng.”
2. “Em vuốt hai ô thường. Block nhận input, GridManager đổi chỗ và GameManager trừ lượt.”
3. “Khi có ba ô cùng loại ngang hoặc dọc, các ô bị xóa và các ô còn lại rơi xuống.”
4. “Nếu có match mới sau đó, game chạy cascade mà không trừ thêm lượt.”
5. “Rocket xuống đúng vạch sẽ được châm ngòi; xuống dưới vạch sẽ phóng và cộng tiến độ.”
6. “Búa xử lý một ô, bom xử lý vùng ba nhân ba. Em cũng có thể thêm lượt hoặc xáo màu.”
7. “Settings cho phép dừng game và chỉnh âm lượng. Tiếp tục sẽ mở lại mô phỏng bàn cờ.”

Không cần cố thắng màn bằng một chuỗi vuốt chưa kiểm thử. Nếu không gặp cascade trong demo, dùng phần sơ đồ và ví dụ trong tài liệu giải thích. Màn 1 hiện chỉ có 5 lượt nên nên luyện thao tác trước buổi trình bày.

## 14. Nếu chỉ có 5 phút

Dùng phần 1 và 2 để giới thiệu; phần 5 để giải thích cấu trúc; phần 3, 7 và 8 để nói luồng chơi; phần 12 để nói kết quả và giới hạn. Bỏ phần thuật toán chi tiết, công cụ authoring và inventory thư viện.

## 15. Những câu không nên đọc nhầm từ tài liệu cũ

- “Màn 1 có 22 lượt, bàn 5×5” là cấu hình fallback trong GameManager; asset đang gán là 5 lượt, bàn 4×5.
- “Chỉ swap tạo match mới mất lượt” không đúng với SwapAndCheckRoutine hiện tại.
- “Phải sang lượt sau và vuốt bên dưới vạch mới phóng” không đúng với EvaluateRocketStates hiện tại. Hàm CanLaunchFromMove còn tồn tại nhưng không được gọi trong luồng đó.
- “PortraitGameHUD vẽ toàn bộ UI” không còn đúng: component này hiện rỗng để tương thích; UI chính ở UIManager và Canvas.
- “JSON là file mà game đọc trực tiếp khi chơi” không đúng với luồng đã kiểm tra: game đọc LevelDatabase và có thể dùng LevelBoard trong scene.
- “Game lưu màn đang chơi” chưa được hỗ trợ trong code GameManager đã đọc.
