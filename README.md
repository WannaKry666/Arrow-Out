# Arrow Out

Game giải đố "chạm để thoát", dựng lại cơ chế chính của **Maze Out! – Tap Puzzle**. Bảng kín các mũi tên gấp khúc, nhấn một mũi tên thì nó trườn ra theo hướng đầu nếu đường trống. Gỡ hết mũi tên trước khi hết giờ là thắng. Nhấn mũi tên bị chặn thì mất 1 trong 3 tim, hết tim hoặc hết giờ là thua.

- **Chơi:** _(link web hoặc APK, điền sau khi build)_
- **Engine:** Unity 6 (6000.3.16f1), C#
- **Công cụ AI:** Claude Code (code, màn chơi, tài liệu), Meshy (tạo icon và nền màn chơi)
- **Nhật ký dùng AI:** [Docs/AI-LOG.md](Docs/AI-LOG.md), bảng tóm tắt ở đầu file

> Ghi chú cho người làm bài (xóa trước khi nộp): AI soạn nháp. Câu 1 và câu 4 là ý kiến riêng của bạn, hãy viết lại bằng lời của mình.

## 1. Bạn chọn game nào, và vì sao?

Maze Out!. Luật chỉ có một câu ("đường trống thì mũi tên ra được"), nên phần lớn 72 giờ được dành cho cảm giác chơi và độ khó, thay vì cho vật lý hay hoạt ảnh phức tạp. Luật này cũng kiểm bằng máy được: mô phỏng gỡ lần lượt là biết màn có giải được không và cần bao nhiêu lượt. Nhờ đó làm được công cụ kiểm tra và tự sinh màn, là phần điểm cộng của đề.

## 2. Bạn làm được gì, chưa làm được gì?

**Làm được**

- Cơ chế chính: nhấn để mũi tên trườn ra, bị chặn thì nhích tới rồi lùi về. Có 3 tim, đồng hồ, thắng, thua, chơi lại, tạm dừng.
- 5 màn khó dần, mở khóa lần lượt, lưu tiến độ. Màn 1 có bàn tay chỉ dẫn.
- Dữ liệu màn tách khỏi code: mỗi màn là một file JSON trong `Assets/_Game/Resources/Levels/`. Thả thêm `level_06.json` là có màn 6, không sửa code; đã thử và kiểm bằng mã băm file `.cs`.
- Booster Gợi ý và Dừng giờ (10 giây), vàng thưởng ở lần thắng đầu, shop mua booster.
- **Điểm cộng:** menu **Arrow Out > Thiết kế màn** trong Unity. Cửa sổ này kiểm tra màn có giải được không, đếm chuỗi chặn dài nhất và số mũi tên đi được ngay, cho sửa tay, có bộ tự sinh màn theo thông số và nút Chơi thử.
- Test tự động: test EditMode cho luật, dữ liệu và bộ sinh; test PlayMode tự chơi thắng lần lượt 5 màn.

**Chưa làm được**

- Chưa có người thật chơi thử đủ nhiều, nên thời gian và độ khó mới là số ước lượng.
- Chưa thử trên điện thoại thật (cảm giác nhấn, tai thỏ).
- Một phần hình vẫn vẽ bằng script (đồng hồ, cúp, bóng đèn, khung nút); chưa có hoạt ảnh nhân vật.
- Giá shop so với vàng thưởng chưa được cân bằng qua chơi thử.

## 3. Màn 5 khó hơn màn 1 ở chỗ nào? Bạn tăng độ khó bằng cách nào?

| Màn | Bảng | Mũi tên | Đi được ngay | Chuỗi chặn dài nhất | Giờ | Giây / mũi tên |
|---|---|---|---|---|---|---|
| 1 Khởi động | 5×5 | 5 | 2 | 3 | 45s | 9,0 |
| 2 Khúc cua | 6×6 | 6 | 2 | 4 | 55s | 9,2 |
| 3 Đan xen | 10×9 | 12 | 3 | 7 | 120s | 10,0 |
| 4 Nối đuôi | 9×14 | 16 | 3 | 10 | 150s | 9,4 |
| 5 Tổng lực | 12×16 | 23 | 4 | 13 | 180s | 7,8 |

