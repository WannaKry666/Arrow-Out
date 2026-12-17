# Kế hoạch: mũi tên dài, chạy bao quanh

Trạng thái: **xong** (màn 2–5 đã thay bằng bản mới) · Ngày lập: 18/12/2026

Bạn đã chọn: "dài" tính theo cỡ bảng, khoảng 70% số mũi là dài; tạo bao quanh bằng cả hai cách (xếp lớp ngoài → trong, rồi chấm điểm bao quanh); sửa bộ sinh và làm lại các màn.

## 1. Hiện trạng

| Màn | Bảng | Số mũi | Độ dài (ô) | Số mũi ≤ 5 ô |
|---|---|---|---|---|
| 1 | 5×5 | 5 | 3–7 | 3/5 |
| 2 | 6×6 | 7 | 3–9 | 5/7 |
| 3 | 10×9 | 17 | 3–9 | 10/17 |
| 4 | 9×14 | 24 | 3–9 | 15/24 |
| 5 | 12×16 | 36 | 3–9 | 21/36 |

Bộ sinh chọn độ dài ngẫu nhiên đều trong `minLength..maxLength`. Khi phủ kín bảng, nó chia bảng thành các đoạn bò từ ô kẹt nhất ra, không cố ý tạo vòng ôm. Vì thế các mũi tên nằm rời nhau như những mảnh ghép.

## 2. Định nghĩa

- **Mũi dài**: dài ít nhất `max(4, ⌈cạnh ngắn của bảng / 2⌉)` ô. Ví dụ: 6×6 → 4 ô, 10×9 → 5 ô, 9×14 → 5 ô, 12×16 → 6 ô. Ngưỡng này được tính tự động và hiện trong form, không cần nhập.
- **Mũi bị bao**: mũi B bị mũi A bao nếu có một ô của B mà nhìn theo 3 trong 4 hướng (trong phạm vi nửa bảng) đều gặp A. Nói cách khác, B nằm trong lòng một chữ U, C hoặc vòng xoắn của A.
- Mũi ngoài luôn phải gỡ trước, vì đường thoát của các mũi bên trong đi qua nó. Nhờ vậy chuỗi chặn tự có chiều sâu.

## 3. Thay đổi bộ sinh (`LevelGenerator`, `GeneratorSettings`)

1. **Thông số mới** trong form *Tạo tự động*:
   - `longShare`: tỉ lệ mũi dài, mặc định 70%.
   - `wrap`: tỉ lệ mũi bị bao, mặc định 30%.
   - `maxLength` mặc định tăng theo bảng, khoảng gấp đôi ngưỡng dài, tối đa 20.
   - Form báo lỗi khi `maxLength` nhỏ hơn ngưỡng dài.
2. **Xếp lớp ngoài → trong** (khi phủ kín bảng): trước khi chia phần còn lại, đặt vài mũi "khung". Mỗi mũi khung chạy theo 3 hoặc 3,5 cạnh của một hình chữ nhật ngẫu nhiên còn trống, thành hình U, C hoặc xoắn, đầu chĩa ra ngoài. Hình chữ nhật đi từ lớn tới nhỏ nên có thể lồng nhau.
3. **Chia phần còn lại** như hiện nay, nhưng độ dài nghiêng về mũi dài để đạt `longShare`.
4. **Chấm điểm**: hàm `Score` thêm hai khoản. Khoản thứ nhất phạt khi tỉ lệ mũi dài thấp hơn `longShare`. Khoản thứ hai phạt khi tỉ lệ mũi bị bao thấp hơn `wrap`. Bước tinh chỉnh hiện có (đảo, dời ô cuối, gộp, tách) sẽ vừa làm màn gỡ được vừa giữ các tỉ lệ này.
5. Phần kiểm tra số mũi, chuỗi chặn, số mũi đi được ngay và kiểm tra gỡ được hết giữ nguyên. Màn tạo ra vẫn phải qua `LevelValidator`.

## 4. Cửa sổ thiết kế màn

Bảng *Kiểm tra* thêm hai dòng: "Mũi dài: x/y (z%)" và "Mũi bị bao: x/y". Bảng so sánh các file màn thêm hai cột tương ứng để giữ đều tay giữa các màn.

## 5. Làm lại các màn

- **Màn 1** (hướng dẫn, 5×5) **giữ nguyên**: 4/5 mũi đã đạt ngưỡng dài, và màn đầu nên dễ hiểu.
- **Màn 2–5** sinh lại theo quy tắc mới.
  - Giữ: kích thước bảng, tên, thời gian, tim, vàng, gợi ý, chuỗi chặn và số mũi đi được ngay (độ khó) gần như cũ.
  - Số mũi sẽ ít đi vì mũi dài hơn. Ước tính: màn 2 khoảng 6, màn 3 khoảng 13, màn 4 khoảng 17, màn 5 khoảng 23.
- Mỗi màn tạo vài phương án và chụp ảnh. **Bạn duyệt ảnh xong mình mới ghi đè file màn.**

## 6. Kiểm tra

- Thêm test trong `LevelGeneratorTests`:
  - nhận đúng hình chữ U bao một mũi;
  - màn sinh ra đạt `longShare` và `wrap`;
  - màn sinh ra vẫn gỡ được hết.
- Chỉ chạy `LevelGeneratorTests` và `LevelFilesTests` bằng Unity CLI, không chạy cả bộ test.

## 7. Không làm lần này

- Không đổi luật chơi, không đổi cách vẽ mũi tên.
- Không thêm quy tắc mới vào `LevelValidator`: màn cũ không đạt tỉ lệ dài vẫn hợp lệ, chỉ hiện số đo trong editor.
