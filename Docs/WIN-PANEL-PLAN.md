# Kế hoạch: làm lại bảng chiến thắng theo ảnh mẫu

Trạng thái: **đã làm xong** (18/12/2026). 5 hình Meshy đạt ngay lần đầu, tốn 30 credit. Chi tiết ở mục 30 của `AI-LOG.md` · Ngày lập: 18/12/2026

## Ảnh mẫu có gì

Từ trên xuống:

1. **Dải băng tiêu đề màu cam** đè lên mép trên khung, chữ trắng viền nâu: "Level 6".
2. **Nút X đỏ tròn** ở góc phải trên khung.
3. **Khung xanh dương** viền dày sáng hơn, có đinh tán ở góc và cạnh, mặt trong xanh đậm hơn.
4. **"Perfect!"** chữ to, trắng viền xanh đậm.
5. **"Rewards:"** chữ trắng nhỏ.
6. **Đống đồng xu vàng** to, có lấp lánh, kèm **số "20"** to chữ trắng viền đậm, đặt lệch phải đè lên đống xu.
7. **Nút xanh lá to** "Continue", viền xanh đậm.
8. Pháo giấy rơi phía sau (game đã có `Confetti`), HUD mờ phía sau.

## Bảng thắng hiện tại khác gì

Bảng thắng đang dùng chung thẻ với thua/tạm dừng/thoát (`Hud.ShowOverlay`, prefab `Hud` → `Overlay/Card`):
biểu tượng cúp trên đầu, tiêu đề "Chiến thắng!", dòng "Còn x giây và y tim", dòng vàng "+20" nhỏ, hai nút "Màn tiếp" và "Menu".

## Cách làm đề xuất

**Tách bảng thắng thành prefab riêng `WinPanel`** thay vì nhồi thêm vào thẻ chung. Thẻ chung vẫn giữ cho thua/tạm dừng/thoát nên các bảng đó không đổi.

### 1. Hình (cần chọn cách, xem câu hỏi)
Cần các sprite mới: khung xanh có đinh tán (9-slice), dải băng cam (9-slice), nút X đỏ tròn, nút xanh lá, đống đồng xu.

### 2. Prefab `WinPanel`
- `Ribbon` (dải băng + chữ "Màn N"), `Close` (nút X), `Frame` (khung), `Rating` ("Hoàn hảo!"), `RewardsLabel`, `CoinPile` + `Amount`, `Continue` (nút xanh).
- Chữ viền dày dùng `Outline` + `Shadow` của Unity UI (font hiện tại), không đổi font.
- Hiệu ứng: khung nảy vào (`Tween.Pop` như cũ), dải băng rơi xuống sau 0.1 s, đống xu nảy, số vàng đếm từ 0 lên.

### 3. Code
- Script mới `WinPanel.cs`: `Show(levelNumber, rating, gold, onContinue, onClose)`, `Hide()`.
- `GameController.ShowWin()` gọi `WinPanel` thay vì `Hud.ShowOverlay(OverlayKind.Won, ...)`.
  - Nút xanh = **Màn tiếp** (màn cuối: Chơi lại; màn thử của tool: Chơi lại).
  - Nút X = **về Menu**.
- Bỏ `OverlayKind.Won`, `wonLook`, phần vàng thưởng trong `Hud` nếu không còn dùng.
- Thêm chữ vào `Texts/vi.txt`: `win.level`, `win.rating.*`, `win.rewards`, `win.continue`.
- Sửa test PlayMode đang kiểm tra bảng thắng qua `Hud.RewardVisible` / `OverlayTitle` sang `WinPanel`.

### 4. Kiểm tra
Compile sạch, chụp bảng thắng ở 2 tỉ lệ (9:16 và 9:20.5), chạy riêng các test PlayMode về bảng thắng.

## Đã chốt (18/12/2026)

1. **Hình tạo bằng Meshy**: `meshy_text_to_image`, `nano-banana-2`, 5 ảnh (khung, dải băng, nút X, nút xanh lá, đống xu) ≈ 30 credit, mỗi ảnh tạo lại tối đa 1 lần. Khung, dải băng, nút xanh cắt 9-slice để kéo giãn; nút X và đống xu giữ màu gốc, không tô.
2. **Chữ đánh giá đổi theo số tim**: không mất tim = "Hoàn hảo!", mất 1 tim = "Tuyệt vời!", còn lại = "Tốt lắm!".
3. **Màn đã thắng rồi (0 vàng)**: ẩn "Phần thưởng" và đống xu, khung ngắn lại.
4. **Bỏ hẳn** dòng "Còn x giây và y tim" (xóa `win.message` nếu không còn chỗ dùng).
