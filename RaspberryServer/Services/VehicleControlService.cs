using System.Device.I2c;
using Iot.Device.Pwm;
using Microsoft.Extensions.Options;
using RaspberryServer.Interfaces;
using RaspberryServer.Models.Options;
using RaspberryServer.Models.WebSocket.Messages;

namespace RaspberryServer.Services;

public sealed class VehicleControlService(ILogger<VehicleControlService> logger, IOptions<VehicleControlOptions> options) : IVehicleControlService
{
    private readonly VehicleControlOptions _opts = options.Value;
    private readonly Lock _lock = new();
    private bool _initialized;
    private bool _gpioAvailable;
    private int _gpioBase;
    private int _cameraAngle;
    private int _cameraTilt;
    private int _driveSpeed = 30;
    private Pca9685? _pca9685;

    public void SetSpeed(int speed)
    {
        lock (_lock)
        {
            _driveSpeed = Math.Clamp(speed, 0, 100);
        }
    }

    private void ApplyMotorDirections(int speed)
    {
        int in1, in2;
        if (speed == 0)
            in1 = in2 = 0;
        else if (speed > 0)
        { in1 = 1; in2 = 0; }
        else
        { in1 = 0; in2 = 1; }
        WriteGpio(GpioGlobal(_opts.GpioFrontIn1), in1);
        WriteGpio(GpioGlobal(_opts.GpioFrontIn2), in2);
        WriteGpio(GpioGlobal(_opts.GpioFrontIn3), in1);
        WriteGpio(GpioGlobal(_opts.GpioFrontIn4), in2);
        WriteGpio(GpioGlobal(_opts.GpioRearIn1), in1);
        WriteGpio(GpioGlobal(_opts.GpioRearIn2), in2);
        WriteGpio(GpioGlobal(_opts.GpioRearIn3), in1);
        WriteGpio(GpioGlobal(_opts.GpioRearIn4), in2);
    }

    public void Drive(DriveDirection direction)
    {
        lock (_lock)
        {
            EnsureInitialized();
            var dutyCycle = direction == DriveDirection.Stop ? 0.0 : _driveSpeed / 100.0;
            WritePwmDutyCycle(_opts.PwmChip, _opts.PwmChannel, _opts.FrequencyHz, dutyCycle);

            if (!_gpioAvailable) return;

            // FrontIn1/2 = front-left, FrontIn3/4 = front-right
            // RearIn1/2 = rear-left, RearIn3/4 = rear-right
            // forward: in1=1, in2=0; backward: in1=0, in2=1; stop: 0,0
            int fl1, fl2, fr1, fr2, rl1, rl2, rr1, rr2;
            switch (direction)
            {
                case DriveDirection.Forward:
                    fl1 = fr1 = rl1 = rr1 = 0;
                    fl2 = fr2 = rl2 = rr2 = 1;
                    break;
                case DriveDirection.Backward:
                    fl1 = fr1 = rl1 = rr1 = 1;
                    fl2 = fr2 = rl2 = rr2 = 0;
                    break;
                case DriveDirection.Right:
                    fr1 = 1; fr2 = 0;
                    rr1 = 1; rr2 = 0;
                    fl1 = 0; fl2 = 1;
                    rl1 = 0; rl2 = 1;
                    break;
                case DriveDirection.Left:
                    fl1 = 1; fl2 = 0;
                    rl1 = 1; rl2 = 0;
                    fr1 = 0; fr2 = 1;
                    rr1 = 0; rr2 = 1;
                    break;
                default:
                    fl1 = fl2 = fr1 = fr2 = rl1 = rl2 = rr1 = rr2 = 0;
                    break;
            }

            WriteGpio(GpioGlobal(_opts.GpioFrontIn1), fl1);
            WriteGpio(GpioGlobal(_opts.GpioFrontIn2), fl2);
            WriteGpio(GpioGlobal(_opts.GpioFrontIn3), fr1);
            WriteGpio(GpioGlobal(_opts.GpioFrontIn4), fr2);
            WriteGpio(GpioGlobal(_opts.GpioRearIn1), rl1);
            WriteGpio(GpioGlobal(_opts.GpioRearIn2), rl2);
            WriteGpio(GpioGlobal(_opts.GpioRearIn3), rr1);
            WriteGpio(GpioGlobal(_opts.GpioRearIn4), rr2);
        }
    }

