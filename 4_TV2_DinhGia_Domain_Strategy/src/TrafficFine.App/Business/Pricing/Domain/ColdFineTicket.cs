namespace TrafficFine.Business.Pricing.Domain;

/// <summary>
/// Biên bản phạt nguội (Bảng 2.2-17). Hạn nộp = ngày lập + 15 ngày (BR09);
/// khi nhận ViolationNotice thì hạn nộp = n.ResponseDeadline.
/// </summary>
public class ColdFineTicket : ViolationTicket
{
    private ViolationNotice? _notice;
    private bool _ownerVerified;

    public ColdFineTicket() { }

    public ColdFineTicket(string citizenCccd, Core.Domain.ViolationRecord record,
        decimal decreeReferenceAmount, decimal finalAmount, string strategyName,
        int pointsDeducted, DateTime issuedDate, IEnumerable<string>? breakdown = null,
        decimal lateFeeRatePerDay = 0.0005m)
        : base(citizenCccd, record, decreeReferenceAmount, finalAmount, strategyName,
               pointsDeducted, issuedDate, breakdown, lateFeeRatePerDay)
    {
    }

    /// <summary>Thông báo phạt nguội đi kèm (null cho tới khi gửi).</summary>
    public ViolationNotice? Notice
    {
        get => _notice;
        set => _notice = value;
    }

    /// <summary>Chủ xe đã đến xác minh người điều khiển chưa.</summary>
    public bool OwnerVerified
    {
        get => _ownerVerified;
        set => _ownerVerified = value;
    }

    /// <summary>Ngày lập + 15 ngày (BR09).</summary>
    public override DateTime ComputeDueDate() => IssuedDate.AddDays(15);

    /// <summary>Gắn thông báo; hạn nộp = n.ResponseDeadline.</summary>
    public void AttachNotice(ViolationNotice n)
    {
        _notice = n;
        DueDate = n.ResponseDeadline;
    }
}
