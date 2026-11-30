using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Business.Pricing.Services;
using TrafficFine.Business.Pricing.Strategies;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Enums;
using TrafficFine.Presentation.Controllers;
using Xunit;
using Xunit.Abstractions;

namespace TrafficFine.Tests;

/// <summary>10 ca của Thành viên 2: định giá, biên bản, thông báo, thanh toán (UC05–UC08, BR05–BR11).</summary>
[Trait("Suite", "Report")]
public class Tv2Tests : TestCaseBase
{
    public Tv2Tests(ITestOutputHelper output) : base(output) { }

    private static ColdViolationRecord RedLight(Persona p, DateTime when) =>
        new(p.Category, ViolationType.RED_LIGHT, p.Plate, when, RoadId, CameraId);

    private static OnSiteViolationRecord OnSite(Persona p, ViolationType type, DateTime when, bool signed = true) =>
        new(p.Category, type, p.Plate, when, RoadId, OfficerId, p.Cccd, signed);

    private static (TestHarness H, Citizen C) Setup(Persona p)
    {
        var h = NewHarness();
        return (h, h.Add(p));
    }

    /// <summary>Một lần không đội mũ (trừ 0 điểm) tháng trước, để không còn là "vi phạm lần đầu".</summary>
    private static void AddPriorViolation(FinePricingService pricing, Persona p) =>
        pricing.OnViolationDetected(OnSite(p, ViolationType.NO_HELMET, T.AddMonths(-1)));

    private static ViolationTicket Last(TestHarness h) => h.Tickets.GetAll().Last();

    private void ShowBreakdown(TestHarness h) => Steps(Last(h).Breakdown);

    [Fact(DisplayName = "TC11|TV2|BR05|Thu nhập khả dụng mỗi ngày sau giảm trừ gia cảnh")]
    public void Tc11()
    {
        var settings = new PricingSettings();
        var people = new[] { Hung, new Persona("001095067890", "Vũ Thị Lan", "lao động tự do", 2_000_000, 0,
            VehicleCategory.MOTORBIKE, "29D1-135.79", ""), Mai, Bao };
        var actual = string.Join("; ", people.Select(p =>
            $"{p.Name}: {Money(new Citizen(p.Cccd, p.Name, p.Income, p.Dependents).GetDisposableDailyIncome(settings))}/ngày"));
        Verify("Hệ thống tra thu nhập đã kê khai của 4 công dân để làm cơ sở tính phạt theo thu nhập. " +
               "Người có thu nhập thấp được áp mức sàn 100.000 đ/ngày.",
            "Hùng: 8 triệu/tháng, 1 người phụ thuộc; Lan: 2 triệu, 0 người; Mai: 25 triệu, 1 người; Bảo: 100 triệu, 0 người",
            "Nguyễn Văn Hùng: 100.000 đ/ngày; Vũ Thị Lan: 100.000 đ/ngày; Trần Thị Mai: 666.667 đ/ngày; " +
            "Lê Quốc Bảo: 3.233.333 đ/ngày", actual);
    }

    [Fact(DisplayName = "TC12|TV2|BR06, BR11|Shipper thu nhập thấp vượt đèn đỏ lần đầu")]
    public void Tc12()
    {
        var (h, c) = Setup(Hung);
        h.Pricing(new IncomeProportionalStrategy()).OnViolationDetected(RedLight(Hung, T));
        ShowBreakdown(h);
        Verify("Anh Hùng (shipper, 8 triệu/tháng, nuôi 1 con) vượt đèn đỏ lúc 12:00 khi đang giao hàng. " +
               "Đây là vi phạm đầu tiên; camera ghi lại và hệ thống tính phạt theo thu nhập.",
            $"Xe máy {Hung.Plate}, lỗi vượt đèn đỏ, 12:00 02/03/2026, chưa từng vi phạm; chiến lược: theo thu nhập",
            "Mức phạt: 1.000.000 đ; trừ 4 điểm GPLX; GPLX còn 8/12 điểm",
            $"Mức phạt: {Money(Last(h).FinalAmount)}; trừ {Last(h).PointsDeducted} điểm GPLX; GPLX còn {c.License!.Points}/12 điểm");
    }

