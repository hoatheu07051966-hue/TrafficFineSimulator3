using TrafficFine.Business.Simulation.LightStates;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Business.Simulation.Domain;

/// <summary>
/// Đèn tín hiệu — Context của mẫu State (Bảng 2.2-8).
/// Update(dt) cộng thời gian rồi ủy quyền cho _state.Handle(this); khi một bước Δt vượt qua
/// nhiều mốc đổi pha, đèn chuyển pha liên tiếp và giữ phần thời gian dư, nên màu đèn sau
/// cùng một khoảng thời gian không phụ thuộc cách chia Δt.
/// </summary>
public class TrafficLight
{
    private string _lightId = string.Empty;
    private ITrafficLightState _state;
    private int _greenSec = 30;
    private int _yellowSec = 5;
    private int _redSec = 30;
    private double _elapsedSec;

    public TrafficLight(string lightId)
    {
        _lightId = lightId?.Trim() ?? string.Empty;
        _state = new GreenState();
    }

    public string LightId
    {
        get => _lightId;
        set => _lightId = value?.Trim() ?? string.Empty;
    }

    /// <summary>Trạng thái (pha) hiện tại.</summary>
    public ITrafficLightState State => _state;

    /// <summary>Thời lượng pha xanh (giây), phải dương.</summary>
    public int GreenSec
    {
        get => _greenSec;
        set => _greenSec = ValidatePhase(value, "xanh");
    }

    /// <summary>Thời lượng pha vàng (giây), phải dương.</summary>
    public int YellowSec
    {
        get => _yellowSec;
        set => _yellowSec = ValidatePhase(value, "vàng");
    }

    /// <summary>Thời lượng pha đỏ (giây), phải dương.</summary>
    public int RedSec
    {
        get => _redSec;
        set => _redSec = ValidatePhase(value, "đỏ");
    }

    /// <summary>Thời gian đã trôi trong pha hiện tại (giây); chỉ đèn tự cập nhật.</summary>
    public double ElapsedSec => _elapsedSec;

    private static int ValidatePhase(int seconds, string phase) =>
        seconds > 0 ? seconds : throw new ValidationException($"Thời lượng pha {phase} phải là số giây dương.");

    /// <summary>Cấu hình thời lượng 3 pha.</summary>
    public TrafficLight Configure(int greenSec, int yellowSec, int redSec)
    {
        // Kiểm tra cả ba trước khi gán để cấu hình lỗi không làm đổi đèn.
        ValidatePhase(greenSec, "xanh");
        ValidatePhase(yellowSec, "vàng");
        ValidatePhase(redSec, "đỏ");
        GreenSec = greenSec;
        YellowSec = yellowSec;
        RedSec = redSec;
        return this;
    }

    /// <summary>
    /// Cộng thời gian rồi ủy quyền cho _state.Handle(this). Mỗi lần Handle đổi pha, phần thời gian
    /// còn dư được chuyển sang pha mới (AdvanceTo) nên lặp lại đến khi pha hiện tại chưa hết.
    /// </summary>
    public void Update(double dt)
    {
        if (dt < 0 || double.IsNaN(dt) || double.IsInfinity(dt))
            throw new ValidationException("Thời gian bước Δt phải là số không âm.");
        _elapsedSec += dt;

        // Bỏ qua các chu kỳ trọn vẹn (đèn quay lại đúng pha cũ, đúng độ lệch) để Δt rất lớn vẫn nhanh.
        if (_state is GreenState or YellowState or RedState)
        {
            var cycle = (double)_greenSec + _yellowSec + _redSec;
            if (_elapsedSec >= cycle) _elapsedSec %= cycle;
        }

        // Tối đa 3 lần đổi pha sau khi đã bỏ chu kỳ trọn vẹn; giới hạn để chắc chắn vòng lặp dừng.
        for (int i = 0; i < 4; i++)
        {
            var before = _state;
            _state.Handle(this);
            if (ReferenceEquals(before, _state)) break;
        }
    }

    /// <summary>Chuyển pha và đặt lại _elapsedSec (dùng khi điều khiển đèn từ bên ngoài).</summary>
    public void ChangeState(ITrafficLightState next)
    {
        _state = next ?? throw new ValidationException("ITrafficLightState kế tiếp không được null.");
        _elapsedSec = 0;
    }

    /// <summary>
    /// Pha hiện tại đã chạy đủ <paramref name="phaseDurationSec"/>: chuyển sang pha kế tiếp và giữ
    /// phần thời gian dư (gọi từ các lớp State).
    /// </summary>
    internal void AdvanceTo(ITrafficLightState next, double phaseDurationSec)
    {
        _state = next ?? throw new ValidationException("ITrafficLightState kế tiếp không được null.");
        _elapsedSec = Math.Max(0, _elapsedSec - phaseDurationSec);
    }

    /// <summary>Đèn đang đỏ hay không (camera dùng cho BR02).</summary>
    public bool IsRed() => _state.GetColor() == LightColor.RED;

    /// <summary>Màu hiện tại, lấy từ _state.</summary>
    public LightColor GetColor() => _state.GetColor();
}
