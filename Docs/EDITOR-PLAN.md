# Kế hoạch: tool thiết kế màn (Level Editor)

Trạng thái: **đã duyệt; xong bước 1-6** · Ngày lập: 17/12/2026 · Hạn nộp bài: 17:00 ngày 18/12/2026

Bạn đã chọn (17/12/2026): cửa sổ ngay trong Unity; tự tạo màn bằng form thông số (không gọi AI lúc chạy); làm bản đầy đủ.

## 1. Mục tiêu

Xong khi đạt đủ các điều sau:

- Mở menu **Arrow Out > Thiết kế màn**, mở một file màn có sẵn, sửa bằng chuột, lưu lại; game nạp được file đó mà không sửa code.
- Điền thông số (bảng, số mũi tên, chuỗi chặn...), bấm **Tạo**, nhận vài phương án màn giải được, chọn một cái rồi sửa tay tiếp.
- Mọi thay đổi đều được kiểm tra ngay bằng `LevelValidator` có sẵn: lỗi hiện đỏ trên ô, số đo độ khó cập nhật liền.
- Màn tạo ra luôn qua được test quét file màn (`LevelFilesTests`).

Mục này thay cho dòng "Không làm: trình tạo màn có giao diện" trong [PLAN.md](PLAN.md).

## 2. Bố cục cửa sổ

```
┌──────────────┬──────────────────────────────┬─────────────────────┐
│ File màn     │  Thanh công cụ:               │ Kiểm tra            │
│  level_01 ✓  │  Vẽ · Chọn · Xóa · Kéo dài    │  ✓ Hợp lệ           │
│  level_02 ✓  │  Đảo hướng · Undo · Redo      │  12 mũi tên         │
│  ...         │                               │  Chuỗi chặn: 6      │
│ [Mới][Lưu]   │      Lưới bảng chơi           │  Đi được ngay: 4    │
│ [Lưu thành…] │   (vẽ giống trong game,       │  7.5 giây/mũi tên   │
│              │    số thứ tự gỡ trên mỗi      │                     │
│ Thông số màn │    mũi tên)                   │ Tạo tự động         │
│  Tên, rộng,  │                               │  (form, mục 4)      │
│  cao, giờ,   │  Thanh trượt "Thứ tự gỡ"      │                     │
│  tim, gợi ý… │  ◀ bước 3/12 ▶                │ [Chơi thử]          │
└──────────────┴──────────────────────────────┴─────────────────────┘
```

## 3. Sửa thủ công

| Công cụ | Cách dùng |
|---|---|
| Vẽ | Nhấn ở ô đuôi, kéo qua các ô kề nhau, thả ra là thành mũi tên. Bước cuối là hướng đầu. Kéo lùi lại ô trước thì bỏ bước đó. Không cho đi qua ô đã có mũi tên. |
| Chọn | Nhấn vào mũi tên để xem và sửa id, màu, `path` dạng chữ. Phím mũi tên dời cả mũi tên một ô; kéo thân mũi tên cũng dời được. |
| Xóa | Nhấn vào mũi tên, hoặc phím Delete khi đang chọn. |
| Kéo dài / thu ngắn | Kéo ô đầu hoặc ô đuôi của mũi tên đang chọn. |
| Đảo hướng | Đổi đầu thành đuôi (đảo `path`). |
| Màu | Tự gán màu khác các mũi tên kề bên; đổi được trong ô Chọn. Danh sách màu lấy từ `GameConfig`. |
| Undo / Redo | Ctrl+Z, Ctrl+Y, dùng hệ Undo của Unity. |

**Thông số màn:** tên, rộng, cao, `timeLimit`, `hints`, `freezes`, `hearts`, `tip`, `guide`. Thu nhỏ bảng mà làm mũi tên lọt ra ngoài thì hỏi trước khi cắt. Có nút "Gợi ý giờ" tính `timeLimit` từ số giây mỗi mũi tên của các màn hiện có.

**Hiển thị phụ** (bật tắt được):

