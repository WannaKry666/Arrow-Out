# Kế hoạch: game giải đố mũi tên (tương tự Maze Out)

Trạng thái: **xong cả 6 bước, còn chờ bạn chơi thử để chỉnh giờ và độ khó** · Ngày lập: 16/12/2026 · Tên tạm: Arrow Out (đã có game khác trên App Store dùng tên này, cần đổi nếu phát hành)

Bản này dựa trên `research/ArrowMaze/Docs/PLAN.md` (lập cùng ngày). Khác biệt: lúc đồng hồ bắt đầu chạy, cách hiểu "chồng chéo", cách soạn màn, vị trí dự án, luật 3 tim.

## 1. Mục tiêu

Xong khi đạt đủ các điều sau:

- Chơi được 5 màn khó dần, có đủ 6 yếu tố: Arrows, Linked Arrows, Corners, Pipes, Timer, Hint.
- Thả thêm `level_06.json` vào thư mục màn chơi là có màn 6, không sửa dòng code nào.
- Mọi lần dùng AI đều có trong [AI-LOG.md](AI-LOG.md).

Không làm trong bản này: cửa hàng, quảng cáo, tiền tệ, bảng xếp hạng, trình tạo màn có giao diện.

## 2. Luật chơi

Bảng là lưới ô vuông. Mỗi mũi tên là một đường gấp khúc chiếm nhiều ô, hướng đi là hướng của đầu. "Chồng chéo" được hiểu là các mũi tên đan xen và chắn đường nhau; hai mũi tên không nằm đè lên cùng một ô.

| Yếu tố | Luật cụ thể |
|---|---|
| Arrow | Nhấn vào bất kỳ ô nào của nó. Đường từ đầu ra mép bảng trống thì nó trườn ra, thân đi theo đầu. Bị chặn thì nó nhích tới chỗ vướng rồi lùi về. |
| Linked Arrows | Hai mũi tên nối bằng sợi dây. Nhấn một cái thì cả hai cùng đi, chỉ khi **cả hai** đường đều trống. |
| Corner | Vật cố định, có 2 cạnh mở vuông góc. Vào cạnh mở này thì rẽ 90° ra cạnh kia. Đâm vào cạnh kín thì bị chặn. |
| Pipe | Vật cố định dài nhiều ô, có 2 miệng. Chui vào miệng này thì ra miệng kia. Đâm vào thân ống thì bị chặn. |
| Timer | Chạy ngay khi bảng hiện xong, để không thể ngồi giải trước rồi mới nhấn. Dừng khi tạm dừng game. Hết giờ mà còn mũi tên là thua. |
| Tim | Mỗi lượt chơi có 3 tim. Nhấn sai mất 1 tim, hết tim là thua. Chơi lại hoặc sang màn mới thì đầy lại 3 tim. |
| Hint | Làm sáng một mũi tên đang đi được, ưu tiên cái mở đường cho nhiều mũi tên khác nhất. Số lượt có hạn. |

**Giả định (bạn cho bắt đầu với luật này ngày 16/12/2026):** mô tả chỉ ghi Corners và Pipes là "chướng ngại vật". Tôi không tìm được tài liệu công khai nói rõ luật của chúng trong Maze Out, nên cách hiểu "bẻ hướng" và "dẫn đường" ở trên là của tôi.

**Thế nào là nhấn sai** (luật 3 tim do bạn chốt 16/12/2026, thay cho phạt 3 giây; chi tiết dưới đây là AI đề xuất):

- Nhấn vào mũi tên đang bị chặn: mất 1 tim, mũi tên nhích tới rồi lùi về. Không trừ thêm giờ.
- Nhấn vào cặp Linked Arrows mà một trong hai bị chặn: chỉ mất 1 tim, không phải 2.
- Nhấn ô trống, góc, ống, hoặc mũi tên đang chuyển động: không mất tim.
- Gợi ý không làm mất tim.

Gỡ một mũi tên không bao giờ làm mũi tên khác bị kẹt, nên màn chơi không có ngõ cụt. Giới hạn tim là thứ ngăn việc nhấn loạn để thắng.

## 3. Năm màn chơi

Mỗi màn dạy đúng một thứ mới, màn 5 gộp tất cả. Số liệu là điểm khởi đầu, sẽ chỉnh sau khi chơi thử.

