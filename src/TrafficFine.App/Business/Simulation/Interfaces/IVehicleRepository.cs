using TrafficFine.Business.Simulation.Domain;

namespace TrafficFine.Business.Simulation.Interfaces;

/// <summary>Truy xuất phương tiện theo biển số — Bảng 2.3-3 (thuộc Phân hệ 1 vì Vehicle thuộc Phân hệ 1).</summary>
public interface IVehicleRepository
{
    Vehicle? FindByPlate(string plate);
    List<Vehicle> GetAll();
}
