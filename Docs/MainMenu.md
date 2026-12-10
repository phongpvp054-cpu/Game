# Màn hình chính Monkey Crush

Mở game từ SampleScene như trước. `GameManager > Startup > Show Main Menu On Launch` mặc định bật. Menu xuất hiện trước khi GridManager khởi tạo bàn và game giữ trạng thái tạm dừng. Bắt đầu sẽ mở màn đã mở khóa gần nhất; HUD chỉ hiện lại sau khi rời menu.

## Chỉnh giao diện

Mở `Block Blast > Main Menu > Edit Main Menu Prefab` hoặc mở `Assets/Resources/UI/MainMenu/MainMenu.prefab`.

- Chỉnh logo ở root prefab; trong `Safe Area/Portrait Layout`, chỉnh RectTransform và Image của Start Button, Progress Button, Settings Button. Có thể thay sprite trực tiếp.
- `Tropical Background` dùng ảnh nền riêng; logo và nút là các ảnh trong suốt người dùng cung cấp, được import dạng Sprite 2D.
- Progress Panel và Settings Panel là popup có thể chỉnh kích thước, màu, chữ và vị trí riêng.
- MainMenuController giữ các tham chiếu nút/slider và màu nút level.
- Canvas lấy chiều rộng 1080 làm chuẩn, bố cục giãn theo chiều cao thực tế của thiết bị. Nền phủ toàn màn hình và crop giữ tỷ lệ ảnh; logo trang trí treo từ mép trên. Safe area áp dụng cho nút và popup. Không ép màn iPhone dài vào khung 9:16.

Prefab hiện có được giữ nguyên khi Unity compile lại. Menu tạo prefab chỉ bổ sung art còn thiếu, không dựng lại bố cục đã chỉnh. `Render Preview` xuất ảnh vào `Docs/Previews/MainMenu.png`.

## Nút và dữ liệu

- Bắt đầu: vào màn đã mở khóa gần nhất.
- Tiến trình của tôi: số màn đã hoàn thành, điểm cao nhất, xu, danh sách level. Màn đã mở khóa có thể bấm để chơi; màn khóa bị vô hiệu hóa.
- Bánh răng: chỉnh âm nhạc và âm thanh hiệu ứng bằng các thiết lập GameAudio hiện có. Đóng popup vẫn giữ menu ở trạng thái tạm dừng.
- Khi thắng, CampaignProgress lưu từng màn hoàn thành và mở khóa màn kế tiếp trong PlayerPrefs. Không đặt lại điểm cao nhất, xu hay âm lượng hiện có.

Để Play thẳng vào level khi phát triển, tắt `Show Main Menu On Launch` trên GameManager.

## Kiểm tra

Ngày 2026-10-22: Unity biên dịch runtime/editor thành công trong project kiểm tra riêng. Đã render và xem ảnh dọc bằng Unity. Play Mode kiểm tra sprite, pause ban đầu, ẩn/hiện HUD, cài đặt, tiến trình, lưu mở khóa, nút bắt đầu, setup level và bàn chơi hết xử lý. Báo cáo: `Docs/Tests/MainMenuSmokeResults.txt`. Runner tái hiện: `Docs/Tests/MainMenuSmoke.cs` (dành cho project kiểm tra riêng để không ghi dữ liệu thử vào PlayerPrefs của game).
