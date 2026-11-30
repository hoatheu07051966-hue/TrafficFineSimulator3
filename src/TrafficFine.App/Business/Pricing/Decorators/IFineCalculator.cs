using TrafficFine.Business.Pricing.Services;

namespace TrafficFine.Business.Pricing.Decorators;

/// <summary>Component của Decorator (Bảng 2.3-27).</summary>
public interface IFineCalculator
{
    decimal Calculate(FineContext ctx);
}
