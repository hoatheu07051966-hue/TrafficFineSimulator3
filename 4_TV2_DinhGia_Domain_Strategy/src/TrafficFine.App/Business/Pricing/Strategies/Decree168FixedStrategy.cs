using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Business.Pricing.Services;

namespace TrafficFine.Business.Pricing.Strategies;

/// <summary>
/// Mức giữa khung NĐ168; sàn–trần = [min; max] của NĐ168 (Bảng 2.3-24).
/// </summary>
public class Decree168FixedStrategy : IFinePricingStrategy
{
    public string Name() => "NĐ168 – mức cố định";

    public bool UsesOffenseHistory() => false;

    public decimal CalculateBaseFine(FineContext ctx)
    {
        var mid = ctx.Rule.GetDecreeMidFine();
        ctx.AddStep($"NĐ168: mức giữa khung = ({ctx.Rule.DecreeMinFine:N0} + {ctx.Rule.DecreeMaxFine:N0}) / 2 = {mid:N0} VNĐ");
        return mid;
    }

    public FineBounds GetBounds(FineRule rule) =>
        new(rule.DecreeMinFine, rule.DecreeMaxFine);
}
