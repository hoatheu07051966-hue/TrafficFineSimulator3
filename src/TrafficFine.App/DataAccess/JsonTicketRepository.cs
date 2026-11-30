using System.Text.Json;
using System.Text.Json.Serialization;
using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Core.Interfaces;
using TrafficFine.Business.Pricing.Interfaces;

namespace TrafficFine.DataAccess;

/// <summary>
/// Đọc/ghi Data/tickets.json, cài đủ ITicketRepository (Bảng 2.3-37).
/// ViolationTicket / ViolationRecord dùng polymorphism qua thuộc tính "$type".
/// </summary>
public class JsonTicketRepository : ITicketRepository
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly List<ViolationTicket> _tickets;
    private readonly string _path;
    private readonly bool _persist;

    public JsonTicketRepository(string dataDirectory, bool persist = true)
    {
        _path = Path.Combine(dataDirectory, "tickets.json");
        _persist = persist;
        _tickets = Load(_path, out var backup);
        CorruptBackupPath = backup;
    }

    public bool Persist
    {
        get => _persist;
    }

    /// <summary>
    /// Khác null khi tickets.json bị hỏng lúc khởi động: tệp gốc đã được sao lưu sang
    /// đường dẫn này trước khi lần ghi kế tiếp tạo tệp mới (tránh mất dữ liệu).
    /// </summary>
    public string? CorruptBackupPath { get; }

    public void Add(ViolationTicket ticket)
    {
        if (ticket is null) throw new Core.Exceptions.ValidationException("Biên bản không được null.");
        _tickets.Add(ticket);
        try
        {
            Save();
        }
        catch (Core.Exceptions.TrafficSystemException)
        {
            _tickets.Remove(ticket); // không ghi được tệp thì bỏ biên bản khỏi bộ nhớ luôn
            throw;
        }
    }

    public ViolationTicket? FindById(string ticketId) =>
        string.IsNullOrWhiteSpace(ticketId) ? null : _tickets.FirstOrDefault(t => t.TicketId == ticketId);

    public List<ViolationTicket> FindByCccd(string cccd) =>
        _tickets.Where(t => t.CitizenCccd == cccd?.Trim()).ToList();

    public ViolationTicket? FindByRecordId(string recordId) =>
        string.IsNullOrWhiteSpace(recordId)
            ? null
            : _tickets.FirstOrDefault(t => t.Record is not null && t.Record.RecordId == recordId);

    /// <summary>Cập nhật (hoặc thêm) biên bản; ghi lỗi thì danh sách trong bộ nhớ trở lại như trước.</summary>
    public void Update(ViolationTicket ticket)
    {
        if (ticket is null) throw new Core.Exceptions.ValidationException("Biên bản không được null.");
        var index = _tickets.FindIndex(t => t.TicketId == ticket.TicketId);
        var previous = index >= 0 ? _tickets[index] : null;
        if (index >= 0) _tickets[index] = ticket; else _tickets.Add(ticket);
        try
        {
            Save();
        }
        catch (Core.Exceptions.TrafficSystemException)
        {
            if (previous is not null) _tickets[index] = previous; else _tickets.Remove(ticket);
            throw;
        }
    }

    public List<ViolationTicket> GetAll() => _tickets.ToList();

    /// <summary>
    /// Ghi tickets.json. Lỗi ghi tệp được báo lên dưới dạng TrafficSystemException
    /// để tầng nghiệp vụ biết dữ liệu CHƯA được lưu (không nuốt lỗi).
    /// </summary>
    private void Save()
    {
        if (!_persist) return;
        try
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(_path, JsonSerializer.Serialize(_tickets, Options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new Core.Exceptions.TrafficSystemException(
                $"Không lưu được biên bản vào {_path}: {ex.Message}", ex);
        }
    }

    private static List<ViolationTicket> Load(string path, out string? corruptBackupPath)
    {
        corruptBackupPath = null;
        if (!File.Exists(path)) return new List<ViolationTicket>();
        try
        {
            return JsonSerializer.Deserialize<List<ViolationTicket>>(File.ReadAllText(path), Options)
                   ?? new List<ViolationTicket>();
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException
                                       or Core.Exceptions.TrafficSystemException)
        {
            // Tệp biên bản hỏng: không chặn khởi động, nhưng sao lưu tệp gốc trước để
            // lần Save() kế tiếp không ghi đè mất dữ liệu.
            corruptBackupPath = BackupCorruptFile(path);
            return new List<ViolationTicket>();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Không đọc được tệp (bị khóa, không có quyền): báo lỗi rõ, không coi là tệp hỏng.
            throw new Core.Exceptions.ConfigLoadException($"Không đọc được {path}: {ex.Message}", ex);
        }
    }

    private static string? BackupCorruptFile(string path)
    {
        try
        {
            var backup = $"{path}.corrupt-{DateTime.Now:yyyyMMdd-HHmmss}";
            File.Copy(path, backup, overwrite: true);
            return backup;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
