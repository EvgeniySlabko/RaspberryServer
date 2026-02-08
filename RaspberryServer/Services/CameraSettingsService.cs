using Microsoft.Extensions.Options;
using RaspberryServer.Interfaces;
using RaspberryServer.Models.Options;

namespace RaspberryServer.Services;

public class CameraSettingsService(IOptions<CameraOptions> options) : ICameraSettingsService
{
    private readonly Lock _lock = new();
    private readonly CameraOptions _options = options.Value;

    public int Quality { get; private set; } = options.Value.DefaultQuality;
    public int Fps { get; private set; } = options.Value.DefaultFps;
    
    public int CameraIndex => _options.CameraIndex;
    public int FrameWidth => _options.FrameWidth;
    public int FrameHeight => _options.FrameHeight;

    public CameraSettings GetSettings()
    {
        lock (_lock)
        {
            return new CameraSettings
            {
                Quality = Quality,
                Fps = Fps,
                CameraIndex = CameraIndex,
                FrameWidth = FrameWidth,
                FrameHeight = FrameHeight
            };
        }
    }

    public void SetCameraSettings(SetCameraSettingsRequest request)
    {
        lock (_lock)
        {
            Quality = Math.Clamp(request.Quality, 1, 100);
            Fps = Math.Clamp(request.Fps, 1, 30);
        }
    }
}
