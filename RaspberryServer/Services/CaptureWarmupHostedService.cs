namespace RaspberryServer.Services;

/// <summary>
/// Hosted service that calls GetCapture() on startup to warm up the CaptureService
/// (trigger lazy camera initialization so it is ready when the first client connects).
/// </summary>
public class CaptureWarmupHostedService(
    ICaptureService captureService,
    ILogger<CaptureWarmupHostedService> logger,
    IHostApplicationLifetime lifetime)
    : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        lifetime.ApplicationStarted.Register(OnApplicationStarted);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private void OnApplicationStarted()
    {
        try
        {
            captureService.GetCapture();
            logger.LogInformation("Capture service warmed up");
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Camera is not available; capture will initialize when first client connects");
        }
    }
}