    [Fact(DisplayName = "TC13|TV2|BR06|Nhân viên văn phòng tái phạm vượt đèn đỏ")]
    public void Tc13()
    {
        var (h, _) = Setup(Mai);
        var pricing = h.Pricing(new IncomeProportionalStrategy());
        AddPriorViolation(pricing, Mai);
        pricing.OnViolationDetected(RedLight(Mai, T));
        ShowBreakdown(h);
        Verify("Chị Mai (25 triệu/tháng, 1 người phụ thuộc) tháng trước đã bị phạt không đội mũ bảo hiểm; " +
               "hôm nay tiếp tục vượt đèn đỏ nên không được giảm lần đầu.",
            $"Xe máy {Mai.Plate}, vượt đèn đỏ lúc 12:00 02/03/2026; đã có 1 vi phạm trong 12 tháng; chiến lược: theo thu nhập",
            "Mức phạt: 4.000.000 đ; nằm trong khung NĐ168 (4–6 triệu): có",
            $"Mức phạt: {Money(Last(h).FinalAmount)}; nằm trong khung NĐ168 (4–6 triệu): " +
            $"{(Last(h).FinalAmount is >= 4_000_000 and <= 6_000_000 ? "có" : "không")}");
    }

    [Fact(DisplayName = "TC14|TV2|BR08, BR11|Người thu nhập cao vi phạm giờ cao điểm ở khu trường học")]
    public void Tc14()
    {
        var (h, _) = Setup(Bao);
        h.Roads.SchoolZoneRoads.Add(RoadId);
        var pricing = h.Pricing(new IncomeProportionalStrategy());
        AddPriorViolation(pricing, Bao);
        pricing.OnViolationDetected(RedLight(Bao, T.AddHours(-4))); // 08:00, giờ cao điểm
        ShowBreakdown(h);
        Verify("Anh Bảo (giám đốc, 100 triệu/tháng) vượt đèn đỏ lúc 08:00 trước cổng trường THCS, đúng giờ học sinh " +
               "vào lớp. Mức theo thu nhập rất cao nhưng không được vượt trần của hệ thống.",
            $"Xe máy {Bao.Plate}, vượt đèn đỏ 08:00 02/03/2026, khu trường học + giờ cao điểm; đã có 1 vi phạm trước đó",
            "Mức phạt: 18.000.000 đ (bằng trần 3 × 6.000.000 đ)",
            $"Mức phạt: {Money(Last(h).FinalAmount)} (bằng trần 3 × 6.000.000 đ)");
    }

    [Fact(DisplayName = "TC15|TV2|UC05, Strategy|Đổi chính sách định giá khi hệ thống đang chạy")]
    public void Tc15()
    {
        string Price(string policy)
        {
            var (h, _) = Setup(Mai);
            h.Roads.SchoolZoneRoads.Add(RoadId);
            var service = h.Pricing(new IncomeProportionalStrategy());
            new FinePricingController(service, h.Risk).SetPricingPolicy(policy);
            service.OnViolationDetected(RedLight(Mai, T.AddHours(-4)));
            return Money(Last(h).FinalAmount);
        }

        Verify("Quản trị viên muốn so sánh chính sách: chuyển từ \"theo thu nhập\" sang \"NĐ168 cố định\", sau đó sang " +
               "\"mô hình Anh\", rồi tính lại cùng một vi phạm của chị Mai.",
            $"Xe máy {Mai.Plate} vượt đèn đỏ lần đầu, 08:00, khu trường học; chọn chính sách decree168 rồi uk",
            "NĐ168 cố định: 5.865.000 đ; mô hình Anh: 3.383.654 đ",
            $"NĐ168 cố định: {Price("decree168")}; mô hình Anh: {Price("uk")}");
    }

