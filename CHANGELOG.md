# Nhật ký thay đổi

## 3.1 — 15/12/2026

### Sửa lỗi
- Máy đang ngủ mà mất điện: đoạn thời gian trước khi ngủ bị cộng 2 lần khi mở máy lại.
- Bấm "Hủy" khi Windows hỏi tắt máy làm bộ ghi ngừng hẳn (icon khay biến mất).
- Báo nhầm "Screen Time bị tắt" khi máy mất điện / giữ nút nguồn / đăng xuất.
- Lỗi ghi file giữa chừng có thể làm ghi trùng vài đoạn.
- Bấm ‹ › đổi ngày nhanh lúc đang tải thì bảng vẫn hiện số liệu ngày cũ.
- Bấm icon khay / lối tắt đúng lúc bảng đang đóng thì bảng không mở lên.
- Làm tròn thời gian (2 phút 30 giây hiện "2p" thay vì "3p").

### Khác
- Thêm 30 bài kiểm tra tự động (`tools/test.ps1`).
- Sắp xếp lại thư mục: `src/`, `tests/`, `tools/`, `assets/`, `dist/`.

## 3.0 — 15/12/2026

- Viết lại toàn bộ bằng C#, một file cài duy nhất, không cần Python.
- Bảng nhỏ nằm cố định trên đồng hồ taskbar, giao diện sáng kiểu Windows 11, icon trắng.
- Tab Ngày / Tuần, icon app thật, các lần mở máy.
- Bộ ghi chạy ngầm ~2 MB RAM, ẩn khỏi Alt+Tab / taskbar.
