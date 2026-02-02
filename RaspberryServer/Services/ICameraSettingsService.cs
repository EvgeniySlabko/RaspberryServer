namespace RaspberryServer.Services;

public interface ICameraSettingsService
{
    CameraSettings GetSettings();
    void SetQuality(int quality);
}

public class CameraSettings
{
    public int Quality { get; init; } = 20;
}

public class CameraSettingsRequest
{
    public int Quality { get; init; }
}
