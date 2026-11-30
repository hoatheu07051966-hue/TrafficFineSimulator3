using System.Globalization;
using TrafficFine.Business.Simulation.Domain;
using TrafficFine.Business.Simulation.LightStates;
using TrafficFine.Business.Simulation.Services;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;
using TrafficFine.Core.Interfaces;
using TrafficFine.Presentation.Controllers;
using TrafficFine.Presentation.Views;

namespace TrafficFine.Presentation.Views;

/// <summary>
/// Chế độ tương tác cho toàn bộ hệ thống: Admin (đổi chiến lược, cấu hình,
/// mô phỏng), CSGT (lập biên bản tại chỗ), Công dân (tra cứu / nộp phạt).
/// Mỗi lần chọn đều gọi xuống Controller — giữ nguyên ranh giới tầng của đồ án.
/// </summary>
public class InteractiveMenu
{
    private readonly InfrastructureController _infrastructure;
    private readonly SimulationController _simulation;
    private readonly FinePricingController _pricing;
    private readonly NotificationController _notification;
    private readonly ReportController _report;
    private readonly OnSiteInspectionController _onSite;
    private readonly CitizenPortalController _portal;
    private readonly TextReader _in;
    private readonly TextWriter _out;
    private DateTime _now;
    private bool _eof;

    public InteractiveMenu(
        InfrastructureController infrastructure,
        SimulationController simulation,
        FinePricingController pricing,
        NotificationController notification,
        ReportController report,
        OnSiteInspectionController onSite,
        CitizenPortalController portal,
        DateTime now,
        TextReader input,
        TextWriter output)
    {
        _infrastructure = infrastructure;
        _simulation = simulation;
        _pricing = pricing;
        _notification = notification;
        _report = report;
        _onSite = onSite;
        _portal = portal;
        _now = now;
        _in = input;
        _out = output;
    }

    public void Run()
    {
        while (true)
        {
            ShowMainMenu();
            var choice = Prompt("Chọn").Trim();
            if (_eof) return;
            _out.WriteLine();
            try
            {
                switch (choice)
                {
                    case "1": AdminMenu(); break;
                    case "2": PoliceMenu(); break;
                    case "3": CitizenMenu(); break;
                    case "0": return;
                    default: Info("Lựa chọn không hợp lệ."); break;
                }
            }
            catch (TrafficSystemException ex)
            {
                Info($"Lỗi: {ex.Message}");
            }
            if (_eof) return;
            Line();
        }
    }

    // ─────────────────────────── MENU CHÍNH ───────────────────────────

    private void ShowMainMenu()
    {
        _out.WriteLine("╔══════════════════════════════════════════════════════╗");
        _out.WriteLine("║        HỆ THỐNG PHẠT GIAO THÔNG                     ║");
        _out.WriteLine("╚══════════════════════════════════════════════════════╝");
        _out.WriteLine($"  Chiến lược: {_pricing.ActiveStrategyName}   |   Giờ hệ thống: {_now:yyyy-MM-dd HH:mm}");
        _out.WriteLine("──────────────────────────────────────────────────────");
        _out.WriteLine("  1. Quản trị viên  (chiến lược giá / hạ tầng / mô phỏng / báo cáo)");
        _out.WriteLine("  2. CSGT           (lập biên bản tại chỗ)");
        _out.WriteLine("  3. Công dân       (tra cứu & nộp phạt)");
        _out.WriteLine("  0. Thoát");
        _out.WriteLine("──────────────────────────────────────────────────────");
    }

    // ─────────────────────────── ADMIN ───────────────────────────

