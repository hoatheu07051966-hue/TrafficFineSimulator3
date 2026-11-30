# Kết quả xử lý báo cáo thẩm định v2

Tài liệu này ghi lại cách xử lý từng mục trong *Báo cáo bàn giao sửa lỗi và hoàn thiện đồ án v2* (30/11/2026) và kết quả kiểm thử sau khi sửa.

## Kết quả kiểm thử

| Lệnh | Kết quả |
|---|---|
| `dotnet test TrafficFineSystem.sln -c Debug` | 77/77 đạt, 0 thất bại, 0 bỏ qua |
| `dotnet test TrafficFineSystem.sln -c Release` | 77/77 đạt, 0 thất bại, 0 bỏ qua |
| `dotnet test --filter "Suite=Report"` | 20/20 ca TC01–TC20 của báo cáo |
| `dotnet test --filter "Suite=Assessment"` | 57/57 ca hồi quy |
| `dotnet run -c Release -- --demo decree168 / income / hybrid / uk` | cả 4 chế độ kết thúc với mã 0 |

Bộ `Assessment` (thư mục `tests/TrafficFine.Tests/Assessment/`) do nhóm viết lại theo mục 6 của báo cáo thẩm định, gồm 3 ca từng thất bại với đúng tên trong báo cáo:

- `SimulationAssessmentTests.RejectedCamera_StaysAbsentWhenItsRoadIsAddedLater`
- `SimulationAssessmentTests.Light_AfterEightSecondsAgreesAcrossStepSizes`
- `PersistenceAssessmentTests.FailedIssueAndRetry_LeavesOneTicketOneDeductionAndOneNotice`

Kết quả mong đợi của 20 ca TC01–TC20 không thay đổi.

## Xử lý từng mục

