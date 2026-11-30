# TrafficFineSystem

Hệ thống quản lý và định giá mức phạt giao thông (đồ án OOP) — C# / .NET 8 console.

## Kiến trúc 3 tầng

- **Presentation** — `src/TrafficFine.App/Presentation/` (7 Controllers + 4 Views, menu tương tác)
- **Business** — `src/TrafficFine.App/Business/`
  - `Simulation/` (TV1): mô phỏng xe, đèn, camera phạt nguội; `Simulation/Interfaces` (`IVehicleRepository`)
  - `Pricing/` (TV2): định giá mức phạt, thông báo, thanh toán; `Pricing/Interfaces` (`ITicketRepository`, `IFineRuleRepository`)
- **DataAccess** — `src/TrafficFine.App/DataAccess/` (repository JSON)
- **Core** — `src/TrafficFine.App/Core/` (domain dùng chung, enum, exception và các interface ghép nối hai phân hệ). Core không tham chiếu kiểu nào của Business:
  - Phân hệ 2 tra chủ xe qua `IVehicleOwnerLookup`, tra khu trường học qua `IRoadInfoLookup`.
  - `Citizen` nhận tham số giảm trừ gia cảnh qua `IIncomeDeductionSettings` (`PricingSettings` cài đặt).

Composition root duy nhất: `src/TrafficFine.App/Program.cs`.

## Mẫu thiết kế

| Mẫu | Triển khai |
|---|---|
| **Strategy** | `IFinePricingStrategy` → `Decree168FixedStrategy`, `IncomeProportionalStrategy`, `HybridIncomeRiskStrategy`, `UKWeeklyCapStrategy` |
| **Decorator** | `IFineCalculator` → `BaseFineCalculator` + 5 decorator (trường học, cao điểm, ban đêm, từ chối ký, giảm lần đầu) |
| **Observer** | `IViolationPublisher`/`IViolationObserver` — engine & CSGT phát sự kiện về `FinePricingService`, `AuditLogger` |
| **State** | `ITrafficLightState` → Green/Yellow/Red/FlashingYellow |

## Cách chạy

Hướng dẫn chi tiết từng bước, tình huống mẫu và lỗi thường gặp: **[HUONG_DAN_CHAY.md](HUONG_DAN_CHAY.md)**.

```bash
# Windows
ChayApp.bat          # menu: chạy app, demo, test, reset dữ liệu

# hoặc trực tiếp
dotnet run --project src/TrafficFine.App            # chế độ tương tác
dotnet run --project src/TrafficFine.App -- --demo  # demo tích hợp
dotnet run --project src/TrafficFine.App -- --demo hybrid     # decree168 | income | hybrid | uk
```

## Kiểm thử

```bash
dotnet test                               # toàn bộ 77 ca
dotnet test --filter "Suite=Report"       # 20 ca TC01–TC20 của báo cáo (TV1: 10, TV2: 10) — xem docs/Muc5.2_20CaKiemThu.docx
dotnet test --filter "Suite=Assessment"   # 57 ca hồi quy sau thẩm định (ERR-01 … ERR-09)
```

## Cấu hình

- `Config/appsettings.json` — tham số BR05–BR10 (giảm trừ, giờ cao điểm, hạn nộp, lãi chậm nộp); giá trị ngoài phạm vi bị từ chối khi khởi động
- `Config/fine_rules.json` — khung phạt NĐ168 theo (loại xe, lỗi, mức độ); bộ kiểm thử nạp đúng tệp này
- `Data/*.json` — dữ liệu demo (công dân, xe, biên bản)

### Đối chiếu với NĐ168/2024/NĐ-CP

Khung tiền phạt và điểm trừ lấy theo Điều 6 (ô tô, xe tải), Điều 7 (xe máy), Điều 18 (GPLX);
`baseDayUnits` là tham số của đồ án, không phải của nghị định.

Các điểm mô hình hoá đơn giản so với quy định:

- Nồng độ cồn mức 3: thực tế tước GPLX 22–24 tháng; hệ thống mô phỏng bằng trừ 10 điểm.
- Không có GPLX hoặc GPLX đã hết điểm: ngoài 3 lỗi tại chỗ của đề tài (BR04), chỉ cảnh báo CSGT.
- Nhiều lỗi trong một lần xử phạt: trừ điểm từng lỗi theo BR10; NĐ168 Điều 50 chỉ trừ theo lỗi nặng nhất.
- Không xuất trình GPLX: nghị định chỉ ghi mức phạt "không mang theo" cho xe kinh doanh vận tải; hệ thống áp cho mọi xe.
- Nghị định 238/2026/NĐ-CP (hiệu lực 15/8/2026) sửa một số điều của NĐ168; mới kiểm tra qua bản tóm tắt, không thấy đổi các mức trên.
- Gửi thông báo SMS/email và nộp phạt là chức năng mô phỏng: hệ thống chỉ ghi nhận trạng thái, không kết nối nhà mạng hay cổng thanh toán.

## Use case

UC01 cấu hình hạ tầng · UC02/UC03 mô phỏng · UC04 CSGT lập biên bản ·
UC05 chọn chiến lược · UC06 phạt nguội · UC07 công dân tra cứu/nộp phạt · UC08 báo cáo (chỉ đối chiếu biên bản tính theo thu nhập).
