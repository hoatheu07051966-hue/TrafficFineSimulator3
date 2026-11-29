using System.Text.Json;
using System.Text.Json.Serialization;
using TrafficFine.Business.Pricing.Domain;
using TrafficFine.Core.Interfaces;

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
        Save();
    }

    public ViolationTicket? FindById(string ticketId) =>
        string.IsNullOrWhiteSpace(ticketId) ? null : _tickets.FirstOrDefault(t => t.TicketId == ticketId);

    public List<ViolationTicket> FindByCccd(string cccd) =>
        _tickets.Where(t => t.CitizenCccd == cccd?.Trim()).ToList();

    public ViolationTicket? FindByRecordId(string recordId) =>
        string.IsNullOrWhiteSpace(recordId)
            ? null
            : _tickets.FirstOrDefault(t => t.Record is not null && t.Record.RecordId == recordId);

    public void Update(ViolationTicket ticket)
    {
        var index = _tickets.FindIndex(t => t.TicketId == ticket.TicketId);
        if (index >= 0) _tickets[index] = ticket; else _tickets.Add(ticket);
        Save();
    }

    public List<ViolationTicket> GetAll() => _tickets.ToList();

    private void Save()
    {
        if (!_persist) return;
        try
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(_path, JsonSerializer.Serialize(_tickets, Options));
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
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
