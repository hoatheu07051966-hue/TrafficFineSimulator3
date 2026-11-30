using TrafficFine.Business.Simulation.Services;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Business.Simulation.Domain;

/// <summary>
/// Cảnh sát giao thông (Bảng 2.2-14). ConductInspection() áp 3 lỗi tại chỗ (BR04).
/// </summary>
public class TrafficPoliceOfficer
{
    private string _officerId = string.Empty;
    private string _fullName = string.Empty;
    private string _rank = string.Empty;
    private string _assignedCheckpoint = string.Empty;
    private bool _isOnDuty;

    public TrafficPoliceOfficer(string officerId, string fullName, string rank = "", bool isOnDuty = true)
    {
        _officerId = officerId?.Trim() ?? string.Empty;
        _fullName = fullName?.Trim() ?? string.Empty;
        _rank = rank?.Trim() ?? string.Empty;
        _isOnDuty = isOnDuty;
    }

    public string OfficerId
    {
        get => _officerId;
        set => _officerId = value?.Trim() ?? string.Empty;
    }

    public string FullName
    {
        get => _fullName;
        set => _fullName = value?.Trim() ?? string.Empty;
    }

    public string Rank
    {
        get => _rank;
        set => _rank = value?.Trim() ?? string.Empty;
    }

    public string AssignedCheckpoint
    {
        get => _assignedCheckpoint;
        set => _assignedCheckpoint = value?.Trim() ?? string.Empty;
    }

    public bool IsOnDuty
    {
        get => _isOnDuty;
        set => _isOnDuty = value;
    }

    /// <summary>Ném ValidationException nếu không trong ca trực.</summary>
    public void ValidateOnDuty()
    {
        if (!_isOnDuty)
            throw new ValidationException($"CSGT {OfficerId} không trong ca trực.");
    }

    /// <summary>
    /// Áp 3 lỗi tại chỗ theo BR04, dựa trên kết quả kiểm tra tại chốt:
    /// - ALCOHOL: c &gt; 0 mg/L, chia 3 mức (≤0.25; 0.25–0.4; &gt;0.4).
    /// - NO_HELMET: xe RequiresHelmet() và người lái không đội mũ.
    /// - NO_LICENSE: không xuất trình GPLX — chỉ lập khi công dân có GPLX hợp lệ (quên mang).
    ///   Không có GPLX hoặc GPLX bị treo là hành vi khác: không lập biên bản, chỉ cảnh báo
    ///   CSGT qua GetLicenseWarning.
    /// </summary>
    public List<OnSiteViolationRecord> ConductInspection(Vehicle vehicle, Citizen driver,
        InspectionResult result, DateTime now)
    {
        ValidateOnDuty();
        if (vehicle is null) throw new ValidationException("Cần phương tiện để lập biên bản.");
        if (driver is null) throw new ValidationException("Cần công dân để lập biên bản.");

        var records = new List<OnSiteViolationRecord>();
        var roadId = result.RoadId;
        var category = vehicle.GetCategory();

        // Kiểm tra lỗi hợp lệ theo loại xe (NO_HELMET chỉ áp dụng xe có RequiresHelmet()).
        void Add(ViolationType type, double? measured, int severity)
        {
            var record = new OnSiteViolationRecord(
                category, type, vehicle.LicensePlate, now, roadId, OfficerId,
                driver.Cccd, result.Signed, measured, severity);
            record.ValidateChannelConstraints();
            records.Add(record);
        }

        // ALCOHOL — nồng độ cồn c > 0 mg/L
        if (result.AlcoholMgPerL > 0)
        {
            var (_, severity) = ClassifyAlcohol(result.AlcoholMgPerL);
            Add(ViolationType.ALCOHOL, result.AlcoholMgPerL, severity);
        }

        // NO_HELMET — chỉ khi xe bắt buộc mũ bảo hiểm và _riderWearingHelmet == false (BR04)
        if (vehicle is Motorbike bike)
        {
            bike.RiderWearingHelmet = result.WearingHelmet;
            if (bike.RequiresHelmet() && !bike.RiderWearingHelmet)
            {
                Add(ViolationType.NO_HELMET, null, 1);
            }
        }

        // NO_LICENSE (không mang GPLX) — chỉ khi công dân có GPLX hợp lệ trong hệ thống (BR04).
        if (!result.LicensePresented && driver.HasValidLicense())
        {
            Add(ViolationType.NO_LICENSE, null, 1);
        }

        return records;
    }

    /// <summary>
    /// BR04 — không có GPLX hoặc GPLX đã bị trừ hết điểm là hành vi khác, nằm ngoài 3 lỗi tại chỗ:
    /// chỉ trả về cảnh báo cho CSGT, không lập biên bản. Trả về null nếu GPLX hợp lệ.
    /// </summary>
    public static string? GetLicenseWarning(Citizen driver)
    {
        if (driver is null || driver.HasValidLicense()) return null;
        var reason = driver.License is null ? "không có GPLX" : "GPLX đã bị trừ hết điểm (SUSPENDED)";
        return $"CẢNH BÁO CSGT: công dân {driver.Cccd} {reason} — hành vi ngoài 3 lỗi tại chỗ của hệ thống.";
    }

    /// <summary>
    /// Phân mức nồng độ cồn (BR04): 1 → ≤0.25; 2 → 0.25–0.4; 3 → &gt;0.4 (mg/L).
    /// </summary>
    public static (int Level, int Severity) ClassifyAlcohol(double c)
    {
        if (c <= 0) return (0, 0);
        if (c <= 0.25) return (1, 1);
        if (c <= 0.40) return (2, 2);
        return (3, 3);
    }
}
