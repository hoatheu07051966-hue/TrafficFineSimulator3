using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Business.Pricing.Services;

namespace TrafficFine.Business.Pricing.Strategies;

/// <summary>
/// Chiến lược thu nhập + rủi ro tái phạm (Bảng 2.3-26) — kế thừa IncomeProportionalStrategy,
/// dùng lại công thức BR06 rồi nhân (1 + 0,5·R) theo BR07.
/// </summary>
public class HybridIncomeRiskStrategy : IncomeProportionalStrategy
{
    private readonly RiskScoringService _riskService;

    public HybridIncomeRiskStrategy(RiskScoringService riskService, PricingSettings? settings = null)
        : base(settings)
    {
        _riskService = riskService;
    }

    public override string Name() => "Thu nhập + rủi ro";

    public override bool UsesOffenseHistory() => true;

    public override decimal CalculateBaseFine(FineContext ctx)
    {
        var baseFine = base.CalculateBaseFine(ctx);
        var now = ctx.Record.Timestamp;
        var risk = _riskService.ComputeRiskScore(ctx.Citizen.Cccd, now);
        var factor = 1m + 0.5m * (decimal)risk;
        var final = baseFine * factor;

        ctx.AddStep($"Điểm rủi ro R = {risk:0.###} (BR07) → hệ số (1 + 0,5·R) = {factor:0.###}");
        ctx.AddStep($"F_lai = {baseFine:N0} × {factor:0.###} = {final:N0} VNĐ");
        return final;
    }
}
