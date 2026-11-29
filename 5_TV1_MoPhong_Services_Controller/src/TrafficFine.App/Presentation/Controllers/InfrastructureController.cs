using TrafficFine.Business.Pricing.Services;
using TrafficFine.Business.Simulation.Domain;
using TrafficFine.Business.Simulation.Services;
using TrafficFine.Business.Pricing.Strategies;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Presentation.Controllers;

/// <summary>
/// UC01 — Thiết lập hạ tầng (tuyến đường, làn, vùng cấm đỗ, nút giao, đèn, camera).
/// Controller chỉ gọi xuống tầng nghiệp vụ, không truy cập repository.
/// </summary>
public class InfrastructureController
{
    private readonly SimulationEngine _engine;
    private readonly int _cooldownSec;
    private readonly Action<string>? _cameraLog;

    public InfrastructureController(SimulationEngine engine, int cooldownSec = 30,
        Action<string>? cameraLog = null)
    {
        _engine = engine;
        _cooldownSec = cooldownSec;
        _cameraLog = cameraLog;
    }

    public Road ConfigureRoad(string roadId, string name, int speedLimitKmh,
        double lengthM, bool isSchoolZone = false) =>
        ControllerGuard.Run("Cấu hình đường", () =>
        {
            var road = new Road(roadId, name, speedLimitKmh, lengthM, isSchoolZone);
            _engine.AddRoad(road);
            return road;
        });

    public Intersection AddIntersection(string intersectionId,
        Road road, double stopLinePosM,
        int greenSec = 30, int yellowSec = 5, int redSec = 30) =>
        ControllerGuard.Run("Cấu hình nút giao", () =>
        {
            var node = new Intersection(intersectionId, road, stopLinePosM);
            node.GetLight().Configure(greenSec, yellowSec, redSec);
            _engine.AddIntersection(node);
            return node;
        });

    public TrafficCamera AddCamera(Intersection node,
        string cameraId, double positionM, double scanRadiusM = 50) =>
        ControllerGuard.Run("Cấu hình camera", () =>
        {
            var camera = new TrafficCamera(cameraId, node.Road.RoadId, positionM)
            {
                ScanRadiusM = scanRadiusM,
                CooldownSec = _cooldownSec,
                OnSkipped = _cameraLog
            };
            node.AddCamera(camera);
            return camera;
        });

    public void AddVehicle(Vehicle vehicle) =>
        ControllerGuard.Run("Thêm phương tiện", () => _engine.AddVehicle(vehicle));
}
