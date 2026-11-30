using TrafficFine.Business.Simulation.Domain;
using TrafficFine.Business.Simulation.LightStates;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Business.Simulation.Services;

/// <summary>
/// ConcreteSubject của kênh phạt nguội (Bảng 2.3-8). Giữ tuyến đường, nút giao,
/// phương tiện và đồng hồ mô phỏng; Run() tiến từng bước Δt và gọi camera quét.
/// </summary>
public class SimulationEngine : ViolationPublisherBase
{
    private readonly List<Road> _roads = new();
    private readonly List<Intersection> _intersections = new();
    private readonly List<Vehicle> _vehicles = new();
    private Random _random;
    private DateTime _clock;

    public SimulationEngine(int seed, DateTime? startClock = null)
    {
        _random = new Random(seed);
        _clock = startClock ?? new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    }

    public IReadOnlyList<Road> Roads => _roads;
    public IReadOnlyList<Intersection> Intersections => _intersections;
    public IReadOnlyList<Vehicle> Vehicles => _vehicles;
    public DateTime Clock => _clock;

    /// <summary>Đặt lại bộ sinh số ngẫu nhiên: cùng seed cho cùng một luồng xe (UC02).</summary>
    public void Reseed(uint seed) => _random = new Random(unchecked((int)seed));

    /// <summary>
    /// Đưa xe vào tuyến với trạng thái ban đầu ngẫu nhiên: vị trí 0–150 m, tốc độ 30–75 km/h,
    /// đa số đi đúng làn (khoảng 1/5 đi sai làn).
    /// </summary>
    public void SpawnVehicle(Vehicle vehicle, Road road)
    {
        if (vehicle is null) throw new ValidationException("Vehicle không được null.");
        if (road is null) throw new ValidationException("Road không được null.");

        vehicle.RoadId = road.RoadId;
        vehicle.PreservePrevPosition = false;
        vehicle.ParkedDurationSec = 0;
        vehicle.PositionM = _random.Next(0, 151);
        vehicle.PrevPositionM = vehicle.PositionM;
        vehicle.CurrentSpeedKmh = _random.Next(30, 76);
        var allowed = road.LaneRules.TryGetValue(vehicle.GetCategory(), out var lanes) && lanes.Count > 0;
        vehicle.CurrentLane = allowed && _random.Next(5) > 0 ? lanes![_random.Next(lanes.Count)] : 0;
        AddVehicle(vehicle);
    }

    public void AddRoad(Road road)
    {
        if (road is null) throw new ValidationException("Road không được null.");
        _roads.Add(road);
    }

    public void AddIntersection(Intersection node)
    {
        if (node is null) throw new ValidationException("Intersection không được null.");
        _intersections.Add(node);
        if (!_roads.Contains(node.Road)) _roads.Add(node.Road);
    }

    /// <summary>Thêm xe vào mô phỏng; cùng một đối tượng không được thêm hai lần.</summary>
    public void AddVehicle(Vehicle vehicle)
    {
        if (vehicle is null) throw new ValidationException("Vehicle không được null.");
        if (!_vehicles.Contains(vehicle)) _vehicles.Add(vehicle);
    }

    /// <summary>Đưa xe ra khỏi mô phỏng (camera không còn quét xe này).</summary>
    public bool RemoveVehicle(Vehicle vehicle) => vehicle is not null && _vehicles.Remove(vehicle);

    private int _nightFlashingStartHour = 23;
    private int _nightFlashingEndHour = 5;

    /// <summary>Giờ bắt đầu vàng nhấp nháy (0–23), nạp từ PricingSettings.NightFlashingStartHour.</summary>
    public int NightFlashingStartHour
    {
        get => _nightFlashingStartHour;
        set => _nightFlashingStartHour = ValidateHour(value, nameof(NightFlashingStartHour));
    }

    /// <summary>Giờ kết thúc vàng nhấp nháy (0–23), nạp từ PricingSettings.NightFlashingEndHour.</summary>
    public int NightFlashingEndHour
    {
        get => _nightFlashingEndHour;
        set => _nightFlashingEndHour = ValidateHour(value, nameof(NightFlashingEndHour));
    }

    private static int ValidateHour(int hour, string name) =>
        hour is >= 0 and <= 23 ? hour : throw new ValidationException($"{name} phải trong khoảng 0–23.");

    public Road? FindRoad(string roadId) => _roads.FirstOrDefault(r => r.RoadId == roadId);

    public Intersection? FindIntersection(Road road) =>
        _intersections.FirstOrDefault(i => ReferenceEquals(i.Road, road) || i.Road.RoadId == road.RoadId);

