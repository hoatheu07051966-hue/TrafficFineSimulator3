namespace TrafficFine.Core.Interfaces;

/// <summary>
/// Tham số giảm trừ gia cảnh BR05 mà Citizen cần để tính thu nhập khả dụng.
/// Khai báo ở Core để Citizen không phụ thuộc PricingSettings của Phân hệ 2.
/// </summary>
public interface IIncomeDeductionSettings
{
    /// <summary>C_cơ bản — mức sinh hoạt tối thiểu bản thân/tháng.</summary>
    decimal MinLivingCost { get; }

    /// <summary>C_phụ thuộc — mức giảm trừ mỗi người phụ thuộc/tháng.</summary>
    decimal DependentDeduction { get; }

    /// <summary>I_sàn — sàn thu nhập tính phạt/tháng.</summary>
    decimal IncomeFloor { get; }
}