    private void AdminMenu()
    {
        while (true)
        {
            _out.WriteLine("┌─ QUẢN TRỊ VIÊN ─────────────────────────────────────┐");
            _out.WriteLine($"│  Chiến lược hiện tại: {_pricing.ActiveStrategyName,-30}│");
            _out.WriteLine("└─────────────────────────────────────────────────────┘");
            _out.WriteLine("  1. Đổi chiến lược định giá");
            _out.WriteLine("  2. Cấu hình hạ tầng mẫu (đường / nút giao / camera)");
            _out.WriteLine("  3. Mô phỏng xe qua camera phạt nguội");
            _out.WriteLine("  4. Báo cáo: so sánh NĐ168 vs thu nhập + top rủi ro");
            _out.WriteLine("  5. Gửi lại thông báo phạt nguội quá hạn");
            _out.WriteLine("  6. Đổi giờ hệ thống");
            _out.WriteLine("  7. Mô phỏng luồng xe ngẫu nhiên (seed, số bước)");
            _out.WriteLine("  0. Quay lại");
            var choice = Prompt("Chọn").Trim();
            if (_eof) return;
            _out.WriteLine();
            try
            {
                switch (choice)
                {
                    case "1": ChangeStrategy(); break;
                    case "2": ConfigureInfrastructure(); break;
                    case "3": RunSimulationScenario(); break;
                    case "4": _out.Write(AdminReportText()); break;
                    case "5": Info($"Đã gửi lại {_notification.ResendOverdueNotices(_now)} thông báo quá hạn."); break;
                    case "6": ChangeClock(); break;
                    case "7": RunTrafficFlow(); break;
                    case "0": return;
                    default: Info("Lựa chọn không hợp lệ."); break;
                }
            }
            catch (TrafficSystemException ex)
            {
                // Lỗi nghiệp vụ (ví dụ dữ liệu nhập sai) chỉ hủy thao tác, không làm thoát ứng dụng.
                Info($"Lỗi: {ex.Message}");
            }
            if (_eof) return;
            Line();
        }
    }

    private void ChangeStrategy()
    {
        _out.WriteLine("  Chọn chiến lược:");
        _out.WriteLine("    1. NĐ168 – mức cố định   (decree168)");
        _out.WriteLine("    2. Theo thu nhập         (income)");
        _out.WriteLine("    3. Thu nhập + rủi ro     (hybrid)");
        _out.WriteLine("    4. Mô hình Anh           (uk)");
        var key = Prompt("Lựa chọn (1-4)").Trim();
        var name = key switch
        {
            "1" => "decree168",
            "2" => "income",
            "3" => "hybrid",
            "4" => "uk",
            _ => null
        };
        if (name is null) { Info("Lựa chọn không hợp lệ."); return; }
        _pricing.SetPricingPolicy(name);
        Info($"Đã đổi chiến lược: {_pricing.ActiveStrategyName}");
    }

    private void ChangeClock()
    {
        _out.Write($"  Nhập ngày giờ (yyyy-MM-dd HH:mm) [Enter để giữ {_now:yyyy-MM-dd HH:mm}]: ");
        var raw = (ReadInput() ?? "").Trim();
        if (raw.Length == 0) return;
        if (DateTime.TryParseExact(raw, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed))
        {
            _now = parsed;
            _simulation.SetClock(parsed);
            Info($"Đã đổi giờ hệ thống: {_now:yyyy-MM-dd HH:mm}");
        }
        else
        {
            Info("Định dạng sai. Ví dụ: 2026-03-02 08:30");
        }
    }

    private void ConfigureInfrastructure()
    {
        if (_simulation.HasRoad("R1"))
        {
            Info("Hạ tầng R1 đã được cấu hình trước đó (không tạo trùng).");
            return;
        }

        var road = _infrastructure.ConfigureRoad("R1", "Đường Nguyễn Trãi", 50, 500, isSchoolZone: true);
        road.AllowLane(VehicleCategory.MOTORBIKE, 0);
        road.AllowLane(VehicleCategory.CAR, 1, 2);
        road.AllowLane(VehicleCategory.TRUCK, 2);
        road.AddNoParkingZone(100, 150);
        var node = _infrastructure.AddIntersection("N1", road, stopLinePosM: 200, greenSec: 20, yellowSec: 5, redSec: 20);
        _infrastructure.AddCamera(node, "CAM1", positionM: 200, scanRadiusM: 100);
        Info("Đã cấu hình: R1 (trường học, 50 km/h), nút giao N1, camera CAM1.");
    }

