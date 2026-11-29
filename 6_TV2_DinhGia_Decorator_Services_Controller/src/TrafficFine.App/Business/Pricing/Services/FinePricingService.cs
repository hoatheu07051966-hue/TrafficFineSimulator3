using TrafficFine.Business.Pricing.Decorators;
using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Business.Pricing.Strategies;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;
using TrafficFine.Core.Interfaces;

namespace TrafficFine.Business.Pricing.Services;

/// <summary>
/// Context của Strategy; ConcreteObserver (Bảng 2.3-16). Định giá mức phạt theo BR11,
/// trừ điểm GPLX (BR10), lập biên bản và gửi thông báo phạt nguội (BR09).
/// </summary>
public class FinePricingService : IViolationObserver
{
    private IFinePricingStrategy _activeStrategy;
    private readonly IVehicleRepository _vehicleRepo;
    private readonly ICitizenRepository _citizenRepo;
    private readonly IFineRuleRepository _ruleRepo;
    private readonly ITicketRepository _ticketRepo;
    private readonly RiskScoringService _riskService;
    private readonly NotificationService _notificationService;
    private readonly PricingSettings _settings;
    private readonly IRoadInfoLookup? _roadLookup;

    public FinePricingService(
        IFinePricingStrategy initialStrategy,
        IVehicleRepository vehicleRepo,
        ICitizenRepository citizenRepo,
        IFineRuleRepository ruleRepo,
        ITicketRepository ticketRepo,
        RiskScoringService riskService,
        NotificationService notificationService,
        PricingSettings settings,
        IRoadInfoLookup? roadLookup = null)
    {
        _activeStrategy = initialStrategy ?? throw new ValidationException("Cần chiến lược định giá ban đầu.");
        _vehicleRepo = vehicleRepo;
        _citizenRepo = citizenRepo;
        _ruleRepo = ruleRepo;
        _ticketRepo = ticketRepo;
        _riskService = riskService;
        _notificationService = notificationService;
        _settings = settings;
        _roadLookup = roadLookup;
    }

    public IFinePricingStrategy ActiveStrategy => _activeStrategy;

    /// <summary>Admin đổi chiến lược ngay khi đang chạy (UC05).</summary>
    public void SetStrategy(IFinePricingStrategy strategy) =>
        _activeStrategy = strategy ?? throw new ValidationException("Chiến lược không được null.");

