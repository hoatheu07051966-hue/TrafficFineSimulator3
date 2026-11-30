using System.Text;
using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Business.Pricing.Services;
using TrafficFine.Business.Pricing.Strategies;
using TrafficFine.Business.Simulation.Domain;
using TrafficFine.Business.Simulation.Services;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;
using TrafficFine.Core.Interfaces;
using TrafficFine.DataAccess;
using TrafficFine.Presentation.Controllers;
using TrafficFine.Presentation.Views;
using TrafficFine.Business.Pricing.Interfaces;
using TrafficFine.Business.Simulation.Interfaces;

namespace TrafficFine;

/// <summary>
/// Composition root (Chương 3.1): khởi tạo toàn bộ đối tượng, nối các tầng qua interface
/// và Attach observer — nơi duy nhất biết tất cả lớp cụ thể.
/// </summary>
public static class Program
{
    /// <summary>Giờ hệ thống ban đầu của menu/demo (giờ cao điểm).</summary>
    private static readonly DateTime DefaultSystemTime = new(2026, 3, 2, 8, 30, 0, DateTimeKind.Utc);

    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var baseDir = AppContext.BaseDirectory;
        var isDemo = IsDemo(args);

        try
        {
            // Demo luôn chạy trên bản sao mới của dữ liệu gốc (SeedData) để mỗi lần chạy cho cùng
            // kết quả và không làm đổi dữ liệu của chế độ tương tác.
            var dataDir = isDemo ? PrepareDemoData(baseDir) : Path.Combine(baseDir, "Data");
            var failures = Run(baseDir, dataDir, args);
            if (isDemo && failures > 0)
            {
                Console.Error.WriteLine($"Demo KHÔNG ĐẠT: {failures} thao tác thất bại (xem logs/system.log).");
                return 2;
            }
            return 0;
        }
        catch (TrafficSystemException ex)
        {
            LogSystemError(ex);
            Console.Error.WriteLine($"Lỗi hệ thống: {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            LogSystemError(ex);
            Console.Error.WriteLine($"Lỗi không mong đợi: {ex.Message}");
            return 1;
        }
    }

    private static bool IsDemo(string[] args) => args.Length > 0 && args[0] is "--demo" or "--run";

