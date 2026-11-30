using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Business.Pricing.Strategies;
using TrafficFine.Business.Simulation.Domain;
using TrafficFine.Business.Simulation.LightStates;
using TrafficFine.Business.Simulation.Services;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Interfaces;
using TrafficFine.Presentation.Controllers;
using Xunit;
using Xunit.Abstractions;

namespace TrafficFine.Tests;

/// <summary>10 ca của Thành viên 1: mô phỏng, camera, kênh tại chỗ (UC01–UC04, BR01–BR04).</summary>
[Trait("Suite", "Report")]
public class Tv1Tests : TestCaseBase
{
    public Tv1Tests(ITestOutputHelper output) : base(output) { }

    /// <summary>Tuyến Nguyễn Trãi trước cổng trường THCS: 50 km/h, dài 500 m.</summary>
    private static Road NguyenTrai()
    {
        var road = new Road(RoadId, "Nguyễn Trãi (Thanh Xuân, Hà Nội)", 50, 500, isSchoolZone: true);
        road.AllowLane(VehicleCategory.MOTORBIKE, 0);
        road.AllowLane(VehicleCategory.CAR, 1, 2);
        road.AddNoParkingZone(100, 150);
        return road;
    }

    private static string Lane(bool ok) => ok ? "đúng làn" : "sai làn";
    private static string Zone(bool inside) => inside ? "trong vùng cấm đỗ" : "ngoài vùng cấm đỗ";

    [Fact(DisplayName = "TC01|TV1|UC01|Cấu hình làn xe và đoạn cấm đỗ trước cổng trường")]
    public void Tc01()
    {
        var road = NguyenTrai();
        var actual = $"Ô tô ở làn 0: {Lane(road.IsCorrectLane(VehicleCategory.CAR, 0))}; " +
                     $"ô tô ở làn 1: {Lane(road.IsCorrectLane(VehicleCategory.CAR, 1))}; " +
                     $"dừng ở mốc 120 m: {Zone(road.IsInNoParkingZone(120))}; " +
                     $"dừng ở mốc 160 m: {Zone(road.IsInNoParkingZone(160))}";
        Verify("Cán bộ Sở GTVT khai báo tuyến Nguyễn Trãi trước khi bật camera: làn 0 dành cho xe máy, " +
               "làn 1–2 cho ô tô, cấm đỗ đoạn 100–150 m trước cổng trường THCS.",
            $"Ô tô {Tuan.Plate} đi làn 0, sau đó chuyển sang làn 1; một xe dừng ở mốc 120 m và mốc 160 m",
            "Ô tô ở làn 0: sai làn; ô tô ở làn 1: đúng làn; dừng ở mốc 120 m: trong vùng cấm đỗ; " +
            "dừng ở mốc 160 m: ngoài vùng cấm đỗ", actual);
    }

    [Fact(DisplayName = "TC02|TV1|UC02|Đèn tín hiệu chuyển pha theo chu kỳ (mẫu State)")]
    public void Tc02()
    {
        var engine = new SimulationEngine(seed: 1, startClock: T);
        var infra = new InfrastructureController(engine);
        var node = infra.AddIntersection("NUT-NT-KDT", NguyenTrai(), 200, greenSec: 20, yellowSec: 5, redSec: 20);
        var seen = new List<string>();
        var elapsed = 0;
        foreach (var ticks in new[] { 20, 5, 20 })
        {
            engine.Run(ticks, 1.0);
            elapsed += ticks;
            seen.Add($"sau {elapsed} giây: đèn {Vn(node.GetLight().GetColor())}");
        }
        Verify("Nút giao Nguyễn Trãi – Khuất Duy Tiến cài chu kỳ xanh 20 s, vàng 5 s, đỏ 20 s. " +
               "Chạy mô phỏng và quan sát màu đèn.",
            "Đèn bắt đầu XANH lúc 12:00:00; bước mô phỏng 1 giây; quan sát ở giây 20, 25, 45",
            "sau 20 giây: đèn VÀNG; sau 25 giây: đèn ĐỎ; sau 45 giây: đèn XANH", string.Join("; ", seen));
    }

