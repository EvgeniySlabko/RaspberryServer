namespace RaspberryServer.Models.Options;

/// <summary>
/// Binds to the "Camera" section in appsettings.json. Used as default settings for capture and stream.
/// </summary>
public class CameraOptions
{
    public const string SectionName = "Camera";
    public int DefaultQuality { get; init; }
    public int DefaultFps { get; init; }
    public int CameraIndex { get; init; }
    public int FrameWidth { get; init; }
    public int FrameHeight { get; init; }
}
