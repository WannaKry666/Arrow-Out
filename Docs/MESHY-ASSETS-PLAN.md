# Kế hoạch: thay hình bằng Meshy, test, rà UI, commit và push

Trạng thái: **đã làm xong** (18/12/2026). Thay 12 file; giữ hình cũ cho `icon_clock` (bản Meshy không đọc được kim khi tô màu), `icon_trophy` và `icon_bulb` (lệnh tạo ảnh bị chế độ quyền chặn). Tốn 78 credit. Chi tiết ở mục 28 của `AI-LOG.md` · Ngày lập: 18/12/2026

## Mục tiêu

1. Thay các icon và nền màn chơi do AI vẽ bằng Pillow bằng hình tạo từ Meshy, có khối 3D bóng hợp với robot và nút Chơi ở menu.
2. Game chạy không lỗi, toàn bộ test đạt.
3. Giao diện cân đối, đẹp mắt ở các tỉ lệ màn hình điện thoại.
4. Toàn bộ công việc nằm trên **một nhánh duy nhất** (`main`) và đã được push lên GitHub.

AI tự quyết và tự sửa ở mọi bước, không gửi ảnh cho bạn chọn, không hỏi lại. Gặp chỗ không tự giải quyết được thì giữ bản cũ, ghi lại, rồi làm tiếp.

## Phạm vi hình

**Thay 15 hình (đều đang dùng trong prefab hoặc scene):**

| Nhóm | File | Cách tô màu hiện tại |
|---|---|---|
| Nút | `icon_back`, `icon_gear`, `icon_pause`, `icon_shop`, `icon_close`, `icon_music`, `icon_sound` | Unity tô trắng hoặc màu mực tùy nút |
| Trạng thái | `icon_clock`, `heart`, `icon_heart_broken`, `icon_trophy` | Code tô theo trạng thái (đồng hồ đỏ khi sắp hết giờ, tim đỏ hoặc xám, bảng thắng xanh lá) |
| Booster | `icon_bulb`, `icon_snow` | Tô vàng hoặc màu mực tùy chỗ |
| Vàng | `icon_coin` | Không tô, giữ màu gốc |
| Nền | `background.png` (1080×1920, nền sau bảng chơi) | Không tô |

**Giữ nguyên:** `card`, `circle`, `shadow_soft` (khung kéo giãn), `arrow_head`, `icon_check`, `icon_lock` (không dùng), `logo_arrow`, mũi tên trên bảng (vẽ bằng code), robot, hũ, nút Chơi và nền menu (không do Pillow vẽ), âm thanh.

## Cách làm hình

**Ý chính:** code đang tô màu icon lúc chạy để báo trạng thái. Nếu icon mới có màu sẵn, việc tô màu sẽ hỏng. Vì vậy:

- **14 icon** (trừ đồng xu) được tạo thành **khối 3D màu trắng, đổ bóng xám nhẹ**. Sau đó Pillow chuyển ảnh về thang xám và kéo vùng sáng nhất lên trắng hẳn. Unity nhân màu tô với ảnh xám, nên icon vẫn đổi màu đúng như cũ mà vẫn giữ khối 3D. Không phải sửa code tô màu.
- **`icon_coin`:** tạo đồng xu vàng 3D có màu thật, vì chỗ nào dùng đồng xu cũng không tô.
- **`background.png`:** tạo nền phòng đồ chơi màu xanh pastel nhạt, tương phản thấp, ít chi tiết, để bảng mũi tên vẫn nổi. Tỉ lệ 9:16, không xóa nền.

**Thông số Meshy:** `meshy_text_to_image`, model `nano-banana-2` (6 credit/ảnh), tỉ lệ 1:1, `remove_background` bật cho icon. Mọi prompt dùng chung một câu mô tả phong cách để đồng bộ: khối nhựa 3D bo tròn, bóng mềm, hình khối đơn giản dễ đọc ở cỡ nhỏ, không chữ, nhìn thẳng chính diện.

**Tự duyệt ảnh:** xem từng ảnh ở cỡ thật (64-100 px). Ảnh bị loại nếu không nhận ra ngay là gì, có chữ, nền không sạch, hình bị cắt, hoặc lệch phong cách với bộ còn lại. Mỗi ảnh tạo lại **tối đa 1 lần**. Lần hai vẫn không đạt thì giữ hình cũ.

