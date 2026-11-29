using TrafficFine.Core.Exceptions;

namespace TrafficFine.Business.Simulation.Domain;

/// <summary>
/// Nút giao (Bảng 2.2-7). Hợp thành TrafficLight (tạo trong constructor),
/// kết tập danh sách TrafficCamera (gắn bằng AddCamera).
/// </summary>
public class Intersection
{
    private string _intersectionId = string.Empty;
    private Road _road;
    private double _stopLinePosM;
    private readonly TrafficLight _trafficLight;
    private readonly List<TrafficCamera> _cameras = new();

    public Intersection(string intersectionId, Road road, double stopLinePosM)
    {
        _intersectionId = intersectionId?.Trim() ?? string.Empty;
        _road = road ?? throw new ValidationException("Intersection cần có Road.");
        _stopLinePosM = stopLinePosM;
        // Hợp thành: tạo đèn ngay khi tạo nút giao, không có setter từ ngoài.
        _trafficLight = new TrafficLight($"{_intersectionId}-L");
    }

    public string IntersectionId
    {
        get => _intersectionId;
        set => _intersectionId = value?.Trim() ?? string.Empty;
    }

    public Road Road
    {
        get => _road;
        set => _road = value ?? throw new ValidationException("Road không được null.");
    }

    /// <summary>Vị trí vạch dừng trên tuyến (m).</summary>
    public double StopLinePosM
    {
        get => _stopLinePosM;
        set => _stopLinePosM = value;
    }

    public TrafficLight TrafficLight => _trafficLight;

    public IReadOnlyList<TrafficCamera> Cameras => _cameras;

    /// <summary>Cập nhật đèn tín hiệu sau mỗi bước Δt.</summary>
    public void StepTick(double dt) => _trafficLight.Update(dt);

    /// <summary>Gắn camera đã tạo vào nút giao (UC01).</summary>
    public void AddCamera(TrafficCamera cam)
    {
        if (cam is null) throw new ValidationException("Camera không được null.");
        _cameras.Add(cam);
    }

    /// <summary>Trả về đèn để camera kiểm tra.</summary>
    public TrafficLight GetLight() => _trafficLight;

    /// <summary>Vị trí vạch dừng.</summary>
    public double GetStopLinePos() => _stopLinePosM;
}
