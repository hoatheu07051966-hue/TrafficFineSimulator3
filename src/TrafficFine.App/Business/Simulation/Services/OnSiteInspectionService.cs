using TrafficFine.Business.Simulation.Domain;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;
using TrafficFine.Core.Interfaces;
using TrafficFine.Business.Simulation.Interfaces;

namespace TrafficFine.Business.Simulation.Services;

/// <summary>
/// ConcreteSubject của kênh tại chỗ (Bảng 2.3-9). Xác thực sự hiện diện CSGT +
/// người vi phạm, ủy quyền cho TrafficPoliceOfficer.ConductInspection() rồi phát sự kiện.
/// </summary>
public class OnSiteInspectionService : ViolationPublisherBase
{
    private readonly List<TrafficPoliceOfficer> _officers = new();
    private readonly IVehicleRepository _vehicleRepo;
    private readonly ICitizenRepository _citizenRepo;

    public OnSiteInspectionService(IVehicleRepository vehicleRepo, ICitizenRepository citizenRepo)
    {
        _vehicleRepo = vehicleRepo;
        _citizenRepo = citizenRepo;
    }

    public void AddOfficer(TrafficPoliceOfficer officer)
    {
        if (officer is null) throw new ValidationException("Officer không được null.");
        _officers.Add(officer);
    }

    /// <summary>Tra phương tiện theo biển số cho tầng giao diện.</summary>
    public Vehicle? FindVehicle(string plate) => _vehicleRepo.FindByPlate(plate);

    public List<Vehicle> GetAllVehicles() => _vehicleRepo.GetAll();

    /// <summary>Cảnh báo GPLX không hợp lệ (BR04); null nếu không có gì cần cảnh báo.</summary>
    public string? GetLicenseWarning(string cccd)
    {
        var citizen = _citizenRepo.FindByCccd(cccd);
        return citizen is null ? null : TrafficPoliceOfficer.GetLicenseWarning(citizen);
    }

    public TrafficPoliceOfficer? FindOfficer(string officerId) =>
        _officers.FirstOrDefault(o => o.OfficerId == officerId);

    /// <summary>
    /// Lập biên bản tại chỗ (UC04). Bắt buộc: OfficerId hợp lệ (đang trực), người vi phạm
    /// có mặt, CCCD và biển số khớp dữ liệu.
    /// </summary>
    public List<OnSiteViolationRecord> Inspect(string officerId, string cccd, string plate,
        InspectionResult result, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(officerId))
            throw new PresenceRequiredException("Thiếu mã hiệu CSGT (OfficerId).");
        if (!Citizen.IsValidCccd(cccd))
            throw new ValidationException("CCCD người vi phạm phải gồm 12 chữ số.");

        result.Validate();

        // BR01/UC04 — bắt buộc có mặt cả CSGT và người vi phạm.
        if (!result.ViolatorPresent)
            throw new PresenceRequiredException("Người vi phạm không có mặt — không thể lập biên bản tại chỗ.");

        var officer = FindOfficer(officerId)
            ?? throw new EntityNotFoundException($"Không tìm thấy CSGT {officerId}.");
        officer.ValidateOnDuty();

        var vehicle = _vehicleRepo.FindByPlate(plate)
            ?? throw new EntityNotFoundException($"Không tìm thấy phương tiện biển số {plate}.");
        var citizen = _citizenRepo.FindByCccd(cccd)
            ?? throw new EntityNotFoundException($"Không tìm thấy công dân CCCD {cccd}.");
        if (!string.IsNullOrEmpty(vehicle.OwnerCccd) && vehicle.OwnerCccd != cccd)
            throw new ValidationException("Biển số không thuộc CCCD người vi phạm.");

        var records = officer.ConductInspection(vehicle, citizen, result, now);
        foreach (var record in records) Notify(record);
        return records;
    }
}
