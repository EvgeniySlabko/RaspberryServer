using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Text;
using OpenCvSharp;
using RaspberryServer.Interfaces;

namespace RaspberryServer.Services;

public class VideoStreamService(
    ICaptureService captureService,
    ICameraSettingsService settingsService,
    ILogger<VideoStreamService> logger) : IVideoStreamService
{
    private static readonly byte[] FramePrefix =
        "\r\n--frame\r\nContent-Type: image/jpeg\r\nContent-Length: "u8.ToArray();
    private static readonly byte[] CrLfCrLf = "\r\n\r\n"u8.ToArray();

    private readonly ConcurrentDictionary<Stream, StreamSubscriber> _subscribers = new();
    private readonly ConcurrentDictionary<WebSocket, CancellationToken> _wsSubscribers = new();
    private readonly Lock _captureLock = new();
    private Task? _captureTask;
    private CancellationTokenSource? _captureCts;
    private int Fps => settingsService.Fps is > 0 and <= 120 ? settingsService.Fps : 20;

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

    public async Task StreamWebSocketAsync(WebSocket webSocket, CancellationToken cancellationToken = default)
    {
        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        await using (cancellationToken.Register(() =>
                     {
                         tcs.TrySetResult();
                         _wsSubscribers.TryRemove(webSocket, out _);
                         StopCaptureLoopIfEmpty();
                     }))
        {
            _wsSubscribers.TryAdd(webSocket, cancellationToken);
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
        if (!_subscribers.IsEmpty || !_wsSubscribers.IsEmpty)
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
            await ProcessVideoFrames(stopToken);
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

            if (!_subscribers.IsEmpty || !_wsSubscribers.IsEmpty)
                StartCaptureLoopIfNeeded();
        }
    }

    private async Task ProcessVideoFrames(CancellationToken stopToken)
    {
        var sw = Stopwatch.StartNew();

        while (!stopToken.IsCancellationRequested)
        {
            if (_subscribers.IsEmpty && _wsSubscribers.IsEmpty)
                break;

            sw.Restart();

            using var mat = new Mat();
            if (!captureService.ReadFrame(mat) || mat.Empty())
            {
                await Task.Delay(50, stopToken);
                continue;
            }

            var quality = settingsService.Quality;
            Cv2.ImEncode(".jpg", mat, out var jpeg, [(int)ImwriteFlags.JpegQuality, quality]);

            if (jpeg is not { Length: > 0 })
                continue;

            await DistributeFramesToSubscribers(jpeg);

            var elapsedMs = (int)sw.ElapsedMilliseconds;
            var targetMs = 1000 / Fps;
            var sleepMs = targetMs - elapsedMs;
            if (sleepMs > 1)
                await Task.Delay(sleepMs, stopToken);
        }
    }

    private async Task DistributeFramesToSubscribers(byte[] jpeg)
    {
        var header = BuildFrameHeader(jpeg.Length);

        foreach (var sub in _subscribers.Values)
        {
            if (sub.CancellationToken.IsCancellationRequested)
            {
                RemoveSubscriber(sub);
                continue;
            }

            try
            {
                await sub.Stream.WriteAsync(header, sub.CancellationToken);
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

        foreach (var (ws, ct) in _wsSubscribers)
        {
            if (ct.IsCancellationRequested || ws.State != WebSocketState.Open)
            {
                _wsSubscribers.TryRemove(ws, out _);
                StopCaptureLoopIfEmpty();
                continue;
            }

            try
            {
                using var sendCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                sendCts.CancelAfter(TimeSpan.FromSeconds(3));
                await ws.SendAsync(jpeg, WebSocketMessageType.Binary, true, sendCts.Token);
            }
            catch (OperationCanceledException)
            {
                _wsSubscribers.TryRemove(ws, out _);
                StopCaptureLoopIfEmpty();
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "WebSocket frame send failed");
                _wsSubscribers.TryRemove(ws, out _);
                StopCaptureLoopIfEmpty();
            }
        }
    }

    private static byte[] BuildFrameHeader(int jpegLength)
    {
        var lengthBytes = Encoding.ASCII.GetBytes(jpegLength.ToString());
        var header = new byte[FramePrefix.Length + lengthBytes.Length + CrLfCrLf.Length];
        FramePrefix.CopyTo(header, 0);
        lengthBytes.CopyTo(header, FramePrefix.Length);
        CrLfCrLf.CopyTo(header, FramePrefix.Length + lengthBytes.Length);
        return header;
    }

    private sealed class StreamSubscriber(Stream stream, CancellationToken cancellationToken)
    {
        public Stream Stream { get; } = stream;
        public CancellationToken CancellationToken { get; } = cancellationToken;
    }
}
