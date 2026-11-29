namespace TrafficFine.Business.Pricing.Strategies;

/// <summary>Cặp sàn–trần do từng chiến lược trả về (DTO — Bảng 2.3-23).</summary>
public readonly record struct FineBounds(decimal Floor, decimal Ceiling)
{
    public decimal Clamp(decimal amount) => Math.Min(Math.Max(amount, Floor), Ceiling);
}