- Ô lỗi tô đỏ, kèm câu lỗi của `LevelValidator`.
- Mũi tên đi được ngay có viền đen trắng (viền xanh không thấy trên mũi tên màu xanh lá); mũi tên bị chặn có đường đỏ mảnh chỉ tới cái chặn nó.
- Số trên mỗi mũi tên là lượt sớm nhất có thể gỡ nó; số lớn nhất chính là chuỗi chặn.
- Thanh trượt "Thứ tự gỡ" cho xem bảng sau từng lần gỡ, dùng `Board` thật nên giống hệt lúc chơi.
- Bảng so sánh mọi file màn: số mũi tên, chuỗi chặn, đi được ngay, giây mỗi mũi tên. Dùng để giữ độ khó tăng dần.

**Lưu:**

- Ghi JSON đúng kiểu các file hiện có (mỗi mũi tên một dòng), để dễ đọc và dễ so sánh thay đổi.
- "Lưu thành…" gợi ý tên kế tiếp, ví dụ `level_06.json`.
- Màn có lỗi thì **không cho lưu vào thư mục Levels**, vì game nạp cả thư mục và test sẽ đỏ. Vẫn lưu nháp được ra `Assets/_Game/Editor/LevelDrafts/` (ngoài Resources nên game không nạp).
- Đóng cửa sổ khi chưa lưu thì hỏi.

## 4. Tự tạo màn theo form thông số

| Thông số | Mặc định | Ghi chú |
|---|---|---|
| Rộng × cao | 8 × 10 | |
| Số mũi tên | 12 | |
| Chuỗi chặn mục tiêu | 6 | |
| Đi được ngay mục tiêu | 4 | |
| Độ dài mũi tên | 3 – 7 ô | |
| Số khúc gấp tối thiểu | 1 | Theo quy ước hiện tại: không có mũi tên thẳng |
| Độ kín bảng | 70% | Tỉ lệ ô có mũi tên |
| Seed | ngẫu nhiên | Cùng seed và thông số thì ra cùng kết quả |
| Số phương án | 4 | |
| Số bước thử mỗi phương án | 6000 | Cùng seed và số bước thì ra cùng kết quả |
| Giới hạn thời gian chạy | 10 giây | Có nút Hủy. Chạm giới hạn này thì kết quả không còn lặp lại được |

- **Bạn chỉnh được mọi ô trong form** (chốt 17/12/2026). Cột "Mặc định" chỉ là giá trị lúc mở tool lần đầu. Sau đó form nhớ lần nhập gần nhất (lưu bằng `EditorPrefs`), và nút "Về mặc định" đưa form về như bảng trên.
- Ô nào nhập sai (ví dụ số mũi tên quá nhiều so với số ô, hoặc độ dài nhỏ nhất lớn hơn lớn nhất) thì tô đỏ, kèm lý do, và nút Tạo bị khóa.
- **Mẫu nhanh:** "Giống màn 1" … "Giống màn 5" điền form theo số đo của file màn đó. Sau khi điền vẫn sửa tiếp được.
- **Mẫu của bạn:** lưu bộ thông số đang có thành mẫu có tên, dùng lại sau, xóa được.
- **Khóa mũi tên:** mũi tên vẽ tay có thể đánh dấu khóa; bộ sinh giữ nguyên chúng và xếp thêm xung quanh. Đây là chỗ nối giữa sửa tay và tự tạo.
- **Kết quả:** hiện các phương án dạng hình nhỏ kèm số đo và độ lệch so với mục tiêu. Nhấn một cái là nạp vào lưới để sửa tiếp (Undo quay lại được bản trước).

