using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Business.Pricing.Services;

namespace TrafficFine.Business.Pricing.Strategies;

/// <summary>
/// Strategy (Bảng 2.3-22). Mỗi chiến lược tự tính mức phạt cơ sở và tự trả về
/// khung sàn–trần qua GetBounds(rule).
/// </summary>
public interface IFinePricingStrategy
{
    string Name();
    bool UsesOffenseHistory();
    decimal CalculateBaseFine(FineContext ctx);
    FineBounds GetBounds(FineRule rule);
}
