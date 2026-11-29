using TrafficFine.Core.Enums;

namespace TrafficFine.Business.Pricing.Services;

/// <summary>Khoảng giờ trong ngày (giờ cao điểm).</summary>
public readonly record struct TimeRange(int StartHour, int EndHour)
{
    public bool Contains(int hour) => hour >= StartHour && hour < EndHour;
}

/// <summary>
/// Hằng số BR05–BR10 đọc từ Config/appsettings.json (Bảng 2.3-21).
/// </summary>
public class PricingSettings
{
    /// <summary>C_cơ bản — mức sinh hoạt tối thiểu bản thân/tháng (BR05).</summary>
    public decimal MinLivingCost { get; set; } = 3_000_000m;

    /// <summary>C_phụ thuộc — mức giảm trừ mỗi người phụ thuộc/tháng (BR05).</summary>
    public decimal DependentDeduction { get; set; } = 2_000_000m;

    /// <summary>I_sàn — sàn thu nhập tính phạt/tháng (BR05).</summary>
    public decimal IncomeFloor { get; set; } = 3_000_000m;

    /// <summary>k_xe — hệ số rủi ro phương tiện (BR06): Motorbike=1.0, Car=1.5, Truck=1.8.</summary>
    public Dictionary<VehicleCategory, double> VehicleRiskFactors { get; set; } = new()
    {
        [VehicleCategory.MOTORBIKE] = 1.0,
        [VehicleCategory.CAR] = 1.5,
        [VehicleCategory.TRUCK] = 1.8
    };

    /// <summary>Tỷ lệ sàn = 0,25 × mức tối thiểu NĐ168 (BR06).</summary>
    public double FloorRatio { get; set; } = 0.25;

    /// <summary>Tỷ lệ trần = 3,0 × mức tối đa NĐ168 (BR06).</summary>
    public double CeilingRatio { get; set; } = 3.0;

    /// <summary>Khung giờ cao điểm (BR08): mặc định 07:00–09:00 và 17:00–19:00.</summary>
    public List<TimeRange> PeakHours { get; set; } = new()
    {
        new TimeRange(7, 9),
        new TimeRange(17, 19)
    };

    /// <summary>Lãi chậm nộp 0,05%/ngày (BR10).</summary>
    public decimal LateFeeRatePerDay { get; set; } = 0.0005m;

    /// <summary>Số ngày tới hạn nộp biên bản tại chỗ (mặc định 10).</summary>
    public int OnSiteDueDays { get; set; } = 10;

    /// <summary>Giờ bắt đầu vàng nhấp nháy ban đêm (mở rộng State).</summary>
    public int NightFlashingStartHour { get; set; } = 23;

    /// <summary>Giờ kết thúc vàng nhấp nháy ban đêm (mở rộng State).</summary>
    public int NightFlashingEndHour { get; set; } = 5;

    /// <summary>Thời gian chống ghi trùng của camera, giây (BR03).</summary>
    public int CooldownSec { get; set; } = 30;

    /// <summary>Hệ số rủi ro của một loại xe (mặc định 1.0 nếu thiếu cấu hình).</summary>
    public double RiskFactorFor(VehicleCategory category) =>
        VehicleRiskFactors.TryGetValue(category, out var f) ? f : 1.0;

    /// <summary>Kiểm tra một thời điểm có nằm trong khung giờ cao điểm không.</summary>
    public bool IsPeakHour(DateTime when) => PeakHours.Exists(r => r.Contains(when.Hour));
}