    private void RunSimulationScenario()
    {
        if (!_simulation.HasIntersection("R1"))
        {
            Info("Chưa có nút giao. Hãy cấu hình hạ tầng (mục 2) trước.");
            return;
        }

        var speedInput = PromptNonNegativeNumber("Nhập tốc độ thực đo (km/h) [mặc định 80]", 80);
        if (speedInput is not double speed) return;

        _out.Write("  Nhập biển số xe (Enter để dùng 51A-23456): ");
        var plateRaw = ReadInput();
        if (plateRaw is null) return;
        var plate = plateRaw.Trim();
        if (plate.Length == 0) plate = "51A-23456";

        var vehicle = _simulation.FindVehicle(plate);
        if (vehicle is null) { Info($"Không có xe biển số {plate} trong dữ liệu."); return; }

        var beforeIds = _portal.ViewMyTickets(vehicle.OwnerCccd).Select(t => t.TicketId).ToHashSet();
        var defaultLane = _simulation.DefaultLane(vehicle, "R1");
        var laneInput = PromptNonNegativeNumber($"Làn đang đi [mặc định {defaultLane} - đúng làn]", defaultLane);
        if (laneInput is not double lane) return;

        _out.Write("  Đèn đang đỏ? (y/n) [mặc định y]: ");
        var redLight = !IsNo(ReadInput());
        if (_eof) return;

        var caught = _simulation.RunCameraScenario(vehicle, speed, (int)lane, redLight, "R1", _now);
        var newTickets = _portal.ViewMyTickets(vehicle.OwnerCccd)
            .Where(t => !beforeIds.Contains(t.TicketId)).ToList();

        Info($"Mô phỏng xong: phát hiện {caught} vi phạm. Biên bản mới của chủ xe {vehicle.OwnerCccd}: {newTickets.Count}.");
        if (caught == 0)
            Info("Nếu xe này vừa bị ghi cùng lỗi trong 30 giây, camera bỏ qua theo BR03 — đổi giờ hệ thống (mục 6) rồi chạy lại.");
        // In đủ mọi biên bản mới (một xe có thể cùng lúc quá tốc độ, vượt đèn đỏ, sai làn).
        foreach (var ticket in newTickets)
        {
            _out.WriteLine($"  → {ticket.Record?.ViolationType}: {ticket.FinalAmount:N0} VNĐ " +
                           $"(chiến lược {ticket.StrategyName}, trừ {ticket.PointsDeducted} điểm).");
        }
    }

    private void RunTrafficFlow()
    {
        if (!_simulation.HasIntersection("R1"))
        {
            Info("Chưa có nút giao. Hãy cấu hình hạ tầng (mục 2) trước.");
            return;
        }

        var seedInput = PromptNonNegativeNumber("Seed [mặc định 42]", 42);
        if (seedInput is not double seed) return;
        var ticksInput = PromptNonNegativeNumber("Số bước (giây) [mặc định 30]", 30);
        if (ticksInput is not double ticks) return;

        var caught = _simulation.RunTrafficFlow((uint)Math.Min(seed, uint.MaxValue),
            (int)Math.Min(ticks, 3600), "R1", _now);
        Info($"Luồng xe ngẫu nhiên: phát hiện {caught} vi phạm phạt nguội.");
    }

    private string AdminReportText()
    {
        var sw = new StringWriter();
        var comparison = _report.CompareFixedVsIncomeFines();
        sw.WriteLine("── So sánh NĐ168 vs mức theo thu nhập ──");
        sw.WriteLine($"  Số biên bản tính theo thu nhập: {comparison.Count}" +
                     (comparison.ExcludedCount > 0
                         ? $" (không tính {comparison.ExcludedCount} biên bản lập bằng chiến lược khác)"
                         : ""));
        sw.WriteLine($"  Tổng mức giữa khung NĐ168: {comparison.TotalDecreeMidFine:N0} VNĐ");
        sw.WriteLine($"  Tổng mức theo thu nhập:   {comparison.TotalIncomeBased:N0} VNĐ");
        sw.WriteLine($"  Chênh lệch:               {comparison.TotalDifference:N0} VNĐ");
        sw.WriteLine($"  Thấp hơn NĐ168: {comparison.LowerThanDecreeCount} | Cao hơn: {comparison.HigherThanDecreeCount}");
        sw.WriteLine();
        sw.WriteLine("── Top rủi ro tái phạm ──");
        foreach (var c in _report.GetTopRiskCitizens(5))
        {
            sw.WriteLine($"  {c.FullName} ({c.Cccd}) — GPLX: {CitizenPortalController.LicenseText(c)}");
        }
        return sw.ToString();
    }

