using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;
using TrafficFine.Core.Interfaces;

namespace TrafficFine.Business.Pricing.Services;

/// <summary>Khoảng giờ trong ngày (giờ cao điểm).</summary>
public readonly record struct TimeRange(int StartHour, int EndHour)
{
    public bool Contains(int hour) => hour >= StartHour && hour < EndHour;
}

/// <summary>
/// Hằng số BR05–BR10 đọc từ Config/appsettings.json (Bảng 2.3-21).
/// </summary>
public class PricingSettings : IIncomeDeductionSettings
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

    /// <summary>
    /// Kiểm tra cấu hình hợp lệ (gọi khi nạp appsettings.json). Sai → ValidationException;
    /// ConfigLoader chuyển thành ConfigLoadException.
    /// </summary>
    public void Validate()
    {
        var errors = new List<string>();
        if (MinLivingCost < 0) errors.Add("MinLivingCost không được âm");
        if (DependentDeduction < 0) errors.Add("DependentDeduction không được âm");
        if (IncomeFloor < 0) errors.Add("IncomeFloor không được âm");
        if (FloorRatio < 0) errors.Add("FloorRatio không được âm");
        if (CeilingRatio <= 0) errors.Add("CeilingRatio phải dương");
        if (FloorRatio > CeilingRatio) errors.Add("FloorRatio không được lớn hơn CeilingRatio");
        if (LateFeeRatePerDay < 0) errors.Add("LateFeeRatePerDay không được âm");
        if (OnSiteDueDays <= 0) errors.Add("OnSiteDueDays phải dương");
        if (CooldownSec < 0) errors.Add("CooldownSec không được âm");
        if (NightFlashingStartHour is < 0 or > 23) errors.Add("NightFlashingStartHour phải trong 0–23");
        if (NightFlashingEndHour is < 0 or > 23) errors.Add("NightFlashingEndHour phải trong 0–23");
        foreach (var r in PeakHours)
        {
            if (r.StartHour is < 0 or > 23 || r.EndHour is < 1 or > 24 || r.StartHour >= r.EndHour)
                errors.Add($"Khung giờ cao điểm {r.StartHour}–{r.EndHour} không hợp lệ");
        }
        foreach (var (category, factor) in VehicleRiskFactors)
        {
            if (factor <= 0) errors.Add($"Hệ số rủi ro của {category} phải dương");
        }
        if (errors.Count > 0)
            throw new ValidationException("Cấu hình không hợp lệ: " + string.Join("; ", errors) + ".");
    }
}
