using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Core.Enums;

namespace TrafficFine.Business.Pricing.Interfaces;

/// <summary>Tra bảng quy tắc phạt theo (loại xe, mã lỗi, mức độ) — Bảng 2.3-6 (thuộc Phân hệ 2).</summary>
public interface IFineRuleRepository
{
    FineRule Find(VehicleCategory category, ViolationType type, int severityLevel);
}
