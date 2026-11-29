using TrafficFine.Business.Pricing.Services;

namespace TrafficFine.Presentation.Controllers;

/// <summary>UC06 — Gửi lại thông báo phạt nguội quá hạn (Admin).</summary>
public class NotificationController
{
    private readonly NotificationService _notificationService;

    public NotificationController(NotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    public int ResendOverdueNotices(DateTime now) =>
        ControllerGuard.Run("Gửi lại thông báo", () => _notificationService.ResendOverdue(now));

    public int SentNoticeCount => _notificationService.SentNotices.Count;
}