    /// <summary>Tạo thư mục DemoData mới, chép citizens/vehicles/tickets từ SeedData (dữ liệu gốc).</summary>
    private static string PrepareDemoData(string baseDir)
    {
        var seedDir = Path.Combine(baseDir, "SeedData");
        if (!Directory.Exists(seedDir))
            throw new ConfigLoadException($"Không tìm thấy dữ liệu gốc cho demo: {seedDir}");
        var demoDir = Path.Combine(baseDir, "DemoData");
        try
        {
            if (Directory.Exists(demoDir)) Directory.Delete(demoDir, recursive: true);
            Directory.CreateDirectory(demoDir);
            foreach (var file in Directory.GetFiles(seedDir, "*.json"))
            {
                var target = Path.Combine(demoDir, Path.GetFileName(file));
                File.Copy(file, target);
                File.SetAttributes(target, FileAttributes.Normal); // bản sao luôn ghi được
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ConfigLoadException($"Không chuẩn bị được dữ liệu demo tại {demoDir}: {ex.Message}", ex);
        }
        return demoDir;
    }

    /// <summary>Chạy ứng dụng; trả về số thao tác thất bại (lỗi controller hoặc observer).</summary>
    private static int Run(string baseDir, string dataDir, string[] args)
    {
        var failures = 0;
        ControllerGuard.OnError = ex => { failures++; LogSystemError(ex); };

        // 1) Cấu hình từ Config/*.json (ConfigLoader ném ConfigLoadException khi lỗi).
        var configLoader = new ConfigLoader();
        var settings = configLoader.LoadSettings();
        var rules = configLoader.LoadFineRules();

        // 2) Repository (DataAccess) cài các interface trong Core.
        var vehicleRepo = new JsonVehicleRepository(dataDir);
        var citizenRepo = new JsonCitizenRepository(dataDir);
        var ticketRepo = new JsonTicketRepository(dataDir, persist: true);
        if (ticketRepo.CorruptBackupPath is not null)
        {
            Console.Error.WriteLine($"Cảnh báo: tickets.json bị hỏng, đã sao lưu sang {ticketRepo.CorruptBackupPath} " +
                                    "và bắt đầu với danh sách biên bản rỗng.");
        }
        var ruleRepo = new JsonFineRuleRepository(rules);

        // 3) Phân hệ 2 services.
        var riskService = new RiskScoringService(ticketRepo, citizenRepo);
        var notificationService = new NotificationService(ticketRepo);
        var ticketService = new TicketService(ticketRepo, citizenRepo);

        // 4) Engine mô phỏng (Phân hệ 1) + Observer ghi log. Đồng hồ engine là "giờ hệ thống"
        //    dùng chung (menu đổi giờ gọi engine.SetClock); khung vàng nhấp nháy lấy từ cấu hình.
        var engine = new SimulationEngine(seed: 42, startClock: DefaultSystemTime)
        {
            NightFlashingStartHour = settings.NightFlashingStartHour,
            NightFlashingEndHour = settings.NightFlashingEndHour
        };

        // IRoadInfoLookup: Phân hệ 2 biết tuyến có phải khu vực trường học mà không
        // phụ thuộc trực tiếp gói Simulation.
        var roadLookup = new EngineRoadLookup(engine);

        // Chiến lược định giá: mặc định "income", đổi được từ dòng lệnh
        // (decree168 | income | hybrid) — ví dụ: TrafficFine.App hybrid
        var initialStrategy = ParseStrategy(args, riskService, settings);

        var pricingService = new FinePricingService(
            initialStrategy,
            vehicleRepo, citizenRepo, ruleRepo, ticketRepo,
            riskService, notificationService, settings, roadLookup);

        var auditLogger = new AuditLogger(Path.Combine(baseDir, "logs", "violations.log"));

        // Attach: hai kênh (phạt nguội và tại chỗ) cùng đổ sự kiện về FinePricingService + AuditLogger.
        var onSiteService = new OnSiteInspectionService(vehicleRepo, citizenRepo);
        engine.Attach(pricingService);
        engine.Attach(auditLogger);
        onSiteService.Attach(pricingService);
        onSiteService.Attach(auditLogger);

        void ReportObserverError(Exception ex)
        {
            failures++;
            LogSystemError(ex);
            Console.Error.WriteLine($"Không lập được biên bản: {ex.Message} (đã ghi logs/system.log)");
        }

        engine.OnObserverError = ReportObserverError;
        onSiteService.OnObserverError = ReportObserverError;

        // 5) Seed cán bộ CSGT.
        var officer = new TrafficPoliceOfficer("CS01", "Trần Văn An", "Thượng úy");
        officer.AssignedCheckpoint = "Chốt 1";
        onSiteService.AddOfficer(officer);

        // 6) Controllers.
        var infrastructure = new InfrastructureController(engine, settings.CooldownSec,
            message => LogSystemError(new TrafficSystemException(message)));
        var simulation = new SimulationController(engine, onSiteService);
        var pricing = new FinePricingController(pricingService, riskService, settings);
        var notification = new NotificationController(notificationService);
        var report = new ReportController(ticketService, riskService, () => engine.Clock);
        var onSite = new OnSiteInspectionController(onSiteService, ticketService);
        var portal = new CitizenPortalController(ticketService);

        if (IsDemo(args))
        {
            RunDemo(engine, infrastructure, simulation, pricing, notification, report, onSite, portal, args);
            return failures;
        }

        // Mặc định: chế độ tương tác. (Chạy demo: TrafficFine.App --demo)
        var menu = new InteractiveMenu(
            infrastructure, simulation, pricing, notification, report, onSite, portal,
            DefaultSystemTime,
            Console.In, Console.Out);
        menu.Run();
        return 0; // chế độ tương tác: lỗi đã hiện cho người dùng, không tính là thoát lỗi
    }

    /// <summary>Dựng kịch bản demo tích hợp: hạ tầng → mô phỏng → CSGT → tra cứu → báo cáo.</summary>
    private static void RunDemo(
        SimulationEngine engine,
        InfrastructureController infrastructure,
        SimulationController simulation,
        FinePricingController pricing,
        NotificationController notification,
        ReportController report,
        OnSiteInspectionController onSite,
        CitizenPortalController portal,
        string[] args)
    {
        var outw = Console.Out;
        var now = new DateTime(2026, 3, 2, 8, 30, 0, DateTimeKind.Utc); // giờ cao điểm

        // UC01 — hạ tầng: tuyến trường học (SchoolZone), 1 nút giao, 1 camera, làn cho xe máy/ô tô.
        var road = infrastructure.ConfigureRoad("R1", "Đường Nguyễn Trãi", 50, 500, isSchoolZone: true);
        road.AllowLane(VehicleCategory.MOTORBIKE, 0);
        road.AllowLane(VehicleCategory.CAR, 1, 2);
        road.AllowLane(VehicleCategory.TRUCK, 2);
        road.AddNoParkingZone(100, 150);
        var node = infrastructure.AddIntersection("N1", road, stopLinePosM: 200, greenSec: 20, yellowSec: 5, redSec: 20);
        infrastructure.AddCamera(node, "CAM1", positionM: 200, scanRadiusM: 100);

        // Xe đang chạy quá tốc độ + vượt vạch dừng + sai làn, đúng giờ đèn đỏ.
        var car = new Car("51A-23456", "000000000002");
        car.CurrentSpeedKmh = 80; // 80 - 50 = 30 km/h vượt → bậc 3
        car.CurrentLane = 0;     // sai làn của ô tô
        car.PrevPositionM = 190; // vượt vạch dừng ở 200
        car.PositionM = 210;
        car.PreservePrevPosition = true; // giữ mốc vượt vạch, Move() không ghi đè PrevPositionM
        engine.AddVehicle(car);
        node.GetLight().ChangeState(new Business.Simulation.LightStates.RedState());

        engine.SetClock(now);
        outw.WriteLine("=== DEMO TrafficFineSystem ===");
        outw.WriteLine($"Chiến lược đang áp dụng: {pricing.ActiveStrategyName}");
        simulation.RunSimulation(ticks: 1, dt: 1.0);

        // UC04 — CSGT lập biên bản tại chỗ (nồng độ cồn mức 3 + không mũ + không bằng lái).
        var police = new PoliceCheckpointView(onSite, outw);
        outw.WriteLine();
        outw.WriteLine("── CSGT lập biên bản tại chỗ ──");
        police.RecordViolation("CS01", "000000000001", "29A-01234",
            new InspectionResult(0.55, WearingHelmet: false, LicensePresented: false,
                ViolatorPresent: true, Signed: true) { RoadId = "R1" }, now);

        // UC07 — công dân tra cứu và nộp phạt.
        var citizen = new CitizenMenuView(portal, outw);
        outw.WriteLine();
        outw.WriteLine("── Công dân tra cứu biên bản ──");
        citizen.ShowTickets("000000000001", now);

        // UC08 — báo cáo.
        outw.WriteLine();
        var admin = new AdminMenuView(infrastructure, simulation, pricing, notification, report, outw);
        admin.ShowPricingPolicies();
    }

    /// <summary>Đọc chiến lược từ args[0] (nếu không phải flag). Mặc định: income.</summary>
    private static IFinePricingStrategy ParseStrategy(string[] args, RiskScoringService riskService,
        PricingSettings settings)
    {
        var name = args.FirstOrDefault(a => a is "decree168" or "income" or "hybrid" or "uk") ?? "income";
        return name switch
        {
            "decree168" => new Decree168FixedStrategy(),
            "hybrid" => new HybridIncomeRiskStrategy(riskService, settings),
            "uk" => new UKWeeklyCapStrategy(),
            _ => new IncomeProportionalStrategy(settings),
        };
    }

    private static void LogSystemError(Exception ex)
    {
        try
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "system.log"),
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {ex.GetType().Name}: {ex.Message}{Environment.NewLine}");
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Bọc SimulationEngine thành IRoadInfoLookup cho Phân hệ 2.</summary>
    private sealed class EngineRoadLookup : IRoadInfoLookup
    {
        private readonly SimulationEngine _engine;

        public EngineRoadLookup(SimulationEngine engine) => _engine = engine;

        public bool IsSchoolZone(string roadId) => _engine.FindRoad(roadId)?.IsSchoolZone ?? false;
    }
}
