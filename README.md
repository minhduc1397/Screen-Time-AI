# Screen Time cho Windows

Ứng dụng nhỏ theo dõi **thời gian dùng máy tính** giống Screen Time trên iPhone: máy được mở lúc nào, dùng bao lâu, dùng app gì. Dữ liệu **chỉ lưu trên máy**, không gửi đi đâu.

![icon](icon.png)

## Cài đặt

1. Tải [`dist/ScreenTime-Setup.exe`](dist/ScreenTime-Setup.exe).
2. Chạy file, bấm **Cài đặt**.

App được cài vào `%LOCALAPPDATA%\Programs\ScreenTime`, tạo lối tắt trên Desktop và Start Menu, tự chạy ngầm khi mở máy (icon ở khay hệ thống, cạnh đồng hồ). Gỡ trong **Cài đặt → Ứng dụng → Screen Time**.

Không cần quyền admin, không cần cài thêm gì (dùng .NET Framework 4 có sẵn trong Windows 10/11).

## Tính năng

- **Dạng bảng nhỏ** (320px) nằm cố định ngay trên đồng hồ ở góc phải taskbar, giống bảng lịch của Windows: chỉ có nút tắt, Esc hoặc bấm ra ngoài là đóng, không hiện trong Alt+Tab hay taskbar; bình thường chỉ chạy ngầm.
- **Tab Ngày**: tổng thời gian dùng (biểu đồ vòng theo loại), giờ mở máy, lần dùng gần nhất, thời gian máy bật, danh sách app kèm icon thật (bấm để xem từng phiên và tên cửa sổ), dòng thời gian các lần mở máy.
- **Tab Tuần**: trung bình mỗi ngày, biểu đồ 7 ngày có đường trung bình, app dùng nhiều trong tuần.
- **Chống dùng lén**: cảnh báo khi bộ ghi bị tắt trong lúc máy vẫn bật; lịch sử bật / tắt / ngủ của máy lấy từ nhật ký Windows nên vẫn có cả những ngày trước khi cài.
- **Nhẹ**: bộ ghi chạy ngầm ưu tiên thấp, chế độ tiết kiệm điện (EcoQoS), khoảng 2 MB RAM.

## Cấu trúc

| File | Nội dung |
|---|---|
| `src/App.cs` | Khởi động, cài đặt / gỡ cài đặt |
| `src/Tracker.cs` | Bộ ghi chạy ngầm (2 giây/lần) + icon khay hệ thống |
| `src/Data.cs` | Đọc dữ liệu đã ghi và nhật ký bật/tắt máy của Windows |
| `src/View.cs` | Giao diện (vẽ tay bằng WinForms/GDI+, kiểu Windows 11 sáng) |
| `make_icon.py` | Vẽ icon (`icon.ico`, `icon.png`) bằng Python thuần |
| `build.ps1` | Đóng gói thành `dist/ScreenTime-Setup.exe` |

Dữ liệu lưu ở `%LOCALAPPDATA%\Programs\ScreenTime\data\yyyy-MM-dd.tsv` (mỗi dòng: bắt đầu, kết thúc, trạng thái, loại, exe, tên app, tiêu đề cửa sổ).

## Tự build

```powershell
.\build.ps1
```

Cần Python 3 (chỉ để vẽ icon) và `csc.exe` của .NET Framework 4 (có sẵn trong Windows).
