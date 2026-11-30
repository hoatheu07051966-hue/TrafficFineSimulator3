using TrafficFine.Business.Simulation.Domain;
using TrafficFine.Core.Enums;

namespace TrafficFine.Business.Simulation.LightStates;

/// <summary>
/// State (Bảng 2.3-11): mỗi pha tự quyết định khi nào chuyển pha (Context = TrafficLight).
/// </summary>
public interface ITrafficLightState
{
    void Handle(TrafficLight light);
    LightColor GetColor();
}

/// <summary>Pha xanh: hết _greenSec → YellowState (Bảng 2.3-12).</summary>
public class GreenState : ITrafficLightState
{
    public void Handle(TrafficLight light)
    {
        if (light.ElapsedSec >= light.GreenSec)
            light.AdvanceTo(new YellowState(), light.GreenSec);
    }

    public LightColor GetColor() => LightColor.GREEN;
}

/// <summary>Pha vàng: hết _yellowSec → RedState (Bảng 2.3-13).</summary>
public class YellowState : ITrafficLightState
{
    public void Handle(TrafficLight light)
    {
        if (light.ElapsedSec >= light.YellowSec)
            light.AdvanceTo(new RedState(), light.YellowSec);
    }

    public LightColor GetColor() => LightColor.YELLOW;
}

/// <summary>Pha đỏ: hết _redSec → GreenState (Bảng 2.3-14).</summary>
public class RedState : ITrafficLightState
{
    public void Handle(TrafficLight light)
    {
        if (light.ElapsedSec >= light.RedSec)
            light.AdvanceTo(new GreenState(), light.RedSec);
    }

    public LightColor GetColor() => LightColor.RED;
}

/// <summary>
/// Pha vàng nhấp nháy ban đêm (23:00–05:00) — phần mở rộng TV1 của bảng 4.1.
/// Không bao giờ chuyển pha và không bao giờ đỏ nên camera không bắt lỗi vượt đèn đỏ.
/// </summary>
public class FlashingYellowState : ITrafficLightState
{
    public void Handle(TrafficLight light)
    {
        // Không tự chuyển pha; SimulationEngine chủ động ChangeState ra/ vào theo lịch.
    }

    public LightColor GetColor() => LightColor.YELLOW;
}