    [Fact(DisplayName = "TC03|TV1|BR02|Phân bậc quá tốc độ khác nhau giữa ô tô và xe máy")]
    public void Tc03()
    {
        var speeds = new double[] { 54, 55, 60, 70, 71, 86 };
        Vehicle car = new Car(Tuan.Plate, Tuan.Cccd);
        Vehicle bike = new Motorbike(Hung.Plate, Hung.Cccd);
        string Tiers(Vehicle v) => string.Join(", ", speeds.Select(s => $"{s} km/h → bậc {v.GetSpeedingTier(s - 50)}"));
        Verify("Camera bắn tốc độ trên đoạn giới hạn 50 km/h. Cùng một tốc độ, ô tô và xe máy bị xếp bậc " +
               "theo bảng riêng của từng loại xe (đa hình GetSpeedingTier).",
            $"Ô tô {Tuan.Plate} và xe máy {Hung.Plate} lần lượt chạy 54, 55, 60, 70, 71, 86 km/h",
            "Ô tô: 54 km/h → bậc 0, 55 km/h → bậc 1, 60 km/h → bậc 2, 70 km/h → bậc 2, 71 km/h → bậc 3, 86 km/h → bậc 4; " +
            "Xe máy: 54 km/h → bậc 0, 55 km/h → bậc 1, 60 km/h → bậc 2, 70 km/h → bậc 2, 71 km/h → bậc 3, 86 km/h → bậc 3",
            $"Ô tô: {Tiers(car)}; Xe máy: {Tiers(bike)}");
    }

    [Fact(DisplayName = "TC04|TV1|UC03, BR02|Camera phát hiện đủ 4 lỗi phạt nguội trong một lần quét")]
    public void Tc04()
    {
        var road = NguyenTrai();
        var node = new Intersection("NUT-NT-KDT", road, 200);
        node.GetLight().ChangeState(new RedState());
        var camera = new TrafficCamera(CameraId, RoadId, 200) { ScanRadiusM = 100 };
        var car = new Car(Tuan.Plate, Tuan.Cccd)
        { CurrentSpeedKmh = 80, CurrentLane = 0, PrevPositionM = 190, PositionM = 210 };
        var parked = new Motorbike(Hung.Plate, Hung.Cccd)
        { CurrentSpeedKmh = 0, CurrentLane = 0, PrevPositionM = 120, PositionM = 120, ParkedDurationSec = 16 };

        var records = camera.Scan(new List<Vehicle> { car, parked }, road, node, T);

        var actual = string.Join("; ", records.GroupBy(r => r.LicensePlate).Select(g =>
            $"{g.Key}: " + string.Join(", ", g.Select(r =>
                r.ViolationType == ViolationType.SPEEDING ? $"{Vn(r.ViolationType)} bậc {r.SeverityLevel}" : Vn(r.ViolationType)))));
        Verify("12:00 ngày 02/03/2026, đèn đỏ tại nút Nguyễn Trãi. Ô tô của anh Tuấn chạy 80 km/h trong làn xe máy " +
               "và vượt qua vạch dừng; xe máy của anh Hùng dừng trước cổng trường để giao hàng.",
            $"Ô tô {Tuan.Plate}: 80/50 km/h, làn 0, đi từ mốc 190 m qua vạch dừng 200 m; " +
            $"xe máy {Hung.Plate}: dừng 16 giây ở mốc 120 m",
            $"{Tuan.Plate}: quá tốc độ bậc 3, vượt đèn đỏ, đi sai làn; {Hung.Plate}: đỗ xe sai quy định", actual);
    }

    [Fact(DisplayName = "TC05|TV1|BR03|Không ghi trùng cùng một lỗi trong 30 giây")]
    public void Tc05()
    {
        var road = NguyenTrai();
        var skipped = new List<string>();
        var camera = new TrafficCamera(CameraId, RoadId, 200) { ScanRadiusM = 100, OnSkipped = skipped.Add };
        var car = new Car(Tuan.Plate, Tuan.Cccd) { CurrentSpeedKmh = 80, CurrentLane = 1, PositionM = 210 };
        var list = new List<Vehicle> { car };

        var parts = new[] { 0, 29, 30 }.Select(s =>
        {
            var n = camera.Scan(list, road, null, T.AddSeconds(s)).Count;
            return $"12:00:{s:00} {(n > 0 ? $"ghi {n} bản ghi" : "bỏ qua")}";
        }).ToList();
        Steps(skipped.Select(s => "Nhật ký camera: " + s));

        Verify("Ô tô của anh Tuấn chạy 80 km/h, nằm trong vùng quét của camera qua nhiều chu kỳ quét liên tiếp. " +
               "Hệ thống chỉ được ghi một lỗi cho mỗi 30 giây.",
            $"Ô tô {Tuan.Plate}, 80/50 km/h, làn 1; camera quét lúc 12:00:00, 12:00:29, 12:00:30",
            "12:00:00 ghi 1 bản ghi; 12:00:29 bỏ qua; 12:00:30 ghi 1 bản ghi; số dòng nhật ký bỏ qua: 1",
            $"{string.Join("; ", parts)}; số dòng nhật ký bỏ qua: {skipped.Count}");
    }

