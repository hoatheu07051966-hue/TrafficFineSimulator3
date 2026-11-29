using TrafficFine.Core.Domain;
using TrafficFine.Core.Interfaces;

namespace TrafficFine.Business.Simulation.Services;

/// <summary>
/// Observer ghi mọi vi phạm vào logs/violations.log (Bảng 2.3-15).
/// </summary>
public class AuditLogger : IViolationObserver
{
    private readonly string _logFile;

    public AuditLogger(string logFile)
    {
        _logFile = logFile;
    }

    public void OnViolationDetected(ViolationRecord record)
    {
        try
        {
            var directory = Path.GetDirectoryName(_logFile);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.AppendAllText(_logFile, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {record.GetSummary()}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // Ghi log lỗi không được phép làm hỏng luồng nghiệp vụ chính.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
