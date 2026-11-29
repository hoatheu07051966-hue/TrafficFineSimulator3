using TrafficFine.Core.Domain;

namespace TrafficFine.Core.Interfaces;

/// <summary>Truy xuất công dân — Bảng 2.3-4.</summary>
public interface ICitizenRepository
{
    Citizen? FindByCccd(string cccd);
    void Update(Citizen citizen);
    List<Citizen> GetAll();
}