"Chuỗi chặn" là số lượt gỡ nối tiếp tối thiểu để mở được mũi tên bị chặn sâu nhất. Màn 1 chỉ cần nhìn 3 bước. Ở màn 5, lúc đầu chỉ 4/23 mũi tên đi được (17%), và phải gỡ 13 lượt nối nhau. Người chơi phải lần ngược "cái này chặn cái kia" thay vì nhấn thử, vì nhấn sai mất tim.

Có bốn cách tăng độ khó:

1. Bảng lớn hơn và nhiều mũi tên hơn.
2. Chuỗi chặn dài hơn.
3. Tỉ lệ mũi tên đi được ngay thấp hơn.
4. Ít giây cho mỗi mũi tên hơn ở màn cuối.

Mũi tên luôn phủ kín bảng, không có ô trống làm lộ đường. Các số trên do bộ sinh màn nhắm tới và bộ kiểm tra màn đo lại.

## 4. Nếu có thêm 1 tuần, bạn làm gì trước tiên?

Cho 5-10 người chơi thử bản web hoặc điện thoại, ghi lại màn nào họ thua, mất bao nhiêu giây và nhấn sai ở đâu. Từ đó chỉnh giờ và chuỗi chặn từng màn, rồi dùng bộ sinh màn làm thêm 15-20 màn theo đường độ khó đã kiểm chứng.

## Nguồn tài nguyên

- Font **Baloo 2** (SemiBold, ExtraBold), giấy phép SIL Open Font License, từ Google Fonts.
- Nhạc nền và âm `click`, `blocked`, `win`, `lose`: lấy từ dự án cá nhân trước đó (Nut Away). _(ghi rõ nguồn gốc gốc nếu các file này lấy từ nơi khác)_
- Âm `escape`, `hint`, `tick`, `freeze`, `buy`: tổng hợp bằng script Python.
- **Tạo bằng Meshy** (meshy.ai, text-to-image, model `nano-banana-2`): AI viết prompt, tự chọn ảnh, rồi xử lý bằng Pillow (cắt, chuyển thang xám để Unity tô màu, thu về 160×160). Gồm các icon `icon_back`, `icon_gear`, `icon_pause`, `icon_shop`, `icon_close`, `icon_music`, `icon_sound`, `heart`, `icon_heart_broken`, `icon_snow`, `icon_coin` nền màn chơi `background.png` và bàn tay hướng dẫn `guide_hand.png` (găng tay trắng, giữ màu thật, pivot ở đầu ngón trỏ). Prompt và cách chọn ghi trong [Docs/AI-LOG.md](Docs/AI-LOG.md).
- **Vẽ bằng script Python (Pillow):** `icon_clock` (bản Meshy không đọc được kim khi tô màu), `icon_trophy`, `icon_bulb` (chưa tạo lại bằng Meshy), khung nút `card`, `circle`, `shadow_soft`, `logo_arrow`.
- Robot, hũ mũi tên, nút Chơi, nút Cài đặt và nền menu: _(ghi nguồn: công cụ hoặc trang đã dùng)_
- Không lấy code hay tài nguyên của game gốc.

## Cấu trúc

- `Assets/_Game/Scripts/Core`: luật chơi, bộ kiểm tra và bộ sinh màn, không phụ thuộc Unity scene
- `Assets/_Game/Scripts/Game`: hiển thị, HUD, menu, shop
- `Assets/_Game/Resources/Levels`: file màn JSON
- `Assets/_Game/Editor`: cửa sổ Thiết kế màn
- `Docs/`: kế hoạch và nhật ký AI