    /// <summary>
    /// Nhận bản ghi từ một trong hai kênh và lập biên bản tương ứng (UC05).
    /// </summary>
    public void OnViolationDetected(ViolationRecord record)
    {
        if (record is null) return;

        // (2) Xác định người chịu phạt: phạt nguội tra chủ xe từ biển số; tại chỗ dùng ViolatorCccd.
        var citizen = ResolveCitizen(record);

        // (3) Tra FineRule theo (loại xe, mã lỗi, mức độ) và đếm vi phạm trong 12 tháng.
        var rule = _ruleRepo.Find(record.VehicleCategory, record.ViolationType, record.SeverityLevel);
        var isFirstOffense = _riskService.CountViolations12M(citizen.Cccd, record.Timestamp) == 0;

        // (4) Tạo FineContext và tính mức phạt theo BR11.
        var isSchoolZone = _roadLookup?.IsSchoolZone(record.RoadId) ?? false;
        var isPeakHour = _settings.IsPeakHour(record.Timestamp);
        var refusedToSign = record is OnSiteViolationRecord { ViolatorSigned: false };

        var ctx = new FineContext(record, citizen, rule, _settings,
            isSchoolZone, isPeakHour, refusedToSign, isFirstOffense);

        var calculator = BuildCalculatorChain();
        var f1 = calculator.Calculate(ctx);
        var finalAmount = ApplyBounds(f1, rule);
        var bounds = _activeStrategy.GetBounds(rule);

        ctx.AddStep($"Chặn sàn–trần (BR11): min(max({f1:N0}, {bounds.Floor:N0}), {bounds.Ceiling:N0}) = {finalAmount:N0} VNĐ");
        var decreeMid = rule.GetDecreeMidFine();
        ctx.AddStep($"Mốc đối chiếu NĐ168 (mức giữa khung) = {decreeMid:N0} VNĐ");

        // (5) Trừ điểm GPLX (BR10).
        var pointsDeducted = DeductPoints(citizen, rule, record.Timestamp);

        // (6) Lập ColdFineTicket hoặc OnSiteTicket và lưu; phạt nguội gửi thông báo (BR09).
        ViolationTicket ticket = record is ColdViolationRecord
            ? new ColdFineTicket(citizen.Cccd, record, decreeMid, finalAmount,
                _activeStrategy.Name(), pointsDeducted, record.Timestamp, ctx.Breakdown,
                lateFeeRatePerDay: _settings.LateFeeRatePerDay)
            : new OnSiteTicket(citizen.Cccd, record, decreeMid, finalAmount,
                _activeStrategy.Name(), pointsDeducted, record.Timestamp,
                ((OnSiteViolationRecord)record).OfficerId,
                vehicleImpounded: record.ViolationType == ViolationType.ALCOHOL,
                breakdown: ctx.Breakdown, onSiteDueDays: _settings.OnSiteDueDays,
                lateFeeRatePerDay: _settings.LateFeeRatePerDay);

        _ticketRepo.Add(ticket);
        _citizenRepo.Update(citizen);

        if (ticket is ColdFineTicket coldTicket)
        {
            var notice = _notificationService.SendColdFineNotice(coldTicket, citizen, record.Timestamp);
            coldTicket.AttachNotice(notice);
            _ticketRepo.Update(coldTicket);
        }
    }

    /// <summary>
    /// BR11 — dựng chuỗi Decorator quanh chiến lược đang chọn. Nếu chiến lược dùng lịch sử
    /// vi phạm (Hybrid) thì KHÔNG gắn FirstOffenseDiscountDecorator để tránh tính hai lần (BR07).
    /// </summary>
    private IFineCalculator BuildCalculatorChain()
    {
        IFineCalculator chain = new BaseFineCalculator(_activeStrategy);
        chain = new SchoolZoneDecorator(chain);
        chain = new PeakHourDecorator(chain);
        chain = new NightTimeDecorator(chain);
        chain = new RefusalToSignDecorator(chain);
        if (!_activeStrategy.UsesOffenseHistory())
        {
            chain = new FirstOffenseDiscountDecorator(chain);
        }
        return chain;
    }

    /// <summary>BR11 — chặn sàn–trần theo khung của chiến lược đang chọn (đa hình, không is-check).</summary>
    private decimal ApplyBounds(decimal amount, FineRule rule) =>
        _activeStrategy.GetBounds(rule).Clamp(amount);

    private Citizen ResolveCitizen(ViolationRecord record)
    {
        if (record is ColdViolationRecord)
        {
            var vehicle = _vehicleRepo.FindByPlate(record.LicensePlate)
                ?? throw new EntityNotFoundException($"Không tìm thấy chủ xe cho biển số {record.LicensePlate}.");
            return _citizenRepo.FindByCccd(vehicle.OwnerCccd)
                ?? throw new EntityNotFoundException($"Không tìm thấy công dân CCCD {vehicle.OwnerCccd}.");
        }

        var onsite = (OnSiteViolationRecord)record;
        return _citizenRepo.FindByCccd(onsite.ViolatorCccd)
            ?? throw new EntityNotFoundException($"Không tìm thấy công dân CCCD {onsite.ViolatorCccd}.");
    }

    /// <summary>BR10 — P_mới = max(0, P_cũ − PointDeduction).</summary>
    private int DeductPoints(Citizen citizen, FineRule rule, DateTime when)
    {
        var license = citizen.License;
        if (license is null || rule.PointDeduction <= 0) return 0;

        var before = license.Points;
        license.DeductPoints(rule.PointDeduction, when);
        return before - license.Points;
    }
}
