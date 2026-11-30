using TrafficFine.Business.Pricing.Services;

namespace TrafficFine.Business.Pricing.Decorators;

/// <summary>× 1,20 khi vi phạm trong khu vực trường học (Bảng 2.3-30, BR08).</summary>
public class SchoolZoneDecorator : FineDecorator
{
    public SchoolZoneDecorator(IFineCalculator inner) : base(inner) { }

    protected override decimal GetFactor(FineContext ctx) => ctx.IsSchoolZone ? 1.20m : 1m;

    protected override string Label() => "Khu vực trường học (+20%)";
}

/// <summary>× 1,15 trong khung giờ cao điểm 07:00–09:00 và 17:00–19:00 (Bảng 2.3-31, BR08).</summary>
public class PeakHourDecorator : FineDecorator
{
    public PeakHourDecorator(IFineCalculator inner) : base(inner) { }

    protected override decimal GetFactor(FineContext ctx) => ctx.IsPeakHour ? 1.15m : 1m;

    protected override string Label() => "Giờ cao điểm (+15%)";
}

/// <summary>× 1,10 khi từ chối ký biên bản tại chỗ (Bảng 2.3-32, BR08).</summary>
public class RefusalToSignDecorator : FineDecorator
{
    public RefusalToSignDecorator(IFineCalculator inner) : base(inner) { }

    protected override decimal GetFactor(FineContext ctx) => ctx.RefusedToSign ? 1.10m : 1m;

    protected override string Label() => "Từ chối ký biên bản (+10%)";
}

/// <summary>× 0,85 khi vi phạm lần đầu trong 12 tháng (Bảng 2.3-33, BR08).</summary>
public class FirstOffenseDiscountDecorator : FineDecorator
{
    public FirstOffenseDiscountDecorator(IFineCalculator inner) : base(inner) { }

    protected override decimal GetFactor(FineContext ctx) => ctx.IsFirstOffense12M ? 0.85m : 1m;

    protected override string Label() => "Vi phạm lần đầu (−15%)";
}

/// <summary>
/// × 1,10 khi vi phạm từ 22:00 đến 05:00 — phần mở rộng TV2 (bảng 4.1).
/// Thêm lớp mới mà không sửa logic FinePricingService.
/// </summary>
public class NightTimeDecorator : FineDecorator
{
    public NightTimeDecorator(IFineCalculator inner) : base(inner) { }

    protected override decimal GetFactor(FineContext ctx)
    {
        var hour = ctx.Record.Timestamp.Hour;
        return (hour >= 22 || hour < 5) ? 1.10m : 1m;
    }

    protected override string Label() => "Ban đêm 22:00–05:00 (+10%)";
}
