using OpenCvSharp;
using RaspberryServer.Interfaces;

namespace RaspberryServer.Services;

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
            capture.Set(VideoCaptureProperties.BufferSize, 1);
            _capture = capture;
            return _capture;
        }
    }

    public bool ReadFrame(Mat mat)
    {
        lock (_lock)
        {
            var capture = GetCapture();
            if (capture == null)
                return false;

            capture.Grab();
            var result = capture.Retrieve(mat);
            if (result && !mat.Empty())
                return true;
            DisposeCapture();
            return false;
        }
    }

    private void DisposeCapture()
    {
        _capture?.Dispose();
        _capture = null;
    }
    
    public void Dispose()
    {
        lock (_lock)
            DisposeCapture();
    }
}