    [Fact(DisplayName = "TC06|TV1|BR01|Từ chối lỗi ghi nhận sai kênh")]
    public void Tc06()
    {
        var cold = new ColdViolationRecord(VehicleCategory.CAR, ViolationType.ALCOHOL, Tuan.Plate, T, RoadId, CameraId);
        var onSite = new OnSiteViolationRecord(VehicleCategory.CAR, ViolationType.SPEEDING, Tuan.Plate, T, RoadId,
            OfficerId, Tuan.Cccd, true);
        Verify("Nồng độ cồn chỉ đo được tại chốt (kênh tại chỗ); quá tốc độ chỉ ghi qua camera (kênh phạt nguội). " +
               "Hệ thống phải chặn khi lỗi bị gửi nhầm kênh.",
            $"Camera {CameraId} gửi lỗi nồng độ cồn của xe {Tuan.Plate}; CSGT {OfficerId} lập biên bản tại chỗ lỗi quá tốc độ",
            "Camera gửi lỗi cồn: từ chối (ChannelMismatchException: Lỗi ALCOHOL không thuộc kênh phạt nguội (ColdViolationRecord).); " +
            "CSGT lập lỗi tốc độ: từ chối (ChannelMismatchException: Lỗi SPEEDING không thuộc kênh tại chỗ (OnSiteViolationRecord).)",
            $"Camera gửi lỗi cồn: {Outcome(cold.ValidateChannelConstraints)}; " +
            $"CSGT lập lỗi tốc độ: {Outcome(onSite.ValidateChannelConstraints)}");
    }

    [Fact(DisplayName = "TC07|TV1|BR04|Phân 3 mức vi phạm nồng độ cồn tại chốt kiểm tra")]
    public void Tc07()
    {
        var values = new[] { 0, 0.25, 0.26, 0.40, 0.41 };
        string Level(int l) => l == 0 ? "không vi phạm" : $"mức {l}";
        Verify("Tối thứ Bảy, tổ CSGT lập chốt đo nồng độ cồn trên đường Nguyễn Trãi. " +
               "Năm người điều khiển xe lần lượt thổi vào máy đo.",
            "Kết quả máy đo (mg/L khí thở): 0; 0,25; 0,26; 0,40; 0,41",
            "0 mg/L: không vi phạm; 0,25 mg/L: mức 1; 0,26 mg/L: mức 2; 0,40 mg/L: mức 2; 0,41 mg/L: mức 3",
            string.Join("; ", values.Select(c =>
                $"{(c == 0 ? "0" : c.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ','))} mg/L: " +
                Level(TrafficPoliceOfficer.ClassifyAlcohol(c).Level))));
    }

    [Fact(DisplayName = "TC08|TV1|BR04|Kiểm tra mũ bảo hiểm và GPLX tại chốt")]
    public void Tc08()
    {
        var officer = new TrafficPoliceOfficer(OfficerId, "Đỗ Minh Đức", "Thượng úy");
        var result = new InspectionResult(0, WearingHelmet: false, LicensePresented: false,
            ViolatorPresent: true, Signed: true);
        var hung = new Citizen(Hung.Cccd, Hung.Name, Hung.Income, Hung.Dependents, new DrivingLicense("GPLX-HUNG", "A1"));
        var tuan = new Citizen(Tuan.Cccd, Tuan.Name, Tuan.Income, Tuan.Dependents, new DrivingLicense("GPLX-TUAN", "B"));
        var nam = new Citizen("001092056789", "Hoàng Văn Nam", 8_000_000m, 0, new DrivingLicense("GPLX-NAM", "A1", 0, suspendedDate: T.AddMonths(-1)));
        string Check(Vehicle v, Citizen c)
        {
            var list = officer.ConductInspection(v, c, result, T).Select(r => Vn(r.ViolationType)).ToList();
            return list.Count == 0 ? "không lập lỗi" : "lập lỗi " + string.Join(" + ", list);
        }

        var actual = $"Anh Hùng (xe máy): {Check(new Motorbike(Hung.Plate, hung.Cccd), hung)}; " +
                     $"anh Tuấn (ô tô): {Check(new Car(Tuan.Plate, tuan.Cccd), tuan)}; " +
                     $"anh Nam (GPLX bị treo, 0 điểm): {Check(new Motorbike("29C1-246.80", nam.Cccd), nam)}; " +
                     $"CSGT nhận cảnh báo GPLX của anh Nam: {(TrafficPoliceOfficer.GetLicenseWarning(nam) is not null ? "có" : "không")}";
        Verify("Thượng úy Đỗ Minh Đức dừng 3 xe kiểm tra hành chính. Cả 3 người không xuất trình được GPLX " +
               "và không đội mũ bảo hiểm (nếu đi xe máy).",
            $"Anh Hùng – xe máy {Hung.Plate}; anh Tuấn – ô tô {Tuan.Plate}; anh Nam – xe máy 29C1-246.80, GPLX đã hết điểm",
            "Anh Hùng (xe máy): lập lỗi không đội mũ bảo hiểm + không xuất trình GPLX; " +
            "anh Tuấn (ô tô): lập lỗi không xuất trình GPLX; " +
            "anh Nam (GPLX bị treo, 0 điểm): lập lỗi không đội mũ bảo hiểm; CSGT nhận cảnh báo GPLX của anh Nam: có",
            actual);
    }

