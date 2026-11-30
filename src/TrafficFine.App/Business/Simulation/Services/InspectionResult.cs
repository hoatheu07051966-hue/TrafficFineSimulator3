namespace TrafficFine.Business.Simulation.Services;

/// <summary>
/// Kết quả kiểm tra CSGT nhập tại chốt (DTO — Bảng 2.3-10).
/// </summary>
/// <param name="AlcoholMgPerL">Nồng độ cồn đo được (mg/L khí thở).</param>
/// <param name="WearingHelmet">Người lái có đội mũ bảo hiểm không.</param>
/// <param name="LicensePresented">Có xuất trình GPLX không.</param>
/// <param name="ViolatorPresent">Người vi phạm có mặt tại chốt không.</param>
/// <param name="Signed">Người vi phạm có ký biên bản không.</param>
public sealed record InspectionResult(
    double AlcoholMgPerL,
    bool WearingHelmet,
    bool LicensePresented,
    bool ViolatorPresent,
    bool Signed)
{
    /// <summary>Tuyến đường/điểm kiểm tra — dùng để xác định khu vực trường học và gắn vào bản ghi.</summary>
    public string RoadId { get; init; } = string.Empty;

    /// <summary>Kiểm tra ràng buộc cơ bản; nồng độ cồn âm là không hợp lệ.</summary>
    public void Validate()
    {
        if (AlcoholMgPerL < 0)
            throw new Core.Exceptions.ValidationException("Nồng độ cồn (mg/L) không được âm.");
    }
}
