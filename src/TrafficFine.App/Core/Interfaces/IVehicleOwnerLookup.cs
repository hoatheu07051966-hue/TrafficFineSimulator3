namespace TrafficFine.Core.Interfaces;

/// <summary>
/// Tra CCCD chủ xe từ biển số cho Phân hệ 2 (phạt nguội) mà không tham chiếu kiểu Vehicle
/// của Phân hệ 1. JsonVehicleRepository cài đặt interface này.
/// </summary>
public interface IVehicleOwnerLookup
{
    /// <summary>CCCD chủ xe; null nếu không có xe mang biển số này.</summary>
    string? FindOwnerCccd(string plate);
}
