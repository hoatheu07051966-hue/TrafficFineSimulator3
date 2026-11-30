using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;
using TrafficFine.Core.Interfaces;
using TrafficFine.Business.Pricing.Interfaces;

namespace TrafficFine.DataAccess;

/// <summary>
/// Tra bảng FineRule theo (loại xe, mã lỗi, mức độ), cài đủ IFineRuleRepository (Bảng 2.3-38).
/// Nạp trước từ ConfigLoader.LoadFineRules().
/// </summary>
public class JsonFineRuleRepository : IFineRuleRepository
{
    private readonly List<FineRule> _rules;

    public JsonFineRuleRepository(List<FineRule> rules)
    {
        _rules = rules ?? new List<FineRule>();
    }

    public FineRule Find(VehicleCategory category, ViolationType type, int severityLevel)
    {
        var rule = _rules.FirstOrDefault(r => r.Matches(category, type, severityLevel));
        if (rule is not null) return rule;

        // Không có đúng mức: thử mức 1 (mức cơ bản) của cùng (loại xe, mã lỗi).
        rule = _rules.FirstOrDefault(r => r.Matches(category, type, 1));
        if (rule is not null) return rule;

        throw new ConfigLoadException(
            $"Không có FineRule cho ({category}, {type}, mức {severityLevel}). Kiểm tra Config/fine_rules.json.");
    }

    public IReadOnlyList<FineRule> All => _rules;
}
