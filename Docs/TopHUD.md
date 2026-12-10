# HUD rừng nhiệt đới

HUD mới tự thay `Canvas/TopHUD` khi vào chơi. Menu chính và popup tiếp tục dùng Canvas hiện có. Nút TẠM DỪNG gọi chức năng cài đặt cũ.

## Chỉnh giao diện

Mở **Block Blast → Top HUD → Edit Prefab**, hoặc prefab `Assets/Resources/UI/TropicalHUD/TropicalTopHUD.prefab`.

- `PortraitGameHUD`: tỷ lệ khung, lề, vùng an toàn, chiều cao hàng phụ, màu khi sắp hết lượt.
- Các con trong `Artwork`: chỉnh RectTransform, RawImage, UV Rect, Text, font, màu và cỡ chữ trực tiếp trong Inspector.
- `First/Second/Third Star Score`: điểm cần đạt để sáng từng sao; thanh xanh chạy qua các mốc đó. Đây là hiển thị điểm, không thay đổi điều kiện thắng level.
- `Show Remaining Monkeys`: bật để hiển thị số monkey còn cần thu thập, tắt để hiện `đã thu thập/mục tiêu`.
- `Utility Strip`: số màn, xu, kỷ lục, nút tạm dừng.

Điểm và lượt lấy trực tiếp từ GameManager. Các PNG số mẫu không được dùng làm giá trị gameplay. Ảnh gốc giữ nguyên; UV Rect chỉ lấy phần sạch của các ảnh tách. Không tự ghi đè prefab đã chỉnh khi Unity reload.

HUD co theo chiều rộng và chừa `Screen.safeArea` để tránh tai thỏ. `Artwork` và `Utility Strip` được controller đặt kích thước; hãy chỉnh vị trí các phần tử con, hoặc thông số layout trên component gốc.
