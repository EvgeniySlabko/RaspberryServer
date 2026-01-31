using System.Buffers;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace RaspberryServer;

public static class WebSocketControlHandler
{
    private static readonly string[] AllowedCommands = { "forward", "backward", "left", "right" };

    public static async Task HandleAsync(
        WebSocket webSocket,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var buffer = ArrayPool<byte>.Shared.Rent(4096);
            try
            {
                while (webSocket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
                {
                    var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
                    if (result.MessageType == WebSocketMessageType.Close)
                        break;

                    if (result.MessageType != WebSocketMessageType.Text || !result.EndOfMessage)
                        continue;

                    var json = Encoding.UTF8.GetString(buffer.AsSpan(0, result.Count));
                    if (string.IsNullOrWhiteSpace(json)) continue;

                    var command = ParseCommand(json);
                    if (command != null)
                    {
                        logger.LogInformation("Command: {Command}", command);
                        Console.WriteLine($"Command: {command}");
                    }
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "WebSocket error");
        }
    }

    private static string? ParseCommand(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.TryGetProperty("command", out var cmdEl))
            {
                var cmd = cmdEl.GetString()?.Trim();
                if (!string.IsNullOrEmpty(cmd) && AllowedCommands.Contains(cmd, StringComparer.OrdinalIgnoreCase))
                    return cmd;
            }
            if (root.TryGetProperty("direction", out var dirEl))
            {
                var dir = dirEl.GetString()?.Trim();
                if (!string.IsNullOrEmpty(dir) && AllowedCommands.Contains(dir, StringComparer.OrdinalIgnoreCase))
                    return dir;
            }
        }
        catch (JsonException) { }
        return null;
    }
}
