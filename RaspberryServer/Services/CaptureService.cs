using OpenCvSharp;
using RaspberryServer.Interfaces;

namespace RaspberryServer.Services;

/// <summary>
/// Singleton service that connects to the webcam on first use and provides VideoCapture via GetCapture().
/// Runs a background loop that checks connection and reinitializes the camera if it was lost. Thread-safe.
/// </summary>
public sealed class CaptureService(ICameraSettingsService settingsService) : ICaptureService, IDisposable
{
    private readonly Lock _lock = new();
    private VideoCapture? _capture;

    private VideoCapture? GetCapture()
    {
        lock (_lock)
        {
            if (_capture != null && _capture.IsOpened())
                return _capture;

            var capture = new VideoCapture(settingsService.CameraIndex);
            if (!capture.IsOpened())
            {
                capture.Dispose();
                return null;
            }

            capture.Set(VideoCaptureProperties.FrameWidth, settingsService.FrameWidth);
            capture.Set(VideoCaptureProperties.FrameHeight, settingsService.FrameHeight);
            _capture = capture;
            return _capture;
        }
    }

    public bool ReadFrame(Mat mat)
    {
        var capture = GetCapture();
        lock (_lock)
        {
            if (capture == null)
                return false;
            var result = capture.Read(mat);
            if (result && !mat.Empty()) 
                return true;
            DisposeCapture();
            return false;

        }
    }

    private void DisposeCapture()
    {
        lock (_lock)
        {
            _capture?.Dispose();
            _capture = null;
        }
    }
    
    public void Dispose()
    {
        DisposeCapture();
    }
}
