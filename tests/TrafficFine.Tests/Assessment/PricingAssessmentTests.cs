using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Business.Pricing.Services;
using TrafficFine.Business.Pricing.Strategies;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;
using TrafficFine.Presentation.Controllers;
using Xunit;

namespace TrafficFine.Tests.Assessment;

/// <summary>Kiểm thử hồi quy ERR-03, ERR-05, ERR-06, ERR-08, ERR-09 và nộp phạt trước ngày lập.</summary>
[Trait("Suite", "Assessment")]
public class PricingAssessmentTests
{
    private static readonly DateTime T = new(2026, 3, 2, 12, 0, 0, DateTimeKind.Utc);
    private const string Cccd = "001088045678";
    private const string Plate = "30K-567.89";

    private static (TestHarness H, Citizen C) Setup()
    {
        var h = new TestHarness();
        var c = h.AddCitizen(Cccd, 25_000_000, 1);
        h.AddVehicle(VehicleCategory.CAR, Plate, Cccd);
        return (h, c);
    }

    // ── ERR-03: BR01 qua đường gọi dịch vụ ─────────────────────────────────

    public static IEnumerable<object[]> WrongChannelRecords() => new[]
    {
        new object[] { new ColdViolationRecord(VehicleCategory.CAR, ViolationType.ALCOHOL, Plate, T, "R1", "CAM", severityLevel: 1) },
        new object[] { new OnSiteViolationRecord(VehicleCategory.CAR, ViolationType.SPEEDING, Plate, T, "R1", "CS01", Cccd, true, severityLevel: 2) },
    };

    [Theory]
    [MemberData(nameof(WrongChannelRecords))]
    public void PricingService_RejectsWrongChannelRecord_WithoutSideEffects(ViolationRecord record)
    {
        var (h, c) = Setup();
        var service = h.Pricing(new Decree168FixedStrategy());

        Assert.Throws<ChannelMismatchException>(() => service.OnViolationDetected(record));

        Assert.Empty(h.Tickets.GetAll());
        Assert.Equal(12, c.License!.Points);
        Assert.Empty(h.Notifications.SentNotices);
    }

    // ── ERR-05: bất biến GPLX ──────────────────────────────────────────────

    [Theory]
    [InlineData(nameof(DrivingLicense.Points))]
    [InlineData(nameof(DrivingLicense.Status))]
    [InlineData(nameof(DrivingLicense.LastDeductionDate))]
    [InlineData(nameof(DrivingLicense.SuspendedDate))]
    public void License_StateProperties_HaveNoPublicSetter(string property)
    {
        Assert.Null(typeof(DrivingLicense).GetProperty(property)!.GetSetMethod());
    }

    [Fact]
    public void License_RestoreInconsistentSnapshot_IsRejectedAndStateKept()
    {
        var license = new DrivingLicense("GPLX", "B");
        license.DeductPoints(12, T);
        var before = license.TakeSnapshot();

        Assert.Throws<ValidationException>(() => license.Restore(new LicenseSnapshot(12, LicenseStatus.SUSPENDED, T, T)));
        Assert.Throws<ValidationException>(() => license.Restore(new LicenseSnapshot(0, LicenseStatus.SUSPENDED, T, null)));
        Assert.Throws<ValidationException>(() => license.Restore(new LicenseSnapshot(5, LicenseStatus.ACTIVE, T, T)));
        Assert.Equal(before, license.TakeSnapshot());
    }

    [Fact]
    public void License_ZeroPointsWithoutSuspendedDate_IsRejected()
    {
        Assert.Throws<ValidationException>(() => new DrivingLicense("GPLX", "A1", 0));
        var ok = new DrivingLicense("GPLX", "A1", 0, suspendedDate: T);
        Assert.Equal((0, LicenseStatus.SUSPENDED, (DateTime?)T), (ok.Points, ok.Status, ok.SuspendedDate));
    }

