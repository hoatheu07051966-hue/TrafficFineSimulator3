using TrafficFine.Core.Enums;

namespace TrafficFine.Core.Interfaces;

/// <summary>
/// Tra cứu thuộc tính tuyến đường cho Phân hệ 2 mà không tham chiếu gói Simulation
/// (Phân hệ 1 và Phân hệ 2 không phụ thuộc trực tiếp vào nhau — chỉ qua Core).
/// </summary>
public interface IRoadInfoLookup
{
    /// <summary>Tuyến có phải khu vực trường học không; trả false khi không tìm thấy tuyến.</summary>
    bool IsSchoolZone(string roadId);
}
