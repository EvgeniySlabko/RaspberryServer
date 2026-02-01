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

    private readonly object _lock = new();
    private VideoCapture? _capture;
    private readonly CancellationTokenSource _reconnectCts = new();
    private readonly Task _reconnectTask;

    public CaptureService()
    {
        _reconnectTask = ReconnectLoopAsync(_reconnectCts.Token);
    }

    public VideoCapture? GetCapture()
    {
        lock (_lock)
        {
            if (_capture != null && _capture.IsOpened())
                return _capture;

            _capture?.Dispose();
            _capture = new VideoCapture(CameraIndex);
            if (!_capture.IsOpened())
            {
                _capture.Dispose();
                _capture = null;
                return null;
            }

            _capture.Set(VideoCaptureProperties.FrameWidth, FrameWidth);
            _capture.Set(VideoCaptureProperties.FrameHeight, FrameHeight);
            return _capture;
        }
    }

    private async Task ReconnectLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(ReconnectCheckInterval, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            VideoCapture? capture;
            lock (_lock)
            {
                capture = _capture;
            }

            if (capture == null)
                continue;

            using var mat = new Mat();
            if (capture.Read(mat)) 
                continue;
            lock (_lock)
            {
                if (_capture != capture) 
                    continue;
                _capture.Dispose();
                _capture = null;
            }
        }
    }

    public void Dispose()
    {
        _reconnectCts.Cancel();
        _reconnectCts.Dispose();
        lock (_lock)
        {
            _capture?.Dispose();
            _capture = null;
        }
    }
}
