using TrafficFine.Core.Domain;
using TrafficFine.Core.Enums;

namespace TrafficFine.Business.Simulation.Domain;

/// <summary>
/// Camera giám sát (Bảng 2.2-9). Scan() phát hiện 4 lỗi phạt nguội (BR02) và
/// CanRecord() chống ghi trùng theo cooldown (BR03).
/// </summary>
public class TrafficCamera
{
    private string _cameraId = string.Empty;
    private string _roadId = string.Empty;
    private double _positionM;
    private double _scanRadiusM = 50.0;
    private int _cooldownSec = 30;

    // Khóa "biển số|mã lỗi|tuyến" → thời điểm ghi gần nhất.
    private readonly Dictionary<string, DateTime> _cooldownMap = new();

    public TrafficCamera(string cameraId, string roadId, double positionM)
    {
        _cameraId = cameraId?.Trim() ?? string.Empty;
        _roadId = roadId?.Trim() ?? string.Empty;
        _positionM = positionM;
    }

    public string CameraId
    {
        get => _cameraId;
        set => _cameraId = value?.Trim() ?? string.Empty;
    }

    public string RoadId
    {
        get => _roadId;
        set => _roadId = value?.Trim() ?? string.Empty;
    }

    /// <summary>Vị trí lắp đặt trên tuyến (m).</summary>
    public double PositionM
    {
        get => _positionM;
        set => _positionM = value;
    }

    /// <summary>Bán kính vùng quét (m).</summary>
    public double ScanRadiusM
    {
        get => _scanRadiusM;
        set => _scanRadiusM = Math.Max(0, value);
    }

    /// <summary>Nơi ghi log khi camera bỏ qua một lỗi (UC03, luồng thay thế).</summary>
    public Action<string>? OnSkipped { get; set; }

    /// <summary>Thời gian chống ghi trùng, mặc định 30 giây (đọc từ cấu hình).</summary>
    public int CooldownSec
    {
        get => _cooldownSec;
        set => _cooldownSec = Math.Max(0, value);
    }

    /// <summary>
    /// Phát hiện 4 lỗi phạt nguội trong vùng quét (BR02): quá tốc độ, vượt đèn đỏ,
    /// đi sai làn, đỗ sai nơi quy định.
    /// </summary>
    public List<ColdViolationRecord> Scan(List<Vehicle> vehicles, Road road,
        Intersection? node, DateTime now)
    {
        var records = new List<ColdViolationRecord>();

        foreach (var v in vehicles)
        {
            if (v.RoadId.Length > 0 && v.RoadId != road.RoadId) continue; // xe ở tuyến khác
            if (!IsInScanZone(v)) continue;
            var category = v.GetCategory();

            // 1) SPEEDING — Δv = v_thực_tế − v_giới_hạn ≥ 5 km/h
            var over = v.CurrentSpeedKmh - road.SpeedLimitKmh;
            if (over >= 5)
            {
                var tier = v.GetSpeedingTier(over);
                if (tier > 0)
                {
                    TryAdd(records, v, ViolationType.SPEEDING, road.RoadId, now,
                        measuredValue: over, severity: tier);
                }
            }

            // 2) RED_LIGHT — đèn đỏ + xe vượt qua vạch dừng (x_prev < x_vạch ≤ x_now)
            if (node is not null)
            {
                var stop = node.GetStopLinePos();
                if (node.GetLight().IsRed()
                    && v.PrevPositionM < stop && v.PositionM >= stop)
                {
                    TryAdd(records, v, ViolationType.RED_LIGHT, road.RoadId, now,
                        measuredValue: null, severity: 1);
                }
            }

            // 3) WRONG_LANE — làn hiện tại không được phép cho loại xe
            if (!road.IsCorrectLane(category, v.CurrentLane))
            {
                TryAdd(records, v, ViolationType.WRONG_LANE, road.RoadId, now,
                    measuredValue: null, severity: 1);
            }

            // 4) ILLEGAL_PARKING — v=0 trong đoạn cấm đỗ > 15 giây
            if (v.CurrentSpeedKmh == 0
                && road.IsInNoParkingZone(v.PositionM)
                && v.ParkedDurationSec > TrafficCameraParkingThresholdSec)
            {
                TryAdd(records, v, ViolationType.ILLEGAL_PARKING, road.RoadId, now,
                    measuredValue: null, severity: 1);
            }
        }

        return records;
    }

    /// <summary>Ngưỡng đỗ T_park = 15 giây (BR02).</summary>
    public const double TrafficCameraParkingThresholdSec = 15.0;

    private bool IsInScanZone(Vehicle v) => Math.Abs(v.PositionM - _positionM) <= _scanRadiusM;

    private void TryAdd(List<ColdViolationRecord> records, Vehicle v, ViolationType type,
        string roadId, DateTime now, double? measuredValue, int severity)
    {
        if (!CanRecord(v.LicensePlate, type, roadId, now))
        {
            OnSkipped?.Invoke($"Camera {_cameraId}: bỏ qua {type} của {v.LicensePlate} (trùng trong {_cooldownSec} giây cooldown).");
            return;
        }

        var record = new ColdViolationRecord(
            v.GetCategory(), type, v.LicensePlate, now, roadId, _cameraId,
            evidenceImageRef: $"evidence/{_cameraId}-{now:yyyyMMddHHmmss}-{type}.jpg",
            measuredValue: measuredValue, severityLevel: severity);
        record.ValidateChannelConstraints();
        records.Add(record);

        _cooldownMap[CooldownKey(v.LicensePlate, type, roadId)] = now;
    }

    /// <summary>
    /// BR03 — Cùng cặp (LicensePlate, ViolationType, RoadId) không phát sự kiện mới
    /// trong vòng T_cooldown = 30 giây.
    /// </summary>
    private bool CanRecord(string plate, ViolationType type, string roadId, DateTime now)
    {
        var key = CooldownKey(plate, type, roadId);
        if (!_cooldownMap.TryGetValue(key, out var last)) return true;
        return (now - last).TotalSeconds >= _cooldownSec;
    }

    private static string CooldownKey(string plate, ViolationType type, string roadId) =>
        $"{plate}|{type}|{roadId}";
}
