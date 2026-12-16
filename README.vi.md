<p align="center"><img src="assets/icon.png" width="96" alt="Screen Time"></p>

<p align="center"><a href="README.md">English</a> · <b>Tiếng Việt</b></p>

<h1 align="center">Screen Time cho Windows</h1>

<p align="center">Xem máy tính được mở lúc nào, dùng bao lâu, dùng app gì — giống Screen Time trên iPhone.<br>
Một file cài duy nhất, chạy ngầm rất nhẹ, dữ liệu chỉ nằm trên máy.</p>

---

## Tải và cài đặt

1. Tải [**`dist/ScreenTime-Setup.exe`**](dist/ScreenTime-Setup.exe) (~900 KB).
2. Chạy file → bấm **Cài đặt**.

- Không cần quyền admin, không cần cài thêm gì (dùng .NET Framework 4 có sẵn trong Windows 10/11).
- Cài vào `%LOCALAPPDATA%\Programs\ScreenTime`, tạo lối tắt trên Desktop và Start Menu, tự chạy ngầm khi mở máy.
- Gỡ: **Cài đặt → Ứng dụng → Screen Time → Gỡ cài đặt**.
- Cập nhật: chạy file Setup mới, bấm **Cập nhật** (giữ nguyên dữ liệu).

## Cách dùng

Bấm icon Screen Time ở khay hệ thống (cạnh đồng hồ) hoặc lối tắt trên Desktop → một bảng nhỏ hiện ngay trên đồng hồ.

| Tab | Nội dung |
|---|---|
| **Ngày** | Tổng thời gian dùng (vòng tròn theo loại: học/làm việc, web, giải trí, game…), giờ mở máy, lần dùng gần nhất, máy đã bật bao lâu, số lần mở máy · danh sách app kèm icon (bấm vào app để xem từng phiên và tên cửa sổ) · các lần mở máy |
| **Tuần** | Trung bình mỗi ngày, biểu đồ 7 ngày có đường trung bình (bấm cột để xem ngày đó), app dùng nhiều trong tuần |

- Đổi ngày: nút **‹ ›** hoặc phím **← →**; bấm vào chữ ngày để về hôm nay.
- Đóng: nút **✕**, phím **Esc** hoặc bấm ra ngoài. Bảng không hiện trong Alt+Tab / taskbar; bộ ghi vẫn chạy ngầm.
- Góc trên bên phải bảng, cạnh nút ✕: nút chọn **ngôn ngữ** (ví dụ **VI ▾**) và nút **sáng / tối** (mặt trăng / mặt trời). App nhớ lựa chọn của bạn.
- Có 7 ngôn ngữ: Tiếng Việt, English, 中文, 日本語, 한국어, Español, Français. Mặc định tự chọn: máy có cài tiếng Việt thì hiện tiếng Việt, không thì theo ngôn ngữ Windows. Đổi được cả trong menu icon khay.
- Chuột phải icon khay → **Tắt hẳn Screen Time** để ngừng ghi.

### Tíc — trợ lý phân tích AI

Đầu mỗi tab có **Tíc**, một chiếc đồng hồ báo thức nhỏ, đưa ra 1–2 nhận xét (bấm vào để xem thêm). Tíc **tự học thói quen dùng máy** từ tối đa 28 ngày gần nhất rồi so với ngày đang xem:

- Ngay từ ngày đầu: hôm nay **chủ yếu làm gì**, khen khi phần lớn là học / làm việc hoặc có nghỉ xen kẽ, nhắc nhẹ nghỉ ngơi khi game chiếm phần lớn.
- Máy bị dùng vào **khung giờ lạ**, tức giờ mà bình thường ít khi có ai dùng (học xác suất dùng máy theo từng giờ, ngày thường và cuối tuần tính riêng).
- Hôm nay dùng **nhiều hơn / ít hơn** mọi khi, so ở **cùng thời điểm trong ngày**.
- App bỗng dùng **gấp nhiều lần** bình thường, hoặc app **lần đầu** xuất hiện.
- Lời khuyên nhẹ: dùng khuya, ngồi liền quá lâu nên nghỉ mắt.
- Tab Tuần: so với tuần trước, khung giờ hay dùng nhất, ngày dùng nhiều nhất.

