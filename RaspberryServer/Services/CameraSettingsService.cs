namespace RaspberryServer.Services;

public class CameraSettingsService : ICameraSettingsService
{
    private readonly object _lock = new();
    private int _quality = 20;

    public CameraSettings GetSettings()
    {
        lock (_lock)
        {
            return new CameraSettings { Quality = _quality };
        }
    }

    public void SetQuality(int quality)
    {
        lock (_lock)
        {
            _quality = Math.Clamp(quality, 1, 100);
        }
    }
}
