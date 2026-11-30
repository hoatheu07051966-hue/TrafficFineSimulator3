namespace TrafficFine.Core.Exceptions;

/// <summary>Gốc cây ngoại lệ tự định nghĩa của toàn hệ thống.</summary>
public class TrafficSystemException : Exception
{
    public TrafficSystemException(string message) : base(message) { }
    public TrafficSystemException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>Dữ liệu đầu vào sai định dạng / sai ràng buộc.</summary>
public class ValidationException : TrafficSystemException
{
    public ValidationException(string message) : base(message) { }
}

/// <summary>Lập biên bản tại chỗ nhưng thiếu CSGT hoặc người vi phạm (UC04).</summary>
public class PresenceRequiredException : TrafficSystemException
{
    public PresenceRequiredException(string message) : base(message) { }
}

/// <summary>Lỗi không thuộc đúng kênh ghi nhận (BR01).</summary>
public class ChannelMismatchException : TrafficSystemException
{
    public ChannelMismatchException(string message) : base(message) { }
}

/// <summary>Không tìm thấy thực thể (chủ xe, công dân, biên bản...).</summary>
public class EntityNotFoundException : TrafficSystemException
{
    public EntityNotFoundException(string message) : base(message) { }
}

/// <summary>Lỗi nạp/tệp cấu hình JSON.</summary>
public class ConfigLoadException : TrafficSystemException
{
    public ConfigLoadException(string message) : base(message) { }
    public ConfigLoadException(string message, Exception inner) : base(message, inner) { }
}
