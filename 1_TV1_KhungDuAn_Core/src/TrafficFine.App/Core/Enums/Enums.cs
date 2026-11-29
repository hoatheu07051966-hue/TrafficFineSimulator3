namespace TrafficFine.Core.Enums;

/// <summary>7 mã lỗi của đề tài: 4 lỗi phạt nguội + 3 lỗi tại chỗ.</summary>
public enum ViolationType
{
    SPEEDING,
    RED_LIGHT,
    WRONG_LANE,
    ILLEGAL_PARKING,
    ALCOHOL,
    NO_HELMET,
    NO_LICENSE
}

public enum VehicleCategory
{
    MOTORBIKE,
    CAR,
    TRUCK
}

public enum LightColor
{
    GREEN,
    YELLOW,
    RED
}

public enum LicenseStatus
{
    ACTIVE,
    SUSPENDED
}

public enum TicketStatus
{
    UNPAID,
    PAID,
    OVERDUE
}

public enum NoticeChannel
{
    SMS,
    EMAIL,
    POST
}

public enum DeliveryStatus
{
    PENDING,
    DELIVERED,
    FAILED
}
