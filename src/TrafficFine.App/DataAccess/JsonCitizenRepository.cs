using System.Text.Json;
using System.Text.Json.Serialization;
using TrafficFine.Core.Domain;
using TrafficFine.Core.Interfaces;

namespace TrafficFine.DataAccess;

/// <summary>
/// Đọc/ghi Data/citizens.json, cài đủ ICitizenRepository (Bảng 2.3-36).
/// Có thể ghi lại để lưu trạng thái GPLX sau khi trừ điểm.
/// </summary>
public class JsonCitizenRepository : ICitizenRepository
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly List<Citizen> _citizens;
    private readonly string _path;

    public JsonCitizenRepository(string dataDirectory)
    {
        _path = Path.Combine(dataDirectory, "citizens.json");
        _citizens = Load(_path);
    }

    public Citizen? FindByCccd(string cccd) =>
        string.IsNullOrWhiteSpace(cccd)
            ? null
            : _citizens.FirstOrDefault(c => c.Cccd == cccd.Trim());

    /// <summary>Cập nhật (hoặc thêm) công dân; ghi lỗi thì danh sách trong bộ nhớ trở lại như trước.</summary>
    public void Update(Citizen citizen)
    {
        if (citizen is null) throw new Core.Exceptions.ValidationException("Công dân không được null.");
        var index = _citizens.FindIndex(c => c.Cccd == citizen.Cccd);
        var previous = index >= 0 ? _citizens[index] : null;
        if (index >= 0) _citizens[index] = citizen; else _citizens.Add(citizen);
        try
        {
            Save();
        }
        catch (Core.Exceptions.TrafficSystemException)
        {
            if (previous is not null) _citizens[index] = previous; else _citizens.Remove(citizen);
            throw;
        }
    }

    public List<Citizen> GetAll() => _citizens.ToList();

    /// <summary>
    /// Ghi citizens.json. Lỗi ghi tệp được báo lên dưới dạng TrafficSystemException
    /// để tầng nghiệp vụ hoàn tác việc trừ điểm (không nuốt lỗi).
    /// </summary>
    private void Save()
    {
        try
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(_path, JsonSerializer.Serialize(_citizens, Options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new Core.Exceptions.TrafficSystemException(
                $"Không lưu được dữ liệu công dân vào {_path}: {ex.Message}", ex);
        }
    }

    private static List<Citizen> Load(string path)
    {
        if (!File.Exists(path))
            throw new Core.Exceptions.ConfigLoadException($"Không tìm thấy dữ liệu công dân: {path}");
        try
        {
            var dtoList = JsonSerializer.Deserialize<List<CitizenDto>>(File.ReadAllText(path), Options)
                          ?? new List<CitizenDto>();

            return dtoList.Select(d =>
            {
                // Rehydrate kiểm tra bất biến (Points, Status, SuspendedDate); tệp cũ không có Status thì suy ra từ điểm.
                var license = d.License is null ? null : DrivingLicense.Rehydrate(
                    d.License.LicenseNo, d.License.LicenseClass, d.License.Points, d.License.Status,
                    d.License.LastDeductionDate, d.License.SuspendedDate);
                return new Citizen(d.Cccd, d.FullName, d.MonthlyNetIncome, d.DependentsCount,
                    license, d.Phone, d.Email);
            }).ToList();
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or IOException
                                       or UnauthorizedAccessException or ArgumentException
                                       or Core.Exceptions.ValidationException)
        {
            throw new Core.Exceptions.ConfigLoadException($"Dữ liệu công dân {path} không hợp lệ: {ex.Message}", ex);
        }
    }

    private sealed class CitizenDto
    {
        public string Cccd { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public decimal MonthlyNetIncome { get; set; }
        public int DependentsCount { get; set; }
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public LicenseDto? License { get; set; }
    }

    private sealed class LicenseDto
    {
        public string LicenseNo { get; set; } = string.Empty;
        public string LicenseClass { get; set; } = string.Empty;
        public int Points { get; set; } = 12;
        /// <summary>Có từ bản lưu mới; null với tệp cũ (suy ra từ Points).</summary>
        public Core.Enums.LicenseStatus? Status { get; set; }
        public DateTime? LastDeductionDate { get; set; }
        public DateTime? SuspendedDate { get; set; }
    }
}
