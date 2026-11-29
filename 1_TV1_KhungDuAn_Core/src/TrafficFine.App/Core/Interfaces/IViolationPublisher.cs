using TrafficFine.Core.Domain;

namespace TrafficFine.Core.Interfaces;

/// <summary>Subject của mẫu Observer — nơi phát sự kiện vi phạm (Bảng 2.3-1).</summary>
public interface IViolationPublisher
{
    void Attach(IViolationObserver observer);
    void Detach(IViolationObserver observer);
}

/// <summary>Observer — điểm ghép nối duy nhất giữa Phân hệ 1 và Phân hệ 2 (Bảng 2.3-2).</summary>
public interface IViolationObserver
{
    void OnViolationDetected(ViolationRecord record);
}
