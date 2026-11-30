using System.Text.Json.Serialization;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Enums;

namespace TrafficFine.Business.Pricing.Domain;

/// <summary>
/// Biên bản vi phạm trừu tượng (Bảng 2.2-16). Con: ColdFineTicket / OnSiteTicket
/// override ComputeDueDate().
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(ColdFineTicket), "cold")]
[JsonDerivedType(typeof(OnSiteTicket), "onsite")]
public abstract class ViolationTicket
{
    private string _ticketId = Guid.NewGuid().ToString("N");
    private string _citizenCccd = string.Empty;
    private ViolationRecord _record = null!;
    private decimal _decreeReferenceAmount;
    private decimal _finalAmount;
    private string _strategyName = string.Empty;
    private readonly List<string> _breakdown = new();
    private int _pointsDeducted;
    private TicketStatus _status = TicketStatus.UNPAID;
    private DateTime _issuedDate;
    private DateTime _dueDate;
    private DateTime? _paidDate;
    private decimal _lateFeeRatePerDay = 0.0005m;

    protected ViolationTicket() { }

    protected ViolationTicket(string citizenCccd, ViolationRecord record,
        decimal decreeReferenceAmount, decimal finalAmount, string strategyName,
        int pointsDeducted, DateTime issuedDate, IEnumerable<string>? breakdown = null,
        decimal lateFeeRatePerDay = 0.0005m)
    {
        CitizenCccd = citizenCccd;
        Record = record;
        _decreeReferenceAmount = decreeReferenceAmount;
        _finalAmount = finalAmount;
        _strategyName = strategyName;
        _pointsDeducted = Math.Max(0, pointsDeducted);
        _issuedDate = issuedDate;
        _lateFeeRatePerDay = lateFeeRatePerDay;
        _status = TicketStatus.UNPAID;
        _dueDate = ComputeDueDate();
        if (breakdown is not null) _breakdown.AddRange(breakdown);
    }

    public string TicketId
    {
        get => _ticketId;
        set => _ticketId = string.IsNullOrWhiteSpace(value) ? Guid.NewGuid().ToString("N") : value;
    }

    public string CitizenCccd
    {
        get => _citizenCccd;
        set => _citizenCccd = value?.Trim() ?? string.Empty;
    }

    /// <summary>Bản ghi vi phạm gốc (kết tập).</summary>
    public ViolationRecord Record
    {
        get => _record;
        set => _record = value;
    }

    /// <summary>Mức giữa khung NĐ168, mốc đối chiếu chung.</summary>
    public decimal DecreeReferenceAmount
    {
        get => _decreeReferenceAmount;
        set
        {
            if (value < 0) throw new Core.Exceptions.ValidationException("Mức tham chiếu không được âm.");
            _decreeReferenceAmount = value;
        }
    }

    /// <summary>Mức phải nộp theo chiến lược đang áp dụng.</summary>
    public decimal FinalAmount
    {
        get => _finalAmount;
        set => _finalAmount = value < 0 ? 0 : value;
    }

    /// <summary>Tên chiến lược đã dùng để tính.</summary>
    public string StrategyName
    {
        get => _strategyName;
        set => _strategyName = value ?? string.Empty;
    }

    /// <summary>
    /// Bảng giải trình từng bước tính. Thuộc tính chỉ-đọc nên cần Populate để
    /// System.Text.Json nạp lại nội dung từ tickets.json khi khởi động lại.
    /// </summary>
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public List<string> Breakdown => _breakdown;

    public int PointsDeducted
    {
        get => _pointsDeducted;
        set => _pointsDeducted = Math.Max(0, value);
    }

    /// <summary>Chỉ đổi qua MarkAsPaid / RefreshStatus / ReopenAfterExtension.</summary>
    [JsonInclude]
    public TicketStatus Status
    {
        get => _status;
        private set => _status = value;
    }

