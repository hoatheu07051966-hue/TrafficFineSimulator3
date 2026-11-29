using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Business.Pricing.Services;
using TrafficFine.Business.Simulation.Services;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Presentation.Controllers;

/// <summary>
/// UC04 — Kiểm tra tại chốt &amp; ghi nhận vi phạm tại chỗ (CSGT).
/// Bắt ngoại lệ và chuyển thành thông báo cho View.
/// </summary>
public class OnSiteInspectionController
{
    private readonly OnSiteInspectionService _service;
    private readonly TicketService _ticketService;

    public OnSiteInspectionController(OnSiteInspectionService service, TicketService ticketService)
    {
        _service = service;
        _ticketService = ticketService;
    }

    /// <summary>
    /// Tạo bản ghi tại chỗ rồi lấy biên bản vừa lập để hiển thị/in cho CSGT.
    /// Trả về null nếu không có lỗi được ghi nhận. Ném ngoại lệ đã ánh xạ thành thông báo tiếng Việt.
    /// </summary>
    public (List<OnSiteViolationRecord> Records, List<ViolationTicket> Tickets) CreateOnSiteRecord(
        string officerId, string cccd, string plate, InspectionResult result, DateTime now) =>
        ControllerGuard.Run("Lập biên bản tại chỗ", () =>
        {
            var records = _service.Inspect(officerId, cccd, plate, result, now);
            var tickets = new List<ViolationTicket>();
            foreach (var record in records)
            {
                var ticket = _ticketService.FindByRecordId(record.RecordId);
                if (ticket is not null) tickets.Add(ticket);
            }
            return (records, tickets);
        });

    public string? FindCitizenName(string cccd) => _ticketService.FindCitizen(cccd)?.FullName;

    /// <summary>Gọi trước khi lập biên bản (việc trừ điểm có thể đổi trạng thái GPLX).</summary>
    public string? GetLicenseWarning(string cccd) => _service.GetLicenseWarning(cccd);

    /// <summary>Biên bản tại chỗ do chính CSGT này lập (mục 2.4).</summary>
    public List<ViolationTicket> GetShiftTickets(string officerId) =>
        ControllerGuard.Run("Biên bản ca trực", () => _ticketService.GetOnSiteTicketsByOfficer(officerId));
}
