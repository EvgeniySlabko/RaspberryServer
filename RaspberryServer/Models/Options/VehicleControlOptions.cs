namespace RaspberryServer.Models.Options;

public class VehicleControlOptions
{
    public const string SectionName = "VehicleControl";

    public int PwmChip { get; init; }
    public int PwmChannel { get; init; }
    public int FrequencyHz { get; init; }
    public int GpioFrontIn1 { get; init; }
    public int GpioFrontIn2 { get; init; }
    public int GpioFrontIn3 { get; init; }
    public int GpioFrontIn4 { get; init; }
    public int GpioRearIn1 { get; init; }
    public int GpioRearIn2 { get; init; }
    public int GpioRearIn3 { get; init; }
    public int GpioRearIn4 { get; init; }
    public int MinSpeed { get; init; }
    public int MaxSpeed { get; init; }

    public int ServoPwmChip { get; init; }
    public int ServoPwmChannel { get; init; }
    public int ServoFrequencyHz { get; init; }
    public double ServoMinDutyCycle { get; init; }
    public double ServoMaxDutyCycle { get; init; }
    public double ServoCenterDutyCycle { get; init; }
    public int ServoStepDegrees { get; init; }
    public int ServoMinAngle { get; init; }
    public int ServoMaxAngle { get; init; }
}
