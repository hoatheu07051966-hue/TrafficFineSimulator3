using System.Text.RegularExpressions;
using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Business.Pricing.Services;
using TrafficFine.Business.Pricing.Strategies;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;
using TrafficFine.DataAccess;
using Xunit;

namespace TrafficFine.Tests.Assessment;

/// <summary>Kiểm thử hồi quy ERR-04, ERR-05 (JSON) và ERR-07 trên tệp JSON thật trong thư mục tạm.</summary>
[Trait("Suite", "Assessment")]
public sealed class PersistenceAssessmentTests : IDisposable
{
    private static readonly DateTime T = new(2026, 3, 2, 12, 0, 0, DateTimeKind.Utc);
    private const string Cccd = "001089012345";
    private const string Plate = "29B1-123.45";

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "tfs-assess-" + Guid.NewGuid().ToString("N"));

    public PersistenceAssessmentTests()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "citizens.json"), $$"""
            [ { "cccd": "{{Cccd}}", "fullName": "Hùng", "monthlyNetIncome": 8000000, "dependentsCount": 1,
                "phone": "0912345678", "license": { "licenseNo": "GPLX-1", "licenseClass": "A1", "points": 12 } } ]
            """);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private string PathOf(string file) => Path.Combine(_dir, file);

    /// <summary>Chặn ghi một tệp bằng cách thay nó bằng thư mục cùng tên (chạy được cả Windows lẫn Linux).</summary>
    private void Block(string file)
    {
        var p = PathOf(file);
        if (File.Exists(p)) File.Move(p, p + ".bak");
        Directory.CreateDirectory(p);
    }

    private void Unblock(string file)
    {
        var p = PathOf(file);
        Directory.Delete(p);
        if (File.Exists(p + ".bak")) File.Move(p + ".bak", p);
    }

    private sealed record Rig(JsonCitizenRepository Citizens, JsonTicketRepository Tickets,
        NotificationService Notices, FinePricingService Pricing);

    private Rig Build()
    {
        var harness = new TestHarness();
        harness.AddVehicle(VehicleCategory.MOTORBIKE, Plate, Cccd);
        var citizens = new JsonCitizenRepository(_dir);
        var tickets = new JsonTicketRepository(_dir);
        var notices = new NotificationService(tickets);
        var pricing = new FinePricingService(new Decree168FixedStrategy(), harness.Vehicles, citizens,
            new InMemoryRuleRepo(harness.Rules), tickets, new RiskScoringService(tickets, citizens),
            notices, harness.Settings);
        return new Rig(citizens, tickets, notices, pricing);
    }

    private static ColdViolationRecord RedLight() =>
        new(VehicleCategory.MOTORBIKE, ViolationType.RED_LIGHT, Plate, T, "R1", "CAM");

    private int PointsOnDisk() => new JsonCitizenRepository(_dir).FindByCccd(Cccd)!.License!.Points;

    // ── ERR-04 ──────────────────────────────────────────────────────────────

    [Fact]
    public void FailedIssueAndRetry_LeavesOneTicketOneDeductionAndOneNotice()
    {
        var rig = Build();
        var record = RedLight();

        Block("tickets.json");
        Assert.ThrowsAny<TrafficSystemException>(() => rig.Pricing.OnViolationDetected(record));
        Assert.Equal(12, rig.Citizens.FindByCccd(Cccd)!.License!.Points);
        Assert.Empty(rig.Tickets.GetAll());
        Assert.Empty(rig.Notices.SentNotices);
        Unblock("tickets.json");
        Assert.Equal(12, PointsOnDisk());

        rig.Pricing.OnViolationDetected(record);

        var ticket = Assert.Single(rig.Tickets.GetAll());
        Assert.Equal(8, PointsOnDisk());
        var notice = Assert.Single(rig.Notices.SentNotices);
        Assert.Equal(ticket.TicketId, notice.TicketId);
        Assert.Equal(DeliveryStatus.DELIVERED, notice.DeliveryStatus);

        // Mở lại ứng dụng: thông báo được nạp lại từ tickets.json.
        var reopened = new NotificationService(new JsonTicketRepository(_dir));
        Assert.Equal(ticket.TicketId, Assert.Single(reopened.SentNotices).TicketId);
    }

    [Fact]
    public void CitizenSaveFails_FirstCatchRestoresEverything()
    {
        var rig = Build();
        var before = rig.Citizens.FindByCccd(Cccd)!.License!.TakeSnapshot();

        Block("citizens.json");
        Assert.ThrowsAny<TrafficSystemException>(() => rig.Pricing.OnViolationDetected(RedLight()));
        Unblock("citizens.json");

        Assert.Equal(before, rig.Citizens.FindByCccd(Cccd)!.License!.TakeSnapshot());
        Assert.Empty(rig.Tickets.GetAll());
        Assert.Empty(rig.Notices.SentNotices);
        Assert.Equal(12, PointsOnDisk());
    }

    // ── ERR-05: Status trong citizens.json ──────────────────────────────────

    [Fact]
    public void LicenseState_RoundTripsThroughJson_IncludingStatus()
    {
        var repo = new JsonCitizenRepository(_dir);
        var citizen = repo.FindByCccd(Cccd)!;
        citizen.License!.DeductPoints(12, T);
        repo.Update(citizen);

        Assert.Contains("\"Status\": \"SUSPENDED\"", File.ReadAllText(PathOf("citizens.json")));
        var reloaded = new JsonCitizenRepository(_dir).FindByCccd(Cccd)!.License!;
        Assert.Equal(new LicenseSnapshot(0, LicenseStatus.SUSPENDED, T, T), reloaded.TakeSnapshot());
    }

    [Fact]
    public void LegacyJson_WithoutStatus_InfersSuspendedFromZeroPoints()
    {
        File.WriteAllText(PathOf("citizens.json"), $$"""
            [ { "cccd": "{{Cccd}}", "fullName": "Hùng", "monthlyNetIncome": 8000000,
                "license": { "licenseNo": "G", "licenseClass": "A1", "points": 0, "lastDeductionDate": "2026-03-02T12:00:00Z" } } ]
            """);
        var license = new JsonCitizenRepository(_dir).FindByCccd(Cccd)!.License!;
        Assert.Equal(LicenseStatus.SUSPENDED, license.Status);
        Assert.Equal(T, license.SuspendedDate!.Value.ToUniversalTime());
    }

    [Fact]
    public void Json_WithContradictoryStatus_IsRejected()
    {
        File.WriteAllText(PathOf("citizens.json"), $$"""
            [ { "cccd": "{{Cccd}}", "fullName": "Hùng", "monthlyNetIncome": 8000000,
                "license": { "licenseNo": "G", "licenseClass": "A1", "points": 12, "status": "SUSPENDED" } } ]
            """);
        Assert.Throws<ConfigLoadException>(() => new JsonCitizenRepository(_dir));
    }

    // ── ERR-07 ──────────────────────────────────────────────────────────────

    [Fact]
    public void DueDate_IsKept_WhenItPrecedesIssuedDateInJson()
    {
        var rig = Build();
        rig.Pricing.OnViolationDetected(RedLight());
        var ticket = (ColdFineTicket)rig.Tickets.GetAll().Single();
        var extended = new DateTime(2026, 4, 2, 12, 0, 0, DateTimeKind.Utc);
        ticket.DueDate = extended;
        rig.Tickets.Update(ticket);

        // Đưa trường DueDate lên trước IssuedDate trong tệp.
        var json = File.ReadAllText(PathOf("tickets.json"));
        var dueLine = Regex.Match(json, "\\s*\"DueDate\": \"[^\"]+\",").Value;
        json = json.Replace(dueLine, "").Replace("\"$type\": \"cold\",", "\"$type\": \"cold\"," + dueLine);
        Assert.True(json.IndexOf("\"DueDate\"") < json.IndexOf("\"IssuedDate\""));
        File.WriteAllText(PathOf("tickets.json"), json);

        var reloaded = new JsonTicketRepository(_dir).GetAll().Single();
        Assert.Equal(extended, reloaded.DueDate.ToUniversalTime());
    }

    [Fact]
    public void TicketUpdate_WriteFails_MemoryUnchanged()
    {
        var repo = new JsonTicketRepository(_dir);
        var ticket = new OnSiteTicket(Cccd, new OnSiteViolationRecord(VehicleCategory.MOTORBIKE,
            ViolationType.NO_HELMET, Plate, T, "R1", "CS01", Cccd, true), 500_000, 500_000, "x", 0, T, "CS01");

        Block("tickets.json");
        Assert.ThrowsAny<TrafficSystemException>(() => repo.Update(ticket));
        Assert.Empty(repo.GetAll());
        Unblock("tickets.json");
    }

    [Fact]
    public void CitizenUpdate_WriteFails_MemoryUnchanged()
    {
        var repo = new JsonCitizenRepository(_dir);
        var original = repo.FindByCccd(Cccd)!;
        var replacement = new Citizen(Cccd, "Tên mới", 1);
        var stranger = new Citizen("001099999999", "Người lạ", 1);

        Block("citizens.json");
        Assert.ThrowsAny<TrafficSystemException>(() => repo.Update(replacement));
        Assert.ThrowsAny<TrafficSystemException>(() => repo.Update(stranger));
        Unblock("citizens.json");

        Assert.Same(original, repo.FindByCccd(Cccd));
        Assert.Null(repo.FindByCccd(stranger.Cccd));
        Assert.Single(repo.GetAll());
    }

    [Theory]
    [InlineData("\"floorRatio\": 4, \"ceilingRatio\": 3")]
    [InlineData("\"incomeFloor\": -1")]
    [InlineData("\"nightFlashingStartHour\": 24")]
    [InlineData("\"peakHours\": [ { \"startHour\": 9, \"endHour\": 7 } ]")]
    public void AppSettings_OutOfRange_ThrowsConfigLoadException(string badField)
    {
        Directory.CreateDirectory(PathOf("Config"));
        File.WriteAllText(PathOf(Path.Combine("Config", "appsettings.json")), "{ " + badField + " }");
        Assert.Throws<ConfigLoadException>(() => new ConfigLoader(_dir).LoadSettings());
    }

    [Fact]
    public void AppSettings_Valid_LoadsAndBrokenSyntax_ThrowsConfigLoadException()
    {
        Directory.CreateDirectory(PathOf("Config"));
        var file = PathOf(Path.Combine("Config", "appsettings.json"));
        File.WriteAllText(file, "{ \"incomeFloor\": 3000000, \"cooldownSec\": 30 }");
        Assert.Equal(3_000_000m, new ConfigLoader(_dir).LoadSettings().IncomeFloor);

        File.WriteAllText(file, "{broken");
        Assert.Throws<ConfigLoadException>(() => new ConfigLoader(_dir).LoadSettings());
    }

    [Fact]
    public void FineRules_WithInvertedBounds_ThrowsConfigLoadException()
    {
        Directory.CreateDirectory(PathOf("Config"));
        File.WriteAllText(PathOf(Path.Combine("Config", "fine_rules.json")), """
            { "rules": [ { "vehicleCategory": "CAR", "violationType": "RED_LIGHT", "severityLevel": 1,
                           "decreeMinFine": 20000000, "decreeMaxFine": 18000000, "baseDayUnits": 9, "pointDeduction": 4 } ] }
            """);
        Assert.Throws<ConfigLoadException>(() => new ConfigLoader(_dir).LoadFineRules());
    }

    [Theory]
    [InlineData("vehicles.json")]
    [InlineData("citizens.json")]
    public void BrokenDataFile_ThrowsConfigLoadException(string file)
    {
        File.WriteAllText(PathOf(file), "{broken");
        Assert.Throws<ConfigLoadException>(() =>
        {
            if (file == "vehicles.json") _ = new JsonVehicleRepository(_dir);
            else _ = new JsonCitizenRepository(_dir);
        });
    }
}
