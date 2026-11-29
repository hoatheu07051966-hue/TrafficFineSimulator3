using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Core.Enums;

namespace TrafficFine.Core.Interfaces;

/// <summary>Tra bảng quy tắc phạt theo (loại xe, mã lỗi, mức độ) — Bảng 2.3-6.</summary>
public interface IFineRuleRepository
{
    FineRule Find(VehicleCategory category, ViolationType type, int severityLevel);
}
