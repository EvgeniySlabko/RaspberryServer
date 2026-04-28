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

    public int I2CBusId { get; init; } = 1;
    public int PCA9685Address { get; init; } = 0x40;
    public int PanServoChannel { get; init; } = 0;
    public int TiltServoChannel { get; init; } = 1;

    public int ServoFrequencyHz { get; init; }
    public double ServoMinDutyCycle { get; init; }
    public double ServoMaxDutyCycle { get; init; }
    public double ServoCenterDutyCycle { get; init; }
    public int ServoStepDegrees { get; init; }
    public int ServoMinAngle { get; init; }
    public int ServoMaxAngle { get; init; }

    public double TiltServoMinDutyCycle { get; init; } = 0.05;
    public double TiltServoMaxDutyCycle { get; init; } = 0.1;
    public double TiltServoCenterDutyCycle { get; init; } = 0.075;
    public int TiltServoMinAngle { get; init; } = -90;
    public int TiltServoMaxAngle { get; init; } = 90;
}