| Mã | Cách sửa | Ca kiểm thử hồi quy |
|---|---|---|
| ERR-01 | `SimulationEngine.AttachRoadCamera` kiểm tra tuyến tồn tại và chặn trùng (cùng đối tượng hoặc cùng `CameraId`) **trước** khi thêm. Thêm `RoadCameras` để kiểm tra. | 3 ca: camera bị từ chối không ghi nhận; gắn lại sau khi có tuyến ghi đúng 1 lần; gắn trùng chỉ còn 1 camera |
| ERR-02 | `TrafficLight.Update` chuyển pha liên tiếp và giữ phần thời gian dư qua `AdvanceTo(next, thời lượng pha)`; bỏ qua chu kỳ trọn vẹn. Thời lượng pha phải dương. `ElapsedSec` chỉ đọc. Δt âm, NaN, vô cực bị từ chối. | 13 ca: dt = 8 / 5 / 7 / 15 / 38 / 0,5; bốn cấu hình có pha 0 giây; Δt sai; vàng nhấp nháy; không có setter |
| ERR-03 | `FinePricingService.OnViolationDetected` gọi `record.ValidateChannelConstraints()` ngay đầu hàm, trước khi tra công dân, trừ điểm, lập biên bản. | 2 ca: phạt nguội lỗi cồn và tại chỗ lỗi quá tốc độ đều ném `ChannelMismatchException`, không đổi biên bản, điểm, thông báo |
| ERR-04 | `SendColdFineNotice` chỉ tạo thông báo; thông báo được gắn vào biên bản để lưu cùng `tickets.json` và chỉ được ghi nhận bằng `RegisterSent` **sau khi** lưu xong cả công dân lẫn biên bản. | 2 ca: lỗi ghi `tickets.json` rồi thử lại (1 biên bản, 8 điểm, 1 thông báo, mở lại vẫn nạp được); lỗi ghi `citizens.json` (nhánh catch đầu) |
| ERR-05 | `DrivingLicense` bỏ setter công khai của `Points`, `LastDeductionDate`, `SuspendedDate`. Bất biến: 0 điểm ⇔ `SUSPENDED` + có ngày treo; còn điểm ⇔ `ACTIVE` + không ngày treo. Kiểm tra trong constructor, `Restore` và `Rehydrate`. Lớp miền không dùng `DateTime.UtcNow`. `LicenseDto` đọc thêm `Status`. | 10 ca: không có setter; snapshot mâu thuẫn bị từ chối; GPLX 0 điểm cần ngày treo; JSON mới giữ `Status`; JSON cũ suy ra trạng thái; JSON mâu thuẫn bị từ chối |
| ERR-06 | `MonthsBetween` dùng `from.AddMonths(months) > to` nên xét cả ngày cuối tháng lẫn giờ, phút, giây. | 8 ca: bốn cặp mốc ở Bảng 5 và kết quả phục hồi tương ứng |
| ERR-07 | (1) Setter `IssuedDate` không còn tính lại `DueDate`. (2) `Update` của hai repository khôi phục danh sách trong bộ nhớ khi ghi lỗi. (3) Lỗi đọc `vehicles.json`, `citizens.json`, `tickets.json` được bọc thành `ConfigLoadException`. `PricingSettings.Validate()` được gọi trong `ConfigLoader.LoadSettings()`; luật phạt sai cũng báo `ConfigLoadException`. `ConfigLoader` nhận thư mục gốc để kiểm thử đọc tệp cấu hình thật. | 14 ca: `DueDate` đứng trước `IssuedDate`; `Update` lỗi ở cả hai repository; `vehicles.json`/`citizens.json` dạng `{broken`; `appsettings.json` có giá trị ngoài phạm vi (4 trường hợp) hoặc sai cú pháp; `fine_rules.json` có min > max; ba giá trị cấu hình ngoài phạm vi qua `Validate()` |
| ERR-08 | Công dân chưa có GPLX hiển thị "Chưa có GPLX" ở cổng công dân và báo cáo quản trị (`CitizenPortalController.LicenseText`). Quy ước điểm rủi ro ghi trong `RiskScoringService`: thành phần GPLX = 0. Báo cáo UC08 chỉ cộng biên bản tính theo chiến lược "Theo thu nhập" và đếm riêng số biên bản bị loại. | 2 ca: UC08 với hai chính sách; công dân chưa có GPLX |
| ERR-09 | Menu CSGT hỏi tuyến kiểm tra (mặc định R1) và hiển thị tuyến có phải khu trường học. Mô phỏng camera in đủ mọi biên bản mới. `IncomeProportionalStrategy` dùng chung một `PricingSettings` cho mức phạt và khung sàn–trần. `FineRule` chỉ đổi khung qua `UpdateBounds(min, max)`. | 2 ca: khung phạt không đảo được; chiến lược dùng đúng cấu hình. Menu CSGT và việc in đủ biên bản được kiểm tra bằng chạy thật (ô tô 80 km/h, sai làn, vượt đèn đỏ → in đủ 3 biên bản) |
| Bổ sung | Nộp phạt trước ngày lập biên bản bị từ chối (`ViolationTicket.MarkAsPaid`). | 1 ca |
| ARC-01 | `ITicketRepository`, `IFineRuleRepository` chuyển sang `Business/Pricing/Interfaces`; `IVehicleRepository` sang `Business/Simulation/Interfaces`. Phân hệ 2 tra chủ xe qua `Core.Interfaces.IVehicleOwnerLookup`; `Citizen` nhận `Core.Interfaces.IIncomeDeductionSettings`. Core không còn `using TrafficFine.Business…`. | Kiểm tra bằng build |
| OPS-01 | CI chạy toàn bộ ca kiểm thử và 4 chế độ demo. `ChayApp.bat` có lựa chọn `uk`. `ChayKiemThu.ps1` chỉ chạy 20 ca báo cáo. Sửa chú thích `TrafficPoliceOfficer`. Bỏ `NO_HELMET` của CAR, TRUCK khỏi `fine_rules.json`. Test harness nạp đúng `Config/fine_rules.json`. Cập nhật `README.md`, `HUONG_DAN_CHAY.md`. Dọn tệp tạm Word, bản trùng trong `docs/` và tệp `.trx`; `.claude/` nằm trong `.gitignore`. | — |
