using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Core.Domain;

/// <summary>
/// GPLX của công dân, quản lý 12 điểm (Bảng 2.2-5). Ba trạng thái BR10:
/// - DeductPoints: trừ điểm, về 0 → SUSPENDED.
/// - TryRestorePoints: phục hồi đủ 12 điểm khi đủ điều kiện.
/// </summary>
public class DrivingLicense
{
    private string _licenseNo = string.Empty;
    private string _licenseClass = string.Empty;
    private int _points = 12;
    private LicenseStatus _status = LicenseStatus.ACTIVE;
    private DateTime? _lastDeductionDate;
    private DateTime? _suspendedDate;

    public DrivingLicense() { }

    public DrivingLicense(string licenseNo, string licenseClass, int points = 12)
    {
        LicenseNo = licenseNo;
        LicenseClass = licenseClass;
        Points = points;
        _status = points > 0 ? LicenseStatus.ACTIVE : LicenseStatus.SUSPENDED;
        if (_status == LicenseStatus.SUSPENDED) _suspendedDate = DateTime.UtcNow;
    }

    public string LicenseNo
    {
        get => _licenseNo;
        set => _licenseNo = value?.Trim() ?? string.Empty;
    }

    public string LicenseClass
    {
        get => _licenseClass;
        set => _licenseClass = value?.Trim() ?? string.Empty;
    }

    /// <summary>Điểm còn lại, trong khoảng 0–12.</summary>
    public int Points
    {
        get => _points;
        set
        {
            if (value is < 0 or > 12)
                throw new ValidationException("Điểm GPLX phải trong khoảng 0–12.");
            _points = value;
            if (_points == 0 && _status == LicenseStatus.ACTIVE)
            {
                _status = LicenseStatus.SUSPENDED;
                _suspendedDate ??= _lastDeductionDate ?? DateTime.UtcNow;
            }
        }
    }

    /// <summary>Chỉ đổi qua DeductPoints / TryRestorePoints / Points.</summary>
    public LicenseStatus Status => _status;

    public DateTime? LastDeductionDate
    {
        get => _lastDeductionDate;
        set => _lastDeductionDate = value;
    }

    public DateTime? SuspendedDate
    {
        get => _suspendedDate;
        set => _suspendedDate = value;
    }

    /// <summary>
    /// Trừ điểm theo FineRule.PointDeduction (BR10): P_mới = max(0, P_cũ − pts).
    /// Về 0 → SUSPENDED và ghi ngày hết điểm.
    /// </summary>
    public void DeductPoints(int pts, DateTime when)
    {
        if (pts < 0) throw new ValidationException("Số điểm trừ không được âm.");
        if (pts == 0) return;

        _points = Math.Max(0, _points - pts);
        _lastDeductionDate = when;
        if (_points == 0)
        {
            _status = LicenseStatus.SUSPENDED;
            _suspendedDate = when;
        }
    }

    /// <summary>
    /// Phục hồi điểm (BR10):
    /// - GPLX chưa SUSPENDED, không bị trừ thêm trong 12 tháng kể từ lần trừ gần nhất → đủ 12 điểm.
    /// - GPLX SUSPENDED: chỉ phục hồi 12 điểm (ACTIVE) khi đã qua ≥ 6 tháng kể từ ngày hết điểm
    ///   VÀ đạt bài kiểm tra (passedTest).
    /// </summary>
    public bool TryRestorePoints(DateTime now, bool passedTest)
    {
        if (_status == LicenseStatus.SUSPENDED)
        {
            if (_suspendedDate is null) return false;
            var months = MonthsBetween(_suspendedDate.Value, now);
            if (months < 6 || !passedTest) return false;

            _points = 12;
            _status = LicenseStatus.ACTIVE;
            _suspendedDate = null;
            _lastDeductionDate = null;
            return true;
        }

        // Đang ACTIVE: phục hồi nếu ≥ 12 tháng không bị trừ thêm và còn thiếu điểm.
        if (_points >= 12) return false;
        if (_lastDeductionDate is null) return false;
        var idleMonths = MonthsBetween(_lastDeductionDate.Value, now);
        if (idleMonths < 12) return false;

        _points = 12;
        return true;
    }

    /// <summary>Số tháng trọn vẹn từ <paramref name="from"/> đến <paramref name="to"/>.</summary>
    public static int MonthsBetween(DateTime from, DateTime to)
    {
        if (to < from) return 0;
        int months = (to.Year - from.Year) * 12 + (to.Month - from.Month);
        if (to.Day < from.Day) months--;
        return Math.Max(0, months);
    }
}
