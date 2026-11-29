using TrafficFine.Business.Simulation.LightStates;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Business.Simulation.Domain;

/// <summary>
/// Đèn tín hiệu — Context của mẫu State (Bảng 2.2-8).
/// Update(dt) cộng thời gian rồi ủy quyền cho _state.Handle(this).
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

    public int GreenSec
    {
        get => _greenSec;
        set => _greenSec = Math.Max(0, value);
    }

    public int YellowSec
    {
        get => _yellowSec;
        set => _yellowSec = Math.Max(0, value);
    }

    public int RedSec
    {
        get => _redSec;
        set => _redSec = Math.Max(0, value);
    }

    /// <summary>Thời gian đã trôi trong pha hiện tại (giây).</summary>
    public double ElapsedSec
    {
        get => _elapsedSec;
        set => _elapsedSec = value;
    }

    /// <summary>Cấu hình thời lượng 3 pha.</summary>
    public TrafficLight Configure(int greenSec, int yellowSec, int redSec)
    {
        GreenSec = greenSec;
        YellowSec = yellowSec;
        RedSec = redSec;
        return this;
    }

    /// <summary>Cộng thời gian rồi ủy quyền cho _state.Handle(this).</summary>
    public void Update(double dt)
    {
        if (dt < 0) throw new ValidationException("Thời gian bước Δt không được âm.");
        _elapsedSec += dt;
        _state.Handle(this);
    }

    /// <summary>Chuyển pha và đặt lại _elapsedSec.</summary>
    public void ChangeState(ITrafficLightState next)
    {
        _state = next ?? throw new ValidationException("ITrafficLightState kế tiếp không được null.");
        _elapsedSec = 0;
    }

    /// <summary>Đèn đang đỏ hay không (camera dùng cho BR02).</summary>
    public bool IsRed() => _state.GetColor() == LightColor.RED;

    /// <summary>Màu hiện tại, lấy từ _state.</summary>
    public LightColor GetColor() => _state.GetColor();
}
