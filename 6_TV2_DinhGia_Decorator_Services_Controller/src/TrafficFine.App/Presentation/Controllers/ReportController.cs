using TrafficFine.Business.Pricing.Services;
using TrafficFine.Core.Domain;

namespace TrafficFine.Presentation.Controllers;

/// <summary>UC08 — Thống kê, đối chiếu NĐ168 với mức theo thu nhập, xếp hạng rủi ro.</summary>
public class ReportController
{
    private readonly TicketService _ticketService;
    private readonly RiskScoringService _riskService;
    private readonly Func<DateTime> _clock;

    public ReportController(TicketService ticketService, RiskScoringService riskService, Func<DateTime>? clock = null)
    {
        _ticketService = ticketService;
        _riskService = riskService;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    public ComparisonSummary CompareFixedVsIncomeFines() =>
        ControllerGuard.Run("Báo cáo", () => _ticketService.CompareFixedVsIncome());

    public List<Citizen> GetTopRiskCitizens(int top) =>
        ControllerGuard.Run("Báo cáo", () => _riskService.GetTopRiskCitizens(top, _clock()));
}
