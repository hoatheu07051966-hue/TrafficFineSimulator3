using TrafficFine.Core.Exceptions;

namespace TrafficFine.Presentation.Controllers;

/// <summary>
/// Mục 2.4 / 5.1 — Controller bắt TrafficSystemException, ghi nhật ký hệ thống và chuyển
/// thành thông báo cho View.
/// </summary>
public static class ControllerGuard
{
    /// <summary>Nơi ghi lỗi (Program.cs gắn vào logs/system.log).</summary>
    public static Action<Exception>? OnError { get; set; }

    public static T Run<T>(string context, Func<T> action)
    {
        try
        {
            return action();
        }
        catch (TrafficSystemException ex)
        {
            OnError?.Invoke(ex);
            throw new TrafficSystemException($"[{context}] {ex.Message}", ex);
        }
    }

    public static void Run(string context, Action action) =>
        Run(context, () => { action(); return true; });
}