    [Fact(DisplayName = "TC16|TV2|BR07|Hệ số rủi ro tái phạm tăng mức phạt")]
    public void Tc16()
    {
        var (h, _) = Setup(Mai);
        var pricing = h.Pricing(new HybridIncomeRiskStrategy(h.Risk));
        AddPriorViolation(pricing, Mai);
        var risk = h.Risk.ComputeRiskScore(Mai.Cccd, T);
        pricing.OnViolationDetected(RedLight(Mai, T));
        ShowBreakdown(h);
        Verify("Chính sách \"thu nhập + rủi ro\": chị Mai đã có 1 lần vi phạm trong 12 tháng, GPLX còn đủ 12 điểm, " +
               "chưa từng vi phạm nồng độ cồn. Hôm nay chị vượt đèn đỏ.",
            $"Xe máy {Mai.Plate}, vượt đèn đỏ 12:00 02/03/2026; chiến lược: hybrid",
            "Hệ số rủi ro R = 0,08; mức phạt: 4.160.000 đ (= 4.000.000 × (1 + 0,5 × 0,08))",
            $"Hệ số rủi ro R = {risk.ToString("0.00").Replace('.', ',')}; mức phạt: {Money(Last(h).FinalAmount)} (= 4.000.000 × (1 + 0,5 × 0,08))");
    }

    [Fact(DisplayName = "TC17|TV2|BR08, Decorator|Không đội mũ lúc 23:00 và từ chối ký biên bản")]
    public void Tc17()
    {
        var (h, _) = Setup(Hung);
        h.Pricing(new Decree168FixedStrategy())
            .OnViolationDetected(OnSite(Hung, ViolationType.NO_HELMET, T.AddHours(11), signed: false)); // 23:00
        ShowBreakdown(h);
        Verify("23:00, anh Hùng chở hàng không đội mũ bảo hiểm và bị tổ tuần tra dừng xe. Anh không đồng ý và từ chối " +
               "ký biên bản. Đây là lần vi phạm đầu tiên.",
            $"Xe máy {Hung.Plate}, không đội mũ, 23:00 02/03/2026, không ký; chiến lược NĐ168 (mức giữa 500.000 đ)",
            "Mức phạt: 514.250 đ (= 500.000 × 1,10 ban đêm × 1,10 từ chối ký × 0,85 lần đầu)",
            $"Mức phạt: {Money(Last(h).FinalAmount)} (= 500.000 × 1,10 ban đêm × 1,10 từ chối ký × 0,85 lần đầu)");
    }

    [Fact(DisplayName = "TC18|TV2|UC06, BR09|Gửi thông báo phạt nguội và nhắc lại khi quá hạn")]
    public void Tc18()
    {
        var (h, _) = Setup(Hung);
        h.Pricing(new Decree168FixedStrategy()).OnViolationDetected(RedLight(Hung, T));
        var ticket = (ColdFineTicket)Last(h);
        var first = $"Gửi {ticket.Notice!.Channel} tới {Hung.Phone}, hạn nộp {Date(ticket.DueDate)}";
        var early = h.Notifications.ResendOverdue(T.AddDays(10));
        var late = h.Notifications.ResendOverdue(T.AddDays(16));
        var actual = $"{first}; ngày 12/03 gửi lại {early} thông báo; ngày 18/03 gửi lại {late} thông báo; " +
                     $"hạn nộp mới {Date(ticket.DueDate)}";
        Verify("Camera ghi anh Hùng vượt đèn đỏ. Anh không đăng ký email nên hệ thống nhắn SMS. " +
               "Quá hạn mà anh vẫn chưa nộp, hệ thống tự gửi lại và gia hạn.",
            $"Chủ xe {Hung.Plate}, SĐT {Hung.Phone}, không có email; vi phạm 02/03/2026; kiểm tra quá hạn ngày 12/03 và 18/03",
            $"Gửi SMS tới {Hung.Phone}, hạn nộp 17/03/2026; ngày 12/03 gửi lại 0 thông báo; " +
            "ngày 18/03 gửi lại 1 thông báo; hạn nộp mới 02/04/2026", actual);
    }

