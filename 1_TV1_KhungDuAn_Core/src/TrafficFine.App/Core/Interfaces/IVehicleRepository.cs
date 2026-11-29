using TrafficFine.Business.Simulation.Domain;

namespace TrafficFine.Core.Interfaces;

/// <summary>Truy xuất phương tiện theo biển số (phạt nguội tra chủ xe) — Bảng 2.3-3.</summary>
public interface IVehicleRepository
{
    Vehicle? FindByPlate(string plate);
    List<Vehicle> GetAll();
}
