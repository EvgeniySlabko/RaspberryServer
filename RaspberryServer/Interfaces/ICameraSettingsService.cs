namespace RaspberryServer.Interfaces;

public interface ICameraSettingsService
{
    public int Quality { get; }
    public int Fps { get; }
    
    public int CameraIndex { get; }
    public int FrameWidth { get; }
    public int FrameHeight { get; }
    
    public CameraSettings GetSettings();
    void SetCameraSettings(SetCameraSettingsRequest request);
}

public class CameraSettings
{
    public int Quality { get; init; }
    public int Fps { get; init; }
    public int CameraIndex { get; init; }
    public int FrameWidth { get; init; }
    public int FrameHeight { get; init; }
}

public class SetCameraSettingsRequest
{
    public int Quality { get; init; }
    public int Fps { get; init; }
}
