using System.Text.Json;
using System.Text.Json.Serialization;
using TrafficFine.Business.Simulation.Domain;
using TrafficFine.Core.Interfaces;
using TrafficFine.Business.Simulation.Interfaces;

namespace TrafficFine.DataAccess;

/// <summary>
/// Đọc/ghi Data/vehicles.json, cài đủ mọi phương thức IVehicleRepository (Bảng 2.3-34).
/// </summary>
public class JsonVehicleRepository : IVehicleRepository, IVehicleOwnerLookup
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly List<Vehicle> _vehicles;

    public JsonVehicleRepository(string dataDirectory)
    {
        _vehicles = Load(Path.Combine(dataDirectory, "vehicles.json"));
    }

    public Vehicle? FindByPlate(string plate) =>
        string.IsNullOrWhiteSpace(plate)
            ? null
            : _vehicles.FirstOrDefault(v => string.Equals(v.LicensePlate, plate.Trim(), StringComparison.OrdinalIgnoreCase));

    public List<Vehicle> GetAll() => _vehicles.ToList();

    /// <summary>IVehicleOwnerLookup — Phân hệ 2 chỉ cần CCCD chủ xe, không cần kiểu Vehicle.</summary>
    public string? FindOwnerCccd(string plate) => FindByPlate(plate)?.OwnerCccd;

    private static List<Vehicle> Load(string path)
    {
        if (!File.Exists(path))
            throw new Core.Exceptions.ConfigLoadException($"Không tìm thấy dữ liệu phương tiện: {path}");
        try
        {
            return Parse(path);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException
                                       or KeyNotFoundException or ArgumentException or InvalidOperationException
                                       or Core.Exceptions.ValidationException)
        {
            throw new Core.Exceptions.ConfigLoadException($"Dữ liệu phương tiện {path} không hợp lệ: {ex.Message}", ex);
        }
    }

    private static List<Vehicle> Parse(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var root = doc.RootElement;
        var array = root.ValueKind == JsonValueKind.Array
            ? root
            : root.GetProperty("vehicles");

        var result = new List<Vehicle>();
        foreach (var element in array.EnumerateArray())
        {
            var category = Enum.Parse<Core.Enums.VehicleCategory>(
                element.GetProperty("category").GetString() ?? "MOTORBIKE", ignoreCase: true);
            var plate = element.GetProperty("licensePlate").GetString() ?? string.Empty;
            var owner = element.TryGetProperty("ownerCccd", out var o) ? o.GetString() ?? string.Empty : string.Empty;

            Vehicle vehicle = category switch
            {
                Core.Enums.VehicleCategory.MOTORBIKE => BuildMotorbike(element, plate, owner),
                Core.Enums.VehicleCategory.CAR => new Car(plate, owner, GetInt(element, "seatCount", 5)),
                Core.Enums.VehicleCategory.TRUCK => new Truck(plate, owner, GetDouble(element, "maxLoadTon", 10)),
                _ => new Car(plate, owner)
            };
            result.Add(vehicle);
        }
        return result;
    }

    private static Vehicle BuildMotorbike(JsonElement element, string plate, string owner)
    {
        var engineCc = GetInt(element, "engineCc", 110);
        var electric = element.TryGetProperty("electric", out var e) && e.GetBoolean();
        return electric
            ? new ElectricMotorbike(plate, owner, GetDouble(element, "batteryKw", 3.0))
            : new Motorbike(plate, owner, engineCc);
    }

    private static int GetInt(JsonElement element, string name, int fallback) =>
        element.TryGetProperty(name, out var v) && v.TryGetInt32(out var i) ? i : fallback;

    private static double GetDouble(JsonElement element, string name, double fallback) =>
        element.TryGetProperty(name, out var v) && v.TryGetDouble(out var d) ? d : fallback;
}