    public void Yaw(YawDirection direction)
    {
        lock (_lock)
        {
            EnsureInitialized();
            WritePwmDutyCycle(_opts.PwmChip, _opts.PwmChannel, _opts.FrequencyHz, _driveSpeed / 100.0);

            if (!_gpioAvailable) return;

            int fl1, fl2, fr1, fr2, rl1, rl2, rr1, rr2;
            if (direction == YawDirection.Left)
            {
                fl1 = 1; fl2 = 0;  // front-left: backward
                fr1 = 0; fr2 = 1;  // front-right: forward
                rl1 = 0; rl2 = 1;  // rear-left: forward
                rr1 = 1; rr2 = 0;  // rear-right: backward
            }
            else
            {
                fl1 = 0; fl2 = 1;  // front-left: forward
                fr1 = 1; fr2 = 0;  // front-right: backward
                rl1 = 1; rl2 = 0;  // rear-left: backward
                rr1 = 0; rr2 = 1;  // rear-right: forward
            }

            WriteGpio(GpioGlobal(_opts.GpioFrontIn1), fl1);
            WriteGpio(GpioGlobal(_opts.GpioFrontIn2), fl2);
            WriteGpio(GpioGlobal(_opts.GpioFrontIn3), fr1);
            WriteGpio(GpioGlobal(_opts.GpioFrontIn4), fr2);
            WriteGpio(GpioGlobal(_opts.GpioRearIn1), rl1);
            WriteGpio(GpioGlobal(_opts.GpioRearIn2), rl2);
            WriteGpio(GpioGlobal(_opts.GpioRearIn3), rr1);
            WriteGpio(GpioGlobal(_opts.GpioRearIn4), rr2);
        }
    }

    public void SetCameraAngle(int angle)
    {
        lock (_lock)
        {
            EnsureInitialized();
            _cameraAngle = ClampCameraAngle(angle);
            ApplyCameraAngle();
        }
    }

    public void CenterCamera()
    {
        lock (_lock)
        {
            EnsureInitialized();
            _cameraAngle = 0;
            ApplyCameraAngle();
        }
    }

    public void MoveCameraRight()
    {
        lock (_lock)
        {
            EnsureInitialized();
            _cameraAngle = ClampCameraAngle(_cameraAngle - _opts.ServoStepDegrees);
            ApplyCameraAngle();
        }
    }

    public void MoveCameraLeft()
    {
        lock (_lock)
        {
            EnsureInitialized();
            _cameraAngle = ClampCameraAngle(_cameraAngle + _opts.ServoStepDegrees);
            ApplyCameraAngle();
        }
    }

    public void SetCameraTilt(int angle)
    {
        lock (_lock)
        {
            EnsureInitialized();
            _cameraTilt = ClampTiltAngle(-angle);
            ApplyCameraTilt();
        }
    }

    public void CenterCameraTilt()
    {
        lock (_lock)
        {
            EnsureInitialized();
            _cameraTilt = 0;
            ApplyCameraTilt();
        }
    }

    public void MoveCameraUp()
    {
        lock (_lock)
        {
            EnsureInitialized();
            _cameraTilt = ClampTiltAngle(_cameraTilt + _opts.ServoStepDegrees);
            ApplyCameraTilt();
        }
    }

    public void MoveCameraDown()
    {
        lock (_lock)
        {
            EnsureInitialized();
            _cameraTilt = ClampTiltAngle(_cameraTilt - _opts.ServoStepDegrees);
            ApplyCameraTilt();
        }
    }

    private void EnsureInitialized()
    {
        if (_initialized)
            return;

        EnsurePwm(_opts.PwmChip, _opts.PwmChannel, _opts.FrequencyHz);
        InitPca9685();
        _gpioAvailable = EnsureGpioExported(_opts.GpioFrontIn1);
        _gpioAvailable &= EnsureGpioExported(_opts.GpioFrontIn2);
        _gpioAvailable &= EnsureGpioExported(_opts.GpioFrontIn3);
        _gpioAvailable &= EnsureGpioExported(_opts.GpioFrontIn4);
        _gpioAvailable &= EnsureGpioExported(_opts.GpioRearIn1);
        _gpioAvailable &= EnsureGpioExported(_opts.GpioRearIn2);
        _gpioAvailable &= EnsureGpioExported(_opts.GpioRearIn3);
        _gpioAvailable &= EnsureGpioExported(_opts.GpioRearIn4);
        
        if (!_gpioAvailable)
            logger.LogWarning("GPIO not available; motors will not work");

        _initialized = true;
    }

