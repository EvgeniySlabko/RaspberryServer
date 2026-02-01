using OpenCvSharp;

namespace RaspberryServer.Services;

public interface ICaptureService
{
    /// <summary>
    /// Returns the shared VideoCapture instance. Connects to the camera on first call.
    /// Returns null if the camera is unavailable. Caller must not dispose the returned instance.
    /// Thread-safe.
    /// </summary>
    VideoCapture? GetCapture();
}
