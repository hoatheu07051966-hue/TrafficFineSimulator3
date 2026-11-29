using TrafficFine.Core.Exceptions;
using TrafficFine.Business.Pricing.Strategies;
using TrafficFine.Business.Pricing.Services;

namespace TrafficFine.Presentation.Controllers;

/// <summary>
/// UC05 — Chọn chính sách &amp; định giá mức phạt. Admin đổi chiến lược để so sánh.
/// Controller đăng ký tên chính sách (Bảng 4.1) rồi gọi FinePricingService.SetStrategy().
/// </summary>
public class FinePricingController
{
    private readonly FinePricingService _service;
    private readonly RiskScoringService _riskService;

    private readonly PricingSettings? _settings;

    public FinePricingController(FinePricingService service, RiskScoringService riskService,
        PricingSettings? settings = null)
    {
        _settings = settings;
        _service = service;
        _riskService = riskService;
    }

    /// <summary>Đổi chiến lược theo tên. Tên không hợp lệ → báo lỗi.</summary>
    public void SetPricingPolicy(string name) =>
        ControllerGuard.Run("Chọn chính sách", () => _service.SetStrategy(CreateStrategy(name)));

    private IFinePricingStrategy CreateStrategy(string name) => name switch
    {
        "decree168" => new Decree168FixedStrategy(),
        "income" => new IncomeProportionalStrategy(_settings),
        "hybrid" => new HybridIncomeRiskStrategy(_riskService, _settings),
        "uk" => new UKWeeklyCapStrategy(),
        _ => throw new ValidationException($"Không có chiến lược định giá '{name}'.")
    };

    public string ActiveStrategyName => _service.ActiveStrategy.Name();
}
