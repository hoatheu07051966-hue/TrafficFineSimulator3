using TrafficFine.Business.Pricing.Services;

namespace TrafficFine.Business.Pricing.Decorators;

/// <summary>
/// Lớp Decorator trừu tượng (Bảng 2.3-29):
/// Calculate = _inner.Calculate(ctx) × GetFactor(ctx); ghi 1 dòng giải trình nếu hệ số ≠ 1.
/// </summary>
public abstract class FineDecorator : IFineCalculator
{
    private readonly IFineCalculator _inner;

    protected FineDecorator(IFineCalculator inner)
    {
        _inner = inner;
    }

    public decimal Calculate(FineContext ctx)
    {
        var baseAmount = _inner.Calculate(ctx);
        var factor = GetFactor(ctx);
        if (factor == 1m) return baseAmount;

        var result = baseAmount * factor;
        ctx.AddStep($"{Label()}: × {factor:0.00} → {baseAmount:N0} × {factor:0.00} = {result:N0} VNĐ");
        return result;
    }

    /// <summary>Hệ số của tình tiết; mặc định 1 (không áp dụng).</summary>
    protected abstract decimal GetFactor(FineContext ctx);

    /// <summary>Nhãn mô tả tình tiết cho bảng giải trình.</summary>
    protected virtual string Label() => GetType().Name;
}
