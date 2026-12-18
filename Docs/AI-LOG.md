# Nhật ký dùng AI

| Việc | Công cụ | AI làm gì | Bạn phải sửa gì |
|---|---|---|---|
| Lên kế hoạch luật chơi | Claude Code | Viết luật, định dạng JSON, số liệu 5 màn | Bỏ ống, góc, cặp liên kết do AI tự thêm; đổi phạt 3 giây thành 3 tim |
| Luật chơi và kiểm tra màn | Claude Code | Viết luật lõi, bộ kiểm tra màn giải được, test | Bản đầu thiếu giới hạn thời gian |
| Soạn 5 màn | Claude Code, Python | Sinh bố cục theo mục tiêu độ khó | Mũi tên quá to, yêu cầu thon, dài, uốn lượn hơn rồi soạn lại |
| Tool thiết kế màn | Claude Code | Cửa sổ sửa tay, kiểm tra, tự sinh màn, chơi thử | Cảnh luôn bị báo chưa lưu, phải sửa |
| Chỉnh sửa UI | Claude Code, Pillow | Dựng HUD, menu, cài đặt, shop, bảng thắng | UI dựng bằng code không chỉnh tay được, chuyển sang prefab; sửa chữ, bỏ rung |
| Hình ảnh | Meshy, Claude Code | Viết prompt, tạo icon, nền, bàn tay, bảng thắng | Bàn tay vẽ bằng code bị lỗi, đổi sang ảnh Meshy; gửi ảnh mẫu bảng thắng |
| Âm thanh | Claude Code, Python | Tổng hợp tiếng hiệu ứng | Lấy nhạc nền từ dự án cũ Nut Away thay vì để AI tạo |
| Booster, vàng, shop | Claude Code | Gợi ý, Dừng giờ, ví vàng, shop | Booster thành kho của người chơi; vàng chỉ thưởng lần thắng đầu |
| Test tự chơi | Claude Code | Test PlayMode chơi thắng, thua | Cửa sổ Game trắng khi chạy test, phải sửa |
| README | Claude Code | Soạn nháp, đo số liệu độ khó | Xoá ghi chú nháp AI để lại trong bài |
| Build và đăng bản web | Claude Code, Unity CLI, GitHub Actions | Cài module WebGL, script build, khung tự co theo cửa sổ, workflow đăng GitHub Pages | Script xoá nhầm thư mục Docs/ (Windows không phân biệt hoa thường), phải khôi phục; build hết bộ nhớ, phải tắt Unity để build batchmode; chọn build trên máy thay vì để tài khoản Unity trên GitHub |
