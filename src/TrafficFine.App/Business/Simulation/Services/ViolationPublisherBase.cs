using TrafficFine.Core.Domain;
using TrafficFine.Core.Interfaces;

namespace TrafficFine.Business.Simulation.Services;

/// <summary>
/// Cài đặt chung phần Subject của mẫu Observer (Bảng 2.3-7).
/// Hai lớp con (SimulationEngine, OnSiteInspectionService) kế thừa để không lặp code.
/// </summary>
public abstract class ViolationPublisherBase : IViolationPublisher
{
    private readonly List<IViolationObserver> _observers = new();

    public IReadOnlyList<IViolationObserver> Observers => _observers;

    public void Attach(IViolationObserver observer)
    {
        if (observer is null) return;
        if (!_observers.Contains(observer)) _observers.Add(observer);
    }

    public void Detach(IViolationObserver observer) => _observers.Remove(observer);

    /// <summary>Nơi ghi log khi một observer ném ngoại lệ (UC05, luồng thay thế).</summary>
    public Action<Exception>? OnObserverError { get; set; }

    /// <summary>
    /// Phát sự kiện tới mọi observer đã đăng ký. Lỗi của một observer được ghi log và không
    /// làm mất sự kiện của observer khác hay dừng vòng mô phỏng.
    /// </summary>
    protected void Notify(ViolationRecord record)
    {
        foreach (var observer in _observers.ToList())
        {
            try
            {
                observer.OnViolationDetected(record);
            }
            catch (Exception ex)
            {
                OnObserverError?.Invoke(ex);
            }
        }
    }
}