| Màn | Lưới | Mũi tên | Yếu tố mới | Chuỗi chặn dài nhất | Giờ | Hint |
|---|---|---|---|---|---|---|
| 1 | 6×6 | 6 | Luật cơ bản, có bàn tay chỉ dẫn | 3 | 60s | 3 |
| 2 | 7×8 | 9 | Corners | 5 | 75s | 3 |
| 3 | 8×10 | 12 | Pipes | 6 | 90s | 2 |
| 4 | 9×11 | 16 | Linked Arrows (3 cặp) | 8 | 100s | 2 |
| 5 | 10×13 | 20 | Gộp tất cả | 11 | 110s | 1 |

Số mũi tên đi được ngay lúc đầu, từ màn 1 tới 5: 3/6, 4/9, 4/12, 5/16, 5/20. Mũi tên nào cũng có khúc gấp, không có mũi tên thẳng.

"Chuỗi chặn" là số mũi tên phải gỡ lần lượt để mở được cái cuối. Độ khó tăng nhờ chuỗi dài hơn, ít mũi tên đi được ngay lúc đầu hơn và ít giây cho mỗi mũi tên hơn.

**Cách soạn màn:** script liên tục bỏ bớt và thêm mũi tên ngẫu nhiên, chỉ giữ bố cục gỡ được hết, rồi chọn bản gần mục tiêu nhất (độ khó, độ kín bảng, hình dạng đa dạng, góc và ống đều được dùng). Sau đó bộ kiểm tra màn xác nhận lại và đo độ khó.

## 4. Dữ liệu màn chơi

Mỗi màn là một file JSON trong `Assets/_Game/Resources/Levels/`. Game tự nạp cả thư mục và xếp theo tên file; menu chọn màn cũng sinh từ danh sách này. Chọn JSON thay vì ScriptableObject vì dễ đọc, dễ so sánh thay đổi và AI soạn được trực tiếp.

```json
{
  "name": "Ví dụ",
  "width": 5, "height": 5,
  "timeLimit": 60, "hints": 3, "hearts": 3,
  "arrows": [
    { "id": "a1", "x": 1, "y": 1, "path": "RRU", "color": "blue" },
    { "id": "a2", "x": 4, "y": 3, "path": "LLL", "color": "red" },
    { "id": "a3", "x": 0, "y": 0, "path": "R",   "color": "green" }
  ],
  "links":   [],
  "corners": [ { "x": 4, "y": 0, "open": "LU" } ],
  "pipes":   []
}
```

- Gốc (0,0) ở góc dưới bên trái. `x`, `y` là ô đuôi; `path` là các bước từ đuôi tới đầu (U, D, L, R). Chữ cuối là hướng đầu.
- `tip`: lời nhắc hiện trên bảng; `guide`: `true` thì có bàn tay chỉ 2 mũi tên đầu. Cả hai có thể bỏ.
- `hearts`: số tim của màn; không ghi thì mặc định 3. Cả 5 màn đều dùng 3.
- `links`: `{ "a": "a1", "b": "a2" }`. `pipes`: `{ "x", "y", "path" }`, cùng cách ghi như mũi tên.
- Trong ví dụ, a2 chặn cả a1 và a3 (a3 rẽ lên ở góc), nên phải gỡ a2 trước.

**Bộ kiểm tra màn** chạy trong Unity và trong test, báo lỗi kèm tên file và id khi:

- vật nằm ngoài bảng hoặc chồng lên nhau;
- mũi tên tự chặn mình (kể cả khi góc, ống dẫn vòng về chỗ cũ), hoặc đâm vào vật cố định nên không bao giờ ra được;
- hai mũi tên của một cặp cản đường nhau;
- các mũi tên chặn nhau thành vòng tròn, tức màn không giải được.

Nó cũng in chuỗi chặn dài nhất và số mũi tên đi được lúc đầu, để so độ khó giữa các màn.

## 5. Kỹ thuật

Unity 6000.3.16f1, URP, 2D, màn hình dọc, cùng phiên bản với Nut Away. Dự án Unity nằm ở `D:\Games\Arrow Out`, code game trong `Assets/_Game/`.

