namespace TrafficFine.Business.Pricing.Domain;

/// <summary>
/// Biên bản tại chỗ (Bảng 2.2-18). Hạn nộp = ngày lập + số ngày cấu hình (mặc định 10).
/// </summary>
public class OnSiteTicket : ViolationTicket
{
    private string _officerId = string.Empty;
    private bool _vehicleImpounded;

    public OnSiteTicket() { }

    public OnSiteTicket(string citizenCccd, Core.Domain.ViolationRecord record,
        decimal decreeReferenceAmount, decimal finalAmount, string strategyName,
        int pointsDeducted, DateTime issuedDate, string officerId,
        bool vehicleImpounded = false, IEnumerable<string>? breakdown = null,
        int onSiteDueDays = 10, decimal lateFeeRatePerDay = 0.0005m)
        : base(citizenCccd, record, decreeReferenceAmount, finalAmount, strategyName,
               pointsDeducted, issuedDate, breakdown, lateFeeRatePerDay)
    {
        OfficerId = officerId;
        VehicleImpounded = vehicleImpounded;
        OnSiteDueDays = onSiteDueDays;
        DueDate = ComputeDueDate();
    }

    /// <summary>CSGT lập biên bản.</summary>
    public string OfficerId
    {
        get => _officerId;
        set => _officerId = value?.Trim() ?? string.Empty;
    }

    /// <summary>Có tạm giữ phương tiện không.</summary>
    public bool VehicleImpounded
    {
        get => _vehicleImpounded;
        set => _vehicleImpounded = value;
    }

    /// <summary>Số ngày cấu hình cho hạn nộp (mặc định 10).</summary>
    public int OnSiteDueDays { get; set; } = 10;

    /// <summary>Ngày lập + số ngày cấu hình (mặc định 10).</summary>
    public override DateTime ComputeDueDate() => IssuedDate.AddDays(OnSiteDueDays);
}
