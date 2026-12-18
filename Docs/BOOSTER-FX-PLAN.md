# Kế hoạch: hiệu ứng booster

Trạng thái: **đã làm xong** (18/12/2026). Chi tiết ở mục 32 của `AI-LOG.md` · Ngày lập: 18/12/2026

Khác plan một chút: lớp băng dựng bằng code trong `Hud.cs` thay vì thêm vào prefab; vệt sáng dùng màu đặc pha với màu mũi tên thay vì trong suốt.

## Hiện tại

- **Gợi ý**: viền vàng dày (`Palette.Hint`) bọc cả thân và đầu mũi tên, phình/thu theo sin, giữ nguyên tới khi mũi tên thoát
  (`ArrowView.SetHinted`, `glowLine` + `glowHead`, layer `Glow`). Quá lộ: nhìn là thấy ngay, như tô đáp án.
- **Dừng giờ**: chỉ đổi màu thẻ đồng hồ sang `timeCardFrozenColor` và nút đếm ngược (`Hud.PaintClock`, `Hud.SetFreezes`).
- **Nút booster**: bấm không có phản hồi riêng ngoài âm thanh.

## Đã chọn

| Booster | Hiệu ứng mới |
|---|---|
| Gợi ý | Vệt sáng chạy dọc mũi tên, từ đuôi ra đầu theo hướng bay, lặp lại |
| Dừng giờ | Thẻ đồng hồ đóng băng: phủ băng lúc bắt đầu, vỡ ra khi hết giờ dừng |
| Nút booster | Nút nảy (co lại rồi bật ra) khi bấm |

## 1. Gợi ý: vệt sáng chạy dọc

**Bỏ** viền dày (`glowLine`, `glowHead`, `GlowRatio`, `PulseRatio`).

**Thêm** một vệt sáng ngắn nằm trên thân mũi tên:
- Một `Strip` mới tên `Shine`, layer `Arrow + 2` (trên thân và đầu), màu vàng nhạt, alpha ~0.7,
  rộng bằng ~60% nét thân (nằm gọn bên trong, không lòi ra ngoài như viền cũ).
- Dài ~0.8 ô, chạy dọc `track` từ đuôi tới đầu bằng hàm `At(s)` sẵn có, nên tự rẽ theo các khúc của mũi dài.
- Hai đầu vệt mờ dần (alpha thấp ở mép) để trông như ánh lướt, không phải đoạn thẳng cứng.
- Tới đầu mũi tên thì đầu tam giác lóe nhẹ (sáng màu lên ~0.15s), rồi nghỉ ~0.6s và chạy lại.
- Tốc độ ~4 ô/giây, mũi dài thì một lượt lâu hơn nhưng vẫn cùng tốc độ.
- Tắt khi mũi tên bắt đầu bay (`Launch` đã gọi `SetHinted(false)`), giữ API `SetHinted` / `IsHinted` để
  `BoardView.ShowHint` và test không phải đổi.

Thông số (độ dài vệt, tốc độ, thời gian nghỉ, alpha) đưa vào `GameConfig` mục Boosters để chỉnh trong Inspector.

## 2. Dừng giờ: đồng hồ đóng băng

Trong prefab `Hud`, trên thẻ đồng hồ (`timeFace`):
- Thêm `Image` con `FrostOverlay` phủ kín thẻ (sprite băng có tinh thể ở góc, mặt giữa trong suốt để vẫn đọc được số giây).
- **Bắt đầu dừng giờ**: lớp băng hiện từ alpha 0 → 1 trong ~0.25s, kèm phóng nhẹ 1.15 → 1 (dùng `Tween.Pop` sẵn có).
  Vài đốm lấp lánh nhỏ trên thẻ (tùy chọn, nếu kịp).
- **Đang dừng**: lớp băng đứng yên, có thể "thở" alpha rất nhẹ.
- **Hết giờ dừng**: băng vỡ: 4–6 mảnh nhỏ (Image) văng ra xa thẻ, rơi xuống và mờ dần trong ~0.4s; lớp phủ tắt ngay.
- `Hud` theo dõi chuyển trạng thái `frozen` false→true / true→false trong `SetClock` để bật hai hoạt cảnh này.
- Giữ nguyên màu `timeCardFrozenColor` như hiện tại (băng nằm trên màu đó).

**Hình**: lớp băng và mảnh băng sinh bằng code (như `Shapes`), không cần file ảnh.

## 3. Nút booster nảy khi bấm

- Khi bấm nút Gợi ý hoặc Dừng giờ (kể cả lúc hết lượt và mở shop): nút co 0.9 rồi bật 1.08 → 1 trong ~0.2s.
- Thêm hàm `Hud.PunchButton(Button)` dùng `Tween`, gọi từ `GameController.ShowHint` / `FreezeClock`.
- Nếu nút bị khóa (đang dừng giờ, `interactable = false`) thì không nảy.

## Các file sẽ đổi

- `Scripts/Game/ArrowView.cs`: bỏ viền, thêm vệt sáng.
- `Scripts/Game/BoardView.cs`: có thể bỏ layer `Glow` nếu không còn dùng.
- `Scripts/Game/GameConfig.cs`: thông số vệt sáng.
- `Scripts/Game/Hud.cs` + `Prefabs/UI/Hud.prefab`: lớp băng, mảnh vỡ, nảy nút.
- `Scripts/Game/GameController.cs`: gọi nảy nút.
- `Docs/AI-LOG.md`: ghi lại phiên.

## Kiểm tra

Theo nguyên tắc thay đổi giao diện: compile sạch, vào Play Mode chụp màn hình lúc có gợi ý (vệt sáng ở vài vị trí,
cả mũi tên dài nhiều khúc), lúc vừa dừng giờ và lúc băng vỡ. Chạy riêng các test có chạm tới hint/freeze trong
`GameSceneTests`, không chạy cả bộ.

## Đã chốt thêm

1. **Hình băng**: vẽ bằng code (sprite sinh lúc chạy: viền trắng xanh, vài tinh thể ở góc, mảnh vỡ là đa giác nhỏ), không dùng Meshy.
2. **Màu vệt sáng gợi ý**: vàng nhạt (sáng hơn `Palette.Hint`, giữ nhận diện màu gợi ý cũ).
