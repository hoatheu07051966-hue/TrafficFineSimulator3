using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Business.Simulation.Domain;

/// <summary>
/// Phương tiện trừu tượng (Bảng 2.2-10). GetSpeedingTier() mặc định 4 bậc của ô tô;
/// Motorbike override còn 3 bậc (BR02 – đa hình).
/// </summary>
public abstract class Vehicle
{
    private string _licensePlate = string.Empty;
    private string _ownerCccd = string.Empty;
    private double _currentSpeedKmh;
    private double _positionM;
    private double _prevPositionM;
    private int _currentLane;
    private double _parkedDurationSec;
    private string _roadId = string.Empty;

    protected Vehicle(string licensePlate, string ownerCccd)
    {
        LicensePlate = licensePlate;
        OwnerCccd = ownerCccd;
    }

    /// <summary>Biển số xe.</summary>
    public string LicensePlate
    {
        get => _licensePlate;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ValidationException("Biển số xe không được rỗng.");
            _licensePlate = value.Trim();
        }
    }

    /// <summary>CCCD chủ xe, để truy chủ sở hữu khi phạt nguội.</summary>
    public string OwnerCccd
    {
        get => _ownerCccd;
        set => _ownerCccd = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tốc độ hiện tại (km/h).</summary>
    public double CurrentSpeedKmh
    {
        get => _currentSpeedKmh;
        set
        {
            if (value < 0) throw new ValidationException("Tốc độ không được âm.");
            _currentSpeedKmh = value;
        }
    }

    /// <summary>Vị trí hiện tại trên tuyến (m).</summary>
    public double PositionM
    {
        get => _positionM;
        set => _positionM = value;
    }

    /// <summary>Vị trí ở bước trước, dùng xác định xe vượt vạch dừng (BR02).</summary>
    public double PrevPositionM
    {
        get => _prevPositionM;
        set => _prevPositionM = value;
    }

    /// <summary>
    /// Khi bật, Move() KHÔNG ghi đè PrevPositionM — dùng cho kịch bản demo đặt sẵn
    /// cặp (PrevPositionM, PositionM) để mô phỏng xe đã vượt vạch dừng trong một bước.
    /// </summary>
    public bool PreservePrevPosition { get; set; }

    /// <summary>Tuyến xe đang chạy; camera chỉ xét xe cùng tuyến. Rỗng = chưa gán.</summary>
    public string RoadId
    {
        get => _roadId;
        set => _roadId = value?.Trim() ?? string.Empty;
    }

    /// <summary>Làn đang đi.</summary>
    public int CurrentLane
    {
        get => _currentLane;
        set
        {
            if (value < 0) throw new ValidationException("Làn xe không được âm.");
            _currentLane = value;
        }
    }

    /// <summary>Thời gian đứng yên liên tục (BR02 – đỗ sai nơi quy định).</summary>
    public double ParkedDurationSec
    {
        get => _parkedDurationSec;
        set => _parkedDurationSec = Math.Max(0, value);
    }

    /// <summary>Cập nhật vị trí, tốc độ sau mỗi bước Δt (dt tính bằng giây).</summary>
    public virtual void Move(double dt)
    {
        if (dt < 0) throw new ValidationException("Thời gian bước Δt không được âm.");
        if (PreservePrevPosition)
        {
            // Kịch bản demo đã đặt sẵn mốc vượt vạch: giữ PrevPositionM, chỉ nhích PositionM.
            _positionM += _currentSpeedKmh * dt / 3.6;
        }
        else
        {
            PrevPositionM = _positionM;
            _positionM += _currentSpeedKmh * dt / 3.6; // km/h → m/s
        }

        if (_currentSpeedKmh == 0)
        {
            _parkedDurationSec += dt;
        }
        else
        {
            _parkedDurationSec = 0;
        }
    }

    /// <summary>Loại xe.</summary>
    public abstract VehicleCategory GetCategory();

    /// <summary>Loại xe có bắt buộc đội mũ bảo hiểm không.</summary>
    public abstract bool RequiresHelmet();

    /// <summary>
    /// Bậc quá tốc độ theo Δv — mặc định 4 bậc của ô tô (BR02):
    /// [5;10)=1, [10;20]=2, (20;35]=3, trên 35=4.
    /// </summary>
    public virtual int GetSpeedingTier(double overKmh)
    {
        if (overKmh < 5) return 0;              // không ghi nhận
        if (overKmh < 10) return 1;
        if (overKmh <= 20) return 2;
        if (overKmh <= 35) return 3;
        return 4;
    }
}

/// <summary>Xe máy (Bảng 2.2-11): 3 bậc quá tốc độ và bắt buộc mũ bảo hiểm.</summary>
public class Motorbike : Vehicle
{
    private int _engineCc;
    private bool _riderWearingHelmet;

    public Motorbike(string licensePlate, string ownerCccd, int engineCc = 110)
        : base(licensePlate, ownerCccd)
    {
        EngineCc = engineCc;
    }

    public int EngineCc
    {
        get => _engineCc;
        set => _engineCc = Math.Max(0, value);
    }

    public bool RiderWearingHelmet
    {
        get => _riderWearingHelmet;
        set => _riderWearingHelmet = value;
    }

    public override VehicleCategory GetCategory() => VehicleCategory.MOTORBIKE;

    public override bool RequiresHelmet() => true;

    /// <summary>3 bậc của xe máy (BR02): [5;10)=1, [10;20]=2, trên 20=3.</summary>
    public override int GetSpeedingTier(double overKmh)
    {
        if (overKmh < 5) return 0;
        if (overKmh < 10) return 1;
        if (overKmh <= 20) return 2;
        return 3;
    }
}

/// <summary>Xe ô tô (Bảng 2.2-12): dùng 4 bậc mặc định của Vehicle.</summary>
public class Car : Vehicle
{
    private int _seatCount;

    public Car(string licensePlate, string ownerCccd, int seatCount = 5)
        : base(licensePlate, ownerCccd)
    {
        SeatCount = seatCount;
    }

    public int SeatCount
    {
        get => _seatCount;
        set => _seatCount = Math.Max(1, value);
    }

    public override VehicleCategory GetCategory() => VehicleCategory.CAR;

    public override bool RequiresHelmet() => false;
}

/// <summary>Xe tải (Bảng 2.2-13): dùng 4 bậc mặc định của Vehicle.</summary>
public class Truck : Vehicle
{
    private double _maxLoadTon;

    public Truck(string licensePlate, string ownerCccd, double maxLoadTon = 10)
        : base(licensePlate, ownerCccd)
    {
        MaxLoadTon = maxLoadTon;
    }

    public double MaxLoadTon
    {
        get => _maxLoadTon;
        set => _maxLoadTon = Math.Max(0, value);
    }

    public override VehicleCategory GetCategory() => VehicleCategory.TRUCK;

    public override bool RequiresHelmet() => false;
}

/// <summary>
/// Xe máy điện — phần mở rộng TV1 (bảng 4.1): kế thừa Motorbike,
/// thêm dung lượng pin mà không sửa TrafficCamera hay SimulationEngine.
/// </summary>
public class ElectricMotorbike : Motorbike
{
    private double _batteryKw;

    public ElectricMotorbike(string licensePlate, string ownerCccd, double batteryKw = 3.0)
        : base(licensePlate, ownerCccd)
    {
        BatteryKw = batteryKw;
    }

    public double BatteryKw
    {
        get => _batteryKw;
        set => _batteryKw = Math.Max(0, value);
    }
}
