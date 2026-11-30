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

    /// <summary>"8 điểm", "Chưa có GPLX" — cùng một cách hiển thị với báo cáo quản trị.</summary>
    public string GetLicenseText(string cccd) => LicenseText(_ticketService.FindCitizen(cccd));

    /// <summary>Mô tả GPLX dùng chung cho mọi màn hình.</summary>
    public static string LicenseText(Core.Domain.Citizen? citizen) => citizen?.License switch
    {
        null => "Chưa có GPLX",
        { Status: Core.Enums.LicenseStatus.SUSPENDED } l => $"{l.Points} điểm (GPLX bị treo)",
        var l => $"{l.Points} điểm"
    };

    public List<string> ViewFineBreakdown(string ticketId) =>
        ControllerGuard.Run("Giải trình", () => _ticketService.GetBreakdown(ticketId));

    public string PayTicket(string ticketId, string cccd, DateTime now) =>
        ControllerGuard.Run("Nộp phạt", () => _ticketService.PayTicket(ticketId, cccd, now));
}
