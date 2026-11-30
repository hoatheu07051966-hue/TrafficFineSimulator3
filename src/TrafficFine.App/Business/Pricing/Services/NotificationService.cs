using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;
using TrafficFine.Business.Pricing.Interfaces;

namespace TrafficFine.Business.Pricing.Services;

/// <summary>
/// Phát hành thông báo phạt nguội (Bảng 2.3-19, BR09). Chỉ áp dụng ColdFineTicket.
/// </summary>
public class NotificationService
{
    private readonly List<ViolationNotice> _sentNotices;
    private readonly ITicketRepository _ticketRepo;

    public NotificationService(ITicketRepository ticketRepo)
    {
        _ticketRepo = ticketRepo;
        // Nạp lại các thông báo đã gửi từ biên bản đã lưu để còn sau khi khởi động lại.
        _sentNotices = ticketRepo.GetAll().OfType<ColdFineTicket>()
            .Where(t => t.Notice is not null)
            .Select(t => t.Notice!)
            .ToList();
    }

    public IReadOnlyList<ViolationNotice> SentNotices => _sentNotices;

    /// <summary>
    /// BR09 — Tạo ViolationNotice gửi SMS/Email tới chủ xe, ấn định hạn đến làm việc/nộp phạt
    /// sau 15 ngày. Trả về thông báo đã đánh dấu DELIVERED; nơi gọi gắn vào biên bản (Hình 3.13).
    /// </summary>
    public ViolationNotice SendColdFineNotice(ColdFineTicket ticket, Citizen citizen, DateTime now)
    {
        if (ticket is null) throw new ValidationException("Cần biên bản phạt nguội.");
        if (citizen is null) throw new EntityNotFoundException("Không tìm thấy chủ xe để gửi thông báo.");

        var deadline = now.AddDays(15);
        var channel = string.IsNullOrWhiteSpace(citizen.Email) ? NoticeChannel.SMS : NoticeChannel.EMAIL;

        var notice = new ViolationNotice(ticket.TicketId, citizen.Cccd, channel, now, deadline);
        notice.MarkDelivered();
        return notice;
    }

    /// <summary>
    /// Ghi nhận thông báo vào danh sách đã gửi — gọi SAU khi biên bản kèm thông báo đã được lưu,
    /// nên lần lập biên bản thất bại không để lại thông báo. Không thêm trùng cùng một thông báo.
    /// </summary>
    public void RegisterSent(ViolationNotice notice)
    {
        if (notice is null) throw new ValidationException("Thông báo không được null.");
        if (!_sentNotices.Exists(n => n.NoticeId == notice.NoticeId)) _sentNotices.Add(notice);
    }

    /// <summary>
    /// Gửi lại các thông báo phạt nguội quá hạn (UC06). Trả về số thông báo đã gửi lại.
    /// Bỏ qua biên bản đã nộp (PAID). Hạn mới của thông báo cũng là hạn nộp của biên bản
    /// (ColdFineTicket.AttachNotice) và được lưu lại qua repository.
    /// </summary>
    public int ResendOverdue(DateTime now)
    {
        int resent = 0;
        foreach (var notice in _sentNotices)
        {
            if (!notice.IsOverdue(now)) continue;
            if (_ticketRepo.FindById(notice.TicketId) is not ColdFineTicket ticket) continue;
            if (ticket.Status == TicketStatus.PAID) continue;

            // Ghi nhớ trạng thái cũ để hoàn tác nếu lưu thất bại.
            var (oldStatus, oldSent, oldDeadline) = (notice.DeliveryStatus, notice.SentDate, notice.ResponseDeadline);
            var (oldDue, oldTicketStatus, oldPaid) = (ticket.DueDate, ticket.Status, ticket.PaidDate);

            notice.DeliveryStatus = DeliveryStatus.PENDING;
            notice.SentDate = now;
            notice.ResponseDeadline = now.AddDays(15);
            notice.MarkDelivered();
            ticket.AttachNotice(notice);
            // Hạn nộp đã được gia hạn nên trạng thái OVERDUE không còn đúng.
            ticket.ReopenAfterExtension();
            try
            {
                _ticketRepo.Update(ticket);
            }
            catch (TrafficSystemException)
            {
                notice.DeliveryStatus = oldStatus;
                notice.SentDate = oldSent;
                notice.ResponseDeadline = oldDeadline;
                ticket.DueDate = oldDue;
                ticket.RevertPayment(oldTicketStatus, oldPaid);
                throw;
            }
            ++resent;
        }
        return resent;
    }
}
