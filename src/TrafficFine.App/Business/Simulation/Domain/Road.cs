using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Business.Simulation.Domain;

/// <summary>Đoạn cấm đỗ trên tuyến (record theo Bảng 2.2-6).</summary>
public readonly record struct NoParkingZone(double FromM, double ToM);

/// <summary>
/// Tuyến đường mô phỏng (Bảng 2.2-6). Giữ tốc độ giới hạn, làn được phép theo
/// loại xe, đoạn cấm đỗ và cờ khu vực trường học.
/// </summary>
public class Road
{
    private string _roadId = string.Empty;
    private string _name = string.Empty;
    private int _speedLimitKmh = 60;
    private double _lengthM;
    private readonly Dictionary<VehicleCategory, List<int>> _laneRules = new();
    private readonly List<NoParkingZone> _noParkingZones = new();
    private bool _isSchoolZone;

    public Road() { }

    public Road(string roadId, string name, int speedLimitKmh, double lengthM, bool isSchoolZone = false)
    {
        RoadId = roadId;
        Name = name;
        SpeedLimitKmh = speedLimitKmh;
        LengthM = lengthM;
        IsSchoolZone = isSchoolZone;
    }

    public string RoadId
    {
        get => _roadId;
        set => _roadId = value?.Trim() ?? string.Empty;
    }

    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tốc độ tối đa cho phép (km/h).</summary>
    public int SpeedLimitKmh
    {
        get => _speedLimitKmh;
        set
        {
            if (value <= 0) throw new ValidationException("Tốc độ giới hạn phải dương.");
            _speedLimitKmh = value;
        }
    }

    /// <summary>Chiều dài đoạn mô phỏng (m).</summary>
    public double LengthM
    {
        get => _lengthM;
        set
        {
            if (value < 0) throw new ValidationException("Chiều dài đường không được âm.");
            _lengthM = value;
        }
    }

    /// <summary>Danh sách làn được phép theo từng loại xe.</summary>
    public IReadOnlyDictionary<VehicleCategory, IReadOnlyList<int>> LaneRules =>
        _laneRules.ToDictionary(x => x.Key, x => (IReadOnlyList<int>)x.Value.AsReadOnly());

    /// <summary>Các đoạn cấm đỗ.</summary>
    public IReadOnlyList<NoParkingZone> NoParkingZones => _noParkingZones.AsReadOnly();

    /// <summary>Tuyến đi qua khu vực trường học (dùng cho SchoolZoneDecorator).</summary>
    public bool IsSchoolZone
    {
        get => _isSchoolZone;
        set => _isSchoolZone = value;
    }

    /// <summary>Khai báo làn được phép cho một loại xe.</summary>
    public Road AllowLane(VehicleCategory category, params int[] lanes)
    {
        _laneRules[category] = new List<int>(lanes);
        return this;
    }

    /// <summary>Thêm một đoạn cấm đỗ.</summary>
    public Road AddNoParkingZone(double fromM, double toM)
    {
        if (fromM > toM) throw new ValidationException("NoParkingZone: FromM phải ≤ ToM.");
        _noParkingZones.Add(new NoParkingZone(fromM, toM));
        return this;
    }

    /// <summary>Làn hiện tại có được phép với loại xe không (BR02).</summary>
    public bool IsCorrectLane(VehicleCategory category, int lane)
    {
        return _laneRules.TryGetValue(category, out var lanes) && lanes.Contains(lane);
    }

    /// <summary>Vị trí có nằm trong đoạn cấm đỗ không (BR02).</summary>
    public bool IsInNoParkingZone(double positionM)
    {
        foreach (var zone in _noParkingZones)
        {
            if (positionM >= zone.FromM && positionM <= zone.ToM) return true;
        }
        return false;
    }
}
