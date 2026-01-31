using System.Diagnostics;
using System.Net.Http.Json;

namespace RaspberryServer;

public class NgrokHostedService(
    IConfiguration config,
    ILogger<NgrokHostedService> logger,
    IHostApplicationLifetime lifetime)
    : IHostedService
{
    private Process? _ngrokProcess;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        lifetime.ApplicationStarted.Register(OnApplicationStarted);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            _ngrokProcess?.Kill(entireProcessTree: true);
        }
        catch { }
        return Task.CompletedTask;
    }

    private void OnApplicationStarted()
    {
        _ = RunNgrokAndPrintUrlAsync();
    }

    private async Task RunNgrokAndPrintUrlAsync()
    {
        var port = config.GetValue("Ngrok:LocalPort", 5028);
        var authToken = config["Ngrok:AuthToken"];
        var exePath = config["Ngrok:Path"];
        
        var startInfo = new ProcessStartInfo
        {
            FileName = exePath,
            Arguments = $"http {port}",
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(exePath),
        };
        if (!string.IsNullOrEmpty(authToken))
            startInfo.Environment["NGROK_AUTHTOKEN"] = authToken;

        _ngrokProcess = Process.Start(startInfo);
        var apiUrl = config["Ngrok:ApiUrl"];
        using var http = new HttpClient();
        http.Timeout = TimeSpan.FromSeconds(5);
        var response = await http.GetFromJsonAsync<NgrokTunnelsResponse>(apiUrl);
        var publicUrl = response?.Tunnels.First().PublicUrl;
        logger.LogInformation("Public URL: {Url}", publicUrl);
    }
}
