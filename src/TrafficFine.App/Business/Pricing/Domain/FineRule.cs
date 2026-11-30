using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Business.Pricing.Domain;

/// <summary>
/// Quy tắc phạt theo (loại xe, mã lỗi, mức độ) — Bảng 2.2-15.
/// Chứa khung NĐ168, D_lỗi (baseDayUnits) và số điểm trừ.
/// </summary>
public class FineRule
{
    private VehicleCategory _vehicleCategory;
    private ViolationType _violationType;
    private int _severityLevel = 1;
    private decimal _decreeMinFine;
    private decimal _decreeMaxFine;
    private double _baseDayUnits;
    private int _pointDeduction;

    public FineRule(VehicleCategory vehicleCategory, ViolationType violationType, int severityLevel,
        decimal decreeMinFine, decimal decreeMaxFine, double baseDayUnits, int pointDeduction)
    {
        VehicleCategory = vehicleCategory;
        ViolationType = violationType;
        SeverityLevel = severityLevel;
        UpdateBounds(decreeMinFine, decreeMaxFine);
        BaseDayUnits = baseDayUnits;
        PointDeduction = pointDeduction;
        Validate();
    }

    public VehicleCategory VehicleCategory
    {
        get => _vehicleCategory;
        set => _vehicleCategory = value;
    }

    public ViolationType ViolationType
    {
        get => _violationType;
        set => _violationType = value;
    }

    /// <summary>Bậc/mức vi phạm áp dụng.</summary>
    public int SeverityLevel
    {
        get => _severityLevel;
        set => _severityLevel = value < 1 ? 1 : value;
    }

    /// <summary>Mức tối thiểu của khung NĐ168 (VNĐ); đổi qua UpdateBounds.</summary>
    public decimal DecreeMinFine => _decreeMinFine;

    /// <summary>Mức tối đa của khung NĐ168 (VNĐ); đổi qua UpdateBounds.</summary>
    public decimal DecreeMaxFine => _decreeMaxFine;

    /// <summary>
    /// Đổi khung NĐ168 cùng lúc cả hai cận để luôn giữ 0 ≤ min ≤ max (FineBounds.Clamp mới đúng).
    /// Giá trị sai → ValidationException, khung cũ giữ nguyên.
    /// </summary>
    public void UpdateBounds(decimal min, decimal max)
    {
        if (min < 0 || max < 0) throw new ValidationException("Khung phạt không được âm.");
        if (min > max) throw new ValidationException("FineRule: DecreeMinFine phải ≤ DecreeMaxFine.");
        _decreeMinFine = min;
        _decreeMaxFine = max;
    }

    /// <summary>D_lỗi — số ngày thu nhập phạt chuẩn (BR06).</summary>
    public double BaseDayUnits
    {
        get => _baseDayUnits;
        set
        {
            if (value <= 0) throw new ValidationException("D_lỗi (baseDayUnits) phải dương.");
            _baseDayUnits = value;
        }
    }

    /// <summary>Số điểm GPLX bị trừ (0–10).</summary>
    public int PointDeduction
    {
        get => _pointDeduction;
        set
        {
            if (value is < 0 or > 10) throw new ValidationException("Số điểm trừ phải trong 0–10.");
            _pointDeduction = value;
        }
    }

    /// <summary>Mức giữa khung = (min + max) / 2.</summary>
    public decimal GetDecreeMidFine() => (_decreeMinFine + _decreeMaxFine) / 2m;

    /// <summary>Quy tắc có khớp bản ghi vi phạm không.</summary>
    public bool Matches(VehicleCategory category, ViolationType type, int level) =>
        _vehicleCategory == category && _violationType == type && _severityLevel == Math.Max(1, level);

    /// <summary>Kiểm tra min ≤ max, D_lỗi &gt; 0, điểm trừ 0–10.</summary>
    public void Validate()
    {
        if (_decreeMinFine > _decreeMaxFine)
            throw new ValidationException("FineRule: DecreeMinFine phải ≤ DecreeMaxFine.");
        if (_baseDayUnits <= 0)
            throw new ValidationException("FineRule: D_lỗi phải > 0.");
        if (_pointDeduction is < 0 or > 10)
            throw new ValidationException("FineRule: số điểm trừ phải trong 0–10.");
    }

    public override string ToString() =>
        $"{_vehicleCategory}/{_violationType}/mức{_severityLevel} [{_decreeMinFine:N0}–{_decreeMaxFine:N0}] D={_baseDayUnits}";
}
