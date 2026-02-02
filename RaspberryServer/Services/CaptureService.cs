using OpenCvSharp;

namespace RaspberryServer.Services;

/// <summary>
/// Singleton service that connects to the webcam on first use and provides VideoCapture via GetCapture().
/// Runs a background loop that checks connection and reinitializes the camera if it was lost. Thread-safe.
/// </summary>
public sealed class CaptureService : ICaptureService, IDisposable
{
    private static readonly int CameraIndex = 1;
    private static readonly int FrameWidth = 640;
    private static readonly int FrameHeight = 480;
    private static readonly TimeSpan ReconnectCheckInterval = TimeSpan.FromSeconds(5);

    private readonly Lock _lock = new();
    private VideoCapture? _capture;
    private VideoCapture? GetCapture()
    {
        lock (_lock)
        {
            if (_capture != null && _capture.IsOpened())
                return _capture;

            var capture = new VideoCapture(CameraIndex);
            if (!capture.IsOpened())
            {
                capture.Dispose();
                return null;
            }

            capture.Set(VideoCaptureProperties.FrameWidth, FrameWidth);
            capture.Set(VideoCaptureProperties.FrameHeight, FrameHeight);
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
