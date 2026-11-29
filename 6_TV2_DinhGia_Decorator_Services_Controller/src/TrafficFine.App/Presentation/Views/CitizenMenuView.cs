using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Core.Exceptions;
using TrafficFine.Presentation.Controllers;

namespace TrafficFine.Presentation.Views;

/// <summary>
/// Giao diện Công dân: nhập CCCD, xem biên bản, bảng giải trình từng bước và nộp phạt.
/// Chỉ hiển thị biên bản của đúng CCCD đã nhập.
/// </summary>
public class CitizenMenuView
{
    private readonly CitizenPortalController _controller;
    private readonly TextWriter _out;

    public CitizenMenuView(CitizenPortalController controller, TextWriter output)
    {
        _controller = controller;
        _out = output;
    }

    public void ShowTickets(string cccd, DateTime now)
    {
        try
        {
            var tickets = _controller.ViewMyTickets(cccd);
            _out.WriteLine($"Công dân {cccd} — điểm GPLX còn lại: {_controller.GetLicensePoints(cccd)}");
            if (tickets.Count == 0)
            {
                _out.WriteLine("Không có biên bản nào.");
                return;
            }
            foreach (var ticket in tickets)
            {
                ticket.RefreshStatus(now);
                _out.WriteLine($"  [{ticket.Status}] {ticket.TicketId[..Math.Min(8, ticket.TicketId.Length)]}… " +
                               $"{ticket.Record?.ViolationType} — {ticket.FinalAmount:N0} VNĐ");
            }
        }
        catch (TrafficSystemException ex)
        {
            _out.WriteLine($"Lỗi: {ex.Message}");
        }
    }

    public void ShowBreakdown(string ticketId)
    {
        try
        {
            _out.WriteLine("Bảng giải trình:");
            foreach (var line in _controller.ViewFineBreakdown(ticketId))
            {
                _out.WriteLine($"  • {line}");
            }
        }
        catch (TrafficSystemException ex)
        {
            _out.WriteLine($"Lỗi: {ex.Message}");
        }
    }

    public void Pay(string ticketId, string cccd, DateTime now)
    {
        try
        {
            _out.WriteLine(_controller.PayTicket(ticketId, cccd, now));
        }
        catch (TrafficSystemException ex)
        {
            _out.WriteLine($"Lỗi: {ex.Message}");
        }
    }
}
