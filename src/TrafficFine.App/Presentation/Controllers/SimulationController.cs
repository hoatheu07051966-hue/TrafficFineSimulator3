using TrafficFine.Core.Exceptions;
using TrafficFine.Business.Simulation.LightStates;
using TrafficFine.Business.Simulation.Domain;
using TrafficFine.Business.Simulation.Services;

namespace TrafficFine.Presentation.Controllers;

/// <summary>UC02 — Khởi chạy mô phỏng luồng phương tiện theo bước thời gian.</summary>
public class SimulationController
{
    private readonly SimulationEngine _engine;
    private readonly OnSiteInspectionService? _vehicleLookup;

    public SimulationController(SimulationEngine engine, OnSiteInspectionService? vehicleLookup = null)
    {
        _engine = engine;
        _vehicleLookup = vehicleLookup;
    }

    /// <summary>Chạy mô phỏng: engine.Run(ticks, dt). Trả về số vi phạm phạt nguội đã phát.</summary>
    public int RunSimulation(uint seed, int ticks, double dt = 1.0)
    {
        ControllerGuard.Run("Mô phỏng", () => _engine.Reseed(seed));
        return RunSimulation(ticks, dt);
    }

    public int RunSimulation(int ticks, double dt = 1.0) =>
        ControllerGuard.Run("Mô phỏng", () => _engine.Run(ticks, dt));

    public void SetClock(DateTime value) => _engine.SetClock(value);

    public bool HasRoad(string roadId) => _engine.FindRoad(roadId) is not null;

    /// <summary>Mô tả tuyến cho CSGT trước khi lập biên bản (có phải khu trường học hay không).</summary>
    public string DescribeRoad(string roadId) => _engine.FindRoad(roadId) is { } road
        ? $"{road.RoadId} – {road.Name}" + (road.IsSchoolZone ? " (khu vực trường học: mức phạt +20%)" : " (không phải khu trường học)")
        : $"{roadId} – chưa khai báo trong hạ tầng (không áp hệ số khu trường học)";

    public bool HasIntersection(string roadId) =>
        _engine.FindRoad(roadId) is { } road && _engine.FindIntersection(road) is not null;

    public Vehicle? FindVehicle(string plate) => _vehicleLookup?.FindVehicle(plate);

    /// <summary>
    /// UC02 — Sinh luồng xe ngẫu nhiên theo seed trên tuyến rồi chạy <paramref name="ticks"/> bước.
    /// Trả về số vi phạm phạt nguội đã phát.
    /// </summary>
    public int RunTrafficFlow(uint seed, int ticks, string roadId, DateTime now) =>
        ControllerGuard.Run("Mô phỏng", () =>
        {
            var road = _engine.FindRoad(roadId)
                ?? throw new EntityNotFoundException($"Không tìm thấy tuyến {roadId}.");
            var vehicles = _vehicleLookup?.GetAllVehicles() ?? new List<Vehicle>();
            try
            {
                _engine.Reseed(seed);
                _engine.SetClock(now);
                foreach (var vehicle in vehicles) _engine.SpawnVehicle(vehicle, road);
                return RunSimulation(seed, ticks);
            }
            finally
            {
                foreach (var vehicle in vehicles) Release(vehicle);
            }
        });

    /// <summary>Làn đầu tiên loại xe này được đi trên tuyến (0 nếu tuyến không quy định).</summary>
    public int DefaultLane(Vehicle vehicle, string roadId) =>
        _engine.FindRoad(roadId) is { } road
        && road.LaneRules.TryGetValue(vehicle.GetCategory(), out var lanes) && lanes.Count > 0
            ? lanes[0]
            : 0;

    /// <summary>Cho một xe đi qua vạch dừng của nút giao rồi chạy một bước mô phỏng.</summary>
    public int RunCameraScenario(Vehicle vehicle, double speedKmh, int lane, bool redLight,
        string roadId, DateTime now) =>
        ControllerGuard.Run("Mô phỏng", () =>
        {
            var road = _engine.FindRoad(roadId)
                ?? throw new EntityNotFoundException($"Không tìm thấy tuyến {roadId}.");
            var node = _engine.FindIntersection(road)
                ?? throw new EntityNotFoundException($"Tuyến {roadId} chưa có nút giao.");
            try
            {
                var stop = node.GetStopLinePos();
                vehicle.RoadId = roadId;
                vehicle.CurrentSpeedKmh = speedKmh;
                vehicle.CurrentLane = lane;
                vehicle.PrevPositionM = stop - 10;
                vehicle.PositionM = stop + 10;
                vehicle.PreservePrevPosition = true; // giữ mốc vượt vạch
                _engine.AddVehicle(vehicle);
                node.GetLight().ChangeState(redLight ? new RedState() : new GreenState());
                _engine.SetClock(now);
                return _engine.Run(1, 1.0);
            }
            finally
            {
                // Mỗi lần mô phỏng chỉ xét đúng xe vừa nhập.
                Release(vehicle);
            }
        });

    private void Release(Vehicle vehicle)
    {
        vehicle.PreservePrevPosition = false;
        vehicle.RoadId = string.Empty;
        _engine.RemoveVehicle(vehicle);
    }
}