**Cách sinh** (chuyển cách làm của script Python đã dùng soạn màn 2-5 sang C#):

1. Bắt đầu từ các mũi tên khóa (hoặc bảng trống).
2. Lặp: thử thêm một mũi tên ngẫu nhiên (đi ngẫu nhiên có khúc gấp, độ dài trong khoảng cho phép) hoặc bỏ bớt một cái chưa khóa.
3. Chỉ giữ bố cục mà `LevelValidator` báo hợp lệ (gỡ được hết).
4. Chấm điểm theo độ lệch với mục tiêu: số mũi tên, chuỗi chặn, đi được ngay, độ kín, độ đa dạng hình dạng. Giữ các bố cục tốt nhất.
5. Dừng khi đủ điểm hoặc hết giờ. Trả về N phương án tốt nhất, khác nhau đủ nhiều.

Bộ sinh là C# thuần trong `Core/`, không phụ thuộc Unity, nên test được và chạy được ngoài cửa sổ.

## 5. Chơi thử

Nút **Chơi thử** lưu màn ra file tạm, vào Play Mode và mở thẳng màn đó. Cần sửa nhỏ `GameController`: trong Editor, nếu có khóa `EditorPrefs` chỉ tới file tạm thì nạp file đó thay cho menu chọn màn. Đoạn này bọc trong `#if UNITY_EDITOR` nên bản build không đổi.

## 6. File sẽ thêm hoặc sửa

| File | Việc |
|---|---|
| `Scripts/Core/LevelEditing.cs` (mới) | Thao tác trên `LevelData`: thêm, xóa, dời, kéo dài, đảo hướng, đặt id mới, chọn màu. |
| `Scripts/Core/LevelGenerator.cs`, `GeneratorSettings.cs` (mới) | Bộ sinh ở mục 4. |
| `Scripts/Core/SolveOrder.cs` (mới) | Lượt sớm nhất gỡ được của từng mũi tên, dùng cho số trên mũi tên và thanh trượt. |
| `Scripts/Data/LevelWriter.cs` (mới) | Ghi JSON đúng kiểu file hiện có. |
| `Editor/LevelEditorWindow.cs`, `LevelEditorWindow.Tools.cs` (mới) | Cửa sổ, ba cột, file, thông số, lưu; phần Tools: công cụ, chuột, phím tắt, ô sửa mũi tên đang chọn. |
| `Editor/GridCanvas.cs` (mới) | Vẽ lưới và mũi tên, xử lý chuột cho từng công cụ. |
| `Editor/LevelEditorWindow.Generator.cs` (mới) | Form, mẫu, chạy bộ sinh có thanh tiến độ và nút Hủy, hiện phương án. |
| `Editor/LevelEditorWindow.Analysis.cs` (mới) | Lớp phủ, thanh thứ tự gỡ, bảng so sánh, nút Chơi thử. |
| `Editor/LevelFiles.cs` (mới) | Đọc, ghi file màn và nháp, tên file kế tiếp, giây mỗi mũi tên trung bình. (Bỏ `LevelEditorState`: màn đang sửa nằm luôn trong cửa sổ, Undo vẫn chạy.) |
| `Scripts/Game/GameController.cs` (sửa nhỏ) | Mở thẳng màn khi chơi thử từ Editor. |
| `Tests/EditMode/` (mới) | `LevelEditingTests`, `LevelWriterTests`, `LevelGeneratorTests`, `SolveOrderTests`. |

## 7. Các bước làm

Sắp theo thứ tự để sau mỗi bước tool đã dùng được, lỡ không kịp hạn thì dừng ở bước nào cũng có thứ để nộp.

| Bước | Kết quả | Kiểm tra |
|---|---|---|
| 1. Lõi sửa và ghi (**xong**) | `LevelEditing`, `LevelWriter`, `SolveOrder`; `LevelValidator` dùng `SolveOrder` và trả nó trong báo cáo, cả khi màn kẹt vòng | Test: mỗi thao tác đúng; đọc rồi ghi lại 5 file màn ra đúng nội dung cũ |
| 2. Cửa sổ xem và lưu (**xong**) | Mở file, vẽ lưới, sửa thông số, kiểm tra trực tiếp, lưu | Mở và lưu lại cả 5 màn, nội dung file không đổi (so mã băm, vì file màn đang có thay đổi chưa commit nên `git diff` không dùng được) |
| 3. Sửa thủ công (**xong, chờ bạn thử**) | Đủ công cụ ở mục 3, Undo/Redo. Thêm: kéo thân mũi tên để dời | **Mốc dừng:** bạn tự vẽ thử một màn nhỏ |
| 4. Bộ sinh (**xong**) | `LevelGenerator` và test. Mẫu giống màn 1-5 đều ra đúng số mũi tên, chuỗi chặn, số đi được ngay, mỗi lần chạy dưới 0,6 giây | Test: cùng seed ra cùng kết quả; 100 lần sinh đều hợp lệ; mẫu "giống màn 1-5" ra số đo lệch không quá 1 |
| 5. Form tự tạo (**xong**) | Form (tab "Tạo tự động" ở cột phải), mẫu nhanh, mẫu riêng, khóa mũi tên (phím L), phương án, Hủy | Tạo một màn 8×10 từ form, nạp vào lưới, sửa tay, lưu |
| 6. Hiển thị phụ và chơi thử (**xong**) | Đường chặn, thanh thứ tự gỡ, bảng so sánh, nút Chơi thử | Chơi thử thắng được màn vừa tạo |
| 7. Nghiệm thu và ghi chép | Dùng tool tạo `level_06.json`, chơi được, rồi gỡ ra; cập nhật PLAN, AI-LOG, ghi vào README là điểm cộng | Toàn bộ test đạt |

Ước lượng: bước 1-3 khoảng nửa ngày, bước 4-5 khoảng nửa ngày, bước 6-7 phần còn lại. Bản đầy đủ có thể sát hạn 17:00 ngày 18/12; nếu trễ thì bỏ bớt ở bước 6 trước (bảng so sánh, đường chặn).

## 8. Cần bạn chốt

1. ~~Lưu màn có lỗi~~ Đã chốt: chặn lưu vào thư mục Levels, chỉ cho lưu nháp.
2. ~~Giá trị mặc định của form~~ Đã chốt: bạn chỉnh được mọi ô; form nhớ lần nhập gần nhất và lưu được mẫu riêng.
3. ~~Sửa `GameController` cho nút Chơi thử~~ Đã chốt: đồng ý.
4. ~~Làm tool hay nộp bài trước~~ Đã chốt: làm tool trước.

## 9. Hình bảng (thêm 17/12/2026)

Bạn đã chọn: mẫu có sẵn + tô tay; trong game nền vẽ theo đúng hình; bộ sinh sinh trong hình.

- File màn có thêm trường `mask` (không bắt buộc): mỗi dòng một hàng từ trên xuống, `#` là ô thuộc bảng, `.` là ô trống. Không có `mask` là bảng chữ nhật như cũ, nên 6 màn hiện có không đổi.
- Ô ngoài hình là khoảng trống: không đặt mũi tên được, nhưng mũi tên bay qua được và thoát khi ra khỏi khung. Luật chặn giữ nguyên.
- Mẫu (`BoardShape.Preset`): chữ nhật, trái tim, kim cương, tròn, ngôi sao, lục giác, chữ thập, tam giác, vòng tròn rỗng; co giãn theo rộng × cao.
- Tool: nút **Hình** ở cột trái chọn mẫu (hỏi trước nếu phải bỏ mũi tên nằm ngoài); công cụ **Tô hình (S)** kéo để thêm hoặc bỏ từng ô; ô ngoài hình có gạch chéo. Đổi rộng/cao giữ hình, phần mới thêm là ô thuộc bảng.
- Bộ sinh: ô **Hình bảng** trong form (theo màn đang sửa hoặc một mẫu); độ kín tính trên số ô của hình. "Giống màn…" lấy luôn hình của màn đó.
- Game: chấm và nền chỉ vẽ ở ô thuộc hình; nền ghép từ từng miếng bo góc.
- Test: `BoardShapeTests` (mẫu đối xứng, mask đọc/ghi, validator, sửa, bộ sinh).
