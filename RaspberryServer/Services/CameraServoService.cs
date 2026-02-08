using RaspberryServer.Interfaces;

namespace RaspberryServer.Services;

public sealed class CameraServoService(ILogger<CameraServoService> logger) : ICameraServoService
{
    private const int PwmChip = 0;
    private const int PwmChannel = 0;
    private const int Frequency = 50;
    private const double MinDutyCycle = 0.05;
    private const double MaxDutyCycle = 0.10;
    private const double CenterDutyCycle = 0.075;
    private const int StepDegrees = 5;
    private const int MinAngle = -90;
    private const int MaxAngle = 90;

    private bool _initialized;
    private int _angle;

    public void MoveRight()
    {
        EnsureInitialized();
        _angle = ClampAngle(_angle - StepDegrees);
        ApplyAngle();
        logger.LogInformation("Servo: MoveRight");
    }

    public void MoveLeft()
    {
        EnsureInitialized();
        _angle = ClampAngle(_angle + StepDegrees);
        ApplyAngle();
        logger.LogInformation("Servo: MoveLeft");
    }

    public void Center()
    {
        EnsureInitialized();
        _angle = 0;
        ApplyAngle();
        logger.LogInformation("Servo: Center");
    }

    public void SetAngle(int angle)
    {
        EnsureInitialized();
        _angle = ClampAngle(-angle);
        ApplyAngle();
        logger.LogInformation("Servo: SetAngle {Angle}", _angle);
    }

    private void EnsureInitialized()
    {
        if (_initialized)
            return;

        var chipPath = $"/sys/class/pwm/pwmchip{PwmChip}";
        var pwmPath = $"{chipPath}/pwm{PwmChannel}";

        if (!Directory.Exists(pwmPath))
            File.WriteAllText($"{chipPath}/export", PwmChannel.ToString());

        var periodNs = 1_000_000_000 / Frequency;
        File.WriteAllText($"{pwmPath}/period", periodNs.ToString());
        File.WriteAllText($"{pwmPath}/duty_cycle", "0");
        File.WriteAllText($"{pwmPath}/enable", "1");

        _initialized = true;
    }

    private void SetDutyCycle(double dutyCycle)
    {
        var pwmPath = $"/sys/class/pwm/pwmchip{PwmChip}/pwm{PwmChannel}";
        var periodNs = 1_000_000_000 / Frequency;
        var dutyNs = (int)(periodNs * dutyCycle);

        File.WriteAllText($"{pwmPath}/duty_cycle", dutyNs.ToString());
    }

    private void ApplyAngle()
    {
        var ratio = _angle / 90.0;
        var dutyCycle = CenterDutyCycle + ratio * (MaxDutyCycle - CenterDutyCycle);
        SetDutyCycle(dutyCycle);
    }

    private static int ClampAngle(int angle) => Math.Min(MaxAngle, Math.Max(MinAngle, angle));
}
