# Nhật ký sử dụng AI

## Bảng tóm tắt (bản nộp)

> **Bản nháp do AI soạn.** Cột "Bạn phải sửa gì" được tóm từ những lần người làm bài yêu cầu sửa, ghi trong các mục chi tiết bên dưới. Người làm bài cần đọc lại, sửa và bổ sung những chỗ chính mình phát hiện khi chơi thử, rồi xóa dòng ghi chú này.

| Việc | Công cụ | AI làm gì | Bạn phải sửa gì |
|---|---|---|---|
| Lập kế hoạch luật chơi | Claude Code (Opus 5.5) | Viết `PLAN.md`: luật, định dạng JSON, số liệu 5 màn; tự thêm luật góc, ống, cặp mũi tên liên kết và phạt 3 giây khi nhấn sai | Đổi phạt 3 giây thành luật 3 tim. Sau đó bỏ ống, cặp liên kết và góc vì AI tự thêm, game gốc không cần |
| Luật lõi và bộ kiểm tra màn | Claude Code, Unity CLI | Viết `Board`, `PathTracer`, `GameSession`, `LevelValidator` và 51 test EditMode | Nhắc thêm giới hạn thời gian, bản đầu chưa có |
| Cảnh chơi, HUD, menu | Claude Code, Unity CLI | Dựng toàn bộ giao diện bằng code | Giao diện không hiện trong Editor nên không chỉnh tay được. Yêu cầu chuyển sang prefab và gom số liệu vào `GameConfig` |
| Soạn 5 màn | Claude Code, script Python | Tìm bố cục ngẫu nhiên gần mục tiêu độ khó (số mũi tên, chuỗi chặn, số đi được ngay) | Mũi tên quá to: yêu cầu thon và dài hơn, uốn lượn nhiều hơn, rồi cho soạn lại cả 5 màn |
| Test tự chơi trong scene | Claude Code, Unity CLI | Viết test PlayMode chơi thắng, thua, tạm dừng, nhấn chuột | Khi chạy test, cửa sổ Game báo "No camera rendering" rồi trắng màn. Yêu cầu sửa cho thấy được cảnh chơi |
| Thiết kế lại giao diện | Claude Code, Pillow | Vẽ nền, khung, icon bằng script; tách font Baloo 2 | Chọn phong cách và duyệt ảnh trước khi làm tiếp. Đổi chữ "Thất bại", "Menu"; bỏ rung; gom nhạc và hiệu ứng vào Cài đặt |
| Âm thanh | Claude Code, script Python | Tổng hợp tiếng thoát, gợi ý, tích tắc từ sóng sin | Chọn lấy nhạc nền từ dự án cũ Nut Away thay vì để AI tạo |
| Booster Dừng giờ | Claude Code, Unity CLI | Thêm luật dừng 10 giây, nút, icon, âm thanh | Chốt 10 giây và khóa nút khi đang dừng. Sau đó đổi booster từ "theo màn" sang kho riêng của người chơi |
| Tool thiết kế màn (điểm cộng) | Claude Code, Unity CLI | Cửa sổ sửa tay, kiểm tra giải được, đo độ khó, bộ sinh màn theo form, nút Chơi thử | Đặt yêu cầu gồm cả sửa tay lẫn tự tạo. Phát hiện cảnh luôn bị đánh dấu chưa lưu, chọn cách sửa (lỗi do `Backdrop`) |
| Vàng và shop | Claude Code, Unity CLI | Ví vàng, thưởng theo màn, shop booster ở menu và trong màn | Chốt chỉ thưởng ở lần thắng đầu, bán lẻ và bán gói rẻ hơn |
| README, bảng này, chỉnh HUD | Claude Code, Unity CLI | Soạn nháp README và bảng, đo số liệu độ khó từ file màn; hạ hàng nút trên cùng | _(người làm bài tự điền sau khi đọc lại)_ |
| Icon và nền màn chơi | Meshy (nano-banana-2), Claude Code | Viết prompt, tạo 13 ảnh 3D, tự chọn, chuyển thang xám để Unity vẫn tô màu; chạy lại 176 test, chụp 8 màn hình ở 3 tỉ lệ | _(người làm bài tự điền: xem icon mới trong game có hợp không)_ |
| Đổi icon shop | Meshy (nano-banana-pro), Claude Code, Unity CLI | Tạo icon gian hàng mái sọc có màu, cắt về 160×160, bỏ màu tô trên nút Shop | _(người làm bài tự điền)_ |
| Bảng chiến thắng mới | Meshy (nano-banana-2), Claude Code, Unity CLI, Pillow | Lên plan theo ảnh mẫu, tạo 5 hình (khung, dải băng, nút X, nút xanh, đống xu), dựng prefab `WinPanel`, lời khen theo số tim, sửa test | Gửi ảnh mẫu; chọn dùng Meshy, lời khen đổi theo tim, ẩn phần thưởng khi không được vàng, bỏ dòng giây và tim |
| Bàn tay hướng dẫn | Meshy (nano-banana-2), Claude Code, Unity CLI, Pillow | Tạo ảnh găng tay trắng, đặt pivot ở đầu ngón trỏ, thay hình bàn tay vẽ bằng code | Báo hình bàn tay bị lỗi; chọn dùng Meshy, kiểu găng tay trắng, model nano-banana-2 |

## Nhật ký chi tiết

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

## 13. Thiết kế lại giao diện (17/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; script Python do AI viết để vẽ hình và tách font (không nằm trong dự án); Unity CLI
- **Yêu cầu đã đưa:** "lên plan thiết kế lại ui". Khi được hỏi, người dùng chọn: phong cách đồ chơi tươi sáng, làm giao diện và nền bảng, chọn màn kiểu đường đi uốn lượn, hình vẽ bằng script. Sau đó duyệt plan. AI gửi ảnh menu và HUD trước khi làm tiếp bảng thông báo.
- **AI đã làm** (trong `Assets/_Game/`):
  - Dựng lại 5 prefab trong `Prefabs/UI/`, thêm `PathSegment`, `PathHead`; thêm hình nền vào cảnh `Game`
  - `Scripts/Game/`: thêm `ToyColor`, `Backdrop`; sửa `LevelMenu`, `LevelButton`, `Hud`, `SettingsRow`, `PressFeedback`, `GameController`, `Palette`
  - Bỏ `rounded.png` và font biến thiên `Baloo2.ttf`, vì Unity chỉ vẽ được nét mảnh nhất của font này
