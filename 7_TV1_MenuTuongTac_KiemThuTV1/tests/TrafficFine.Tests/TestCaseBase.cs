using System.Globalization;
using TrafficFine.Core.Enums;
using TrafficFine.DataAccess;
using Xunit;
using Xunit.Abstractions;

namespace TrafficFine.Tests;

/// <summary>Một người tham gia giao thông dùng trong các tình huống kiểm thử (dữ liệu giả lập).</summary>
internal sealed record Persona(string Cccd, string Name, string Job, decimal Income, int Dependents,
    VehicleCategory Category, string Plate, string Phone);

/// <summary>Phần chung của 20 ca kiểm thử (mục 5.2): ghi tình huống, đầu vào, kết quả mong đợi, kết quả thực tế.</summary>
public abstract class TestCaseBase
{
    /// <summary>Thời điểm mặc định: 12:00 thứ Hai 02/03/2026 (ngoài giờ cao điểm).</summary>
    protected static readonly DateTime T = new(2026, 3, 2, 12, 0, 0, DateTimeKind.Utc);

    protected const string RoadId = "HN-NGUYEN-TRAI";
    protected const string CameraId = "CAM-NT-01";
    protected const string OfficerId = "CSGT-0215";

    // Dữ liệu giả lập, không phải người thật.
    internal static readonly Persona Hung = new("001089012345", "Nguyễn Văn Hùng", "shipper",
        8_000_000, 1, VehicleCategory.MOTORBIKE, "29B1-123.45", "0912345678");
    internal static readonly Persona Mai = new("001190023456", "Trần Thị Mai", "nhân viên văn phòng",
        25_000_000, 1, VehicleCategory.MOTORBIKE, "29H1-456.78", "0987654321");
    internal static readonly Persona Bao = new("001085034567", "Lê Quốc Bảo", "giám đốc doanh nghiệp",
        100_000_000, 0, VehicleCategory.MOTORBIKE, "30E1-789.01", "0903111222");
    internal static readonly Persona Tuan = new("001088045678", "Phạm Minh Tuấn", "kỹ sư",
        25_000_000, 1, VehicleCategory.CAR, "30K-567.89", "0934555666");

    private readonly ITestOutputHelper _output;

    protected TestCaseBase(ITestOutputHelper output) => _output = output;

    /// <summary>Ghi diễn giải từng bước (hiển thị khi chụp ảnh, không dùng để so sánh).</summary>
    protected void Steps(IEnumerable<string> lines)
    {
        foreach (var line in lines) _output.WriteLine($"STEP|{line}");
    }

    protected void Verify(string scenario, string input, string expected, string actual)
    {
        _output.WriteLine($"SCENARIO|{scenario}");
        _output.WriteLine($"INPUT|{input}");
        _output.WriteLine($"EXPECTED|{expected}");
        _output.WriteLine($"ACTUAL|{actual}");
        Assert.Equal(expected, actual);
    }

    /// <summary>Harness dùng đúng bảng phạt trong Config/fine_rules.json.</summary>
    private protected static TestHarness NewHarness()
    {
        var h = new TestHarness();
        h.Rules.Clear();
        h.Rules.AddRange(new ConfigLoader().LoadFineRules());
        return h;
    }

    /// <summary>Định dạng tiền kiểu Việt Nam: 1.000.000 đ.</summary>
    protected static string Money(decimal amount) =>
        amount.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.') + " đ";

    protected static string Date(DateTime d) => d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>Hệ thống chấp nhận thao tác hay từ chối (kèm thông báo lỗi người dùng thấy).</summary>
    protected static string Outcome(Action action)
    {
        var ex = Record.Exception(action);
        return ex is null ? "chấp nhận" : $"từ chối ({ex.GetType().Name}: {ex.Message})";
    }

    protected static string Vn(ViolationType t) => t switch
    {
        ViolationType.SPEEDING => "quá tốc độ",
        ViolationType.RED_LIGHT => "vượt đèn đỏ",
        ViolationType.WRONG_LANE => "đi sai làn",
        ViolationType.ILLEGAL_PARKING => "đỗ xe sai quy định",
        ViolationType.ALCOHOL => "vi phạm nồng độ cồn",
        ViolationType.NO_HELMET => "không đội mũ bảo hiểm",
        ViolationType.NO_LICENSE => "không xuất trình GPLX",
        _ => t.ToString()
    };

    protected static string Vn(LightColor c) => c switch
    {
        LightColor.GREEN => "XANH",
        LightColor.YELLOW => "VÀNG",
        _ => "ĐỎ"
    };
}
