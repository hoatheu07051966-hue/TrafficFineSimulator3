using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Business.Pricing.Services;

namespace TrafficFine.Presentation.Controllers;

/// <summary>
/// UC07 — Công dân tra cứu biên bản, điểm GPLX, bảng giải trình &amp; nộp phạt.
/// </summary>
public class CitizenPortalController
{
    private readonly TicketService _ticketService;

    public CitizenPortalController(TicketService ticketService)
    {
        _ticketService = ticketService;
    }

    public List<ViolationTicket> ViewMyTickets(string cccd) =>
        ControllerGuard.Run("Tra cứu", () => _ticketService.GetTicketsByCccd(cccd));

    public string? FindCitizenName(string cccd) => _ticketService.FindCitizen(cccd)?.FullName;

    public int GetLicensePoints(string cccd) => _ticketService.FindCitizen(cccd)?.License?.Points ?? 0;

    public List<string> ViewFineBreakdown(string ticketId) =>
        ControllerGuard.Run("Giải trình", () => _ticketService.GetBreakdown(ticketId));

    public string PayTicket(string ticketId, string cccd, DateTime now) =>
        ControllerGuard.Run("Nộp phạt", () => _ticketService.PayTicket(ticketId, cccd, now));
}