    [Fact(DisplayName = "TC19|TV2|BR10|Trừ điểm, treo và phục hồi GPLX; tính lãi chậm nộp")]
    public void Tc19()
    {
        var license = new DrivingLicense("GPLX-BAO", "A1");
        license.DeductPoints(10, T);
        var afterFirst = license.Points;
        license.DeductPoints(4, T);
        var state = $"12 → {afterFirst} → {license.Points} điểm, GPLX {(license.Status == LicenseStatus.SUSPENDED ? "bị treo" : "còn hiệu lực")}";
        var early = license.TryRestorePoints(T.AddMonths(5), passedTest: true);
        var ok = license.TryRestorePoints(T.AddMonths(7), passedTest: true);
        var ticket = new OnSiteTicket(Bao.Cccd, OnSite(Bao, ViolationType.NO_HELMET, T), 500_000, 1_000_000,
            "NĐ168", 0, T, OfficerId);
        var fee = ticket.CalculateLateFee(ticket.DueDate.AddDays(10));
        string Yes(bool b) => b ? "được phục hồi" : "chưa được";
        Verify("Anh Bảo bị trừ 10 điểm vì vi phạm cồn mức 3, sau đó trừ tiếp 4 điểm nên GPLX hết điểm. Anh thi lại " +
               "kiến thức pháp luật và xin phục hồi. Một biên bản 1 triệu đồng khác của anh nộp trễ 10 ngày.",
            "Trừ 10 rồi 4 điểm ngày 02/03/2026; xin phục hồi sau 5 tháng và 7 tháng (đã đạt kiểm tra); lãi 0,05%/ngày",
            "12 → 2 → 0 điểm, GPLX bị treo; sau 5 tháng: chưa được; sau 7 tháng: được phục hồi, 12 điểm; " +
            "lãi chậm nộp 10 ngày: 5.000 đ",
            $"{state}; sau 5 tháng: {Yes(early)}; sau 7 tháng: {Yes(ok)}, {license.Points} điểm; " +
            $"lãi chậm nộp 10 ngày: {Money(fee)}");
    }

    [Fact(DisplayName = "TC20|TV2|UC07, UC08|Công dân nộp phạt trực tuyến và báo cáo đối chiếu")]
    public void Tc20()
    {
        var (h, _) = Setup(Hung);
        h.Pricing(new IncomeProportionalStrategy()).OnViolationDetected(RedLight(Hung, T));
        var service = new TicketService(h.Tickets, h.Citizens);
        var id = Last(h).TicketId;

        var other = Outcome(() => service.PayTicket(id, Mai.Cccd, T));
        var first = Outcome(() => service.PayTicket(id, Hung.Cccd, T));
        var status = Last(h).Status == TicketStatus.PAID ? "ĐÃ NỘP" : "CHƯA NỘP";
        var again = Outcome(() => service.PayTicket(id, Hung.Cccd, T));
        var report = service.CompareFixedVsIncome();

        Verify("Anh Hùng tra cứu biên bản vượt đèn đỏ trên cổng dịch vụ công và nộp phạt. Chị Mai nhập nhầm mã biên bản " +
               "của anh Hùng; anh Hùng bấm nộp hai lần. Cuối ngày, cán bộ xem báo cáo so sánh NĐ168 với mức theo thu nhập.",
            $"Biên bản của CCCD {Hung.Cccd}; chị Mai (CCCD {Mai.Cccd}) nộp thử; anh Hùng nộp 2 lần; mở báo cáo UC08",
            "Chị Mai nộp: từ chối (ValidationException: Biên bản không thuộc CCCD đang tra cứu.); anh Hùng nộp: chấp nhận; " +
            "trạng thái: ĐÃ NỘP; nộp lần hai: từ chối (ValidationException: Biên bản đã nộp.); " +
            "báo cáo: NĐ168 5.000.000 đ, theo thu nhập 1.000.000 đ",
            $"Chị Mai nộp: {other}; anh Hùng nộp: {first}; trạng thái: {status}; nộp lần hai: {again}; " +
            $"báo cáo: NĐ168 {Money(report.TotalDecreeMidFine)}, theo thu nhập {Money(report.TotalIncomeBased)}");
    }
}
