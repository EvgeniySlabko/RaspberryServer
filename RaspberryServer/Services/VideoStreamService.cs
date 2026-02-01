using System.Collections.Concurrent;
using System.Text;
using OpenCvSharp;

namespace RaspberryServer.Services;

/// <summary>
/// Streams MJPEG from the camera. Capture starts only when at least one subscriber is connected
/// and stops when the last subscriber disconnects (lazy capture).
/// </summary>
public class VideoStreamService(
    ICaptureService captureService,
    ILogger<VideoStreamService> logger) : IVideoStreamService
{
    private static readonly int JpegQuality = 20;

    private static readonly byte[] FramePrefix =
        "\r\n--frame\r\nContent-Type: image/jpeg\r\nContent-Length: "u8.ToArray();
    private static readonly byte[] CrLfCrLf = "\r\n\r\n"u8.ToArray();

    private readonly ConcurrentDictionary<Stream, StreamSubscriber> _subscribers = new();
    private readonly object _captureLock = new();
    private Task? _captureTask;
    private CancellationTokenSource? _captureCts;

    public async Task StreamMjpegAsync(Stream outputStream, CancellationToken cancellationToken = default)
    {
        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sub = new StreamSubscriber(outputStream, cancellationToken);

        await using (cancellationToken.Register(() =>
                     {
                         tcs.TrySetResult();
                         RemoveSubscriber(sub);
                     }))
        {
            _subscribers.TryAdd(sub.Stream, sub);
            StartCaptureLoopIfNeeded();
            await tcs.Task;
        }
    }

    private void RemoveSubscriber(StreamSubscriber sub)
    {
        if (!_subscribers.TryRemove(sub.Stream, out _))
            return;
        StopCaptureLoopIfEmpty();
    }

    private void StartCaptureLoopIfNeeded()
    {
        lock (_captureLock)
        {
            if (_captureTask is { IsCompleted: false })
                return;
            _captureCts = new CancellationTokenSource();
            _captureTask = RunCaptureLoopAsync(_captureCts.Token);
        }
    }

    private void StopCaptureLoopIfEmpty()
    {
        if (!_subscribers.IsEmpty)
            return;
        lock (_captureLock)
        {
            _captureCts?.Cancel();
        }
    }

    private async Task RunCaptureLoopAsync(CancellationToken stopToken)
    {
        try
        {
            await ProcessVideoFrame(stopToken);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            logger.LogError(ex, "Video stream error");
        }
        finally
        {
            lock (_captureLock)
            {
                _captureTask = null;
                _captureCts?.Dispose();
                _captureCts = null;
            }
        }
    }

    private async Task ProcessVideoFrame(CancellationToken stopToken)
    {
        using var mat = new Mat();
        while (!stopToken.IsCancellationRequested)
        {
            await Task.Delay(33, stopToken);
            var capture = captureService.GetCapture();
            if (capture is null)
                continue;
                
            if (_subscribers.IsEmpty)
                break;

            var copy = _subscribers.Values.ToList();

            byte[]? jpeg = null;
            if (capture.Read(mat) && !mat.Empty())
                Cv2.ImEncode(".jpg", mat, out jpeg, [(int)ImwriteFlags.JpegQuality, JpegQuality]);

            if (jpeg is not { Length: > 0 })
            {
                continue;
            }

            foreach (var sub in copy)
            {
                if (sub.CancellationToken.IsCancellationRequested)
                {
                    RemoveSubscriber(sub);
                    continue;
                }

                await WriteFrameToStream(sub, jpeg);
            }
        }
    }

    private async Task WriteFrameToStream(StreamSubscriber sub, byte[] jpeg)
    {
        try
        {
            var lengthBytes = Encoding.ASCII.GetBytes(jpeg.Length.ToString());
            await sub.Stream.WriteAsync(FramePrefix, sub.CancellationToken);
            await sub.Stream.WriteAsync(lengthBytes, sub.CancellationToken);
            await sub.Stream.WriteAsync(CrLfCrLf, sub.CancellationToken);
            await sub.Stream.WriteAsync(jpeg, sub.CancellationToken);
            await sub.Stream.FlushAsync(sub.CancellationToken);
        }
        catch (OperationCanceledException)
        {
            RemoveSubscriber(sub);
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Client stream write failed");
            RemoveSubscriber(sub);
        }
    }

    private sealed class StreamSubscriber(Stream stream, CancellationToken cancellationToken)
    {
        public Stream Stream { get; } = stream;
        public CancellationToken CancellationToken { get; } = cancellationToken;
    }
}
