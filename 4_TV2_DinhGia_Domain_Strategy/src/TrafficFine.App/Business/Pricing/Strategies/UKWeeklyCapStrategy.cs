using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Business.Pricing.Services;

namespace TrafficFine.Business.Pricing.Strategies;

/// <summary>
/// Mở rộng TV2 (mục 4.1) — mô phỏng mô hình Anh: phạt theo % thu nhập tuần, có mức trần.
/// Thu nhập tuần = thu nhập tháng × 12 / 52. Tỷ lệ theo bậc vi phạm: bậc 1 = 50%,
/// bậc 2 = 100%, từ bậc 3 = 150% (nằm trong dải 25%–175% nêu ở mục 1.1).
/// Trần = mức tối đa của khung NĐ168; không đặt sàn.
/// </summary>
public class UKWeeklyCapStrategy : IFinePricingStrategy
{
    public string Name() => "Mô hình Anh (thu nhập tuần)";

    public bool UsesOffenseHistory() => false;

    public decimal CalculateBaseFine(FineContext ctx)
    {
        var weekly = ctx.Citizen.MonthlyNetIncome * 12m / 52m;
        var rate = ctx.Record.SeverityLevel switch { 1 => 0.50m, 2 => 1.00m, _ => 1.50m };
        var amount = weekly * rate;
        ctx.AddStep($"Thu nhập tuần = {weekly:N0} VNĐ; tỷ lệ bậc {ctx.Record.SeverityLevel} = {rate:0.##} → {amount:N0} VNĐ");
        return amount;
    }

    public FineBounds GetBounds(FineRule rule) => new(0m, rule.DecreeMaxFine);
}