**Đưa vào dự án:** cắt sát hình, chừa lề như icon cũ, thu về 160×160 (nền 1080×1920). **Ghi đè đúng file cũ**, giữ `.meta` để không mất GUID, nên prefab tự nhận hình mới.

**Chi phí:** 15 × 6 = 90 credit, tạo lại tối đa thêm 90. Tổng tối đa 180 trên số dư 398.

## Các bước

| # | Bước | Xong khi |
|---|---|---|
| 1 | Tạo 15 ảnh bằng Meshy, tự duyệt, tạo lại ảnh hỏng | Mỗi file có ảnh đạt, hoặc được ghi là giữ hình cũ |
| 2 | Xử lý ảnh bằng Pillow, ghi đè file trong `Art/UI`, Unity import lại | Console không lỗi, prefab hiện hình mới |
| 3 | Chạy **toàn bộ** test EditMode và PlayMode | Đạt hết. Test nào hỏng thì tự sửa (code game hoặc test, tùy lỗi nằm ở đâu) rồi chạy lại |
| 4 | Rà thẩm mỹ và bố cục: chụp menu, màn 1, màn 5, bảng thắng, bảng thua, tạm dừng, shop, Cài đặt ở 9:16, 9:20 và 3:4 | Không có chữ hay nút chồng nhau, tràn mép hay sát mép; khoảng cách đều hai bên; icon rõ ở cỡ nhỏ và cùng phong cách; màu tương phản đủ đọc. Thấy lỗi thì tự sửa prefab, chụp lại, chạy lại test liên quan |
| 5 | Ghi nhật ký: thêm mục vào `AI-LOG.md`, thêm dòng vào bảng tóm tắt, sửa phần "Nguồn tài nguyên" của README (icon và nền màn chơi tạo bằng Meshy, model nano-banana-2) | |
| 6 | Commit và push lên một nhánh duy nhất (xem dưới) | `git status` sạch; GitHub có `main` chứa đủ công việc; không còn nhánh nào khác |

## Commit và push (bước 6)

- Nhánh duy nhất là **`main`**. `main` hiện chỉ có commit đầu tiên, còn `ui-prefab` có thêm 2 commit nối thẳng phía sau. Vì vậy chỉ cần đưa `main` tiến tới đầu `ui-prefab`, không có xung đột và không ghi đè lịch sử.
- Commit **toàn bộ** thay đổi đang có, kể cả phần các phiên khác đã làm (vàng, shop, menu mới, tool thiết kế màn, hình robot). Chia làm vài commit theo nội dung để dễ đọc lịch sử, ví dụ: phần game trước hôm nay, hình Meshy, README và nhật ký.
- Không commit các thư mục rác làm việc của AI: thêm `/Screenshots/` và `/AgentScripts/` vào `.gitignore`. `Builds/` đã bị bỏ qua sẵn.
- Trước khi commit, kiểm tra không có file bí mật (khóa API, `.env`) và không có file lớn bất thường (trên 50 MB).
- Push `main` lên `origin` (push thường, không force), rồi xóa nhánh `ui-prefab` ở máy (đã nằm trọn trong `main`). Trên GitHub hiện không có nhánh `ui-prefab`.
- Trạng thái công khai của repo trên GitHub phải chỉnh trong trang cài đặt GitHub; AI không đổi được. Đây là việc bạn làm sáng mai.

## Rủi ro

- Icon 3D có thể rối ở cỡ nhỏ: prompt nhấn mạnh hình đơn giản, và khâu tự duyệt loại ảnh rối.
- Mười mấy ảnh tạo riêng có thể lệch phong cách: dùng chung câu phong cách, tạo lại ảnh lệch.
- Nền mới có thể làm bảng mũi tên khó nhìn: nếu đặt cạnh màn 5 thấy rối thì giữ nền cũ.
- Phiên khác chạy lại trong lúc này có thể ghi đè file. Hiện tất cả đang nghỉ.
- Hạn nộp 17:00. Mỗi hình thay độc lập, nên dừng giữa chừng thì game vẫn chạy.

## Sáng mai bạn cần làm

1. Đọc lại README (câu 1, câu 4, nguồn hình robot và menu) và cột "Bạn phải sửa gì" trong bảng nhật ký.
2. Kiểm tra repo GitHub đang để công khai.
3. Build WebGL hoặc APK, rồi nộp (mục 1 và 2 trong danh sách còn thiếu).
