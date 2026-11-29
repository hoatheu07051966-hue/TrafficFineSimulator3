using TrafficFine.Presentation.Controllers;

namespace TrafficFine.Presentation.Views;

/// <summary>
/// Giao diện Quản trị viên: hạ tầng, mô phỏng, đổi chính sách định giá, gửi lại
/// thông báo quá hạn, xem báo cáo so sánh &amp; xếp hạng rủi ro.
/// </summary>
public class AdminMenuView
{
    private readonly InfrastructureController _infrastructure;
    private readonly SimulationController _simulation;
    private readonly FinePricingController _pricing;
    private readonly NotificationController _notification;
    private readonly ReportController _report;
    private readonly TextWriter _out;

    public AdminMenuView(InfrastructureController infrastructure, SimulationController simulation,
        FinePricingController pricing, NotificationController notification, ReportController report,
        TextWriter output)
    {
        _infrastructure = infrastructure;
        _simulation = simulation;
        _pricing = pricing;
        _notification = notification;
        _report = report;
        _out = output;
    }

    public void ShowPricingPolicies()
    {
        _out.WriteLine($"Chiến lược định giá đang áp dụng: {_pricing.ActiveStrategyName}");
        _out.WriteLine("Có thể đổi: decree168 | income | hybrid | uk");
    }
}
