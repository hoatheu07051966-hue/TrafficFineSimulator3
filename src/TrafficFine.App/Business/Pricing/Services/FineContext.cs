using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Core.Domain;

namespace TrafficFine.Business.Pricing.Services;

/// <summary>
/// Gói dữ liệu đầu vào cho Strategy và Decorator (Bảng 2.3-20).
/// </summary>
public class FineContext
{
    public FineContext(ViolationRecord record, Citizen citizen, FineRule rule,
        PricingSettings settings, bool isSchoolZone, bool isPeakHour,
        bool refusedToSign, bool isFirstOffense12M)
    {
        Record = record;
        Citizen = citizen;
        Rule = rule;
        Settings = settings;
        IsSchoolZone = isSchoolZone;
        IsPeakHour = isPeakHour;
        RefusedToSign = refusedToSign;
        IsFirstOffense12M = isFirstOffense12M;
    }

    public ViolationRecord Record { get; }
    public Citizen Citizen { get; }
    public FineRule Rule { get; }
    public PricingSettings Settings { get; }
    public bool IsSchoolZone { get; }
    public bool IsPeakHour { get; }
    public bool RefusedToSign { get; }
    public bool IsFirstOffense12M { get; }

    /// <summary>Bảng giải trình từng bước tính.</summary>
    public List<string> Breakdown { get; } = new();

    public void AddStep(string text) => Breakdown.Add(text);
}
