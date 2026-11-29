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

    public void Update(Citizen citizen)
    {
        var index = _citizens.FindIndex(c => c.Cccd == citizen.Cccd);
        if (index >= 0) _citizens[index] = citizen; else _citizens.Add(citizen);
        Save();
    }

    public List<Citizen> GetAll() => _citizens.ToList();

    private void Save()
    {
        try
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(_path, JsonSerializer.Serialize(_citizens, Options));
        }
        catch (IOException)
        {
            // Không chặn luồng nghiệp vụ nếu không ghi được (ví dụ thư mục chỉ đọc).
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static List<Citizen> Load(string path)
    {
        if (!File.Exists(path))
            throw new Core.Exceptions.ConfigLoadException($"Không tìm thấy dữ liệu công dân: {path}");

        var dtoList = JsonSerializer.Deserialize<List<CitizenDto>>(File.ReadAllText(path), Options)
                      ?? new List<CitizenDto>();

        return dtoList.Select(d =>
        {
            var license = d.License is null ? null : new DrivingLicense(
                d.License.LicenseNo, d.License.LicenseClass, Math.Clamp(d.License.Points, 0, 12));
            if (license is not null)
            {
                license.LastDeductionDate = d.License!.LastDeductionDate;
                // GPLX hết điểm luôn cần ngày treo, nếu không sẽ không bao giờ phục hồi được.
                license.SuspendedDate = d.License.SuspendedDate
                    ?? (license.Points == 0 ? d.License.LastDeductionDate ?? license.SuspendedDate : null);
            }
            return new Citizen(d.Cccd, d.FullName, d.MonthlyNetIncome, d.DependentsCount,
                license, d.Phone, d.Email);
        }).ToList();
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
        public DateTime? LastDeductionDate { get; set; }
        public DateTime? SuspendedDate { get; set; }
    }
}
