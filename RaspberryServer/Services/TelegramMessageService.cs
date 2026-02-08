using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using RaspberryServer.Interfaces;
using RaspberryServer.Models.Options;

namespace RaspberryServer.Services;

public sealed class TelegramMessageService(IOptions<TelegramOptions> options) : ITelegramMessageService
{
    public async Task SendAsync(string text, CancellationToken cancellationToken = default)
    {
        if (!options.Value.Enabled) return;
        var http = new HttpClient();
        var sendUrl = $"https://api.telegram.org/bot{options.Value.BotToken}/sendMessage";
        var response = await http.PostAsJsonAsync(sendUrl, new { chat_id = options.Value.ChatId, text }, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
