using System.Net.Http.Json;
using RaspberryServer;

namespace RaspberryServer.Services;

public class NgrokHostedService(
    IConfiguration config,
    ILogger<NgrokHostedService> logger,
    IHostApplicationLifetime lifetime)
    : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Registering NgrokHostedService");
        lifetime.ApplicationStarted.Register(OnApplicationStarted);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private void OnApplicationStarted()
    {
        _ = FetchAndPrintPublicUrlAsync();
    }

    private async Task FetchAndPrintPublicUrlAsync()
    {
        await FetchPublicUrlAsync();
    }

    private async Task FetchPublicUrlAsync()
    {
        var apiUrl = config["Ngrok:Url"];
        var tunnelsApi = $"{apiUrl}/api/tunnels";
        using var http = new HttpClient();
        http.Timeout = TimeSpan.FromSeconds(5);
        await Task.Delay(2000);
        logger.LogInformation($"Call {tunnelsApi}");
        var response = await http.GetFromJsonAsync<NgrokTunnelsResponse>(tunnelsApi);
        var publicUrl = response!.Tunnels.First().PublicUrl;
        logger.LogInformation("Public URL:");
        logger.LogInformation(publicUrl);
    }
}