- **Hình:** AI viết script Python (Pillow) vẽ nền, khung, icon và mũi tên logo; không dùng AI tạo ảnh. Font Baloo 2 SemiBold và ExtraBold tách từ font cũ bằng `fonttools`.
- **AI tự đề xuất, không có trong yêu cầu:** bảng màu; tên màn nằm cạnh nút; thẻ đồng hồ nảy theo giây khi sắp hết giờ; bảng thắng ghi thêm số tim còn lại.
- **AI đã kiểm tra:** 72/72 test đạt, gồm 3 test mới về bố cục ở tỉ lệ 9:16, 9:20 và 3:4; xem ảnh chụp các màn hình. Thêm tạm 3 file màn: đường đi tự dài ra và cuộn được, không file `.cs` nào đổi, sau đó đã gỡ.
- **Chưa kiểm tra:** cảm giác nhấn và tai thỏ trên điện thoại thật; bản build mới.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 14. Nhạc nền, bảng Cài đặt, bỏ rung (17/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; script Python do AI viết để vẽ icon; Unity CLI
- **Yêu cầu đã đưa:** "Khi hết tim viết thành là thất bại, chỗ chọn màn chuyển thành menu, bỏ phần rung đi, nhạc nền và âm thanh hiệu ứng gom vào cài đặt". Khi được hỏi nguồn nhạc, chọn nhạc của dự án Nut Away.
- **AI đã làm** (trong `Assets/_Game/`):
  - Hết tim hiện "Thất bại!"; nút "Chọn màn" đổi thành "Menu"
  - Thêm `SettingsPanel` (code và prefab) có hai công tắc Nhạc nền, Hiệu ứng; mở từ nút bánh răng ở menu và nút "Cài đặt" lúc tạm dừng
  - Bỏ toàn bộ phần rung, `SettingsRow` và các icon không còn dùng
- **Âm thanh:** `Resources/Audio/music.wav` chép từ `music_loop.wav` của dự án Nut Away, dài 19 giây, phát lặp. Không dùng AI tạo nhạc ở bước này.
- **AI tự đề xuất, không có trong yêu cầu:** âm lượng nhạc 35%; nhạc vẫn chạy khi tạm dừng; dòng "Hết tim, còn N mũi tên" dưới chữ "Thất bại!"; hết giờ vẫn ghi "Hết giờ!".
- **AI đã kiểm tra:** 73/73 test đạt, có test mới cho bật tắt nhạc; xem ảnh chụp bảng Cài đặt.
- **Chưa kiểm tra:** nghe thử nhạc, chỗ nối khi lặp và độ to so với hiệu ứng.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 15. Bỏ ống và mũi tên liên kết (17/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; script Python do AI viết để soạn màn (không nằm trong dự án); Unity CLI
- **Yêu cầu đã đưa:** hỏi phần ống đổi hướng và liên kết hai mũi tên có phải AI tự thêm không, sau đó "bỏ 2 cái đó đi"
- **AI đã làm** (trong `Assets/_Game/`):
  - Gỡ ống và cặp liên kết khỏi luật chơi, dữ liệu màn, hình vẽ và test; xóa `LinkView.cs`; gộp `ArrowGroup` vào `Arrow`
  - Soạn lại `level_03` tới `level_05` bằng script: màn 3 mới hoàn toàn, màn 4 giữ 15/16 và màn 5 giữ 19/20 mũi tên cũ. Số mũi tên, chuỗi chặn, số đi được ngay, giờ, tim và gợi ý giữ nguyên.
  - `level_01`, `level_02`: chỉ bỏ hai trường `links`, `pipes`
- **AI tự đề xuất, không có trong yêu cầu:** giữ lại góc; đổi tên màn 3 thành "Đan xen", màn 4 thành "Nối đuôi"; bỏ lời nhắc ở hai màn này.
- **AI đã kiểm tra:** 60/60 test đạt (bớt 13 test của hai cơ chế đã bỏ), trong đó có test thắng lần lượt 5 màn; xem ảnh chụp màn 2-5.
- **Chưa kiểm tra:** độ khó khi người thật chơi; bản build mới.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 16. Bỏ góc (17/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; script Python do AI viết để soạn màn (không nằm trong dự án); Unity CLI
- **Yêu cầu đã đưa:** "bỏ luôn cả góc đi"
- **AI đã làm** (trong `Assets/_Game/`):
  - Gỡ góc khỏi luật chơi, dữ liệu màn, hình vẽ và test; xóa `ObstacleView.cs`. Đường thoát nay luôn thẳng nên `PathTracer` viết lại ngắn hơn.
  - Soạn lại màn 2-5 bằng script: màn 2 giữ 8/9, màn 3 giữ 12/12, màn 4 giữ 15/16, màn 5 giữ 19/20 mũi tên. Số mũi tên, chuỗi chặn, số đi được ngay, giờ, tim và gợi ý giữ nguyên. `level_01` chỉ bỏ trường `corners`.
- **AI tự đề xuất, không có trong yêu cầu:** bỏ lời nhắc về góc ở màn 2, giữ tên màn "Khúc cua".
- **AI đã kiểm tra:** 48/48 test đạt (bớt 12 test về góc), trong đó có test thắng lần lượt 5 màn; xem ảnh chụp màn 2-5.
- **Chưa kiểm tra:** độ khó khi người thật chơi; bản build mới.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 17. Booster dừng giờ (17/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; script Python do AI viết để vẽ icon và tạo âm thanh (không nằm trong dự án); Unity CLI
- **Yêu cầu đã đưa:** "ngoài boots gợi ý, thêm 1 boots dừng thời gian cho game", sau đó "lên plan trước". Khi được hỏi, người dùng chọn: dừng 10 giây, mỗi màn 1 lượt, khóa nút khi đồng hồ đang dừng. Sau đó duyệt plan.
- **AI đã làm** (trong `Assets/_Game/`):
  - Luật dừng giờ trong `GameSession`; trường `freezes` trong file màn và bộ kiểm tra màn; `freezeSeconds` trong `GameConfig`
  - Nút "Dừng giờ" trong `Hud.prefab`, nối trong `Hud` và `GameController`; 5 file màn ghi `freezes: 1`
- **Hình và âm thanh:** `icon_snow.png` vẽ bằng Pillow, `freeze.wav` tổng hợp từ sóng sin; không dùng AI tạo ảnh hay âm thanh.
- **AI tự đề xuất, không có trong yêu cầu:** tên "Dừng giờ", màu xanh băng và icon bông tuyết; nút đếm lùi số giây dừng; nút Gợi ý dời sang trái và chữ nhỏ lại để đủ chỗ cho hai nút.
- **AI đã kiểm tra:** 54/54 test đạt, gồm 6 test mới; xem ảnh chụp lúc sẵn sàng, đang dừng và hết lượt. Ảnh chụp lần đầu cho thấy chữ đè lên icon, đã sửa và thêm kiểm tra vào test.
- **Chưa kiểm tra:** nghe thử âm thanh; độ khó khi có thêm 10 giây; bản build mới.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 18. Lên kế hoạch tool thiết kế màn (17/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5
- **Yêu cầu đã đưa:** "lên plan thiết kế tool design gồm cho chỉnh sửa thủ công và có thể nhập yêu cầu để tự tạo". Khi được hỏi, người dùng chọn: cửa sổ trong Unity, tự tạo bằng form thông số, làm bản đầy đủ. Sau đó: "được quyền điều chỉnh form".
- **AI đã làm:** đọc code `Core/`, `Editor/` và file màn; viết `Docs/EDITOR-PLAN.md`. Chưa viết code.
- **AI tự đề xuất, không có trong yêu cầu:** bố cục 3 cột; chặn lưu màn lỗi vào thư mục Levels và lưu nháp ra chỗ khác; khóa mũi tên vẽ tay để bộ sinh xếp quanh; mẫu "giống màn 1-5"; nút Chơi thử cần sửa nhỏ `GameController`; form nhớ lần nhập gần nhất, có nút về mặc định và lưu mẫu riêng; thứ tự các bước để dừng giữa chừng vẫn có thứ nộp.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 19. Tool thiết kế màn, bước 1: lõi sửa và ghi (17/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Unity CLI
- **Yêu cầu đã đưa:** "Đồng ý, làm bước 1" (đồng ý luôn các mặc định còn chờ chốt trong `EDITOR-PLAN.md`)
- **AI đã làm** (trong `Assets/_Game/`):
  - `Scripts/Core/LevelEditing.cs`: thêm, xóa, dời, đảo hướng, kéo dài, thu ngắn mũi tên; đổi kích thước bảng; đặt id mới; chọn màu tránh màu mũi tên sát bên
  - `Scripts/Core/SolveOrder.cs`: lượt gỡ sớm nhất của từng mũi tên và các mũi tên bị kẹt; `LevelValidator` chuyển sang dùng nó và trả nó trong báo cáo
  - `Scripts/Data/LevelWriter.cs`: ghi JSON đúng kiểu file màn đang có
  - Test mới: `LevelEditingTests`, `LevelWriterTests`, `SolveOrderTests`
- **AI tự đề xuất, không có trong yêu cầu:** sửa tay không cho đè ô hay ra ngoài bảng, nhưng vẫn cho tạo bố cục kẹt để bộ kiểm tra báo; báo cáo kiểm tra có thứ tự gỡ cả khi màn không giải được.
- **AI đã kiểm tra:** 61/61 test EditMode đạt, gồm 23 test mới; đọc rồi ghi lại cả 5 file màn ra đúng từng ký tự; số lượt gỡ khớp chuỗi chặn 3, 5, 6, 8, 11 trong PLAN.md; console không lỗi. Người dùng tự lưu cảnh `Game.unity` để test chạy được.
- **Chưa kiểm tra:** chưa có giao diện nên chưa thử bằng tay.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 20. Tool thiết kế màn, bước 2: cửa sổ xem và lưu (17/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Unity CLI
- **Yêu cầu đã đưa:** "Làm bước 2"
- **AI đã làm** (trong `Assets/_Game/Editor/`):
  - `LevelEditorWindow.cs`: menu **Arrow Out > Thiết kế màn**, 3 cột: danh sách file (✓/✗) và thông số màn; bảng; kết quả kiểm tra và số đo độ khó. Lưu, Lưu thành, Lưu nháp, hỏi khi rời màn chưa lưu, Undo khi sửa thông số.
  - `GridCanvas.cs`: vẽ lưới và mũi tên đúng màu trong `GameConfig`, số lượt gỡ trên đuôi, viền đỏ và ✗ cho mũi tên bị kẹt, ô đỏ cho chỗ chồng lên nhau, tọa độ ô dưới chuột.
  - `LevelFiles.cs`: đọc, ghi file (UTF-8 không BOM, xuống dòng LF như file cũ), tên file kế tiếp, gợi ý giờ theo số giây mỗi mũi tên trung bình.
  - `ArrowOut.Editor.asmdef`: thêm tham chiếu `ArrowOut.Game` để lấy màu mũi tên.
- **AI tự đề xuất, không có trong yêu cầu:** bỏ `LevelEditorState` trong plan; giới hạn kích thước bảng 2-20; nút "Gợi ý" giờ làm tròn tới 5 giây; dấu * trên tiêu đề cửa sổ khi chưa lưu.
- **AI đã kiểm tra:** mở và lưu lại cả 5 màn qua cửa sổ, mã băm file không đổi; chụp cửa sổ với màn 1, màn 3, màn có ô chồng nhau và màn kẹt vòng; 61/61 test EditMode đạt; console không lỗi. Ảnh chụp đầu tiên sau khi nạp lại code cho thấy lỗi NullReference (báo cáo kiểm tra bị mất khi Unity nạp lại code), đã sửa và chụp lại.
- **Chưa kiểm tra:** các hộp thoại lưu và hỏi lưu, Undo thông số bằng Ctrl+Z, đổi kích thước bảng cắt mũi tên: cần bấm tay.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 21. Tool thiết kế màn, bước 3: sửa thủ công (17/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Unity CLI
- **Yêu cầu đã đưa:** "Làm bước 3"
- **AI đã làm** (trong `Assets/_Game/`):
  - `Scripts/Core/LevelEditing.cs`: thêm kéo nét vẽ (chuột nhảy ô thì điền ô giữa, quay lại ô cũ thì cắt nét), kéo đầu/đuôi để kéo dài hoặc thu ngắn, kéo thân để dời (vướng thì trượt theo trục còn lại), đổi id, gõ path
  - `Editor/LevelEditorWindow.Tools.cs` (mới): thanh công cụ Vẽ (B), Chọn (V), Xóa (E), nút Undo/Redo; xử lý chuột; phím tắt R, Delete, phím mũi tên, Esc; ô sửa mũi tên đang chọn (id, màu, nút Tự chọn màu, path, lượt gỡ và mũi tên chặn nó)
  - `Editor/GridCanvas.cs`: viền vàng cho mũi tên đang chọn, tay nắm ở đầu và đuôi, nét đang vẽ hiện mờ đúng màu sẽ dùng
  - `Tests/EditMode/LevelEditingTests.cs`: 4 test mới cho các hàm kéo, đổi id, gõ path
- **AI tự đề xuất, không có trong yêu cầu:** kéo thân để dời; phím tắt B/V/E; cột hai bên rộng 300 và cửa sổ tối thiểu 980×560.
- **AI đã kiểm tra:** 65/65 test EditMode đạt (trước mấy sửa giao diện cuối); gửi sự kiện chuột và phím thật vào cửa sổ: vẽ có nhảy ô, vẽ rồi kéo lùi, kéo dài đầu, dời bằng kéo thân, R, Undo hai lần, Redo, phím mũi tên ra mép bảng bị chặn, xóa, chọn; chụp cửa sổ; console không lỗi.
- **Lỗi AI tự gây ra rồi sửa:** dòng gợi ý dài xuống 2 dòng làm bảng nhảy chỗ khi đổi công cụ (cố định chiều cao); cột phải tràn mép cửa sổ (nới cột); sau Undo, đường dẫn rỗng bị Unity đổi từ null sang "" nên nút Lưu với màn mới sẽ ghi vào đường dẫn rỗng (đã sửa trước khi người dùng bấm).
- **Chưa kiểm tra:** người dùng chưa vẽ thử bằng tay.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 22. Sửa hình nền làm cảnh luôn bị đánh dấu chưa lưu (17/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Unity CLI
- **Yêu cầu đã đưa:** "Đã xử lý, chạy test". Test vẫn bị Unity từ chối vì cảnh chưa lưu; khi được hỏi, người dùng chọn "Sửa Backdrop".
- **AI đã làm:** tìm ra `Scripts/Game/Backdrop.cs` có `[ExecuteAlways]` nên lúc không Play vẫn đổi scale hình nền theo kích thước Game view, làm cảnh bị đánh dấu chưa lưu mỗi khi Game view đổi kích thước. Bỏ `[ExecuteAlways]` và chỉ gán scale khi giá trị đổi. Trong game, hình nền vẫn phủ kín như cũ.
- **AI tự đề xuất, không có trong yêu cầu:** đoán ban đầu (mục 21) rằng Undo/Redo khi giả lập gây ra việc này là sai.
- **AI đã kiểm tra:** sau khi người dùng lưu cảnh, 65/65 test EditMode đạt; cảnh vẫn sạch sau khi chạy test; console không lỗi.
- **Chưa kiểm tra:** lúc không Play, hình nền trong Scene view giữ scale đã lưu, không tự phủ khi đổi tỉ lệ Game view; chưa vào Play xem hình nền.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 23. Tool thiết kế màn, bước 4: bộ sinh màn (17/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Unity CLI
- **Yêu cầu đã đưa:** "Làm bước 4"
- **AI đã làm** (trong `Assets/_Game/`):
  - `Scripts/Core/GeneratorSettings.cs`: thông số form, kiểm tra thông số (mỗi lỗi ghi tên trường để form tô đỏ đúng ô), mẫu "giống màn" lấy số đo từ một file màn
  - `Scripts/Core/LevelGenerator.cs`: sinh màn bằng cách thêm, bỏ, thay mũi tên ngẫu nhiên, chỉ giữ bố cục gỡ được hết, nhận bố cục kém hơn với xác suất giảm dần (luyện kim); chấm điểm theo độ lệch số mũi tên, chuỗi chặn, số đi được ngay, độ kín và số hình trùng nhau; giữ mũi tên khóa; gán màu và id; báo tiến độ và dừng được
  - `Tests/EditMode/LevelGeneratorTests.cs`: 21 test
- **AI tự đề xuất, không có trong yêu cầu:** thêm thông số "số bước thử" để cùng seed ra cùng kết quả; lệch độ kín dưới 5% không tính; giờ màn làm tròn tới 5 giây; mũi tên khóa chặn nhau thì báo lỗi.
- **AI đã kiểm tra:** 86/86 test EditMode đạt; đo thử: mẫu giống màn 1-5 và thông số mặc định đều ra 4 phương án đúng hẳn số mũi tên, chuỗi chặn, số đi được ngay, mỗi lần chạy 46-530 ms; console không lỗi. Test dừng sớm lúc đầu hỏng vì màn nhỏ đạt mục tiêu ngay, đã đổi sang mục tiêu không đạt được.
- **Chưa kiểm tra:** chưa có form nên chưa chạy từ giao diện; chưa chơi thử màn do bộ sinh tạo.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 24. Tool thiết kế màn, bước 5: form tự tạo (17/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Unity CLI
- **Yêu cầu đã đưa:** "Làm bước 5"
- **AI đã làm** (trong `Assets/_Game/Editor/`):
  - `LevelEditorWindow.Generator.cs` (mới): tab "Tạo tự động" ở cột phải; form đủ thông số, ô sai tô đỏ kèm lý do và khóa nút Tạo; nhớ lần nhập gần nhất (`EditorPrefs`); "Về mặc định"; "Mẫu nhanh" gồm "Giống màn/…" từ các file màn và mẫu riêng (lưu, dùng lại, xóa); thanh tiến độ có Hủy; danh sách phương án dạng hình nhỏ kèm số đo, nhấn để nạp vào bảng (có Undo)
  - `LevelEditorWindow.Tools.cs`, `GridCanvas.cs`: khóa mũi tên (ô Khóa và phím L), ổ khóa vẽ trên mũi tên khóa, vẽ hình nhỏ cho phương án
- **AI tự đề xuất, không có trong yêu cầu:** nạp phương án thì thành màn mới chưa lưu (Lưu sẽ hỏi tên, không ghi đè file đang mở); tùy chọn "Seed mới mỗi lần tạo"; nút "Theo bảng đang sửa"; có mũi tên khóa thì bắt giữ kích thước bảng; chọn mẫu "Giống màn" giữ phần "Chạy" đang dùng.
- **AI đã kiểm tra:** giả lập trong cửa sổ: tạo màn 8×10 từ form ra 4 phương án khớp hết mục tiêu; nạp phương án, nhấn Delete bỏ một mũi tên, vẫn hợp lệ; lưu ra file nháp, đọc lại giống hệt, rồi xóa file thử; khóa a3, tạo lại, cả 4 phương án giữ nguyên a3; nhập 40 mũi tên thì ô tô đỏ và nút Tạo bị khóa. Chụp cửa sổ từng bước. 86/86 test EditMode đạt; console không lỗi; cảnh không bị đánh dấu.
- **Lỗi AI tự gây ra rồi sửa:** tiêu đề danh sách phương án quá dài làm cột phải tràn (cho xuống dòng); ổ khóa vẽ bằng cung tròn gần như không thấy (vẽ lại bằng hình chữ nhật).
- **Chưa kiểm tra:** hộp thoại Lưu thành và nút Hủy trên thanh tiến độ cần bấm tay; người dùng chưa thử form.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 25. Tool thiết kế màn, bước 6: hiển thị phụ và Chơi thử (17/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Unity CLI
- **Yêu cầu đã đưa:** "Làm bước 6"
- **AI đã làm:**
  - `Editor/LevelEditorWindow.Analysis.cs` (mới):
    - Hai ô bật tắt "Đi được ngay" và "Đường chặn" trên bảng.
    - Thanh "Thứ tự gỡ": ◀ ▶ và thanh kéo, bảng ẩn dần các mũi tên đã gỡ, mũi tên gỡ kế tiếp có bóng xám. Lúc đang xem thì bảng chỉ để xem; sửa màn thì thanh về 0.
    - Bảng "So sánh các màn": số mũi tên, chuỗi chặn, đi được ngay, giây mỗi mũi tên; chuỗi chặn ngắn hơn màn liền trước thì tô đỏ.
    - Nút "Chơi thử" ở đầu cột phải: ghi màn ra `Temp/ArrowOut/playtest.json`, mở scene Game nếu chưa mở, vào Play Mode.
  - `Editor/GridCanvas.cs`: vẽ viền đen trắng cho mũi tên đi được ngay, đường đỏ từ đầu mũi tên tới ô vướng đầu tiên, ẩn mũi tên đã gỡ.
  - `Scripts/Game/GameController.cs` (sửa nhỏ, đã duyệt ở bước lập kế hoạch): phần đọc khóa `EditorPrefs` bọc trong `#if UNITY_EDITOR`; khóa chỉ dùng một lần. Lúc chơi thử, thắng không ghi tiến độ, "Chơi lại" mở lại đúng màn thử.
  - `Tests/PlayMode/GameSceneTests.cs`: thêm test `PlayTest_OpensLevelDirectly_WithoutTouchingProgress`.
- **AI tự đề xuất, không có trong yêu cầu:** khóa sửa bảng khi đang xem thứ tự gỡ; tô đỏ chuỗi chặn giảm trong bảng so sánh; nút đổi thành "Dừng chơi thử" khi đang Play; test PlayMode mới.
- **AI đã kiểm tra:** chụp cửa sổ với level_04 ở bước 0 và bước 5 của thanh thứ tự gỡ. Bấm Chơi thử bằng script: vào Play Mode, tiêu đề "Chơi thử: Nối đuôi", không qua menu. Lần đầu thua vì hết giờ trong lúc chờ; "Chơi lại" mở lại đúng màn thử, chơi theo gợi ý thì thắng với 3 tim, bảng thắng có "Chơi lại" thay vì "Màn tiếp". Test: 86/86 EditMode, 17/17 PlayMode; console không lỗi; cảnh không bị đánh dấu.
- **Lỗi AI tự gây ra rồi sửa:** viền xanh trùng màu mũi tên xanh lá; nút bật tắt kiểu thanh công cụ không nhìn ra đang bật; bóng mũi tên kế tiếp loang chỗ chồng; dòng rê chuột vẫn hiện mũi tên đã gỡ.
- **Chưa kiểm tra:** hộp hỏi lưu scene khi bấm Chơi thử lúc đang mở scene khác; người dùng chưa tự bấm thử.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 26. Vàng và shop booster (18/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Unity CLI; script Python do AI viết để vẽ icon và tạo âm thanh (không nằm trong dự án)
- **Yêu cầu đã đưa:** "lên plan thêm vàng cho game, thắng 1 level sẽ thưởng vàng, vàng dùng để mua booster trong shop", rồi "Đồng ý, làm đi". Khi được hỏi: vàng ghi theo từng màn; bản chính thức không cho chơi lại màn đã thắng; shop mở ở menu và trong màn; bán lẻ và bán gói rẻ hơn.
- **AI đã làm:**
  - `Scripts/Core/Wallet.cs`, `ShopOffer.cs` (mới): ví vàng; một món hàng (booster, số cái, giá); mua thì trừ vàng và cộng booster, thiếu vàng thì không đổi gì.
  - `Scripts/Data/Gold.cs` (mới): lưu vàng bằng PlayerPrefs.
  - File màn có trường `gold`; màn 1-5 thưởng 10/15/20/25/30. `LevelWriter`, `LevelValidator` và ô "Gold" trong cửa sổ Thiết kế màn hiểu trường này; màn không ghi thì lấy `defaultLevelGold` trong GameConfig.
  - `GameConfig`: thêm `startGold`, `defaultLevelGold` và danh sách món trong shop (Gợi ý, Dừng giờ: 1 cái 25 vàng, 5 cái 100 vàng).
  - `GameController`: chỉ trao vàng ở lần thắng đầu của mỗi màn, chơi thử từ Level Editor không được vàng. Hết Gợi ý hoặc Dừng giờ thì bấm nút sẽ mở shop, đồng hồ dừng trong lúc mở shop.
  - Giao diện: `GoldCounter` (ô vàng đếm dần), `ShopPanel` và `ShopRow` (prefab mới). Menu có thêm nút Shop và ô vàng; HUD có ô vàng ở góc trên. Bảng thắng có dòng "+10" kèm đồng xu. Các nút được dựng bằng script.
  - Hình `icon_coin.png` và `icon_shop.png` vẽ bằng Pillow; `buy.wav` tổng hợp từ sóng sin.
  - Menu Editor "Add 100 Gold" và "Reset Gold" để thử.
- **AI tự đề xuất, không có trong yêu cầu:** bấm ô vàng cũng mở shop; mở shop thì đồng hồ dừng; âm thanh khi mua; ô vàng đếm dần khi số vàng đổi.
- **AI đã kiểm tra:** test EditMode cho ví, mua hàng và trường `gold`; test PlayMode: thắng lần đầu được đúng vàng của màn, thắng lại không được thêm, chơi thử không được vàng, mua ở shop trừ đúng vàng và cộng đúng booster, nút không đủ vàng bị khóa, hết booster thì bấm nút mở shop và đồng hồ đứng. 147/147 EditMode, 21/21 PlayMode; console không lỗi. Đã xem ảnh chụp menu, shop, bảng thắng và HUD ở 9:16, 9:20, 3:4.
- **Lỗi AI tự gây ra rồi sửa:** số vàng trên menu sát vào đồng xu (nới rộng ô vàng); hình túi shop lần đầu trông như ổ khóa (vẽ lại); một test ban đầu không vào đúng chế độ chơi thử.
- **Chưa kiểm tra:** người thật bấm thử; nghe thử âm mua; độ cân bằng giá so với vàng thưởng.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 27. README, bảng nhật ký, hạ hàng nút trên cùng, plan Meshy (18/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Unity CLI; script Python do AI viết để đo độ khó màn (không nằm trong dự án)
- **Yêu cầu đã đưa:** "cho tôi các yêu cầu từ file pdf mà tôi chưa làm", rồi "làm số 3 và số 4, lên thêm plan để thay thế các asset bạn tự tạo bằng meshy tự làm không cần đưa ảnh rồi nhờ tôi chọn, hạ phần ui back heart coin setting xuống nhẹ 1 chút để cân đối"
- **AI đã làm:**
  - `README.md` (mới): trả lời 4 câu của đề, bảng số đo 5 màn, nguồn tài nguyên. Câu 1 và câu 4 là nháp, người làm bài cần viết lại bằng ý mình.
  - Bảng tóm tắt 11 dòng ở đầu file này, theo mẫu của đề.
  - `Prefabs/UI/Hud.prefab`: Back, thẻ giờ, thẻ tim, Cài đặt hạ 24 đơn vị; tên màn và thẻ gợi ý hạ theo. `Prefabs/UI/LevelMenu.prefab`: hàng Shop, vàng, Cài đặt hạ 24 đơn vị.
  - `Scripts/Game/GameController.cs`: `BoardTopWithTip` từ 0,79 xuống 0,78 để bảng không chạm thẻ gợi ý đã hạ.
  - `Docs/MESHY-ASSETS-PLAN.md` (mới): plan thay 15 hình bằng Meshy, chưa tạo ảnh nào.
- **AI tự đề xuất, không có trong yêu cầu:** hạ cả hàng nút ở menu, không chỉ trong màn chơi; dời tên màn và thẻ gợi ý theo; đổi `BoardTopWithTip`.
- **AI đã kiểm tra:** số đo trong README khớp bộ kiểm tra màn trong Unity (chuỗi chặn 3, 4, 7, 10, 13; đi được ngay 2, 2, 3, 3, 4); chụp menu, màn 1, màn 5 ở 9:16 sau khi sửa; console không lỗi.
- **Chưa kiểm tra:** tỉ lệ 9:20 và 3:4; chưa chạy test PlayMode về bố cục.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 28. Thay icon bằng Meshy, chạy lại test, rà UI, commit và push (18/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Meshy (meshy.ai) text-to-image, model `nano-banana-2`; Unity CLI; script Python (Pillow) do AI viết (`Screenshots/meshy/process.py`, không nằm trong dự án)
- **Yêu cầu đã đưa:** "lên thêm plan để thay thế các asset bạn tự tạo bằng meshy tự làm không cần đưa ảnh rồi nhờ tôi chọn", rồi duyệt plan gồm: chạy test và tự sửa lỗi, tự rà thẩm mỹ và bố cục, commit hết vào một nhánh, push lên GitHub; "nhớ bổ sung có sử dụng meshy để tạo asset ở readme".
- **AI đã làm:**
  - Tạo 13 ảnh bằng Meshy (78 credit). Câu phong cách dùng chung cho icon: "chunky 3D toy made of pure white glossy plastic, monochrome, soft studio lighting with gentle light-grey shading, rounded bevelled edges, simple bold silhouette, single object, centered, front view, no text, plain solid dark navy background", bật xóa nền. Đồng xu dùng nhựa vàng; nền màn chơi là phòng đồ chơi pastel xanh nhạt, tỉ lệ 9:16.
  - Xử lý bằng Pillow: xóa phần nền xanh đậm còn sót (lỗ giữa bánh răng), chuyển 10 icon sang thang xám với vùng tối nhất 62% để Unity vẫn tô màu được (tim đỏ/xám, nút mực/trắng), cắt và đặt cùng cỡ, cùng vị trí như icon cũ, ghi đè file cũ nên prefab không phải nối lại. Đồng xu tăng sáng 17%; nền màn chơi trộn 20% với màu nền cũ cho dịu.
  - Thay 12 file trong `Assets/_Game/Art/UI/`: `icon_back`, `icon_gear`, `icon_pause`, `icon_shop`, `icon_close`, `icon_music`, `icon_sound`, `heart`, `icon_heart_broken`, `icon_snow`, `icon_coin`, `background`.
  - Test `SolveOrderTests.ShippedLevels_MatchPlannedChains` hỏng vì 5 màn đã được soạn lại nhưng bảng trong `PLAN.md` còn số cũ (3, 5, 6, 14, 18). Sửa test và bảng theo màn hiện tại (3, 4, 7, 10, 13).
  - README: thêm dòng công cụ AI có Meshy, liệt kê file nào tạo bằng Meshy, file nào vẫn vẽ bằng Pillow.
  - Gộp nhánh `ui-prefab` vào `main` (tiến thẳng, không ghi đè lịch sử), commit toàn bộ, push `main`; bỏ `Screenshots/`, `AgentScripts/` khỏi git.
- **Giữ hình cũ:** `icon_clock` (bản Meshy khi tô màu mực thành khối tròn đặc, không thấy kim); `icon_trophy`, `icon_bulb` (lệnh tạo ảnh bị chế độ quyền của Claude Code chặn).
- **AI tự đề xuất, không có trong yêu cầu:** cách chuyển thang xám để giữ màu tô; giữ đồng hồ cũ; làm dịu nền; sửa test theo màn thay vì sửa màn theo test.
- **AI đã kiểm tra:** 176/176 test EditMode và PlayMode đạt; console không lỗi; chụp menu, màn 1, màn 5, tạm dừng, thắng, thua, shop, Cài đặt ở 9:16, 9:20 và 3:4. Không có chữ hay nút chồng nhau, tràn mép; bảng không chạm thẻ gợi ý hay nút booster.
- **Chưa kiểm tra:** người thật xem icon mới trên điện thoại; bản build mới.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 29. Đổi icon shop (18/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Meshy text-to-image, model `nano-banana-pro` (9 credit); Unity CLI; Pillow
- **Yêu cầu đã đưa:** "đổi cho tôi icon shop". Khi được hỏi: hình gian hàng có mái che, có màu nổi bật, dùng `nano-banana-pro`.
- **Prompt:** "Game UI icon of a small market stall shop: a striped awning in bright red and white on top, a warm orange-yellow wooden counter below, chunky 3D toy made of glossy plastic, soft studio lighting with gentle shading, rounded bevelled edges, simple bold silhouette readable at small size, single object, centered, front view, no text, no people, plain solid dark navy background", tỉ lệ 1:1, bật xóa nền.
- **AI đã làm:**
  - Ghi đè `Assets/_Game/Art/UI/icon_shop.png` (cắt sát hình, thu về 160×160, giữ `.meta` nên GUID không đổi).
  - `Prefabs/UI/LevelMenu.prefab`: màu tô của icon trên nút Shop đổi từ xanh mực sang trắng để icon giữ màu thật.
  - Theo yêu cầu tiếp "nền trùng màu với cài đặt": nền nút Shop đổi từ vàng sang xanh, lấy màu đo trên nút Cài đặt (mặt nút 70,144,216; đế 23,78,159).
- **AI đã kiểm tra:** chụp menu trong Play Mode, icon hiện rõ trên nút Shop vàng; console không lỗi.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 30. Bảng chiến thắng theo ảnh mẫu (18/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Meshy text-to-image, model `nano-banana-2` (5 ảnh, 30 credit); Unity CLI; Pillow
- **Yêu cầu đã đưa:** "plan chỉnh ui khi chiến thắng giống ảnh tôi gửi" kèm ảnh bảng thắng mẫu (dải băng "Level 6", "Perfect!", "Rewards:", đống xu 20, nút Continue xanh lá, nút X đỏ). Khi được hỏi: tạo hình bằng Meshy; lời khen đổi theo số tim; màn đã thắng thì ẩn phần thưởng; bỏ dòng "Còn x giây và y tim". Rồi "Bắt đầu làm".
- **Prompt (chung phong cách):** "Mobile casual puzzle game UI asset: ... Glossy rounded 3D plastic cartoon style, soft lighting, straight front view, no text, clean isolated", bật xóa nền. Năm hình: khung vuông xanh viền dày có đinh tán, dải băng cam có đuôi hai bên, nút tròn đỏ dấu X trắng, nút dài xanh lá không chữ, đống đồng xu vàng có ngôi sao.
- **AI đã làm:**
  - `Docs/WIN-PANEL-PLAN.md` (mới): plan và các lựa chọn đã chốt.
  - Pillow: cắt sát hình, bỏ điểm nhiễu ở nền, thu nhỏ. Khung: xóa đinh tán giữa các cạnh, làm phẳng dải cạnh và phần giữa để kéo giãn 9-slice không bị vệt. Thêm 5 file `Art/UI/win_frame`, `win_ribbon`, `win_close`, `button_green`, `win_coins` (khung, dải băng, nút xanh cắt 9-slice).
  - `Scripts/Game/WinPanel.cs` (mới) và `Prefabs/UI/WinPanel.prefab` (dựng bằng script `AgentScripts/BuildWinPanel.cs`): dải băng tên màn, lời khen, "Phần thưởng:", đống xu với số vàng đếm từ 0, nút "Tiếp tục", nút X về Menu. Khung nảy lên, dải băng rơi xuống, đống xu nảy. Không được vàng thì ẩn phần thưởng và khung ngắn lại.
  - `GameController.cs`: gọi `WinPanel` khi thắng; lời khen: không mất tim "Hoàn hảo!", mất 1 "Tuyệt vời!", hơn nữa "Tốt lắm!"; màn cuối "Phá đảo!" và nút "Chơi lại"; nút Back của Android trên bảng thắng về Menu.
  - `Hud.cs`, `Hud.prefab`: bảng thông báo chung chỉ còn cho thua, tạm dừng, thoát; bỏ dòng vàng thưởng cũ.
  - `vi.txt`, `GameText.cs`: thêm `win.perfect`, `win.great`, `win.good`, `win.rewards`, `button.continue`; bỏ `win.title`, `win.message`, `button.next`; số vàng hiện "20" thay vì "+20" như ảnh mẫu.
  - `GameSceneTests.cs`: các test thắng chuyển sang `WinPanel`, thêm kiểm tra lời khen và ảnh chụp bảng thắng không có vàng.
- **Sửa lần 2:** "đang bị sáng quá so với màu game", "nhìn màu sắc của game đối chiếu lại". AI đọc màu trong các prefab (nút xanh dương #2F6FED/#1E4DB0, nút Mua xanh lá #2FA36B/#1F7A4E, cam #F08A2E/#B9631A, đỏ #E5484D/#AE2D33, chữ #24304F) rồi dùng Pillow ánh xạ độ sáng của khung, dải băng, nút xanh, nút X sang đúng các màu này, giữ khối 3D. Đống xu giữ nguyên vì đã gần độ sáng `icon_coin`. Viền chữ đổi sang #24304F, cam sẫm và xanh lá sẫm. Sửa thêm: 5 hình Meshy có alpha 247–254 nên thấy mờ bảng chơi phía sau, đã đặt lại thành đục hẳn.
- **Sửa lần 3:** "màu đang bị nhạt, làm lại cho nó tươi hơn giống các game hybrid casual". AI gửi ảnh so sánh 3 mức tươi; người làm bài chọn mức A (độ đậm màu ×1,35, tương phản ×1,08, sáng ×1,04) cho khung, dải băng, nút X, đống xu, và đổi nút Tiếp tục sang xanh chuối (chọn trong 3 màu xanh: lá cỏ, chuối, ngọc). Viền chữ trên nút đổi sang xanh chuối sẫm #2F6E0C.
- **AI tự đề xuất, không có trong yêu cầu:** tách bảng thắng thành prefab riêng; nút X về Menu; màn cuối vẫn hiện "Phá đảo!"; bỏ dấu "+" trước số vàng.
- **AI đã kiểm tra:** biên dịch sạch; 22/22 test PlayMode `GameSceneTests` đạt; console không lỗi; chụp bảng thắng có vàng (9:16, 9:20) và không vàng (9:20).
- **Chưa kiểm tra:** test EditMode (không đổi code lõi); xem trên điện thoại thật.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 31. Thay hình bàn tay hướng dẫn (18/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Meshy text-to-image, model `nano-banana-2` (2 ảnh, 12 credit); Unity CLI; Pillow
- **Yêu cầu đã đưa:** "phần bàn tay chỉ ở màn hướng dẫn bị lỗi", rồi "hình ảnh phần bàn tay bị lỗi". Khi được hỏi: tạo ảnh bằng Meshy, kiểu găng tay trắng, model `nano-banana-2`.
- **Nguyên nhân:** bàn tay cũ vẽ bằng code, ghép từ 4 khối tròn nên ngón cái thành một cục méo, lòng bàn tay lồi lõm.
- **Prompt:** "Mobile casual puzzle game tutorial pointer: a cartoon white glove hand with the index finger pointing straight up, other fingers curled into the palm, thumb tucked on the side, thick dark navy outline, glossy rounded 3D plastic cartoon style, soft lighting with gentle light-grey shading, simple bold silhouette readable at small size, single object, centered, straight front view, no wrist cuff details, no text, clean isolated on plain solid light blue background", tỉ lệ 1:1, bật xóa nền.
- **AI đã làm:**
  - Pillow: cắt sát hình, đặt phần thân đục hẳn, thu về 165×256. Thêm `Art/UI/guide_hand.png`, nhập dạng Sprite với pivot ở đầu ngón trỏ.
  - `GameConfig.cs`, `GameConfig.asset`: thêm `guideHand` (ảnh bàn tay) và `guideHandHeight` (cao 1,6 ô).
  - `Effects.cs`: `GuideHand` dùng ảnh mới, nghiêng 20°, nhấp nhô dọc theo ngón trỏ. `Shapes.cs`: bỏ code vẽ bàn tay cũ.
- **Sửa lần 2:** "bàn tay lật úp", "ý tôi là lòng bàn tay úp vào trong phong cách đơn giản giống game casual". Ảnh đầu nhìn thấy lòng bàn tay (ngón cái vắt ngang các ngón gập). Tạo lại với prompt nhìn từ mu bàn tay: "Simple casual mobile game tutorial pointer icon: a cartoon white glove hand seen from the BACK of the hand (palm facing away from the viewer, toward the screen), index finger pointing straight up, the other three fingers folded down showing only their rounded knuckles, thumb tucked behind on the side, small simple cuff at the wrist, smooth clean flat cartoon shading with one soft shadow tone, thick dark navy outline, ...". Chế độ xóa nền của Meshy làm phần trắng bên trong gần như trong suốt; Pillow tô lại phần bên trong viền cho đục và tô viền ngoài cùng màu xanh đậm để không có quầng trắng. Ghi đè `guide_hand.png`, giữ `.meta`.
- **AI đã kiểm tra:** biên dịch sạch; console không lỗi; test PlayMode `Guide_PointsAtRightArrows_ThenLeaves` đạt; chụp màn 1 ở 9:20, ngón trỏ chỉ đúng mũi tên cam (cả hai bản ảnh).
- **Chưa kiểm tra:** xem trên điện thoại thật.
- **Người kiểm tra / sửa:** _(chưa điền)_

## 32. Hiệu ứng booster (18/12/2026)

- **Công cụ:** Claude Code, model Claude Opus 5.5; Unity CLI; Pillow (phóng to ảnh chụp để xem)
- **Yêu cầu đã đưa:** "plan hiệu ứng cho booster, tôi thấy hiệu ứng hint quá rõ ràng". Khi được hỏi: Gợi ý dùng vệt sáng chạy dọc, màu vàng nhạt; Dừng giờ thì đóng băng đồng hồ, hình băng vẽ bằng code; nút booster nảy khi bấm. Rồi "Duyệt, làm luôn".
- **AI đã làm:**
  - `Docs/BOOSTER-FX-PLAN.md` (mới): plan và các lựa chọn đã chốt.
  - `ArrowView.cs`: bỏ viền vàng dày quanh mũi tên được gợi ý. Thay bằng vệt sáng vàng nhạt nằm trong thân, chạy từ đuôi ra đầu theo đường bay (tự rẽ theo khúc), đầu mũi tên lóe nhẹ khi vệt chạy tới, nghỉ rồi chạy lại. Vệt dùng màu đặc pha với màu mũi tên để chỗ rẽ không bị đốm sáng.
  - `GameConfig.cs`: thêm `hintShineLength`, `hintShineSpeed`, `hintShinePause`, `hintShineAlpha`. `Palette.cs`: màu gợi ý đổi sang vàng nhạt #FFE58A. `BoardView.cs`: bỏ layer `Glow` không còn dùng.
  - `Shapes.cs`: thêm sprite `Frost` (9-slice, mép băng mờ dần vào giữa, tinh thể sáu cánh ở bốn góc).
  - `Hud.cs`: khi dừng giờ, lớp băng hiện ra và nảy trên thẻ đồng hồ, "thở" nhẹ khi đang dừng; hết giờ dừng thì 6 mảnh băng văng ra, rơi và mờ đi. Vào màn mới thì xóa băng ngay. Thêm `Punch` cho nút nảy.
  - `GameController.cs`: nút Gợi ý và Dừng giờ nảy khi bấm (cả lúc hết lượt và mở shop).
- **Sửa lần 2:** "khi dùng hint phần đầu mũi tên được gợi ý sẽ có 1 đường thẳng chỉ hướng nó đi". Khi được hỏi: nét liền, chạy tới mép bảng, cùng màu mũi tên. `ArrowView.cs`: thêm nét mảnh (40% độ dày thân), màu mũi tên pha trắng 35%, nằm dưới mũi tên, từ đầu mũi tên theo đường thoát; ẩn khi mũi tên bay đi. Theo yêu cầu tiếp "đường kẻ chạy hết màn hình game": kéo dài nét ra khỏi màn hình thay vì dừng ở mép bảng. Kiểm tra: biên dịch sạch, test `HintButton_LightsFreeArrow_UntilItLeaves` đạt, xem ảnh chụp màn 1.
- **AI đã kiểm tra:** biên dịch sạch; console không lỗi; 3 test PlayMode `HintButton_LightsFreeArrow_UntilItLeaves`, `FreezeButton_StopsClock_LocksItself_ThenClockRunsAgain`, `EmptyBooster_OpensShop_AndTheClockWaits` đạt; xem ảnh chụp lúc có gợi ý và lúc đang dừng giờ, chỉnh 2 lần cho góc băng khớp góc thẻ và tinh thể không đè chữ.
- **Chưa kiểm tra:** hoạt cảnh băng vỡ và nút nảy chỉ chạy qua test, chưa xem bằng mắt; xem trên điện thoại thật.
- **Người kiểm tra / sửa:** _(chưa điền)_
