using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Business.Simulation.Domain;
using TrafficFine.Business.Pricing.Services;
using TrafficFine.Business.Pricing.Strategies;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Tests;

/// <summary>Fixture dựng các đối tượng dùng chung cho test (mock repository in-memory).</summary>
internal sealed class TestHarness
{
    public PricingSettings Settings { get; } = new();
    public InMemoryVehicleRepo Vehicles { get; } = new();
    public InMemoryCitizenRepo Citizens { get; } = new();
    public InMemoryTicketRepo Tickets { get; } = new();
    public FakeRoadLookup Roads { get; } = new();
    public List<FineRule> Rules { get; } = new();

    public RiskScoringService Risk;
    public NotificationService Notifications;

    public TestHarness()
    {
        Notifications = new NotificationService(Tickets);
        Risk = new RiskScoringService(Tickets, Citizens);
        AddStandardRules();
    }

    public FinePricingService Pricing(IFinePricingStrategy strategy) =>
        new(strategy, Vehicles, Citizens, new InMemoryRuleRepo(Rules), Tickets,
            Risk, Notifications, Settings, Roads);

    public Citizen AddCitizen(string cccd, decimal income, int dependents, int licensePoints = 12,
        string? name = null, string phone = "")
    {
        var citizen = new Citizen(cccd, name ?? "Citizen " + cccd, income, dependents,
            new DrivingLicense("GPLX-" + cccd, "A1", licensePoints), phone);
        Citizens.Add(citizen);
        return citizen;
    }

    /// <summary>Đăng ký một người và phương tiện của họ.</summary>
    public Citizen Add(Persona p)
    {
        var c = AddCitizen(p.Cccd, p.Income, p.Dependents, name: p.Name, phone: p.Phone);
        AddVehicle(p.Category, p.Plate, p.Cccd);
        return c;
    }

    public Vehicle AddVehicle(VehicleCategory category, string plate, string owner)
    {
        Vehicle v = category switch
        {
            VehicleCategory.CAR => new Car(plate, owner),
            VehicleCategory.TRUCK => new Truck(plate, owner),
            _ => new Motorbike(plate, owner)
        };
        Vehicles.Add(v);
        return v;
    }

    public FineRule Rule(ViolationType type, VehicleCategory cat = VehicleCategory.MOTORBIKE, int level = 1) =>
        Rules.First(r => r.Matches(cat, type, level));

    /// <summary>
    /// Nạp đúng bảng phạt của ứng dụng (Config/fine_rules.json, được chép cạnh tệp test khi build)
    /// để khung tiền và điểm trừ trong kiểm thử luôn đồng bộ với cấu hình thật.
    /// </summary>
    private void AddStandardRules() => Rules.AddRange(SharedRules.Value);

    private static readonly Lazy<List<FineRule>> SharedRules =
        new(() => new DataAccess.ConfigLoader().LoadFineRules());
}

internal sealed class InMemoryVehicleRepo : Business.Simulation.Interfaces.IVehicleRepository, Core.Interfaces.IVehicleOwnerLookup
{
    private readonly List<Business.Simulation.Domain.Vehicle> _items = new();
    public void Add(Business.Simulation.Domain.Vehicle v) => _items.Add(v);
    public Business.Simulation.Domain.Vehicle? FindByPlate(string plate) =>
        _items.FirstOrDefault(v => v.LicensePlate == plate);
    public List<Business.Simulation.Domain.Vehicle> GetAll() => _items.ToList();
    public string? FindOwnerCccd(string plate) => FindByPlate(plate)?.OwnerCccd;
}

internal sealed class InMemoryCitizenRepo : Core.Interfaces.ICitizenRepository
{
    private readonly List<Citizen> _items = new();
    public void Add(Citizen c) => _items.Add(c);
    public Citizen? FindByCccd(string cccd) => _items.FirstOrDefault(c => c.Cccd == cccd);
    public void Update(Citizen c)
    {
        var i = _items.FindIndex(x => x.Cccd == c.Cccd);
        if (i >= 0) _items[i] = c; else _items.Add(c);
    }
    public List<Citizen> GetAll() => _items.ToList();
}

internal sealed class InMemoryTicketRepo : Business.Pricing.Interfaces.ITicketRepository
{
    private readonly List<ViolationTicket> _items = new();
    public void Add(ViolationTicket t) => _items.Add(t);
    public ViolationTicket? FindById(string id) => _items.FirstOrDefault(t => t.TicketId == id);
    public List<ViolationTicket> FindByCccd(string cccd) => _items.Where(t => t.CitizenCccd == cccd).ToList();
    public ViolationTicket? FindByRecordId(string id) =>
        _items.FirstOrDefault(t => t.Record is not null && t.Record.RecordId == id);
    public void Update(ViolationTicket t)
    {
        var i = _items.FindIndex(x => x.TicketId == t.TicketId);
        if (i >= 0) _items[i] = t; else _items.Add(t);
    }
    public List<ViolationTicket> GetAll() => _items.ToList();
}

internal sealed class InMemoryRuleRepo : Business.Pricing.Interfaces.IFineRuleRepository
{
    private readonly List<FineRule> _rules;
    public InMemoryRuleRepo(List<FineRule> rules) => _rules = rules;
    public FineRule Find(VehicleCategory c, ViolationType t, int level) =>
        _rules.FirstOrDefault(r => r.Matches(c, t, level))
        ?? _rules.First(r => r.Matches(c, t, 1));
}

internal sealed class FakeRoadLookup : Core.Interfaces.IRoadInfoLookup
{
    public HashSet<string> SchoolZoneRoads { get; } = new();
    public bool IsSchoolZone(string roadId) => SchoolZoneRoads.Contains(roadId);
}