    [Fact]
    public void License_Rehydrate_ChecksStatusAgainstPoints()
    {
        Assert.Throws<ValidationException>(() =>
            DrivingLicense.Rehydrate("G", "A1", 12, LicenseStatus.SUSPENDED, null, null));
        Assert.Throws<ValidationException>(() =>
            DrivingLicense.Rehydrate("G", "A1", 0, LicenseStatus.ACTIVE, T, T));

        var legacy = DrivingLicense.Rehydrate("G", "A1", 0, status: null, lastDeductionDate: T, suspendedDate: null);
        Assert.Equal((LicenseStatus.SUSPENDED, (DateTime?)T), (legacy.Status, legacy.SuspendedDate));
    }

    // ── ERR-06: MonthsBetween ở cuối tháng và theo giờ ──────────────────────

    [Theory]
    [InlineData("2026-08-31 12:00:00", "2027-02-28 12:00:00", 6)]
    [InlineData("2026-03-31 12:00:00", "2026-09-30 12:00:00", 6)]
    [InlineData("2024-02-29 12:00:00", "2025-02-28 12:00:00", 12)]
    [InlineData("2026-03-02 23:59:59", "2026-09-02 00:00:00", 5)]
    public void MonthsBetween_EndOfMonthAndTimeOfDay(string from, string to, int expected)
    {
        Assert.Equal(expected, DrivingLicense.MonthsBetween(DateTime.Parse(from), DateTime.Parse(to)));
    }

    [Theory]
    [InlineData("2026-08-31 12:00:00", "2027-02-28 12:00:00", true)]
    [InlineData("2026-03-31 12:00:00", "2026-09-30 12:00:00", true)]
    [InlineData("2026-03-02 23:59:59", "2026-09-02 00:00:00", false)]
    public void SuspendedLicense_RestoredExactlyAfterSixMonths(string suspended, string check, bool restored)
    {
        var license = new DrivingLicense("G", "A1");
        license.DeductPoints(12, DateTime.Parse(suspended));
        Assert.Equal(restored, license.TryRestorePoints(DateTime.Parse(check), passedTest: true));
    }

    [Fact]
    public void ActiveLicense_RestoredExactlyAfterTwelveMonths_FromLeapDay()
    {
        var license = new DrivingLicense("G", "A1");
        license.DeductPoints(4, DateTime.Parse("2024-02-29 12:00:00"));
        Assert.True(license.TryRestorePoints(DateTime.Parse("2025-02-28 12:00:00"), passedTest: false));
        Assert.Equal(12, license.Points);
    }

    // ── Nộp phạt trước ngày lập ─────────────────────────────────────────────

    [Fact]
    public void PayTicket_BeforeIssuedDate_IsRejected()
    {
        var (h, _) = Setup();
        h.Pricing(new IncomeProportionalStrategy()).OnViolationDetected(
            new ColdViolationRecord(VehicleCategory.CAR, ViolationType.RED_LIGHT, Plate, T, "R1", "CAM"));
        var ticket = h.Tickets.GetAll().Single();

        var service = new TicketService(h.Tickets, h.Citizens);
        Assert.Throws<ValidationException>(() => service.PayTicket(ticket.TicketId, Cccd, T.AddDays(-1)));
        Assert.Equal(TicketStatus.UNPAID, ticket.Status);
        Assert.Null(ticket.PaidDate);
    }

    // ── ERR-08: UC08 và công dân chưa có GPLX ───────────────────────────────