    // ─────────────────────────── CSGT ───────────────────────────

    private void PoliceMenu()
    {
        _out.WriteLine("┌─ LẬP BIÊN BẢN TẠI CHỖ ─────────────────────────────┐");
        _out.WriteLine("  Nhập CCCD người vi phạm (X: xem biên bản ca trực, Enter: quay lại):");
        var cccd = Prompt("CCCD").Trim();
        if (cccd.Length == 0) return;
        if (cccd.Equals("x", StringComparison.OrdinalIgnoreCase))
        {
            new PoliceCheckpointView(_onSite, _out).ShowShiftTickets("CS01");
            return;
        }

        var name = _onSite.FindCitizenName(cccd);
        if (name is null) { Info($"Không tìm thấy công dân CCCD {cccd}."); return; }
        _out.WriteLine($"  Người vi phạm: {name}");

        _out.Write("  Biển số xe: ");
        var plate = (ReadInput() ?? "").Trim();
        if (_eof) return;
        if (plate.Length == 0) { Info("Cần nhập biển số xe."); return; }

        _out.Write("  Tuyến kiểm tra [Enter để dùng R1]: ");
        var roadRaw = ReadInput();
        if (roadRaw is null) return;
        var roadId = roadRaw.Trim().Length == 0 ? "R1" : roadRaw.Trim();
        Info($"Tuyến kiểm tra: {_simulation.DescribeRoad(roadId)}");

        var alcoholInput = PromptNonNegativeNumber("Nồng độ cồn (mg/L khí thở, 0 nếu không có) [mặc định 0]", 0);
        if (alcoholInput is not double alcohol) return;

        _out.Write("  Có đội mũ bảo hiểm? (y/n) [mặc định y]: ");
        var wearHelmet = !IsNo(ReadInput());

        _out.Write("  Có xuất trình GPLX? (y/n) [mặc định y]: ");
        var hasLicense = !IsNo(ReadInput());

        _out.Write("  Có ký biên bản? (y/n) [mặc định y]: ");
        var signed = !IsNo(ReadInput());

        // Hết dữ liệu vào giữa chừng: không lập biên bản với câu trả lời mặc định.
        if (_eof) return;

        var result = new InspectionResult(alcohol, wearHelmet, hasLicense,
            ViolatorPresent: true, Signed: signed) { RoadId = roadId };

        var police = new PoliceCheckpointView(_onSite, _out);
        var ok = police.RecordViolation("CS01", cccd, plate, result, _now);
        if (!ok) Info("Không thể lập biên bản.");
    }

    // ─────────────────────────── CÔNG DÂN ───────────────────────────

