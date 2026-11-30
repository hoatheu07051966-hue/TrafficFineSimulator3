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
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Báo lỗi lên Subject: Notify() bắt riêng từng observer và chuyển cho OnObserverError,
            // nên luồng nghiệp vụ chính (định giá, lập biên bản) vẫn chạy tiếp.
            throw new TrafficFine.Core.Exceptions.TrafficSystemException(
                $"Không ghi được nhật ký vi phạm {_logFile}: {ex.Message}", ex);
        }
    }
}
