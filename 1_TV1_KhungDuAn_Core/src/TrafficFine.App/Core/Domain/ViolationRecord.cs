using System.Text.Json.Serialization;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Core.Domain;

/// <summary>
/// Lớp trừu tượng gốc cho mọi bản ghi vi phạm (Bảng 2.2-1).
/// Hai kênh ColdViolationRecord / OnSiteViolationRecord kế thừa và override
/// IsViolatorPresent() + ValidateChannelConstraints().
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(ColdViolationRecord), "cold")]
[JsonDerivedType(typeof(OnSiteViolationRecord), "onsite")]
public abstract class ViolationRecord
{
    private static readonly HashSet<ViolationType> ColdTypes = new()
    {
        ViolationType.SPEEDING, ViolationType.RED_LIGHT,
        ViolationType.WRONG_LANE, ViolationType.ILLEGAL_PARKING
    };

    private static readonly HashSet<ViolationType> OnSiteTypes = new()
    {
        ViolationType.ALCOHOL, ViolationType.NO_HELMET, ViolationType.NO_LICENSE
    };

    private string _recordId = Guid.NewGuid().ToString("N");
    private string _licensePlate = string.Empty;
    private VehicleCategory _vehicleCategory;
    private ViolationType _violationType;
    private double? _measuredValue;
    private int _severityLevel = 1;
    private DateTime _timestamp;
    private string _roadId = string.Empty;

    protected ViolationRecord() { }

    protected ViolationRecord(VehicleCategory vehicleCategory, ViolationType violationType,
        string licensePlate, DateTime timestamp, string roadId,
        double? measuredValue = null, int severityLevel = 1)
    {
        VehicleCategory = vehicleCategory;
        ViolationType = violationType;
        LicensePlate = licensePlate;
        Timestamp = timestamp;
        RoadId = roadId;
        MeasuredValue = measuredValue;
        SeverityLevel = severityLevel;
    }

    public string RecordId
    {
        get => _recordId;
        // Đọc lại từ JSON có thể cung cấp mã sẵn; sinh mới khi rỗng.
        set => _recordId = string.IsNullOrWhiteSpace(value) ? Guid.NewGuid().ToString("N") : value;
    }

    public string LicensePlate
    {
        get => _licensePlate;
        set => _licensePlate = value?.Trim() ?? string.Empty;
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

    /// <summary>Số km/h vượt (SPEEDING) hoặc mg/L khí thở (ALCOHOL); null với lỗi không cần đo.</summary>
    public double? MeasuredValue
    {
        get => _measuredValue;
        set
        {
            if (value is < 0)
                throw new ValidationException("Giá trị đo (MeasuredValue) không được âm.");
            _measuredValue = value;
        }
    }

    /// <summary>Bậc/mức độ vi phạm; mặc định 1.</summary>
    public int SeverityLevel
    {
        get => _severityLevel;
        set => _severityLevel = value < 1 ? 1 : value;
    }

    public DateTime Timestamp
    {
        get => _timestamp;
        set => _timestamp = value;
    }

    public string RoadId
    {
        get => _roadId;
        set => _roadId = value?.Trim() ?? string.Empty;
    }

    /// <summary>Người vi phạm có mặt hay không (BR01).</summary>
    public abstract bool IsViolatorPresent();

    /// <summary>Kiểm tra lỗi đúng kênh; sai thì ném ChannelMismatchException (BR01).</summary>
    public abstract void ValidateChannelConstraints();

    public virtual string GetSummary() =>
        $"{ViolationType} trên biển số {LicensePlate} ({VehicleCategory}) " +
        $"lúc {Timestamp:yyyy-MM-dd HH:mm:ss}, mức {SeverityLevel}";

    /// <summary>Kiểm tra một lỗi thuộc nhóm kênh phạt nguội.</summary>
    protected static bool IsColdType(ViolationType type) => ColdTypes.Contains(type);

    /// <summary>Kiểm tra một lỗi thuộc nhóm kênh tại chỗ.</summary>
    protected static bool IsOnSiteType(ViolationType type) => OnSiteTypes.Contains(type);
}