    /// <summary>
    /// Chạy mô phỏng <paramref name="ticks"/> bước, mỗi bước Δt giây (UC02, UC03).
    /// Mỗi bước: di chuyển xe → cập nhật đèn → camera quét và phát sự kiện (Notify).
    /// Trả về tổng số bản ghi vi phạm phạt nguội đã phát.
    /// </summary>
    public int Run(int ticks, double dt)
    {
        if (ticks < 0) throw new ValidationException("Số bước ticks không được âm.");
        if (dt <= 0) throw new ValidationException("Bước thời gian Δt phải dương.");

        int emitted = 0;
        for (int tick = 0; tick < ticks; ++tick)
        {
            // 1) Xe di chuyển.
            foreach (var vehicle in _vehicles) vehicle.Move(dt);

            // 2) Nút giao cập nhật đèn.
            foreach (var node in _intersections) node.StepTick(dt);

            // 3) Áp lịch vàng nhấp nháy ban đêm (phần mở rộng State).
            ApplyNightFlashing();

            // 4) Camera quét, ghi nhận và phát sự kiện.
            foreach (var node in _intersections)
            {
                foreach (var camera in node.Cameras)
                {
                    var records = camera.Scan(_vehicles, node.Road, node, _clock);
                    emitted += EmitDeduplicated(camera, records);
                }
            }

            // Camera trên tuyến chưa có nút giao: quét không kèm đèn (không bắt vượt đèn đỏ).
            foreach (var camera in _standaloneCameras)
            {
                var road = FindRoad(camera.RoadId);
                if (road is null) continue;
                var records = camera.Scan(_vehicles, road, null, _clock);
                emitted += EmitDeduplicated(camera, records);
            }

            _clock = _clock.AddSeconds(dt);
        }

        return emitted;
    }

    // BR03 trên toàn tuyến: khóa "biển số|mã lỗi|tuyến" → lần phát gần nhất, dùng chung cho mọi camera.
    private readonly Dictionary<string, DateTime> _roadCooldownMap = new();

    /// <summary>
    /// BR03 mở rộng cho nhiều camera: các camera có vùng quét chồng nhau trên cùng tuyến
    /// chỉ phát MỘT sự kiện cho cùng (biển số, mã lỗi, tuyến) trong T_cooldown.
    /// Trả về số bản ghi thực sự được phát.
    /// </summary>
    private int EmitDeduplicated(TrafficCamera camera, List<ColdViolationRecord> records)
    {
        int count = 0;
        foreach (var record in records)
        {
            var key = $"{record.LicensePlate}|{record.ViolationType}|{record.RoadId}";
            if (_roadCooldownMap.TryGetValue(key, out var last)
                && (record.Timestamp - last).TotalSeconds < camera.CooldownSec)
            {
                camera.OnSkipped?.Invoke(
                    $"Camera {camera.CameraId}: bỏ qua {record.ViolationType} của {record.LicensePlate} " +
                    $"(camera khác trên tuyến {record.RoadId} đã ghi trong {camera.CooldownSec} giây).");
                continue;
            }

            _roadCooldownMap[key] = record.Timestamp;
            Notify(record);
            ++count;
        }
        return count;
    }

    private readonly List<TrafficCamera> _standaloneCameras = new();

    public IReadOnlyList<TrafficCamera> RoadCameras => _standaloneCameras;

    /// <summary>
    /// Gắn camera lên tuyến nhưng không qua nút giao (vẫn bắt 3/4 lỗi). Kiểm tra hết điều kiện
    /// TRƯỚC khi thêm: đăng ký lỗi thì camera không được lưu; cùng camera (hoặc cùng CameraId)
    /// không được gắn hai lần.
    /// </summary>
    public void AttachRoadCamera(TrafficCamera camera)
    {
        if (camera is null) throw new ValidationException("Camera không được null.");
        if (FindRoad(camera.RoadId) is null)
            throw new ValidationException($"Camera {camera.CameraId} trỏ tới tuyến {camera.RoadId} chưa tồn tại.");
        if (_standaloneCameras.Exists(c => ReferenceEquals(c, camera) || c.CameraId == camera.CameraId))
            throw new ValidationException($"Camera {camera.CameraId} đã được gắn trước đó.");
        _standaloneCameras.Add(camera);
    }

    /// <summary>
    /// Chuyển đèn sang vàng nhấp nháy trong [NightFlashingStartHour; NightFlashingEndHour)
    /// (mặc định 23:00–05:00, có thể vắt qua nửa đêm), ngược lại về lịch thường.
    /// Start == End nghĩa là không dùng vàng nhấp nháy.
    /// </summary>
    private void ApplyNightFlashing()
    {
        foreach (var node in _intersections)
        {
            var light = node.GetLight();
            var isNight = IsNightFlashingHour(_clock.Hour);
            if (isNight && light.State is not FlashingYellowState)
            {
                light.ChangeState(new FlashingYellowState());
            }
            else if (!isNight && light.State is FlashingYellowState)
            {
                light.ChangeState(new GreenState());
            }
        }
    }

    /// <summary>Giờ <paramref name="hour"/> có thuộc khung vàng nhấp nháy ban đêm không.</summary>
    public bool IsNightFlashingHour(int hour)
    {
        var start = _nightFlashingStartHour;
        var end = _nightFlashingEndHour;
        if (start == end) return false;
        return start > end
            ? hour >= start || hour < end   // vắt qua nửa đêm, ví dụ 23–5
            : hour >= start && hour < end;  // trong cùng một ngày, ví dụ 1–4
    }

    /// <summary>Cập nhật đồng hồ mô phỏng trực tiếp (dùng cho test xác định thời điểm).</summary>
    public void SetClock(DateTime value) => _clock = value;
}