| Phần | Việc |
|---|---|
| `Core/` (C# thuần, không phụ thuộc cảnh Unity) | `Board`: ô nào bị chiếm. `PathTracer`: đường thoát qua góc và ống. `LevelValidator`, `HintPicker`. |
| `Data/` | `LevelData` (khớp JSON), `LevelRepository` (nạp thư mục), lưu tiến độ. |
| `Game/` | `GameController` (vòng đời ván, nhấn chọn), `BoardView` và `ArrowView` (bảng, mũi tên trườn), `ObstacleView` (góc, ống), `LinkView` (dây nối), `Strip` (vẽ đường dày), `Hud` (đồng hồ, tim, thắng, thua), `Palette` (màu bảng chơi), `Shapes` (hình của bảng, vẽ bằng code), `LevelMenu` (chọn màn), `Feedback` (âm thanh, rung, cài đặt), `Effects` (bàn tay, giấy màu), `LevelButton`, `SettingsRow`, `SafeArea`, `PressFeedback` (gắn trên prefab), `GameConfig` (số liệu chung). |
| `Prefabs/UI/` | Bố cục, chữ và màu của menu, HUD, bảng thông báo; đặt sẵn trong cảnh `Game` nên chỉnh được khi chưa bấm Play. Tim và nút màn trong prefab chỉ là mẫu, khi chạy được thay bằng dữ liệu thật. |
| `Resources/GameConfig.asset` | ScriptableObject: tốc độ mũi tên, mốc cảnh báo giờ, nhịp combo, màu mũi tên. |
| `Tests/` | Test luật chơi và test quét **mọi** file màn. |

- JSON giữ dữ liệu từng màn, `GameConfig` giữ số liệu chung cho mọi màn; không lưu cùng một dữ liệu ở cả hai nơi.
- Vật cố định không di chuyển nên đường thoát của mỗi mũi tên chỉ tính một lần khi nạp màn.
- Khi một mũi tên bắt đầu thoát, ô của nó được giải phóng ngay. Người chơi nhấn nhanh không phải chờ hoạt ảnh.
- Xem xét dùng lại từ Nut Away: hiệu ứng UI, âm thanh, rung, vùng an toàn, font Baloo 2.
- Hình và tên tự làm, không lấy hình, âm thanh, màn chơi hay tên của Maze Out.

## 6. Các bước làm

| Bước | Kết quả | Kiểm tra |
|---|---|---|
| 1. Luật lõi và dữ liệu (**xong**) | Project, Core, đọc JSON, bộ kiểm tra màn | Test đạt cho từng luật ở mục 2 và từng lỗi ở mục 4 |
| 2. Chơi được (**xong, chờ chơi thử**) | Màn 1 với hình đơn giản: nhấn, trườn, bị chặn, giờ, tim, thắng, thua | Chơi hết màn 1 trong Editor |
| 3. Đủ yếu tố (**xong**) | Corners, Pipes, Linked Arrows, Hint | Mỗi yếu tố có một màn thử nhỏ |
| 4. Năm màn (**xong**) | 5 file JSON, menu chọn màn, lưu tiến độ | Cả 5 màn qua bộ kiểm tra và chơi thắng được |
| 5. Hoàn thiện (**xong phần làm, chờ chơi thử**) | Hình, âm thanh, rung, hướng dẫn màn 1 | Bạn chơi thử, chỉnh giờ và độ khó |
| 6. Nghiệm thu (**xong trên Windows**) | Thêm `level_06.json`, build lại, rồi gỡ ra | Màn 6 hiện và chơi được, không file `.cs` nào đổi |

Bước 2 là mốc nên dừng lại để bạn thử cảm giác chơi trước khi làm tiếp.

## 7. Ghi lại việc dùng AI

File [AI-LOG.md](AI-LOG.md), thêm một mục sau mỗi bước, gồm: ngày, công cụ và model, yêu cầu đã đưa, AI tạo ra gì (file nào), người đã kiểm tra hoặc sửa gì. Hình và âm thanh do AI tạo thì ghi thêm prompt của từng cái. Cột "người kiểm tra" do bạn điền; AI không tự điền thay.

## 8. Cần bạn chốt

1. Luật Corners và Pipes ở mục 2 có đúng ý bạn không?
2. ~~Phạt khi nhấn sai~~ Đã chốt: 3 tim, nhấn sai mất 1 tim, hết tim là thua.
3. "Chồng chéo" có đúng là đan xen, không đè lên cùng ô? Mặc định: đúng.
4. Nền tảng: mặc định Android màn hình dọc, chạy thử trong Unity Editor.
