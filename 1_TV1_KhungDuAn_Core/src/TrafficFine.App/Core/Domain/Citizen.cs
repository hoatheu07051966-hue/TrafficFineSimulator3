using System.Text.Json.Serialization;
using TrafficFine.Business.Pricing.Services;
using TrafficFine.Core.Exceptions;

namespace TrafficFine.Core.Domain;

/// <summary>
/// Công dân / chủ phương tiện (Bảng 2.2-4). Chứa thu nhập, số người phụ thuộc và
/// GPLX hợp thành; cung cấp GetDisposableDailyIncome() theo BR05.
/// </summary>
public class Citizen
{
    private string _cccd = string.Empty;
    private string _fullName = string.Empty;
    private decimal _monthlyNetIncome;
    private int _dependentsCount;
    private DrivingLicense? _license;
    private string _phone = string.Empty;
    private string _email = string.Empty;

    public Citizen() { }

    public Citizen(string cccd, string fullName, decimal monthlyNetIncome,
        int dependentsCount = 0, DrivingLicense? license = null, string phone = "", string email = "")
    {
        Cccd = cccd;
        FullName = fullName;
        MonthlyNetIncome = monthlyNetIncome;
        DependentsCount = dependentsCount;
        License = license;
        Phone = phone;
        Email = email;
    }

    /// <summary>Số CCCD 12 chữ số, khóa định danh công dân.</summary>
    public string Cccd
    {
        get => _cccd;
        set
        {
            if (!IsValidCccd(value))
                throw new ValidationException("CCCD phải gồm đúng 12 chữ số.");
            _cccd = value!.Trim();
        }
    }

    public string FullName
    {
        get => _fullName;
        set => _fullName = value?.Trim() ?? string.Empty;
    }

    /// <summary>Thu nhập ròng/tháng khai báo (VNĐ), đầu vào của BR05.</summary>
    public decimal MonthlyNetIncome
    {
        get => _monthlyNetIncome;
        set
        {
            if (value < 0) throw new ValidationException("Thu nhập tháng không được âm.");
            _monthlyNetIncome = value;
        }
    }

    /// <summary>Số người phụ thuộc dùng để giảm trừ gia cảnh.</summary>
    public int DependentsCount
    {
        get => _dependentsCount;
        set
        {
            if (value < 0) throw new ValidationException("Số người phụ thuộc không được âm.");
            _dependentsCount = value;
        }
    }

    public DrivingLicense? License
    {
        get => _license;
        set => _license = value;
    }

    [JsonIgnore]
    public bool HasLicense => _license is not null;

    public string Phone
    {
        get => _phone;
        set => _phone = value?.Trim() ?? string.Empty;
    }

    public string Email
    {
        get => _email;
        set => _email = value?.Trim() ?? string.Empty;
    }

    /// <summary>Có GPLX và GPLX đang ACTIVE.</summary>
    public bool HasValidLicense() =>
        _license is not null && _license.Status == Core.Enums.LicenseStatus.ACTIVE;

    /// <summary>
    /// BR05 — Thu nhập khả dụng/ngày sau giảm trừ gia cảnh:
    /// I_ngày = max(I_sàn, I_tháng − C_cơ bản − n_phụ thuộc·C_phụ thuộc) / 30.
    /// Mặc định: C_cơ bản = 3.000.000, C_phụ thuộc = 2.000.000, I_sàn = 3.000.000 VNĐ/tháng.
    /// </summary>
    public decimal GetDisposableDailyIncome(PricingSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var disposable = _monthlyNetIncome
                         - settings.MinLivingCost
                         - _dependentsCount * settings.DependentDeduction;
        var floored = Math.Max(settings.IncomeFloor, disposable);
        return floored / 30m;
    }

    /// <summary>Kiểm tra CCCD hợp lệ: đúng 12 chữ số.</summary>
    public static bool IsValidCccd(string? cccd)
    {
        if (string.IsNullOrWhiteSpace(cccd) || cccd.Length != 12) return false;
        foreach (var ch in cccd)
        {
            if (ch is < '0' or > '9') return false;
        }
        return true;
    }

    public override string ToString() => $"{FullName} ({Cccd})";
}
