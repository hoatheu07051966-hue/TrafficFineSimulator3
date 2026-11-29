using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Core.Domain;

/// <summary>
/// Bản ghi vi phạm do CSGT lập tại chốt (kênh tại chỗ — Bảng 2.2-3).
/// IsViolatorPresent() luôn true; chỉ nhận 3 lỗi tại chỗ.
/// </summary>
public class OnSiteViolationRecord : ViolationRecord
{
    private string _officerId = string.Empty;
    private string _violatorCccd = string.Empty;
    private bool _violatorSigned;

    /// <summary>Bắt buộc dùng cho deserialization (System.Text.Json).</summary>
    public OnSiteViolationRecord() { }

    public OnSiteViolationRecord(VehicleCategory vehicleCategory, ViolationType violationType,
        string licensePlate, DateTime timestamp, string roadId, string officerId,
        string violatorCccd, bool violatorSigned, double? measuredValue = null, int severityLevel = 1)
        : base(vehicleCategory, violationType, licensePlate, timestamp, roadId, measuredValue, severityLevel)
    {
        OfficerId = officerId;
        ViolatorCccd = violatorCccd;
        ViolatorSigned = violatorSigned;
    }

    public string OfficerId
    {
        get => _officerId;
        set => _officerId = value?.Trim() ?? string.Empty;
    }

    public string ViolatorCccd
    {
        get => _violatorCccd;
        set => _violatorCccd = value?.Trim() ?? string.Empty;
    }

    /// <summary>Người vi phạm đã ký biên bản (false = từ chối ký).</summary>
    public bool ViolatorSigned
    {
        get => _violatorSigned;
        set => _violatorSigned = value;
    }

    public override bool IsViolatorPresent() => true;

    public override void ValidateChannelConstraints()
    {
        if (!IsOnSiteType(ViolationType))
            throw new ChannelMismatchException(
                $"Lỗi {ViolationType} không thuộc kênh tại chỗ (OnSiteViolationRecord).");
        if (string.IsNullOrWhiteSpace(OfficerId))
            throw new ChannelMismatchException("Biên bản tại chỗ bắt buộc có OfficerId.");
        if (!Domain.Citizen.IsValidCccd(ViolatorCccd))
            throw new ChannelMismatchException("Biên bản tại chỗ bắt buộc có CCCD hợp lệ (12 chữ số).");
    }

    public override string GetSummary() =>
        $"[Tại chỗ] {base.GetSummary()}, CSGT {OfficerId}" +
        (ViolatorSigned ? "" : " (từ chối ký)");
}