    private void CitizenMenu()
    {
        _out.WriteLine("┌─ CÔNG DÂN ──────────────────────────────────────────┐");
        var cccd = Prompt("Nhập CCCD (Enter để quay lại)").Trim();
        if (cccd.Length == 0) return;

        var name = _portal.FindCitizenName(cccd);
        if (name is null) { Info($"Không tìm thấy công dân CCCD {cccd}."); return; }

        while (true)
        {
            _out.WriteLine();
            _out.WriteLine($"  Công dân: {name}  |  GPLX: {_portal.GetLicenseText(cccd)}");
            _out.WriteLine("  1. Xem biên bản");
            _out.WriteLine("  2. Xem chi tiết (giải trình) 1 biên bản");
            _out.WriteLine("  3. Nộp phạt");
            _out.WriteLine("  0. Quay lại");
            var choice = Prompt("Chọn").Trim();
            if (_eof) return;
            var citizenView = new CitizenMenuView(_portal, _out);
            switch (choice)
            {
                case "1":
                    citizenView.ShowTickets(cccd, _now);
                    break;
                case "2":
                    var tid = Prompt("Nhập mã biên bản (8 ký tự đầu)").Trim();
                    var full = ResolveTicketId(cccd, tid);
                    if (full is null) { Info("Không tìm thấy biên bản."); break; }
                    citizenView.ShowBreakdown(full);
                    break;
                case "3":
                    var pid = Prompt("Nhập mã biên bản (8 ký tự đầu)").Trim();
                    var payId = ResolveTicketId(cccd, pid);
                    if (payId is null) { Info("Không tìm thấy biên bản."); break; }
                    citizenView.Pay(payId, cccd, _now);
                    break;
                case "0":
                    return;
                default:
                    Info("Lựa chọn không hợp lệ.");
                    break;
            }
        }
    }

    /// <summary>
    /// Chấp nhận mã đầy đủ hoặc tiền tố (như 8 ký tự hiển thị trong danh sách).
    /// Tiền tố khớp nhiều biên bản thì không đoán, yêu cầu nhập dài hơn để tránh nộp nhầm.
    /// </summary>
    private string? ResolveTicketId(string cccd, string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var tickets = _portal.ViewMyTickets(cccd);
        var exact = tickets.FirstOrDefault(t => string.Equals(t.TicketId, input, StringComparison.OrdinalIgnoreCase));
        if (exact is not null) return exact.TicketId;

        var matches = tickets.Where(t => t.TicketId.StartsWith(input, StringComparison.OrdinalIgnoreCase)).ToList();
        if (matches.Count > 1)
        {
            Info($"Mã '{input}' khớp {matches.Count} biên bản — hãy nhập thêm ký tự.");
            return null;
        }
        return matches.FirstOrDefault()?.TicketId;
    }

    // ─────────────────────────── HELPERS ───────────────────────────

    private static bool IsNo(string? s) =>
        (s ?? "").Trim().ToLowerInvariant() is "n" or "no" or "khong" or "không" or "0";

    /// <summary>Đọc một dòng; null (hết dữ liệu vào / stdin đóng) thì bật cờ _eof để các menu thoát.</summary>
    private string? ReadInput()
    {
        var line = _in.ReadLine();
        if (line is null) _eof = true;
        return line;
    }

    private string Prompt(string label)
    {
        _out.Write($"  {label}: ");
        return ReadInput() ?? "";
    }

    /// <summary>
    /// Hỏi một số thực ≥ 0. Enter → <paramref name="defaultValue"/>; nhập sai → báo lỗi và hỏi lại
    /// (không lặng lẽ dùng giá trị mặc định). Trả về null nếu hết dữ liệu vào.
    /// </summary>
    private double? PromptNonNegativeNumber(string prompt, double defaultValue)
    {
        while (true)
        {
            _out.Write($"  {prompt}: ");
            var raw = ReadInput();
            if (raw is null) return null;
            if (raw.Trim().Length == 0) return defaultValue;
            if (TryParseNumber(raw, out var value) && value >= 0) return value;
            Info("Giá trị không hợp lệ — nhập số ≥ 0, ví dụ 0.25 hoặc 0,25.");
        }
    }

    /// <summary>
    /// Đọc số thực, chấp nhận dấu thập phân là dấu chấm hoặc dấu phẩy kiểu Việt Nam ("0,2" = 0.2).
    /// Không chấp nhận dấu phân cách hàng nghìn, số mũ, NaN/vô cực.
    /// </summary>
    public static bool TryParseNumber(string? raw, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        var normalized = raw.Trim().Replace(',', '.');
        const NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        return double.TryParse(normalized, style, CultureInfo.InvariantCulture, out value)
               && double.IsFinite(value);
    }

    private void Info(string message) => _out.WriteLine($"  ℹ {message}");

    private void Line() => _out.WriteLine(new string('─', 54));
}