    [Fact(DisplayName = "TC09|TV1|UC04|Biên bản tại chỗ bắt buộc có mặt CSGT và người vi phạm")]
    public void Tc09()
    {
        var h = NewHarness();
        h.Add(Hung);
        var service = new OnSiteInspectionService(h.Vehicles, h.Citizens);
        service.AddOfficer(new TrafficPoliceOfficer(OfficerId, "Đỗ Minh Đức", "Thượng úy"));
        service.Attach(h.Pricing(new Decree168FixedStrategy()));
        var absent = new InspectionResult(0.3, true, true, ViolatorPresent: false, Signed: true);
        var present = absent with { ViolatorPresent = true };

        var actual = $"Người vi phạm vắng mặt: {Outcome(() => service.Inspect(OfficerId, Hung.Cccd, Hung.Plate, absent, T))}; " +
                     $"bỏ trống mã CSGT: {Outcome(() => service.Inspect("", Hung.Cccd, Hung.Plate, present, T))}; " +
                     $"số biên bản đã lập: {h.Tickets.GetAll().Count}";
        Verify("Xe máy của anh Hùng đo được 0,3 mg/L nồng độ cồn nhưng người lái bỏ đi trước khi lập biên bản; " +
               "lần khác, cán bộ nhập biên bản mà quên mã hiệu CSGT.",
            $"CCCD {Hung.Cccd}, xe {Hung.Plate}, nồng độ 0,3 mg/L; lần 1: vắng mặt người vi phạm; lần 2: mã CSGT rỗng",
            "Người vi phạm vắng mặt: từ chối (PresenceRequiredException: Người vi phạm không có mặt — không thể lập biên bản tại chỗ.); " +
            "bỏ trống mã CSGT: từ chối (PresenceRequiredException: Thiếu mã hiệu CSGT (OfficerId).); số biên bản đã lập: 0",
            actual);
    }

    private sealed class CountingObserver : IViolationObserver
    {
        public int Count { get; private set; }
        public void OnViolationDetected(ViolationRecord record) => Count++;
    }

    [Fact(DisplayName = "TC10|TV1|UC03, Observer|Một vi phạm được phát tới mọi bộ nhận đã đăng ký")]
    public void Tc10()
    {
        var h = NewHarness();
        h.Add(Tuan);
        var engine = new SimulationEngine(seed: 1, startClock: T);
        var road = NguyenTrai();
        var node = new Intersection("NUT-NT-KDT", road, 400);
        node.AddCamera(new TrafficCamera(CameraId, RoadId, 100) { ScanRadiusM = 50 });
        engine.AddIntersection(node);
        engine.AddVehicle(new Car(Tuan.Plate, Tuan.Cccd) { CurrentSpeedKmh = 80, CurrentLane = 1, PositionM = 80 });
        var counter = new CountingObserver();
        engine.Attach(h.Pricing(new Decree168FixedStrategy()));
        engine.Attach(counter);
        engine.Attach(counter); // đăng ký trùng bị bỏ qua

        var emitted = engine.Run(1, 1.0);
        var tickets = h.Tickets.GetAll();

        var actual = $"Engine phát {emitted} sự kiện; bộ đếm nhận {counter.Count} lần; " +
                     $"bộ định giá lập {tickets.OfType<ColdFineTicket>().Count()} biên bản phạt nguội cho {tickets.Single().Record.LicensePlate}";
        Verify("Ô tô của anh Tuấn chạy quá tốc độ qua camera. Sự kiện vi phạm gửi đồng thời cho bộ định giá và " +
               "bộ đếm thống kê; bộ đếm bị đăng ký nhầm 2 lần.",
            $"Ô tô {Tuan.Plate} 80/50 km/h đi qua {CameraId}; chạy 1 bước mô phỏng",
            $"Engine phát 1 sự kiện; bộ đếm nhận 1 lần; bộ định giá lập 1 biên bản phạt nguội cho {Tuan.Plate}", actual);
    }
}