Nét mặt Tíc đổi theo nhận xét (vui, bình thường, ngạc nhiên, buồn ngủ, đang suy nghĩ). Mọi phép tính chạy **ngay trên máy**: không cần mạng, không gửi dữ liệu đi đâu. Từ ngày thứ 3, Tíc bắt đầu so sánh với mọi khi; càng gần 7 ngày càng chuẩn.

### Chống dùng lén

- Nếu Screen Time bị tắt (Task Manager) trong lúc máy vẫn bật, tab Ngày hiện cảnh báo đỏ kèm khoảng thời gian.
- Không báo nhầm khi máy được tắt, cho ngủ, đăng xuất, mất điện hay khởi động lại.
- Lịch sử bật / tắt / ngủ của máy lấy từ nhật ký Windows, nên có cả những ngày trước khi cài.

### Giới hạn

- Chỉ ghi tài khoản Windows đã cài app. Người dùng tài khoản khác trên cùng máy sẽ không được ghi.
- Người có quyền admin vẫn có thể gỡ app hoặc xóa thư mục dữ liệu.

## Nhẹ

| | RAM | CPU |
|---|---|---|
| Bộ ghi chạy ngầm | ~2 MB | ~0,01% (ưu tiên thấp, chế độ tiết kiệm điện EcoQoS) |
| Bảng xem (chỉ khi mở) | ~45 MB | 0 khi không thao tác |

## Cấu trúc mã nguồn

```
src/
  App.cs        Khởi động, cài đặt / gỡ cài đặt, đường dẫn
  Lang.cs       Ngôn ngữ: tự chọn + bảng dịch
  Tracker.cs    Bộ ghi chạy ngầm (2 giây/lần) + icon khay hệ thống
  Audio.cs      App phía trước có đang phát tiếng không (xem video / tay cầm vẫn tính là dùng)
  Data.cs       Đọc dữ liệu đã ghi + nhật ký bật/tắt máy của Windows
  Insights.cs   Phân tích AI: tự học thói quen, tìm điều khác thường, lời khuyên
  View.cs       Giao diện bảng (WinForms + GDI+ vẽ tay, kiểu Windows 11 sáng) + linh vật Tíc
tests/
  Tests.cs      Kiểm tra tự động phần ghi / đọc dữ liệu và phân tích (48 bài, có bài soát chữ nào chưa dịch)
tools/
  build.ps1     Đóng gói thành dist/ScreenTime-Setup.exe
  test.ps1      Chạy kiểm tra tự động
  make_icon.py  Vẽ icon (assets/icon.ico, icon.png) bằng Python thuần
assets/         Icon
dist/           File cài đặt đã build
```

### Dữ liệu

Lưu ở `%LOCALAPPDATA%\Programs\ScreenTime\data\`:

| File | Nội dung |
|---|---|
| `yyyy-MM-dd.tsv` | Mỗi dòng 1 đoạn: bắt đầu, kết thúc (giây Unix), trạng thái (`active` / `idle` / `locked`), loại, exe, tên app, tiêu đề cửa sổ |
| `current.tsv` | Đoạn đang ghi (cập nhật mỗi 15 giây, dùng để phục hồi khi mất điện) |
| `runs.tsv` | Các lần bộ ghi chạy (để phát hiện bị tắt) |
| `apps.tsv` | Đường dẫn exe của từng app (để lấy icon) |

## Tự build

```powershell
.\tools\test.ps1          # chạy kiểm tra
.\tools\build.ps1         # vẽ icon + build -> dist\ScreenTime-Setup.exe
.\tools\build.ps1 -NoIcon # chỉ build, dùng icon có sẵn
```

Cần `csc.exe` của .NET Framework 4 (có sẵn trong Windows) và Python 3 (chỉ để vẽ lại icon).
