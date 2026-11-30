using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Core.Domain;

/// <summary>
/// GPLX của công dân, quản lý 12 điểm (Bảng 2.2-5). Ba trạng thái BR10:
/// - DeductPoints: trừ điểm, về 0 → SUSPENDED.
/// - TryRestorePoints: phục hồi đủ 12 điểm khi đủ điều kiện.
/// Bất biến: Points == 0 ⇔ Status == SUSPENDED và có SuspendedDate; Points &gt; 0 ⇔ ACTIVE và SuspendedDate == null.
/// Điểm, trạng thái và các mốc ngày chỉ đổi qua DeductPoints / TryRestorePoints / Restore,
/// không có setter công khai nên mã bên ngoài không thể đặt GPLX vào trạng thái mâu thuẫn.
/// </summary>
public class DrivingLicense
{
    private string _licenseNo = string.Empty;
    private string _licenseClass = string.Empty;
    private int _points = 12;
    private LicenseStatus _status = LicenseStatus.ACTIVE;
    private DateTime? _lastDeductionDate;
    private DateTime? _suspendedDate;

    /// <summary>
    /// Tạo GPLX. GPLX 0 điểm (đã bị treo) bắt buộc truyền <paramref name="suspendedDate"/>,
    /// lớp miền không tự lấy đồng hồ hệ thống.
    /// </summary>
    public DrivingLicense(string licenseNo, string licenseClass, int points = 12, DateTime? suspendedDate = null)
    {
        LicenseNo = licenseNo;
        LicenseClass = licenseClass;
        Apply(points, points > 0 ? LicenseStatus.ACTIVE : LicenseStatus.SUSPENDED,
            lastDeductionDate: null, suspendedDate: points > 0 ? null : suspendedDate);
    }

    /// <summary>
    /// Dựng lại GPLX từ dữ liệu đã lưu (DataAccess). <paramref name="status"/> = null với tệp JSON cũ
    /// chưa có trường Status: trạng thái suy ra từ điểm. Dữ liệu mâu thuẫn → ValidationException.
    /// </summary>
    public static DrivingLicense Rehydrate(string licenseNo, string licenseClass, int points,
        LicenseStatus? status, DateTime? lastDeductionDate, DateTime? suspendedDate)
    {
        var license = new DrivingLicense(licenseNo, licenseClass);
        var expected = points > 0 ? LicenseStatus.ACTIVE : LicenseStatus.SUSPENDED;
        if (status is not null && status != expected)
            throw new ValidationException(
                $"GPLX {licenseNo}: {points} điểm nhưng trạng thái lưu là {status} (phải là {expected}).");
        // Tệp cũ: GPLX hết điểm thiếu ngày treo thì lấy ngày trừ điểm gần nhất.
        var suspended = points == 0 ? suspendedDate ?? lastDeductionDate : suspendedDate;
        license.Apply(points, expected, lastDeductionDate, suspended);
        return license;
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

    /// <summary>Điểm còn lại, trong khoảng 0–12 (chỉ đọc từ bên ngoài).</summary>
    public int Points => _points;

    /// <summary>ACTIVE hoặc SUSPENDED, luôn khớp với Points.</summary>
    public LicenseStatus Status => _status;

    /// <summary>Lần trừ điểm gần nhất (mốc tính 12 tháng phục hồi).</summary>
    public DateTime? LastDeductionDate => _lastDeductionDate;

    /// <summary>Ngày GPLX hết điểm (mốc tính 6 tháng phục hồi); null khi đang ACTIVE.</summary>
    public DateTime? SuspendedDate => _suspendedDate;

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

    /// <summary>
    /// Số tháng tròn từ <paramref name="from"/> đến <paramref name="to"/>, xét cả ngày lẫn giờ.
    /// Mốc k tháng là from.AddMonths(k); tháng đích thiếu ngày thì .NET lấy ngày cuối tháng
    /// (31/08 + 6 tháng = 28/02).
    /// </summary>
    public static int MonthsBetween(DateTime from, DateTime to)
    {
        if (to < from) return 0;
        int months = (to.Year - from.Year) * 12 + (to.Month - from.Month);
        if (from.AddMonths(months) > to) months--;
        return Math.Max(0, months);
    }

    /// <summary>Chụp lại trạng thái GPLX để hoàn tác nếu lưu dữ liệu thất bại.</summary>
    public LicenseSnapshot TakeSnapshot() =>
        new(_points, _status, _lastDeductionDate, _suspendedDate);

    /// <summary>Trả GPLX về đúng trạng thái đã chụp; ảnh chụp mâu thuẫn → ValidationException.</summary>
    public void Restore(LicenseSnapshot s) =>
        Apply(s.Points, s.Status, s.LastDeductionDate, s.SuspendedDate);

    /// <summary>Gán bộ bốn giá trị sau khi kiểm tra bất biến; không đổi gì nếu dữ liệu sai.</summary>
    private void Apply(int points, LicenseStatus status, DateTime? lastDeductionDate, DateTime? suspendedDate)
    {
        if (points is < 0 or > 12)
            throw new ValidationException("Điểm GPLX phải trong khoảng 0–12.");
        if (points == 0 && (status != LicenseStatus.SUSPENDED || suspendedDate is null))
            throw new ValidationException("GPLX 0 điểm phải ở trạng thái SUSPENDED và có ngày treo (SuspendedDate).");
        if (points > 0 && (status != LicenseStatus.ACTIVE || suspendedDate is not null))
            throw new ValidationException("GPLX còn điểm phải ở trạng thái ACTIVE và không có ngày treo.");

        _points = points;
        _status = status;
        _lastDeductionDate = lastDeductionDate;
        _suspendedDate = suspendedDate;
    }
}

/// <summary>Ảnh chụp trạng thái GPLX (điểm, trạng thái, các mốc ngày).</summary>
public readonly record struct LicenseSnapshot(
    int Points, LicenseStatus Status, DateTime? LastDeductionDate, DateTime? SuspendedDate);
