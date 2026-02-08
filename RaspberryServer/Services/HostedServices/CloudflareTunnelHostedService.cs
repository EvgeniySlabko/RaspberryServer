using System.Diagnostics;
using Microsoft.Extensions.Options;
using RaspberryServer.Models.Options;

namespace RaspberryServer.Services.HostedServices;

public sealed class CloudflareTunnelHostedService(
    IOptions<CloudflareOptions> options,
    ILogger<CloudflareTunnelHostedService> logger,
    IHostApplicationLifetime lifetime)
    : IHostedService
{
    private Process? _process;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        lifetime.ApplicationStarted.Register(OnApplicationStarted);
        lifetime.ApplicationStopping.Register(OnApplicationStopping);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private void OnApplicationStarted()
    {
        if (!options.Value.Enabled) return;

        var startInfo = new ProcessStartInfo
        {
            FileName = options.Value.Path,
            Arguments = $"tunnel --url http://localhost:{options.Value.Port} --no-autoupdate",
            WorkingDirectory = AppContext.BaseDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        process.OutputDataReceived += (_, args) => LogLine(args.Data);
        process.ErrorDataReceived += (_, args) => LogLine(args.Data);
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        _process = process;
        logger.LogInformation("Cloudflare tunnel started");
    }

    private void OnApplicationStopping()
    {
        if (_process is null) return;
        if (!_process.HasExited)
            _process.Kill(entireProcessTree: true);
        _process.Dispose();
        _process = null;
    }

    private void LogLine(string? line)
    {
        logger.LogInformation("cloudflared: {Line}", line);
    }
}
