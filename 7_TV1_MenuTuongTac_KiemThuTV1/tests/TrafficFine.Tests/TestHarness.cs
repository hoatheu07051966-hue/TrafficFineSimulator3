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

    private void AddStandardRules()
    {
        // Xe máy: vượt đèn đỏ 4–6tr, D=6, trừ 4 điểm (đúng ví dụ báo cáo).
        Rules.Add(new FineRule(VehicleCategory.MOTORBIKE, ViolationType.RED_LIGHT, 1, 4_000_000, 6_000_000, 6, 4));
        Rules.Add(new FineRule(VehicleCategory.MOTORBIKE, ViolationType.NO_HELMET, 1, 400_000, 600_000, 1.5, 0));
        Rules.Add(new FineRule(VehicleCategory.MOTORBIKE, ViolationType.ILLEGAL_PARKING, 1, 800_000, 1_000_000, 2, 0));
        Rules.Add(new FineRule(VehicleCategory.MOTORBIKE, ViolationType.WRONG_LANE, 1, 400_000, 600_000, 3, 2));
        Rules.Add(new FineRule(VehicleCategory.MOTORBIKE, ViolationType.SPEEDING, 1, 400_000, 600_000, 1, 1));
        Rules.Add(new FineRule(VehicleCategory.MOTORBIKE, ViolationType.SPEEDING, 2, 800_000, 1_000_000, 2, 2));
        Rules.Add(new FineRule(VehicleCategory.MOTORBIKE, ViolationType.SPEEDING, 3, 3_000_000, 4_000_000, 5, 4));
        Rules.Add(new FineRule(VehicleCategory.MOTORBIKE, ViolationType.ALCOHOL, 3, 8_000_000, 10_000_000, 20, 10));
        Rules.Add(new FineRule(VehicleCategory.MOTORBIKE, ViolationType.NO_LICENSE, 1, 100_000, 200_000, 1, 0));

        Rules.Add(new FineRule(VehicleCategory.CAR, ViolationType.SPEEDING, 3, 6_000_000, 8_000_000, 6, 6));
        Rules.Add(new FineRule(VehicleCategory.CAR, ViolationType.RED_LIGHT, 1, 18_000_000, 20_000_000, 9, 4));
    }
}

internal sealed class InMemoryVehicleRepo : Core.Interfaces.IVehicleRepository
{
    private readonly List<Business.Simulation.Domain.Vehicle> _items = new();
    public void Add(Business.Simulation.Domain.Vehicle v) => _items.Add(v);
    public Business.Simulation.Domain.Vehicle? FindByPlate(string plate) =>
        _items.FirstOrDefault(v => v.LicensePlate == plate);
    public List<Business.Simulation.Domain.Vehicle> GetAll() => _items.ToList();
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

internal sealed class InMemoryTicketRepo : Core.Interfaces.ITicketRepository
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

internal sealed class InMemoryRuleRepo : Core.Interfaces.IFineRuleRepository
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
