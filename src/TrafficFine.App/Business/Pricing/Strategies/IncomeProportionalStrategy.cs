using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Business.Pricing.Services;

namespace TrafficFine.Business.Pricing.Strategies;

/// <summary>
/// Chiến lược theo thu nhập (Bảng 2.3-25) — công thức BR06:
/// F = D_lỗi × k_xe × I_ngày, chặn sàn–trần [0,25·min; 3·max] (áp ở bước sau cùng BR11).
/// </summary>
public class IncomeProportionalStrategy : IFinePricingStrategy
{
    private readonly PricingSettings _settings;

    public IncomeProportionalStrategy(PricingSettings? settings = null)
    {
        _settings = settings ?? new PricingSettings();
    }

    /// <summary>Tên hiển thị, cũng là nhãn lưu trong ViolationTicket.StrategyName (UC08 lọc theo nhãn này).</summary>
    public const string DisplayName = "Theo thu nhập";

    public virtual string Name() => DisplayName;

    public virtual bool UsesOffenseHistory() => false;

    public virtual decimal CalculateBaseFine(FineContext ctx)
    {
        // Dùng cùng một đối tượng cấu hình _settings với GetBounds để mức phạt và khung sàn–trần nhất quán.
        var dailyIncome = ctx.Citizen.GetDisposableDailyIncome(_settings);
        var kVehicle = (decimal)_settings.RiskFactorFor(ctx.Record.VehicleCategory);
        var dayUnits = (decimal)ctx.Rule.BaseDayUnits;

        var amount = dayUnits * kVehicle * dailyIncome;

        ctx.AddStep($"Thu nhập khả dụng/ngày = {dailyIncome:N0} VNĐ (sau giảm trừ gia cảnh, BR05)");
        ctx.AddStep($"D_lỗi = {dayUnits} ngày, k_xe = {kVehicle} → F = {dayUnits} × {kVehicle} × {dailyIncome:N0} = {amount:N0} VNĐ");
        return amount;
    }

    /// <summary>Khung sàn–trần BR06: [FloorRatio·min; CeilingRatio·max], tỷ lệ lấy từ cấu hình.</summary>
    public virtual FineBounds GetBounds(FineRule rule) => new(
        (decimal)_settings.FloorRatio * rule.DecreeMinFine,
        (decimal)_settings.CeilingRatio * rule.DecreeMaxFine);
}