    /// <summary>
    /// Ngày lập. Setter KHÔNG tính lại hạn nộp: hạn nộp tính một lần trong constructor và chỉ đổi
    /// tường minh (AttachNotice, DueDate), nên đọc JSON theo thứ tự trường nào cũng giữ đúng hạn đã gia hạn.
    /// </summary>
    public DateTime IssuedDate
    {
        get => _issuedDate;
        set => _issuedDate = value;
    }

    public DateTime DueDate
    {
        get => _dueDate;
        set => _dueDate = value;
    }

    public DateTime? PaidDate
    {
        get => _paidDate;
        set => _paidDate = value;
    }

    /// <summary>
    /// Lãi suất chậm nộp mỗi ngày (BR10). Mặc định 0,0005 (0,05%/ngày),
    /// được nạp từ Config/appsettings.json qua PricingSettings.LateFeeRatePerDay.
    /// </summary>
    public decimal LateFeeRatePerDay
    {
        get => _lateFeeRatePerDay;
        set => _lateFeeRatePerDay = value < 0 ? 0 : value;
    }

    /// <summary>Tính hạn nộp theo từng kênh (ColdFineTicket +15 ngày, OnSiteTicket +10 ngày).</summary>
    public abstract DateTime ComputeDueDate();

    /// <summary>
    /// Lãi chậm nộp 0,05%/ngày (BR10): F_thực nộp = F_gốc × (1 + 0,0005·d), d &gt; 0 ngày.
    /// Trả về CHÊNH LỆCH tiền lãi (tiền gốc không tính vào lãi).
    /// </summary>
    public decimal CalculateLateFee(DateTime payDate)
    {
        if (payDate <= _dueDate) return 0m;
        var days = (decimal)Math.Floor((payDate - _dueDate).TotalDays);
        if (days <= 0) return 0m;
        return _finalAmount * _lateFeeRatePerDay * days;
    }

    /// <summary>Chuyển trạng thái PAID.</summary>
    public void MarkAsPaid(DateTime payDate)
    {
        if (_status == TicketStatus.PAID) return;
        if (payDate < _issuedDate)
            throw new Core.Exceptions.ValidationException(
                $"Ngày nộp {payDate:dd/MM/yyyy HH:mm} trước ngày lập biên bản {_issuedDate:dd/MM/yyyy HH:mm}.");
        _paidDate = payDate;
        _status = TicketStatus.PAID;
    }

    /// <summary>
    /// Hoàn tác MarkAsPaid khi lưu thanh toán thất bại: trả lại trạng thái và ngày nộp cũ.
    /// </summary>
    public void RevertPayment(TicketStatus previousStatus, DateTime? previousPaidDate)
    {
        _status = previousStatus;
        _paidDate = previousPaidDate;
    }

    /// <summary>Nội dung biên lai.</summary>
    public string GetReceiptSummary()
    {
        var late = _paidDate is null ? 0m : CalculateLateFee(_paidDate.Value);
        var total = _finalAmount + late;
        return $"BIÊN LAI NỘP PHẠT\nBiên bản: {_ticketId}\nNgười nộp: {_citizenCccd}\n" +
               $"Mức phạt: {_finalAmount:N0} VNĐ\nLãi chậm nộp: {late:N0} VNĐ\n" +
               $"Tổng cộng: {total:N0} VNĐ\nNgày nộp: {_paidDate:yyyy-MM-dd}\n" +
               $"Trạng thái: {_status}";
    }

    /// <summary>Cập nhật trạng thái OVERDUE nếu quá hạn mà chưa nộp.</summary>
    public void RefreshStatus(DateTime now)
    {
        if (_status == TicketStatus.UNPAID && now > _dueDate)
        {
            _status = TicketStatus.OVERDUE;
        }
    }

    /// <summary>Hạn nộp được gia hạn nên biên bản quá hạn trở lại chưa nộp.</summary>
    public void ReopenAfterExtension()
    {
        if (_status == TicketStatus.OVERDUE) _status = TicketStatus.UNPAID;
    }

    /// <summary>Không có bản ghi gốc thì hiển thị (null).</summary>
    [JsonIgnore]
    public string RecordSummary => Record?.GetSummary() ?? "(không có bản ghi)";
}
