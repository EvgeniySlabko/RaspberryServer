using System.Diagnostics;
using Microsoft.Extensions.Options;
using RaspberryServer.Interfaces;
using RaspberryServer.Models.Options;

namespace RaspberryServer.Services.HostedServices;

public sealed class CloudflareTunnelHostedService(
    IOptions<CloudflareOptions> options,
    ITelegramMessageService telegram,
    ILogger<CloudflareTunnelHostedService> logger,
    IHostApplicationLifetime lifetime)
    : IHostedService
{
    private Process? _process;
    private bool _sentUrl;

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
        process.OutputDataReceived += OnOutputDataReceived;
        process.ErrorDataReceived += OnErrorDataReceived;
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

    private void OnOutputDataReceived(object? sender, DataReceivedEventArgs args) => HandleLine(args.Data);

    private void OnErrorDataReceived(object? sender, DataReceivedEventArgs args) => HandleLine(args.Data);

    private void HandleLine(string? line)
    {
        if (_sentUrl || line is null) return;

        if (!line.Contains("INF |"))
            return;

        var urlIndex = line.IndexOf("https://", StringComparison.OrdinalIgnoreCase);
        if (urlIndex >= 0)
        {
            var url = line.Substring(urlIndex).Split(' ')[0];
            _ = telegram.SendAsync(url);
            _sentUrl = true;
            UnsubscribeFromProcess();
        }
    }

    private void UnsubscribeFromProcess()
    {
        if (_process is null) return;
        _process.OutputDataReceived -= OnOutputDataReceived;
        _process.ErrorDataReceived -= OnErrorDataReceived;
    }
}
