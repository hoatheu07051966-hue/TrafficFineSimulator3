using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Exceptions;
using TrafficFine.Core.Interfaces;
using TrafficFine.Business.Pricing.Interfaces;

namespace TrafficFine.Business.Pricing.Services;

/// <summary>Một dòng so sánh NĐ168 (cố định) với mức theo thu nhập.</summary>
public readonly record struct ComparisonRow(
    string TicketId,
    string Cccd,
    string ViolationType,
    decimal DecreeMidFine,
    decimal IncomeBasedFine);

/// <summary>
/// Tổng hợp so sánh phục vụ UC08. Chỉ gồm biên bản tính theo chiến lược "Theo thu nhập";
/// biên bản tính bằng chiến lược khác được đếm riêng ở ExcludedCount, không cộng vào tổng.
/// </summary>
public class ComparisonSummary
{
    public List<ComparisonRow> Rows { get; } = new();

    /// <summary>Số biên bản bị loại vì không tính theo thu nhập (NĐ168, lai, mô hình Anh).</summary>
    public int ExcludedCount { get; set; }

    public int Count => Rows.Count;

    public decimal TotalDecreeMidFine => Rows.Sum(r => r.DecreeMidFine);

    public decimal TotalIncomeBased => Rows.Sum(r => r.IncomeBasedFine);

    /// <summary>Chênh lệch tổng (theo thu nhập − NĐ168).</summary>
    public decimal TotalDifference => TotalIncomeBased - TotalDecreeMidFine;

    /// <summary>Số biên bản theo thu nhập thấp hơn mức giữa khung NĐ168.</summary>
    public int LowerThanDecreeCount => Rows.Count(r => r.IncomeBasedFine < r.DecreeMidFine);

    /// <summary>Số biên bản theo thu nhập cao hơn mức giữa khung NĐ168.</summary>
    public int HigherThanDecreeCount => Rows.Count(r => r.IncomeBasedFine > r.DecreeMidFine);
}

/// <summary>
/// Tra cứu, giải trình, thanh toán biên bản (Bảng 2.3-17).
/// </summary>
public class TicketService
{
    private readonly ITicketRepository _ticketRepo;
    private readonly ICitizenRepository _citizenRepo;

    public TicketService(ITicketRepository ticketRepo, ICitizenRepository citizenRepo)
    {
        _ticketRepo = ticketRepo;
        _citizenRepo = citizenRepo;
    }

    /// <summary>Các biên bản của một CCCD (UC07).</summary>
    public List<ViolationTicket> GetTicketsByCccd(string cccd)
    {
        if (!Citizen.IsValidCccd(cccd))
            throw new ValidationException("CCCD sai định dạng (cần 12 chữ số).");
        return _ticketRepo.FindByCccd(cccd).OrderBy(t => t.IssuedDate).ToList();
    }

    /// <summary>Tra công dân (tên, điểm GPLX) cho tầng giao diện.</summary>
    public Citizen? FindCitizen(string cccd) => _citizenRepo.FindByCccd(cccd);

    /// <summary>Biên bản tại chỗ do một CSGT lập (mục 2.4).</summary>
    public List<ViolationTicket> GetOnSiteTicketsByOfficer(string officerId) =>
        _ticketRepo.GetAll()
            .Where(t => t is OnSiteTicket o && o.OfficerId == officerId)
            .OrderBy(t => t.IssuedDate)
            .ToList();

    /// <summary>Tìm biên bản vừa lập theo mã bản ghi (UC04).</summary>
    public ViolationTicket? FindByRecordId(string recordId) => _ticketRepo.FindByRecordId(recordId);

    /// <summary>Bảng giải trình từng bước tính của một biên bản (UC07).</summary>
    public List<string> GetBreakdown(string ticketId)
    {
        var ticket = _ticketRepo.FindById(ticketId)
            ?? throw new EntityNotFoundException($"Không tìm thấy biên bản {ticketId}.");
        if (ticket.Breakdown.Count > 0) return ticket.Breakdown.ToList();

        // Biên bản cũ chưa lưu giải trình: dựng bảng giải trình tối thiểu từ dữ liệu sẵn có.
        return new List<string>
        {
            $"Mức giữa khung NĐ168: {ticket.DecreeReferenceAmount:N0} VNĐ",
            $"Chiến lược áp dụng: {ticket.StrategyName}",
            $"Mức phải nộp: {ticket.FinalAmount:N0} VNĐ",
            $"Số điểm GPLX bị trừ: {ticket.PointsDeducted}"
        };
    }

    /// <summary>
    /// Nộp phạt (UC07): tính lãi chậm nộp nếu quá hạn, chuyển PAID, trả về biên lai.
    /// Chỉ cho phép nộp biên bản thuộc đúng CCCD và chưa nộp.
    /// </summary>
    public string PayTicket(string ticketId, string cccd, DateTime now)
    {
        if (!Citizen.IsValidCccd(cccd))
            throw new ValidationException("CCCD sai định dạng (cần 12 chữ số).");

        var ticket = _ticketRepo.FindById(ticketId)
            ?? throw new EntityNotFoundException($"Không tìm thấy biên bản {ticketId}.");
        if (ticket.CitizenCccd != cccd)
            throw new ValidationException("Biên bản không thuộc CCCD đang tra cứu.");
        if (ticket.Status == Core.Enums.TicketStatus.PAID)
            throw new ValidationException("Biên bản đã nộp.");

        // Chỉ trả biên lai khi đã lưu được; lưu lỗi thì hoàn tác trạng thái rồi báo lỗi.
        var previousStatus = ticket.Status;
        var previousPaidDate = ticket.PaidDate;
        ticket.MarkAsPaid(now);
        try
        {
            _ticketRepo.Update(ticket);
        }
        catch (TrafficSystemException ex)
        {
            ticket.RevertPayment(previousStatus, previousPaidDate);
            throw new TrafficSystemException(
                $"Chưa ghi nhận được thanh toán, vui lòng thử lại. ({ex.Message})", ex);
        }
        return ticket.GetReceiptSummary();
    }

    /// <summary>
    /// UC08 — đối chiếu mức cố định NĐ168 (mốc giữa khung) với mức thực theo thu nhập.
    /// Chỉ lấy biên bản tính bằng chiến lược "Theo thu nhập"; biên bản của chiến lược khác
    /// không có "mức theo thu nhập" nên không được cộng vào cột này.
    /// </summary>
    public ComparisonSummary CompareFixedVsIncome()
    {
        var summary = new ComparisonSummary();
        foreach (var ticket in _ticketRepo.GetAll())
        {
            if (ticket.StrategyName != Strategies.IncomeProportionalStrategy.DisplayName)
            {
                summary.ExcludedCount++;
                continue;
            }
            summary.Rows.Add(new ComparisonRow(
                ticket.TicketId,
                ticket.CitizenCccd,
                ticket.Record?.ViolationType.ToString() ?? "?",
                ticket.DecreeReferenceAmount,
                ticket.FinalAmount));
        }
        return summary;
    }
}