    private void InitPca9685()
    {
        try
        {
            var i2c = I2cDevice.Create(new I2cConnectionSettings(_opts.I2CBusId, _opts.PCA9685Address));
            _pca9685 = new Pca9685(i2c, pwmFrequency: _opts.ServoFrequencyHz);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "PCA9685 not available; servos will not work");
        }
    }

    private static void EnsurePwm(int chip, int channel, int frequencyHz)
    {
        var chipPath = $"/sys/class/pwm/pwmchip{chip}";
        var pwmPath = $"{chipPath}/pwm{channel}";

        if (!Directory.Exists(pwmPath))
            File.WriteAllText($"{chipPath}/export", channel.ToString());

        var periodNs = 1_000_000_000 / frequencyHz;
        File.WriteAllText($"{pwmPath}/period", periodNs.ToString());
        File.WriteAllText($"{pwmPath}/duty_cycle", "0");
        File.WriteAllText($"{pwmPath}/enable", "1");
    }

    private static void WritePwmDutyCycle(int chip, int channel, int frequencyHz, double dutyCycle)
    {
        var periodNs = 1_000_000_000 / frequencyHz;
        var dutyNs = (int)(periodNs * dutyCycle);
        var pwmPath = $"/sys/class/pwm/pwmchip{chip}/pwm{channel}";
        File.WriteAllText($"{pwmPath}/duty_cycle", dutyNs.ToString());
    }

    private void ApplyCameraAngle()
    {
        if (_pca9685 is null) return;
        var ratio = _cameraAngle / 90.0;
        var dutyCycle = _opts.ServoCenterDutyCycle + ratio * (_opts.ServoMaxDutyCycle - _opts.ServoCenterDutyCycle);
        _pca9685.SetDutyCycle(_opts.PanServoChannel, dutyCycle);
    }

    private void ApplyCameraTilt()
    {
        if (_pca9685 is null) return;
        var ratio = _cameraTilt / 90.0;
        var dutyCycle = _opts.TiltServoCenterDutyCycle + ratio * (_opts.TiltServoMaxDutyCycle - _opts.TiltServoCenterDutyCycle);
        _pca9685.SetDutyCycle(_opts.TiltServoChannel, dutyCycle);
    }

    private int ClampCameraAngle(int angle) =>
        Math.Clamp(angle, _opts.ServoMinAngle, _opts.ServoMaxAngle);

    private int ClampTiltAngle(int angle) =>
        Math.Clamp(angle, _opts.TiltServoMinAngle, _opts.TiltServoMaxAngle);

    private int GpioGlobal(int bcmPin) => _gpioBase + bcmPin;

    private bool EnsureGpioExported(int gpio)
    {
        var globalNum = GpioGlobal(gpio);
        var path = $"/sys/class/gpio/gpio{globalNum}";

        if (!Directory.Exists(path))
        {
            try
            {
                File.WriteAllText("/sys/class/gpio/export", globalNum.ToString());
            }
            catch (IOException ex) when (ex.Message.Contains("Invalid argument", StringComparison.OrdinalIgnoreCase) && _gpioBase == 0)
            {
                _gpioBase = 512;
                globalNum = GpioGlobal(gpio);
                path = $"/sys/class/gpio/gpio{globalNum}";
                if (!Directory.Exists(path))
                {
                    try
                    {
                        File.WriteAllText("/sys/class/gpio/export", globalNum.ToString());
                    }
                    catch (Exception ex2)
                    {
                        logger.LogWarning(ex2, "Failed to export GPIO {Gpio} (global {Global})", gpio, globalNum);
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to export GPIO {Gpio}", gpio);
                return false;
            }
        }

        try
        {
            File.WriteAllText($"{path}/direction", "out");
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to set GPIO {Gpio} direction", gpio);
            return false;
        }
    }

    private static void WriteGpio(int globalNum, int value)
    {
        File.WriteAllText($"/sys/class/gpio/gpio{globalNum}/value", value.ToString());
    }
}
