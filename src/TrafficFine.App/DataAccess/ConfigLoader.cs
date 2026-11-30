using System.Text.Json;
using System.Text.Json.Serialization;
using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Business.Pricing.Services;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.DataAccess;

/// <summary>
/// Đọc Config/*.json qua Path.Combine(AppContext.BaseDirectory, ...) (Bảng 2.3-35).
/// Lỗi đọc/định dạng → ConfigLoadException.
/// </summary>
public class ConfigLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _baseDirectory;

    /// <summary>
    /// <paramref name="baseDirectory"/> = thư mục chứa Config/; mặc định là thư mục chương trình
    /// (AppContext.BaseDirectory). Kiểm thử truyền thư mục tạm để thử tệp cấu hình sai.
    /// </summary>
    public ConfigLoader(string? baseDirectory = null)
    {
        _baseDirectory = baseDirectory ?? AppContext.BaseDirectory;
    }

    /// <summary>Đọc Config/appsettings.json thành PricingSettings.</summary>
    public PricingSettings LoadSettings()
    {
        var path = Path.Combine(_baseDirectory, "Config", "appsettings.json");
        var dto = ReadFile<SettingsDto>(path);
        var settings = dto.ToSettings();
        try
        {
            settings.Validate();
        }
        catch (ValidationException ex)
        {
            throw new ConfigLoadException($"{path}: {ex.Message}", ex);
        }
        return settings;
    }

    /// <summary>Đọc Config/fine_rules.json thành danh sách FineRule.</summary>
    public List<FineRule> LoadFineRules()
    {
        var path = Path.Combine(_baseDirectory, "Config", "fine_rules.json");
        var dtos = ReadFile<FineRulesFile>(path).Rules;
        var rules = new List<FineRule>();
        foreach (var dto in dtos)
        {
            try
            {
                var rule = new FineRule(
                    dto.VehicleCategory, dto.ViolationType, dto.SeverityLevel,
                    dto.DecreeMinFine, dto.DecreeMaxFine, dto.BaseDayUnits, dto.PointDeduction);
                rule.Validate();
                rules.Add(rule);
            }
            catch (ValidationException ex)
            {
                throw new ConfigLoadException(
                    $"{path}: quy tắc ({dto.VehicleCategory}, {dto.ViolationType}, mức {dto.SeverityLevel}) sai — {ex.Message}", ex);
            }
        }
        if (rules.Count == 0)
            throw new ConfigLoadException("fine_rules.json không có quy tắc nào.");
        return rules;
    }

    private static T ReadFile<T>(string path) where T : class
    {
        if (!File.Exists(path))
            throw new ConfigLoadException($"Không tìm thấy tệp cấu hình: {path}");
        try
        {
            var json = File.ReadAllText(path);
            var value = JsonSerializer.Deserialize<T>(json, Options);
            return value ?? throw new ConfigLoadException($"Tệp cấu hình rỗng: {path}");
        }
        catch (JsonException ex)
        {
            throw new ConfigLoadException($"Lỗi định dạng cấu hình {path}: {ex.Message}", ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw new ConfigLoadException($"Không đọc được cấu hình {path}: {ex.Message}", ex);
        }
    }

    // --- DTO cấu hình ---

    private sealed class SettingsDto
    {
        public decimal MinLivingCost { get; set; } = 3_000_000m;
        public decimal DependentDeduction { get; set; } = 2_000_000m;
        public decimal IncomeFloor { get; set; } = 3_000_000m;
        public Dictionary<VehicleCategory, double>? VehicleRiskFactors { get; set; }
        public double FloorRatio { get; set; } = 0.25;
        public double CeilingRatio { get; set; } = 3.0;
        public List<TimeRangeDto>? PeakHours { get; set; }
        public decimal LateFeeRatePerDay { get; set; } = 0.0005m;
        public int OnSiteDueDays { get; set; } = 10;
        public int CooldownSec { get; set; } = 30;
        public int NightFlashingStartHour { get; set; } = 23;
        public int NightFlashingEndHour { get; set; } = 5;

        public PricingSettings ToSettings()
        {
            var s = new PricingSettings
            {
                MinLivingCost = MinLivingCost,
                DependentDeduction = DependentDeduction,
                IncomeFloor = IncomeFloor,
                FloorRatio = FloorRatio,
                CeilingRatio = CeilingRatio,
                LateFeeRatePerDay = LateFeeRatePerDay,
                OnSiteDueDays = OnSiteDueDays,
                CooldownSec = CooldownSec,
                NightFlashingStartHour = NightFlashingStartHour,
                NightFlashingEndHour = NightFlashingEndHour
            };
            if (VehicleRiskFactors is { Count: > 0 }) s.VehicleRiskFactors = VehicleRiskFactors;
            if (PeakHours is { Count: > 0 })
                s.PeakHours = PeakHours.Select(p => new TimeRange(p.StartHour, p.EndHour)).ToList();
            return s;
        }
    }

    private sealed class TimeRangeDto
    {
        public int StartHour { get; set; }
        public int EndHour { get; set; }
    }

    private sealed class FineRulesFile
    {
        public List<FineRuleDto> Rules { get; set; } = new();
    }

    private sealed class FineRuleDto
    {
        public VehicleCategory VehicleCategory { get; set; }
        public ViolationType ViolationType { get; set; }
        public int SeverityLevel { get; set; } = 1;
        public decimal DecreeMinFine { get; set; }
        public decimal DecreeMaxFine { get; set; }
        public double BaseDayUnits { get; set; }
        public int PointDeduction { get; set; }
    }
}
