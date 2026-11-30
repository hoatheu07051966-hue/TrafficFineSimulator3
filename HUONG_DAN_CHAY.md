# Hướng dẫn chạy TrafficFineSystem

Hệ thống quản lý và định giá mức phạt giao thông — ứng dụng console C# / .NET 8.

## Mục lục
1. [Chuẩn bị](#1-chuẩn-bị)
2. [Chạy nhanh trên Windows](#2-chạy-nhanh-trên-windows-khuyên-dùng)
3. [Chạy bằng lệnh (Windows, macOS, Linux)](#3-chạy-bằng-lệnh-windows-macos-linux)
4. [Dùng thử một tình huống hoàn chỉnh](#4-dùng-thử-một-tình-huống-hoàn-chỉnh)
5. [Chạy kiểm thử](#5-chạy-kiểm-thử)
6. [Chạy trên GitHub (không cần cài gì)](#6-chạy-trên-github-không-cần-cài-gì)
7. [Dữ liệu mẫu](#7-dữ-liệu-mẫu)
8. [Lỗi thường gặp](#8-lỗi-thường-gặp)

---

## 1. Chuẩn bị

| Cần có | Ghi chú |
|---|---|
| **.NET 8 SDK** | Tải tại https://dotnet.microsoft.com/download/dotnet/8.0 (chọn **SDK**, không phải Runtime) |
| Mã nguồn | Trên GitHub: **Code → Download ZIP**, giải nén. Hoặc `git clone <địa chỉ kho>` |

Kiểm tra đã cài đúng — mở PowerShell / Terminal và gõ:

```bash
dotnet --version
```

Kết quả phải bắt đầu bằng `8.` (ví dụ `8.0.404`). Nếu báo *không nhận ra lệnh*, cài lại SDK rồi **mở lại** cửa sổ dòng lệnh.

> Lần chạy đầu tiên .NET tải thư viện kiểm thử (xUnit) từ NuGet nên cần mạng và mất khoảng 1 phút.

---

## 2. Chạy nhanh trên Windows (khuyên dùng)

Mở thư mục dự án, nhấp đúp **`ChayApp.bat`**. Menu hiện ra:

```
  [1] Mo app tuong tac (menu nhap lieu)   - khuyen dung
  [2] Chay demo cau truc (khong tuong tac)
  [3] Demo - Theo thu nhap        (income)
  [4] Demo - Nghi dinh 168        (decree168)
  [5] Demo - Thu nhap + rui ro    (hybrid)
  [6] Demo - Mo hinh Anh          (uk)
  [T] Chay unit test  (dotnet test)
  [R] Reset danh sach bien ban (tickets.json)
  [0] Thoat
```

| Phím | Tác dụng |
|---|---|
| **1** | App tương tác: đóng vai Quản trị viên, CSGT hoặc Công dân |
| **2–6** | Demo tự chạy từ đầu đến cuối với chiến lược định giá tương ứng. Mỗi lần chạy dùng bản sao mới của dữ liệu gốc (`SeedData` → `DemoData`), nên chạy bao nhiêu lần cũng ra cùng kết quả và không ảnh hưởng dữ liệu của app tương tác. Demo trả mã thoát khác 0 nếu có biên bản không lập được |
| **T** | Chạy 20 ca kiểm thử của báo cáo, hiển thị từng trang để chụp ảnh |
| **R** | Xoá biên bản cũ của **app tương tác** (phím 1) và trả GPLX về đủ điểm — nên làm trước mỗi lần trình diễn |

Chỉ muốn chạy kiểm thử: nhấp đúp **`ChayKiemThu.bat`**.

---

## 3. Chạy bằng lệnh (Windows, macOS, Linux)

Mở terminal **tại thư mục gốc dự án** (nơi có `TrafficFineSystem.sln`):

```bash
# Build toàn bộ
dotnet build

# App tương tác
dotnet run --project src/TrafficFine.App

# Demo tự chạy — chọn 1 trong 4 chiến lược định giá
dotnet run --project src/TrafficFine.App -- --demo income      # theo thu nhập (mặc định)
dotnet run --project src/TrafficFine.App -- --demo decree168   # mức cố định NĐ168
dotnet run --project src/TrafficFine.App -- --demo hybrid      # thu nhập + rủi ro tái phạm
dotnet run --project src/TrafficFine.App -- --demo uk          # mô hình Anh

# Kiểm thử
dotnet test                                   # toàn bộ 77 ca: 20 ca báo cáo + 57 ca hồi quy
dotnet test --filter "Suite=Report"            # chỉ 20 ca TC01–TC20 của báo cáo
dotnet test --filter "Suite=Assessment"        # chỉ 57 ca hồi quy sau thẩm định
```

Lưu ý dấu `--` đứng riêng trước `--demo`: phần sau nó là tham số truyền cho app.

### Cấu trúc menu tương tác

```
1. Quản trị viên
   1. Đổi chiến lược định giá            (decree168 / income / hybrid / uk)
   2. Cấu hình hạ tầng mẫu               (đường R1, nút giao N1, camera CAM1)  ← làm trước
   3. Mô phỏng xe qua camera phạt nguội
   4. Báo cáo: so sánh NĐ168 vs thu nhập + top rủi ro
   5. Gửi lại thông báo phạt nguội quá hạn
   6. Đổi giờ hệ thống                   (định dạng 2026-03-02 08:30)
   7. Mô phỏng luồng xe ngẫu nhiên
2. CSGT          — lập biên bản tại chỗ (cồn, mũ bảo hiểm, GPLX)
3. Công dân      — tra cứu, xem giải trình, nộp phạt
0. Thoát
```

Ở các câu hỏi có `[mặc định ...]`, chỉ cần nhấn **Enter** để dùng giá trị mặc định.
Số thập phân nhập kiểu nào cũng được: `0,3` hoặc `0.3`.

---

## 4. Dùng thử một tình huống hoàn chỉnh

**Bối cảnh:** 08:30 sáng thứ Hai 02/03/2026 (giờ cao điểm), đường Nguyễn Trãi trước cổng trường.

### Bước 0 — Làm sạch dữ liệu
`ChayApp.bat` → **R**, rồi **1** để mở app. Đầu màn hình phải ghi `Giờ hệ thống: 2026-03-02 08:30`.

### Bước 1 — Quản trị viên dựng camera
Gõ `1` → `2`. App báo:
```
ℹ Đã cấu hình: R1 (trường học, 50 km/h), nút giao N1, camera CAM1.
```

### Bước 2 — Camera bắt xe vượt đèn đỏ (phạt nguội)
Gõ `3`, rồi trả lời:

| Câu hỏi | Nhập |
|---|---|
| Tốc độ thực đo | `45` |
| Biển số xe | `29A-01234` |
| Làn đang đi | *Enter* |
| Đèn đang đỏ? | `y` |

Kết quả:
```
ℹ Mô phỏng xong: phát hiện 1 vi phạm. Biên bản mới của chủ xe 000000000001: 1.
→ RED_LIGHT: 1.055.700 VNĐ (chiến lược Theo thu nhập, trừ 4 điểm).
```
Gõ `0` để về menu chính.

### Bước 3 — CSGT lập biên bản tại chỗ
Gõ `2`, rồi trả lời:

| Câu hỏi | Nhập |
|---|---|
| CCCD | `000000000004` → hiện *Người vi phạm: Phạm Gia Huy* |
| Biển số xe | `43A-45678` |
| Tuyến kiểm tra | *Enter* (R1) → hiện *R1 – Đường Nguyễn Trãi (khu vực trường học: mức phạt +20%)* |
| Nồng độ cồn | `0,3` |
| Có đội mũ bảo hiểm? | `n` |
| Có xuất trình GPLX? | `y` |
| Có ký biên bản? | `n` |

Kết quả:
```
Đã lập OnSiteTicket cho ALCOHOL — 7.741.800 VNĐ (hạn nộp 2026-03-12), trừ 10 điểm GPLX.
Đã lập OnSiteTicket cho NO_HELMET — 1.138.500 VNĐ (hạn nộp 2026-03-12), trừ 0 điểm GPLX.
```

### Bước 4 — Công dân tra cứu và nộp phạt
Gõ `3` → nhập CCCD `000000000001`:

| Gõ | Kết quả |
|---|---|
| — | `Công dân: Nguyễn Minh Anh  \|  GPLX: 8 điểm` |
| `1` | `[UNPAID] xxxxxxxx… RED_LIGHT — 1.055.700 VNĐ` |
| `2` + 8 ký tự mã | Giải trình từng bước tính tiền |
| `3` + 8 ký tự mã | Nộp phạt, in biên lai |
| `1` | Biên bản chuyển sang `[PAID]` |

Mã biên bản sinh ngẫu nhiên — dùng mã hiện trên máy bạn.

### Bước 5 — Báo cáo
`0` → `0` → `1` → `4`: so sánh tổng mức NĐ168 với mức theo thu nhập và danh sách rủi ro cao.

> Muốn so sánh chính sách: trước Bước 2 vào `1` → `1` → `1` để đổi sang **NĐ168 cố định**, cùng tình huống sẽ ra số tiền khác.

---

## 5. Chạy kiểm thử

| Cách | Lệnh / thao tác |
|---|---|
| Hiển thị từng trang để chụp ảnh (Windows) | Nhấp đúp `ChayKiemThu.bat`, Enter để sang trang |
| Cả 20 ca TC01–TC20 của báo cáo | `dotnet test --filter "Suite=Report"` |
| 57 ca hồi quy sau thẩm định (Assessment) | `dotnet test --filter "Suite=Assessment"` |
| Toàn bộ 77 ca | `dotnet test` |
| Chỉ 1 ca, ví dụ TC12 | `dotnet test --filter "FullyQualifiedName~Tc12" --logger "console;verbosity=detailed"` |
| 10 ca của TV1 / TV2 | `dotnet test --filter "FullyQualifiedName~Tv1Tests"` (hoặc `Tv2Tests`) |
| Bằng chuột | VS Code + C# Dev Kit → biểu tượng ống nghiệm **Testing** → ▶ |

Tuỳ chọn của `ChayKiemThu.ps1`:

```powershell
powershell -ExecutionPolicy Bypass -File ChayKiemThu.ps1 -PerPage 5         # 5 ca mỗi trang
powershell -ExecutionPolicy Bypass -File ChayKiemThu.ps1 -ShowExpected      # hiện thêm kết quả mong đợi
powershell -ExecutionPolicy Bypass -File ChayKiemThu.ps1 -NoPause           # in liền, không dừng
```

Kết quả đúng: `TỔNG: 20/20 ca đạt · TV1: 10/10 · TV2: 10/10`.

---

## 6. Chạy trên GitHub (không cần cài gì)

### Xem kết quả kiểm thử tự động
Tab **Actions** của kho → chọn lần chạy mới nhất → bước **Chay toan bo ca kiem thu**.
Dấu ✅ cạnh mỗi commit nghĩa là code build được, cả 77 ca kiểm thử đạt và 4 chế độ demo đều kết thúc với mã 0.
Muốn chạy lại: **Actions → Build va kiem thu → Run workflow**.

### Chạy app trong trình duyệt (Codespaces)
1. Trang kho → **Code → Codespaces → Create codespace on main**.
2. Chờ VS Code mở trong trình duyệt, ở khung **Terminal** gõ các lệnh ở [mục 3](#3-chạy-bằng-lệnh-windows-macos-linux).
3. Xong việc: vào https://github.com/codespaces → **Stop** để không tốn giờ miễn phí.

Codespaces là máy Linux nên file `.bat` / `.ps1` không chạy được — dùng lệnh `dotnet`.

---

## 7. Dữ liệu mẫu

**Công dân** (`src/TrafficFine.App/Data/citizens.json`) — dữ liệu giả lập:

| CCCD | Họ tên | Thu nhập/tháng | Người phụ thuộc | Xe |
|---|---|---|---|---|
| 000000000001 | Nguyễn Minh Anh | 9.500.000 | 1 | Xe máy 29A-01234 |
| 000000000002 | Trần Văn Bình | 25.000.000 | 1 | Ô tô 51A-23456 |
| 000000000003 | Lê Thị Chi | 12.000.000 | 2 | Xe tải 50H-34567 |
| 000000000004 | Phạm Gia Huy | 18.000.000 | 0 | Xe máy 43A-45678 |
| 000000000005 | Vũ Thảo Linh | 40.000.000 | 0 | Xe máy điện 59B-99999 |

**Cấu hình** (`src/TrafficFine.App/Config/`):

| File | Nội dung |
|---|---|
| `fine_rules.json` | Khung phạt NĐ168 theo loại xe, lỗi, mức độ; số điểm GPLX bị trừ |
| `appsettings.json` | Tham số BR05–BR10: giảm trừ gia cảnh, giờ cao điểm, hạn nộp, lãi chậm nộp |

Biên bản lập trong lúc chạy được lưu tại `src/TrafficFine.App/bin/<Debug|Release>/net8.0/Data/tickets.json`
(không sửa file gốc trong `Data/`). Nhật ký: thư mục `logs/` cạnh đó.

---

## 8. Lỗi thường gặp

| Hiện tượng | Cách xử lý |
|---|---|
| `'dotnet' is not recognized` | Chưa cài .NET 8 SDK hoặc chưa mở lại cửa sổ sau khi cài |
| `NETSDK1045: The current .NET SDK does not support targeting .NET 8.0` | Máy chỉ có .NET 6/7 — cài thêm .NET 8 SDK |
| Chữ tiếng Việt bị lỗi font trong cửa sổ đen | Dùng `ChayApp.bat` (đã bật UTF-8) hoặc gõ `chcp 65001` trước khi chạy |
| `.ps1 cannot be loaded because running scripts is disabled` | Chạy qua `ChayKiemThu.bat`, hoặc thêm `-ExecutionPolicy Bypass` như mục 5 |
| Số tiền / điểm GPLX khác hướng dẫn | Dữ liệu lần chạy trước còn lưu — `ChayApp.bat` → **R**, hoặc xoá thư mục `bin` rồi chạy lại |
| `Không có xe biển số ...` | Biển số phải đúng như bảng mục 7 (có dấu gạch ngang) |
| `Chưa có nút giao. Hãy cấu hình hạ tầng (mục 2) trước.` | Vào Quản trị viên → `2` trước khi mô phỏng |
| `dotnet test` báo lỗi tải gói | Kiểm tra mạng — lần đầu cần tải xUnit từ NuGet |
