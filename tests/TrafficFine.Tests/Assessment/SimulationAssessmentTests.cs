using TrafficFine.Business.Simulation.Domain;
using TrafficFine.Business.Simulation.LightStates;
using TrafficFine.Business.Simulation.Services;
using TrafficFine.Core.Enums;
using TrafficFine.Core.Exceptions;
using Xunit;

namespace TrafficFine.Tests.Assessment;

/// <summary>Kiểm thử hồi quy ERR-01 (đăng ký camera) và ERR-02 (đèn tín hiệu theo bước Δt).</summary>
[Trait("Suite", "Assessment")]
public class SimulationAssessmentTests
{
    private static readonly DateTime T = new(2026, 3, 2, 12, 0, 0, DateTimeKind.Utc);

    private static Road R1()
    {
        var road = new Road("R1", "Tuyến thử", 50, 500);
        road.AllowLane(VehicleCategory.CAR, 1);
        return road;
    }

    /// <summary>Ô tô đúng làn, 60 km/h trên tuyến 50 km/h, nằm trong vùng quét của camera ở mốc 100 m.</summary>
    private static Car SpeedingCar() =>
        new("30K-567.89", "001088045678") { CurrentSpeedKmh = 60, CurrentLane = 1, PositionM = 100, RoadId = "R1" };

    // ── ERR-01 ──────────────────────────────────────────────────────────────

    [Fact]
    public void RejectedCamera_StaysAbsentWhenItsRoadIsAddedLater()
    {
        var engine = new SimulationEngine(1, T);
        var c1 = new TrafficCamera("C1", "R1", 100) { ScanRadiusM = 50 };

        Assert.Throws<ValidationException>(() => engine.AttachRoadCamera(c1));
        engine.AddRoad(R1());
        engine.AddVehicle(SpeedingCar());

        Assert.Equal(0, engine.Run(1, 1));
        Assert.Empty(engine.RoadCameras);
    }

    [Fact]
    public void RejectedCamera_ReattachedAfterRoadExists_RecordsExactlyOnce()
    {
        var engine = new SimulationEngine(1, T);
        var c1 = new TrafficCamera("C1", "R1", 100) { ScanRadiusM = 50 };
        Assert.Throws<ValidationException>(() => engine.AttachRoadCamera(c1));

        engine.AddRoad(R1());
        engine.AttachRoadCamera(c1);
        engine.AddVehicle(SpeedingCar());

        Assert.Equal(1, engine.Run(1, 1));
    }

    [Fact]
    public void SameCamera_AttachedTwice_IsRegisteredOnce()
    {
        var engine = new SimulationEngine(1, T);
        engine.AddRoad(R1());
        var c1 = new TrafficCamera("C1", "R1", 100);

        engine.AttachRoadCamera(c1);
        Assert.Throws<ValidationException>(() => engine.AttachRoadCamera(c1));
        Assert.Throws<ValidationException>(() => engine.AttachRoadCamera(new TrafficCamera("C1", "R1", 300)));

        Assert.Single(engine.RoadCameras, c => c.CameraId == "C1");
    }

    // ── ERR-02 ──────────────────────────────────────────────────────────────

    private static TrafficLight Light() => new TrafficLight("L").Configure(5, 2, 8);

    [Fact]
    public void Light_AfterEightSecondsAgreesAcrossStepSizes()
    {
        var oneStep = Light();
        oneStep.Update(8);

        var eightSteps = Light();
        for (int i = 0; i < 8; i++) eightSteps.Update(1);

        Assert.Equal(LightColor.RED, oneStep.GetColor());
        Assert.Equal(LightColor.RED, eightSteps.GetColor());
        Assert.Equal(1, oneStep.ElapsedSec, 9);
        Assert.Equal(1, eightSteps.ElapsedSec, 9);
    }

    [Theory]
    [InlineData(5, LightColor.YELLOW, 0)]   // đúng mốc đổi xanh → vàng
    [InlineData(7, LightColor.RED, 0)]      // đúng mốc đổi vàng → đỏ
    [InlineData(15, LightColor.GREEN, 0)]   // trọn một chu kỳ 5 + 2 + 8
    [InlineData(38, LightColor.RED, 1)]     // 38 = 2 chu kỳ + 8 giây
    public void Light_SingleLargeStep_MatchesOneSecondSteps(double dt, LightColor color, double elapsed)
    {
        var big = Light();
        big.Update(dt);

        var small = Light();
        for (int i = 0; i < (int)dt; i++) small.Update(1);

        Assert.Equal(color, big.GetColor());
        Assert.Equal(color, small.GetColor());
        Assert.Equal(elapsed, big.ElapsedSec, 9);
        Assert.Equal(elapsed, small.ElapsedSec, 9);
    }

    [Fact]
    public void Light_HalfSecondSteps_MatchOneLargeStep()
    {
        var half = Light();
        for (int i = 0; i < 16; i++) half.Update(0.5);

        Assert.Equal(LightColor.RED, half.GetColor());
        Assert.Equal(1, half.ElapsedSec, 9);
    }

    [Theory]
    [InlineData(0, 2, 8)]
    [InlineData(5, 0, 8)]
    [InlineData(5, 2, 0)]
    [InlineData(0, 0, 0)]
    public void Light_ZeroLengthPhase_IsRejectedAndLightUnchanged(int g, int y, int r)
    {
        var light = Light();
        Assert.Throws<ValidationException>(() => light.Configure(g, y, r));
        Assert.Equal((5, 2, 8), (light.GreenSec, light.YellowSec, light.RedSec));

        light.Update(1000); // vẫn kết thúc, không lặp vô hạn
        Assert.Contains(light.GetColor(), new[] { LightColor.GREEN, LightColor.YELLOW, LightColor.RED });
    }

    [Fact]
    public void Light_NegativeOrInvalidStep_IsRejected()
    {
        var light = Light();
        Assert.Throws<ValidationException>(() => light.Update(-1));
        Assert.Throws<ValidationException>(() => light.Update(double.NaN));
        Assert.Equal(0, light.ElapsedSec);
    }

    [Fact]
    public void Light_FlashingYellow_StaysFlashingForAnyStep()
    {
        var light = Light();
        light.ChangeState(new FlashingYellowState());
        light.Update(3600);
        Assert.IsType<FlashingYellowState>(light.State);
    }

    [Fact]
    public void ElapsedSec_HasNoPublicSetter()
    {
        var setter = typeof(TrafficLight).GetProperty(nameof(TrafficLight.ElapsedSec))!.GetSetMethod();
        Assert.Null(setter);
    }
}
