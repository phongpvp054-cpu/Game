# Cách đọc code đã được chú thích

Đã bổ sung chú thích tiếng Việt ngày 14/10/2026 cho **39 file do dự án viết**: 34 file C# (449 hàm/constructor/local function) và 5 tiện ích FMOD Studio.

## Bắt đầu từ đâu?

1. [GameManager.cs](D:/UnityProject/Game/Assets/Scripts/GameManager.cs) — hiểu lượt, điểm, mục tiêu Rocket và kết quả. Đọc Awake, StartNewGame, SetupRound rồi UseMove/OnRocketCollected.
2. [Block.cs](D:/UnityProject/Game/Assets/Scripts/Block.cs) — hiểu một ô nhận thao tác vuốt thế nào. Bắt đầu OnMouseDown/OnMouseUp.
3. [GridManager.cs](D:/UnityProject/Game/Assets/Scripts/GridManager.cs) — lần theo TrySwapBlocks → SwapAndCheckRoutine → FindAllMatches → ProcessMatchesAndCascade.
4. Trong cùng GridManager, đọc ResolveBoardAfterRemoval → CollapseColumn → EvaluateRocketStates → refill để hiểu rơi và Rocket.
5. [UIManager.cs](D:/UnityProject/Game/Assets/Scripts/UIManager.cs) — hiểu dữ liệu từ GameManager thành chữ và nút.
6. [LevelDatabase.cs](D:/UnityProject/Game/Assets/Scripts/LevelDatabase.cs) — hiểu thiết kế màn và queue trái cây từng cột.

Không cần đọc GridManager từ đầu tới cuối một lần. Theo một thao tác cụ thể và mở đúng hàm được gọi tiếp theo.

## Dấu hiệu chú thích mới

- Đầu mỗi C# file có **HƯỚNG DẪN ĐỌC**: trách nhiệm, ai gọi, thứ tự nên đọc và từ vựng.
- Trước mọi hàm có **HỌC CODE — tên hàm**: đầu vào, các bước và ý nghĩa kết quả; có các lưu ý theo source thực tế.
- Bên trong luồng quan trọng có ví dụ và giải thích mảng, HashSet, cursor, yield, null, state và khóa input.
- Các file runtime/editor hiện tại dùng block **HỌC CODE** khi cần giải thích luồng.

Comment là lời giải thích, không phải lệnh máy chạy. Trong C#, // kéo đến hết dòng; /* ... */ là chú thích nhiều dòng. Attribute [SerializeField] và string trong code không phải comment: chúng vẫn có tác dụng thực tế.

## Phân biệt các nhóm

| Nhóm | Vai trò |
|---|---|
| Assets/Scripts | Code Unity hiện tại |
| Assets/Editor | Tool thiết kế trong Unity Editor |
| Docs/Tests | Test hồi quy, không phải component gameplay |
| MonkeyCrush/Scripts | Tool FMOD Studio; không chạy trong Unity player |

Thư viện vendor FMOD/DragonBones, cache Library/obj và file IDE sinh tự động không được chỉnh chú thích hàng loạt. Những điểm game sử dụng thư viện đã được giải thích tại GameAudio và MonkeyRocketAnimation. Scene/prefab/asset/JSON là dữ liệu, không phải code cần chèn comment; JSON cũng không hỗ trợ comment chuẩn.

## Những chỗ source dễ gây hiểu nhầm đã được đánh dấu

- Swap hợp lệ không match vẫn mất lượt; comment UseMove cũ đã được sửa cho đúng caller.
- Rocket dưới vạch phóng ngay; CanLaunchFromMove tồn tại nhưng không được luồng đánh giá hiện tại gọi.
- RocketBooster xóa cột là API khác búa/bom; ClearColumn hiện không thưởng mục tiêu cho Rocket bị Destroy.
- PortraitGameHUD rỗng; UI chính là Canvas/UIManager.
- GameFeelVFX có style/label data nhưng source hiện chưa thấy renderer tiêu thụ labels; không mặc định chỉnh style asset là mọi chữ thay đổi.
- Tool bootstrap có hàm tồn tại nhưng chưa được đăng ký chạy; comment chỉ rõ entry thật.
- FMOD build_audio_pack xóa rồi tạo lại event; đây là tool authoring có tác dụng lên project âm thanh, không nên chạy chỉ vì đang đọc source.

## Kiểm tra thay đổi

- Runtime C# trước và sau: biên dịch thành công bằng Roslyn đi kèm Unity 2022.3.62f2, dùng response file/reference assemblies của project.
- Editor C# trước và sau: biên dịch thành công.
- Roslyn so token và directive của 34 file trước/sau ở cấu hình Editor/Standalone và nhánh không có symbol: giống nhau, không lỗi cú pháp. Token là các thành phần lệnh/giá trị của code; comment bị bỏ qua, nên kiểm tra này xác nhận code thực thi không bị sửa.
- 5 tiện ích FMOD: bỏ các block comment vừa thêm thu được đúng nguyên văn source ban đầu; không thực thi utility FMOD.
- git diff --check không báo lỗi whitespace. Cảnh báo Git LF/CRLF là quy tắc chuyển newline của Git trên Windows, không lỗi C#.
- Cảnh báo compile giữ nguyên: 2 API DragonBones cũ CS0618; RocketBooster.launchSpeed chưa dùng CS0414.
- Không chạy Play Mode/build player hoặc test gameplay mới: phạm vi lần này là comment-only, không thay lệnh hay dữ liệu.

Snapshot, response file và DLL kiểm tra được lưu ngoài project tại thư mục tạm RocketFun-Comments-1Ayj4K; không ghi DLL kiểm tra vào Assets/Library.

Để đọc giải thích dài với ví dụ, mở [GiaiThichCodeGame.md](D:/UnityProject/Game/Docs/GiaiThichCodeGame.md). Để luyện nói, mở [KichBanTrinhBayGame.md](D:/UnityProject/Game/Docs/KichBanTrinhBayGame.md).