    [Fact]
    public void Uc08_IncomeColumn_SumsOnlyIncomeStrategyTickets()
    {
        var (h, _) = Setup();
        var cold = new Func<int, ColdViolationRecord>(day =>
            new ColdViolationRecord(VehicleCategory.CAR, ViolationType.RED_LIGHT, Plate, T.AddDays(day), "R1", "CAM"));
        for (int i = 0; i < 3; i++) h.Pricing(new IncomeProportionalStrategy()).OnViolationDetected(cold(i));
        var incomeTickets = h.Tickets.GetAll().ToList();
        for (int i = 0; i < 3; i++) h.Pricing(new Decree168FixedStrategy()).OnViolationDetected(cold(10 + i));

        var report = new TicketService(h.Tickets, h.Citizens).CompareFixedVsIncome();

        Assert.Equal(3, report.Count);
        Assert.Equal(3, report.ExcludedCount);
        Assert.Equal(incomeTickets.Sum(t => t.FinalAmount), report.TotalIncomeBased);
        Assert.Equal(incomeTickets.Sum(t => t.DecreeReferenceAmount), report.TotalDecreeMidFine);
    }

    [Fact]
    public void CitizenWithoutLicense_ShownConsistently_AndRiskHasNoLicenseComponent()
    {
        var h = new TestHarness();
        var noLicense = new Citizen("001099000001", "Không GPLX", 10_000_000);
        h.Citizens.Add(noLicense);

        Assert.Equal("Chưa có GPLX", CitizenPortalController.LicenseText(noLicense));
        Assert.Equal("Chưa có GPLX", new CitizenPortalController(new TicketService(h.Tickets, h.Citizens))
            .GetLicenseText(noLicense.Cccd));
        Assert.Equal(0.0, h.Risk.ComputeRiskScore(noLicense.Cccd, T));
    }

    // ── ERR-09: khung phạt và nguồn cấu hình ────────────────────────────────

    [Fact]
    public void FineRule_BoundsCannotBeInverted()
    {
        var rule = new FineRule(VehicleCategory.CAR, ViolationType.RED_LIGHT, 1, 18_000_000, 20_000_000, 9, 4);
        Assert.Throws<ValidationException>(() => rule.UpdateBounds(21_000_000, 20_000_000));
        Assert.Equal((18_000_000m, 20_000_000m), (rule.DecreeMinFine, rule.DecreeMaxFine));
        Assert.Throws<ValidationException>(() =>
            new FineRule(VehicleCategory.CAR, ViolationType.RED_LIGHT, 1, 5, 1, 9, 4));
    }

    [Fact]
    public void IncomeStrategy_UsesItsOwnSettings_ForFineAndBounds()
    {
        var custom = new PricingSettings { IncomeFloor = 9_000_000, MinLivingCost = 0, DependentDeduction = 0 };
        var (h, c) = Setup();
        var rule = h.Rule(ViolationType.RED_LIGHT, VehicleCategory.CAR);
        var ctx = new FineContext(new ColdViolationRecord(VehicleCategory.CAR, ViolationType.RED_LIGHT, Plate, T, "R1", "CAM"),
            c, rule, new PricingSettings(), false, false, false, false);

        var amount = new IncomeProportionalStrategy(custom).CalculateBaseFine(ctx);

        // D = 9, k_xe = 1,5, I_ngày = 25.000.000 / 30 theo cấu hình riêng (không giảm trừ).
        Assert.Equal(9m * 1.5m * (25_000_000m / 30m), amount);
    }

    [Theory]
    [InlineData(nameof(PricingSettings.FloorRatio))]
    [InlineData(nameof(PricingSettings.IncomeFloor))]
    [InlineData(nameof(PricingSettings.NightFlashingStartHour))]
    public void PricingSettings_OutOfRange_IsRejected(string field)
    {
        var s = new PricingSettings();
        switch (field)
        {
            case nameof(PricingSettings.FloorRatio): s.FloorRatio = 4; s.CeilingRatio = 3; break;
            case nameof(PricingSettings.IncomeFloor): s.IncomeFloor = -1; break;
            default: s.NightFlashingStartHour = 24; break;
        }
        Assert.Throws<ValidationException>(() => s.Validate());
        new PricingSettings().Validate(); // mặc định hợp lệ
    }
}
