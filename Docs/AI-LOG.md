# Nhật ký sử dụng AI

Mỗi lần dùng AI thêm một mục, mới nhất ở cuối. Phần "Người kiểm tra / sửa" do thành viên dự án tự điền.

## 1. Lập kế hoạch (16/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5
- **Yêu cầu đã đưa:** "Tôi muốn làm 1 game tương tự maze out!", kèm mô tả gameplay và bảng 6 yếu tố (Arrows, Linked Arrows, Corners, Pipes, Timer, Hint). Lưu ý: "Làm 5 màn khó dần. Thông tin từng màn để riêng ở dạng dữ liệu, để thêm màn thứ 6 không phải sửa code. dùng AI nhưng phải ghi lại".
- **AI đã làm:** xem dự án Nut Away để lấy phiên bản Unity và quy ước; tìm web về Maze Out (không thấy tài liệu luật chi tiết); viết `Docs/PLAN.md` và file này.
- **AI tự đề xuất, không có trong yêu cầu:** luật cụ thể của Corners và Pipes, phạt 3 giây khi nhấn sai, định dạng JSON, số liệu 5 màn.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 2. Rà lại kế hoạch, chuyển sang thư mục Arrow Out (16/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5
- **Yêu cầu đã đưa:** cùng nội dung như mục 1, kèm "lên Plane" (AI hiểu là "lên plan").
- **AI đã làm:** đọc kế hoạch ở `ArrowMaze/Docs`, tìm web thêm một lần (vẫn không thấy luật chi tiết của Maze Out), chép kế hoạch và nhật ký sang `Arrow Out/Docs` rồi sửa. Chưa viết code.
- **AI tự đề xuất, không có trong yêu cầu:** đồng hồ chạy ngay khi bảng hiện, mũi tên không đè lên cùng ô, soạn màn bằng cách xếp ngược.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 3. Đổi luật nhấn sai sang 3 tim (16/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5
- **Yêu cầu đã đưa:** "1 màn có 3 trái tim, nhấn sai sẽ bị trừ 1 tim, mất hết tim xem như thua"
- **AI đã làm:** sửa `Docs/PLAN.md`: thêm luật tim, bỏ phạt 3 giây, đổi trường `wrongTapPenalty` thành `hearts` trong dữ liệu màn. Chưa viết code.
- **AI tự đề xuất, không có trong yêu cầu:** cặp liên kết chỉ mất 1 tim; nhấn ô trống, vật cản hoặc mũi tên đang chuyển động không mất tim; chơi lại thì đầy tim.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 4. Bước 1: luật lõi và dữ liệu màn (16/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; biên dịch và chạy test bằng Unity CLI
- **Yêu cầu đã đưa:** "và đảm bảo mà có cả thời gian giới hạn", "bắt đầu". Khi được hỏi nơi đặt game, chọn `D:\Games\Arrow Out`.
- **AI đã làm** (toàn bộ code dưới đây do AI viết, trong `Assets/_Game/`):
  - `Scripts/Core/`: `LevelData`, `Grid`, `Pieces`, `PathTracer`, `Board`, `LevelValidator`, `HintPicker`, `GameSession`
  - `Scripts/Data/LevelRepository.cs`: nạp mọi file JSON trong `Resources/Levels`
  - `Editor/LevelCheckMenu.cs`: menu "Arrow Out > Kiểm tra các màn"
  - `Resources/Levels/level_01.json`: bố cục màn 1
  - `Tests/EditMode/`: 51 test, đạt cả 51
  - Chép kế hoạch và nhật ký sang `Docs/` của dự án này.
- **AI tự đề xuất, không có trong yêu cầu:** thân mũi tên luôn tính là vật cản với chính nó; xin gợi ý lại khi chưa dùng gợi ý cũ thì không tốn lượt.
- **Chưa kiểm tra:** menu "Kiểm tra các màn" chưa được chạy thử.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 5. Bước 2: chơi được màn 1 (16/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; biên dịch và chạy test bằng Unity CLI
- **Yêu cầu đã đưa:** "Làm bước 2"
- **AI đã làm** (toàn bộ do AI viết, trong `Assets/_Game/`):
  - `Scenes/Game.unity`
  - `Scripts/Game/`: `GameController`, `BoardView`, `ArrowView`, `Hud`, `Palette`, `Shapes`
  - `Tests/PlayMode/GameSceneTests.cs`: 5 test tự chơi trong scene (thắng, hết tim, hết giờ, tạm dừng, nhấn chuột), đạt cả 5. 51 test cũ vẫn đạt; test quét file màn kiểm tra thêm tên màu.
  - Xem ảnh chụp từ test, phát hiện và sửa hình trái tim bị khuyết.
- **Hình và chữ:** hình vẽ bằng code, không dùng AI tạo ảnh. Font Baloo 2 chép từ dự án Nut Away.
- **AI tự đề xuất, không có trong yêu cầu:** có nút tạm dừng và che bảng khi dừng; đồng hồ đỏ khi còn 10 giây; bảng màu và bố cục.
- **Chưa kiểm tra:** cảm giác chơi bằng tay, chạy trên điện thoại.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 6. Bước 3: góc, ống, cặp liên kết, gợi ý (16/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; biên dịch và chạy test bằng Unity CLI
- **Yêu cầu đã đưa:** "Làm bước 3"
- **AI đã làm** (toàn bộ do AI viết, trong `Assets/_Game/`):
  - Thêm `Scripts/Game/`: `ObstacleView`, `LinkView`, `Strip`; sửa `ArrowView`, `BoardView`, `Hud`, `GameController`, `Palette`, `Shapes`
  - Thêm 5 test PlayMode: nút gợi ý, và 4 màn thử nhỏ (góc, ống, cặp liên kết, gộp) nằm trong `GameSceneTests.cs`, không lẫn vào danh sách màn chơi. Tổng 61 test, đạt cả 61.
  - Xem ảnh chụp, phát hiện và sửa: ống và góc bị méo, viền gợi ý lồi, dây nối kéo khắp bảng, thân mũi tên nhạt màu hơn đầu.
- **AI tự đề xuất, không có trong yêu cầu:** mũi tên khuất khi chui trong ống; dây nối đứt khi bị kéo dài thêm 2,5 ô; mũi tên được gợi ý sáng viền vàng tới khi thoát ra.
- **Chưa kiểm tra:** cảm giác chơi bằng tay, chạy trên điện thoại.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 7. Bước 4: năm màn, menu chọn màn, lưu tiến độ (16/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; script Python do AI viết để soạn màn (không nằm trong dự án); Unity CLI
- **Yêu cầu đã đưa:** "Làm bước 4"
- **AI đã làm** (trong `Assets/_Game/`):
  - `Resources/Levels/level_02.json` tới `level_05.json`. Bố cục do script tìm ngẫu nhiên rồi chọn bản gần mục tiêu độ khó nhất, không phải người xếp tay. Màn 4 làm lại 1 lần vì dây nối khó đọc; màn 5 làm lại vì quá dễ (13/30 mũi tên đi được ngay, còn 5/30).
  - `Scripts/Data/Progress.cs`, `Scripts/Game/LevelMenu.cs`, `Ui.cs`; sửa `GameController`, `Hud`
  - Test: thắng lần lượt mọi màn, mở khóa và nhớ tiến độ. Test phát hiện lỗi mở lại menu bị hỏng, đã sửa.
- **AI tự đề xuất, không có trong yêu cầu:** thắng màn trước mới mở màn sau; tên các màn; file màn bị lỗi thì bỏ qua và báo ở Console.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 8. Bước 5: hoàn thiện (16/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Unity CLI
- **Yêu cầu đã đưa:** "Làm bước 5"
- **AI đã làm** (trong `Assets/_Game/`):
  - `Scripts/Game/`: `Feedback.cs`, `UiParts.cs`, `Effects.cs`; sửa các file giao diện; thêm trường `tip` và `guide` vào dữ liệu màn
  - Bàn tay chỉ dẫn ở màn 1, lời nhắc ở màn 1-4, giấy màu khi thắng, bóng bảng, nút lún, tim nảy khi mất
  - Thêm 2 test. Tổng 69 test, đạt cả 69.
- **Âm thanh** (`Resources/Audio/`), không dùng AI tạo âm thanh:
  - `escape`, `hint`, `tick`: AI viết script Python tổng hợp từ sóng sin và tiếng ồn
  - `click`, `blocked`, `win`, `lose`: chép từ dự án Nut Away
- **Hình:** vẽ bằng code, không dùng AI tạo ảnh.
- **AI tự đề xuất, không có trong yêu cầu:** nút bật tắt âm thanh và rung; tích tắc khi còn 5 giây; gỡ liên tiếp thì âm cao dần; nút Back của Android.
- **Chưa kiểm tra:** nghe thử âm thanh, rung trên điện thoại, độ khó và thời gian khi người thật chơi.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 9. Camera phụ trong test PlayMode (16/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5
- **Yêu cầu đã đưa:** "màn hình thông báo liên tục 'No camera rendering'", sau đó "Thêm camera phụ"
- **AI đã làm:** sửa `Assets/_Game/Tests/PlayMode/GameSceneTests.cs`: thêm một camera rỗng trong lúc test, vì test chuyển camera của game sang RenderTexture nên cửa sổ Game không còn camera nào. Không sửa code game.
- **AI đã kiểm tra** (Unity CLI): chạy 14 test PlayMode, đạt cả 14; trong lúc test luôn có camera phụ vẽ ra Display 1, trừ một lúc ngắn khi bắt đầu, trước khi scene game được nạp.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 9. Bước 6: nghiệm thu thêm màn 6 (16/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; script Python soạn màn (như bước 4); Unity CLI
- **Yêu cầu đã đưa:** "Làm bước 6"
- **AI đã làm:**
  - Thêm `level_06.json` (9×11, 24 mũi tên, do script tạo). So mã băm toàn bộ file `.cs` và `.asmdef` trước và sau: không file nào đổi.
  - Với 6 màn: 70/70 test đạt, trong đó có test thắng màn 6. Bản build Windows hiện đủ 6 màn ở menu.
  - Gỡ `level_06.json`: 69/69 test đạt, build lại bản 5 màn.
  - Đưa cảnh `Game.unity` vào danh sách build, bỏ `SampleScene` khỏi danh sách (file cảnh vẫn còn).
- **Thay đổi do Unity tự ghi khi build:** `UnityConnectSettings.asset` (`m_Enabled` từ 0 thành 1), `ProjectSettings.asset`, vài file trong `Assets/Settings/`.
- **Chưa kiểm tra:** chơi màn 6 bằng tay trong bản build (mới thắng bằng test trong Editor); build Android.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 10. Hiện cảnh chơi trong cửa sổ Game khi chạy test (16/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Unity CLI
- **Yêu cầu đã đưa:** "khi bạn chạy test, tôi chỉ thấy phần game màn hình trắng rồi bị chóp"
- **AI đã làm:** sửa `Assets/_Game/Tests/PlayMode/GameSceneTests.cs`: chiếu RenderTexture mà test đang chơi lên cửa sổ Game, vì camera phụ ở mục "Camera phụ trong test PlayMode" chỉ tô nền. Không sửa code game.
- **AI đã kiểm tra:** 14 test PlayMode đạt cả 14; ảnh chụp cửa sổ Game trong lúc test thấy được cảnh chơi, đúng tỉ lệ dọc.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 11. Chuyển menu và HUD sang prefab, thêm GameConfig (16/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Unity CLI
- **Yêu cầu đã đưa:** hỏi vì sao không thấy menu và màn chơi trong Editor; chọn chuyển menu và HUD sang prefab; hỏi về việc dùng JSON kết hợp ScriptableObject; "duyệt cả plan, làm GameConfig bản nhỏ"
- **Nói rõ lại các bước trước:** dựng menu, HUD và bảng chơi bằng code là do AI tự chọn, đề bài không yêu cầu, và lúc đó AI chưa hỏi.
- **AI đã làm** (trong `Assets/_Game/`):
  - `Prefabs/UI/`: `Hud`, `LevelMenu`, `LevelButton`, `SettingsRow`, `Heart`; đặt `Hud` và `LevelMenu` vào cảnh `Game`
  - `Art/UI/`: `rounded.png`, `heart.png`, xuất từ đúng công thức hình cũ, không dùng AI tạo ảnh
  - `Resources/GameConfig.asset` và `GameConfig.cs`, giữ nguyên các số cũ
  - Sửa `Hud`, `LevelMenu`, `GameController`, `ArrowView`, `Effects`, `Palette`, `Shapes`; tách `UiParts.cs`; bỏ `Ui.cs`
  - Sửa test nhấn chuột: chuột thật nhúc nhích trong lúc test làm test trượt, nay tạm tắt chuột thật khi test.
- **AI tự đề xuất, không có trong yêu cầu:** đặt sẵn tim và nút mẫu trong prefab; chọn những số nào đưa vào `GameConfig`.
- **AI đã kiểm tra:** 69/69 test đạt; ảnh menu và màn 2-5 trước và sau giống nhau từng điểm ảnh; thêm tạm `level_06.json` thì 70/70 test đạt, không file `.cs` nào đổi, sau đó đã gỡ.
- **Chưa kiểm tra:** bản build mới (bản trong `Builds/` vẫn là bản cũ), chạy trên điện thoại.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 12. Mũi tên thon hơn và uốn lượn hơn (16-17/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; script Python do AI viết để soạn màn (không nằm trong dự án); Unity CLI
- **Yêu cầu đã đưa:** "hiện tại mũi tên đang quá to, điều chỉnh kích thước cho thon gọn lại tăng chiều dài", sau đó yêu cầu mũi tên có nhiều hình dạng uốn lượn hơn
- **AI đã làm:**
  - `Scripts/Game/ArrowView.cs`: thân 0,34 còn 0,2 ô, đầu nhỏ lại, đuôi kéo dài thêm, viền gợi ý mảnh theo
  - `level_01.json` tới `level_05.json`: bố cục mới do script tìm ngẫu nhiên, không phải người xếp tay. Giữ nguyên tên màn, giờ, tim và số gợi ý.
- **AI tự đề xuất, không có trong yêu cầu:** màn 3, 4, 5 cao thêm một hàng; số mũi tên ít đi vì mỗi mũi tên dài hơn; chuỗi chặn mỗi màn dài thêm 1.
- **AI đã kiểm tra:** 69/69 test đạt, trong đó có test thắng lần lượt 5 màn; xem ảnh chụp cả 5 màn.
- **Chưa kiểm tra:** người chơi thật có đủ giờ không; bản build mới.
- **Người kiểm tra / sửa:** _(chưa điền)_
