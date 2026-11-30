using TrafficFine.Business.Simulation.Services;
using TrafficFine.Core.Exceptions;
using TrafficFine.Presentation.Controllers;

namespace TrafficFine.Presentation.Views;

/// <summary>
/// Giao diện CSGT: lập biên bản tại chỗ (3 lỗi) và xem biên bản do ca trực lập.
/// Bắt TrafficSystemException và hiển thị thông báo.
/// </summary>
public class PoliceCheckpointView
{
    private readonly OnSiteInspectionController _controller;
    private readonly TextWriter _out;

    public PoliceCheckpointView(OnSiteInspectionController controller, TextWriter output)
    {
        _controller = controller;
        _out = output;
    }

    public bool RecordViolation(string officerId, string cccd, string plate,
        InspectionResult result, DateTime now)
    {
        try
        {
            var warning = _controller.GetLicenseWarning(cccd);
            if (warning is not null) _out.WriteLine(warning);

            var (records, tickets) = _controller.CreateOnSiteRecord(officerId, cccd, plate, result, now);
            if (records.Count == 0)
            {
                _out.WriteLine($"Không ghi nhận lỗi nào cho CCCD {cccd} / biển số {plate}.");
                return true;
            }

            foreach (var ticket in tickets)
            {
                _out.WriteLine($"Đã lập {ticket.GetType().Name} cho {ticket.Record.ViolationType} " +
                               $"— {ticket.FinalAmount:N0} VNĐ (hạn nộp {ticket.DueDate:yyyy-MM-dd}), " +
                               $"trừ {ticket.PointsDeducted} điểm GPLX.");
            }

            // Lỗi đã ghi nhận nhưng bước định giá/lưu thất bại (Notify chỉ ghi log): báo rõ cho CSGT.
            var ticketed = tickets.Select(t => t.Record.RecordId).ToHashSet();
            var missing = records.Where(r => !ticketed.Contains(r.RecordId)).ToList();
            foreach (var record in missing)
            {
                _out.WriteLine($"CHƯA lập được biên bản cho {record.ViolationType} — xem logs/system.log rồi lập lại.");
            }
            return missing.Count == 0;
        }
        catch (TrafficSystemException ex)
        {
            _out.WriteLine($"Lỗi: {ex.Message}");
            return false;
        }
    }

    /// <summary>Xem biên bản tại chỗ do chính ca trực lập (mục 2.4). Không sửa, không xóa.</summary>
    public void ShowShiftTickets(string officerId)
    {
        try
        {
            var tickets = _controller.GetShiftTickets(officerId);
            _out.WriteLine($"Biên bản tại chỗ do CSGT {officerId} lập: {tickets.Count}");
            foreach (var t in tickets)
            {
                _out.WriteLine($"  [{t.Status}] {t.IssuedDate:yyyy-MM-dd HH:mm} {t.CitizenCccd} " +
                               $"{t.Record?.ViolationType} — {t.FinalAmount:N0} VNĐ");
            }
        }
        catch (TrafficSystemException ex)
        {
            _out.WriteLine($"Lỗi: {ex.Message}");
        }
    }
}
