using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Core.Domain;

/// <summary>
/// Bản ghi vi phạm do camera ghi nhận (kênh phạt nguội — Bảng 2.2-2).
/// IsViolatorPresent() luôn false; chỉ nhận 4 lỗi phạt nguội.
/// </summary>
public class ColdViolationRecord : ViolationRecord
{
    private string _cameraId = string.Empty;
    private string _evidenceImageRef = string.Empty;

    /// <summary>Bắt buộc dùng cho deserialization (System.Text.Json).</summary>
    public ColdViolationRecord() { }

    public ColdViolationRecord(VehicleCategory vehicleCategory, ViolationType violationType,
        string licensePlate, DateTime timestamp, string roadId, string cameraId,
        string evidenceImageRef = "", double? measuredValue = null, int severityLevel = 1)
        : base(vehicleCategory, violationType, licensePlate, timestamp, roadId, measuredValue, severityLevel)
    {
        CameraId = cameraId;
        EvidenceImageRef = evidenceImageRef;
    }

    public string CameraId
    {
        get => _cameraId;
        set => _cameraId = value?.Trim() ?? string.Empty;
    }

    public string EvidenceImageRef
    {
        get => _evidenceImageRef;
        set => _evidenceImageRef = value?.Trim() ?? string.Empty;
    }

    public override bool IsViolatorPresent() => false;

    public override void ValidateChannelConstraints()
    {
        if (!IsColdType(ViolationType))
            throw new ChannelMismatchException(
                $"Lỗi {ViolationType} không thuộc kênh phạt nguội (ColdViolationRecord).");
        if (string.IsNullOrWhiteSpace(CameraId))
            throw new ChannelMismatchException("Phạt nguội bắt buộc có CameraId.");
        if (string.IsNullOrWhiteSpace(LicensePlate))
            throw new ChannelMismatchException("Phạt nguội bắt buộc có LicensePlate.");
    }

    public override string GetSummary() =>
        $"[Phạt nguội] {base.GetSummary()}, camera {CameraId}";
}
