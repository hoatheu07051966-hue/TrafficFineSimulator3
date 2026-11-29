using TrafficFine.Core.Enums;

namespace TrafficFine.Business.Pricing.Domain;

/// <summary>
/// Thông báo phạt nguội gửi tới chủ xe (Bảng 2.2-19).
/// </summary>
public class ViolationNotice
{
    private string _noticeId = Guid.NewGuid().ToString("N");
    private string _ticketId = string.Empty;
    private string _recipientCccd = string.Empty;
    private NoticeChannel _channel;
    private DateTime _sentDate;
    private DateTime _responseDeadline;
    private DeliveryStatus _deliveryStatus = DeliveryStatus.PENDING;

    public ViolationNotice() { }

    public ViolationNotice(string ticketId, string recipientCccd, NoticeChannel channel,
        DateTime sentDate, DateTime responseDeadline)
    {
        TicketId = ticketId;
        RecipientCccd = recipientCccd;
        Channel = channel;
        SentDate = sentDate;
        ResponseDeadline = responseDeadline;
    }

    public string NoticeId
    {
        get => _noticeId;
        set => _noticeId = string.IsNullOrWhiteSpace(value) ? Guid.NewGuid().ToString("N") : value;
    }

    /// <summary>Biên bản phạt nguội liên quan.</summary>
    public string TicketId
    {
        get => _ticketId;
        set => _ticketId = value?.Trim() ?? string.Empty;
    }

    /// <summary>CCCD chủ xe nhận thông báo.</summary>
    public string RecipientCccd
    {
        get => _recipientCccd;
        set => _recipientCccd = value?.Trim() ?? string.Empty;
    }

    /// <summary>SMS / EMAIL / POST.</summary>
    public NoticeChannel Channel
    {
        get => _channel;
        set => _channel = value;
    }

    public DateTime SentDate
    {
        get => _sentDate;
        set => _sentDate = value;
    }

    /// <summary>Hạn đến làm việc/nộp phạt.</summary>
    public DateTime ResponseDeadline
    {
        get => _responseDeadline;
        set => _responseDeadline = value;
    }

    /// <summary>PENDING / DELIVERED / FAILED.</summary>
    public DeliveryStatus DeliveryStatus
    {
        get => _deliveryStatus;
        set => _deliveryStatus = value;
    }

    /// <summary>Đánh dấu đã gửi thành công.</summary>
    public void MarkDelivered() => _deliveryStatus = DeliveryStatus.DELIVERED;

    /// <summary>Đã quá hạn phản hồi chưa.</summary>
    public bool IsOverdue(DateTime now) => now > _responseDeadline;
}
