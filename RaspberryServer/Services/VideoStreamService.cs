using OpenCvSharp;

namespace RaspberryServer.Services;

public class VideoStreamService : IVideoStreamService
{
    private static readonly int CameraIndex = 1;
    private static readonly int FrameWidth = 640;
    private static readonly int FrameHeight = 480;
    private static readonly int JpegQuality = 80;

    private readonly ILogger<VideoStreamService> _logger;

    public VideoStreamService(ILogger<VideoStreamService> logger) => _logger = logger;

    public async Task StreamMjpegAsync(Stream outputStream, CancellationToken cancellationToken = default)
    {
        using var capture = new VideoCapture(CameraIndex);
        if (!capture.IsOpened())
        {
            _logger.LogWarning("Camera with index {Index} is not available", CameraIndex);
            return;
        }

        capture.Set(VideoCaptureProperties.FrameWidth, FrameWidth);
        capture.Set(VideoCaptureProperties.FrameHeight, FrameHeight);

        const string boundary = "frame";
        using var mat = new Mat();
        var boundaryFirst = System.Text.Encoding.ASCII.GetBytes($"--{boundary}\r\nContent-Type: image/jpeg\r\nContent-Length: ");
        var boundaryNext = System.Text.Encoding.ASCII.GetBytes($"\r\n--{boundary}\r\nContent-Type: image/jpeg\r\nContent-Length: ");
        var firstFrame = true;

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                byte[]? jpeg = null;
                if (capture.Read(mat) && !mat.Empty())
                    Cv2.ImEncode(".jpg", mat, out jpeg, new int[] { (int)ImwriteFlags.JpegQuality, JpegQuality });

                if (jpeg is { Length: > 0 })
                {
                    var boundaryBytes = firstFrame ? boundaryFirst : boundaryNext;
                    firstFrame = false;
                    var lengthStr = jpeg.Length.ToString();
                    await outputStream.WriteAsync(boundaryBytes, cancellationToken);
                    await outputStream.WriteAsync(System.Text.Encoding.ASCII.GetBytes(lengthStr), cancellationToken);
                    await outputStream.WriteAsync(System.Text.Encoding.ASCII.GetBytes("\r\n\r\n"), cancellationToken);
                    await outputStream.WriteAsync(jpeg, cancellationToken);
                    await outputStream.FlushAsync(cancellationToken);
                }

                await Task.Delay(33, cancellationToken);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Video stream error");
        }
    }
}
