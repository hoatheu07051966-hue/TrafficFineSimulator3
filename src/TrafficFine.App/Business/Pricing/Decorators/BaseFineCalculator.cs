using TrafficFine.Business.Pricing.Services;
using TrafficFine.Business.Pricing.Strategies;

namespace TrafficFine.Business.Pricing.Decorators;

/// <summary>
/// ConcreteComponent: gọi _strategy.CalculateBaseFine(ctx) (Bảng 2.3-28).
/// </summary>
public class BaseFineCalculator : IFineCalculator
{
    private readonly IFinePricingStrategy _strategy;

    public BaseFineCalculator(IFinePricingStrategy strategy)
    {
        _strategy = strategy;
    }

    public decimal Calculate(FineContext ctx) => _strategy.CalculateBaseFine(ctx);
}
