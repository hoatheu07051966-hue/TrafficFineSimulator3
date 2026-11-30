using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Interfaces;
using TrafficFine.Business.Pricing.Interfaces;

namespace TrafficFine.Business.Pricing.Services;

/// <summary>
/// Tính điểm rủi ro tái phạm (Bảng 2.3-18, BR07).
/// </summary>
public class RiskScoringService
{
    private readonly ITicketRepository _ticketRepo;
    private readonly ICitizenRepository _citizenRepo;

    public RiskScoringService(ITicketRepository ticketRepo, ICitizenRepository citizenRepo)
    {
        _ticketRepo = ticketRepo;
        _citizenRepo = citizenRepo;
    }

    /// <summary>Đếm số lần vi phạm (biên bản) của CCCD trong 12 tháng tính tới now.</summary>
    public int CountViolations12M(string cccd, DateTime now)
    {
        var windowStart = now.AddMonths(-12);
        return _ticketRepo.FindByCccd(cccd)
            .Count(t => t.IssuedDate > windowStart && t.IssuedDate <= now);
    }

    /// <summary>Đếm số lần vi phạm nồng độ cồn của CCCD trong 12 tháng.</summary>
    public int CountAlcoholViolations12M(string cccd, DateTime now)
    {
        var windowStart = now.AddMonths(-12);
        return _ticketRepo.FindByCccd(cccd)
            .Count(t => t.Record is not null
                        && t.Record.ViolationType == ViolationType.ALCOHOL
                        && t.IssuedDate > windowStart && t.IssuedDate <= now);
    }

    /// <summary>
    /// BR07 — R = min(1, 0,4·N_vp/5 + 0,35·(12−P_GPLX)/12 + 0,25·I_cồn).
    /// Quy ước khi công dân CHƯA CÓ GPLX: không có điểm bị trừ nên thành phần GPLX = 0
    /// (coi P_GPLX = 12); rủi ro chỉ tính từ số vi phạm và vi phạm nồng độ cồn trong 12 tháng.
    /// </summary>
    public double ComputeRiskScore(string cccd, DateTime now)
    {
        var nViolations = CountViolations12M(cccd, now);
        var alcoholFlag = CountAlcoholViolations12M(cccd, now) > 0 ? 1.0 : 0.0;

        var citizen = _citizenRepo.FindByCccd(cccd);
        const int NoLicensePoints = 12; // quy ước "chưa có GPLX" ở trên
        int points = citizen?.License?.Points ?? NoLicensePoints;
        points = Math.Clamp(points, 0, 12);

        var score = 0.4 * nViolations / 5.0
                    + 0.35 * (12 - points) / 12.0
                    + 0.25 * alcoholFlag;
        return Math.Min(1.0, Math.Max(0.0, score));
    }

    /// <summary>Lấy <paramref name="top"/> công dân có điểm rủi ro cao nhất.</summary>
    public List<Citizen> GetTopRiskCitizens(int top, DateTime now)
    {
        if (top <= 0) return new List<Citizen>();
        return _citizenRepo.GetAll()
            .Select(c => (Citizen: c, Score: ComputeRiskScore(c.Cccd, now)))
            .OrderByDescending(x => x.Score)
            .Take(top)
            .Select(x => x.Citizen)
            .ToList();
    }

    /// <summary>Toàn bộ công dân kèm điểm rủi ro, sắp giảm dần (dùng cho báo cáo).</summary>
    public List<(Citizen Citizen, double Score)> GetAllWithRisk(DateTime now) =>
        _citizenRepo.GetAll()
            .Select(c => (c, ComputeRiskScore(c.Cccd, now)))
            .OrderByDescending(x => x.Item2)
            .ToList();
}
