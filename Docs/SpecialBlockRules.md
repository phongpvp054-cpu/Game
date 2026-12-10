# Luật trái cây đặc biệt

## Tạo và kích hoạt

| Loại | Cách tạo | Kích hoạt |
| --- | --- | --- |
| Sọc ngang | Bộ 4 cùng màu, thao tác đổi chỗ ngang | Ghép cùng màu: xóa toàn hàng |
| Sọc dọc | Bộ 4 cùng màu, thao tác đổi chỗ dọc | Ghép cùng màu: xóa toàn cột |
| Bọc | Hai bộ ít nhất 3 viên cùng màu giao nhau thành L/T | Nổ 3×3 quanh viên bọc |
| Bom màu | Bộ thẳng ít nhất 5 viên | Đổi với trái thường: xóa màu của trái đó |

Hướng sọc theo thao tác đổi chỗ, kể cả khi bộ 4 nằm theo hướng khác. Viên mới ưu tiên đặt ở ô đích nếu ô này thuộc bộ ghép, sau đó đến ô nguồn. Bộ ghép từ cascade không có thao tác mới: sọc theo hướng bộ ghép. Các nhóm ghép độc lập có thể tạo nhiều viên đặc biệt trong cùng đợt.

Bom màu không được xem là màu gốc của sprite để ghép bộ ba. Đổi sọc hoặc bọc với trái thường chỉ nổ khi tạo ra bộ ghép hợp lệ.

## Combo

Hai viên đặc biệt cạnh nhau đổi chỗ được combo ngay, không cần bộ ba. Mỗi combo tiêu thụ hai viên tham gia một lần.

| Combo | Phạm vi |
| --- | --- |
| Sọc + Sọc | Hàng và cột qua ô đích thao tác |
| Sọc + Bọc | 3 hàng và 3 cột qua ô đích, với mọi hướng sọc |
| Sọc + Bom màu | Các trái còn lại cùng màu với sọc được chuyển thành cùng loại sọc; không kích hoạt trong lượt chuyển đổi |
| Bọc + Bọc | Vùng 5×5 quanh ô đích |
| Bọc + Bom màu | Xóa màu của bọc; đợi rơi và refill hoàn tất; chọn ngẫu nhiên một màu khác đang hiện diện để xóa tiếp; sau đó mới xử lý cascade |
| Bom màu + Bom màu | Tất cả trái cây có thể bị nổ trên bàn |

Nếu sau refill không có màu khác thì bỏ qua đợt màu thứ hai. Phạm vi ngoài bàn được cắt tại mép bàn. Các viên đặc biệt khác bị trúng có thể kích hoạt liên hoàn.

## Monkey và hiển thị

Nổ đặc biệt không xóa, kích hoạt hay tính thu thập monkey trực tiếp. Gravity và luật monkey qua vạch vẫn theo cơ chế bàn hiện có. Hiệu ứng nổ không trực tiếp đánh obstacle; block bị obstacle khóa được bỏ qua. Match thường và cascade vẫn dùng luật obstacle hiện có.

VFX đánh dấu các ô thực tế bị xóa. Thông số hiển thị block nằm ở `GridManager > Special Block Visuals`; thông số tia và vùng nổ nằm ở `Block Blast > Select Special Block VFX Settings`. Mã đặc biệt trong layout khởi đầu và lớp refill được giữ nguyên loại và màu khi sinh.

## Kiểm tra

`Docs/Tests/SpecialBlockRulesTests.cs` kiểm tra hướng sọc theo thao tác, L/T, bộ thẳng 5, nhóm độc lập, phạm vi combo và mép bàn, nổ liên hoàn, monkey, bom đổi trái thường, chuyển đổi sọc cho lượt sau, hai đợt màu qua refill và special trong lớp refill. Bộ kiểm tra dùng PlayMode test assembly tham chiếu assembly game; đặt ngoài Assets để không đưa NUnit vào bản game.

Kết quả ngày 2026-10-21: **30/30 PlayMode tests đạt**, gồm cả thao tác đổi chỗ thực tế, trừ đúng một lượt và giải phóng input sau combo. Báo cáo: `Docs/Tests/SpecialBlockRulesResults.xml`.
