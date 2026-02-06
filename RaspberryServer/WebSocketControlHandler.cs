using System.Buffers;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using RaspberryServer.Services;

namespace RaspberryServer;

public static class WebSocketControlHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static async Task HandleAsync(
        WebSocket webSocket,
        ILogger logger,
        IL298NService motorService,
        CancellationToken cancellationToken = default)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(4096);
        try
        {
            while (webSocket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                if (await ProcessWebSocketMessage(webSocket, motorService, cancellationToken, buffer))
                    break;
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static async Task<bool> ProcessWebSocketMessage(WebSocket webSocket, IL298NService motorService, CancellationToken cancellationToken,
        byte[] buffer)
    {
        var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
        if (result.MessageType == WebSocketMessageType.Close)
            return true;
        if (result.MessageType != WebSocketMessageType.Text || !result.EndOfMessage)
            return false;

        var json = Encoding.UTF8.GetString(buffer.AsSpan(0, result.Count));
        if (string.IsNullOrWhiteSpace(json))
            return false;

        var envelope = JsonSerializer.Deserialize<MessageEnvelope>(json, JsonOptions)!;
        var handle = envelope.Type switch
        {
            MessageType.Move => HandleMove(JsonSerializer.Deserialize<MoveMessage>(json, JsonOptions)!, motorService)!,
            MessageType.Rotate => HandleRotate(JsonSerializer.Deserialize<RotateMessage>(json, JsonOptions)!)!,
            _ => throw new ArgumentOutOfRangeException(nameof(envelope.Type))
        };
                
        await handle;
        return false;
    }

    private static Task HandleMove(MoveMessage message, IL298NService motorService)
    {
        Console.WriteLine($"Move message: {message.Direction}");
        
        switch (message.Direction)
        {
            case Direction.Forward:
                motorService.MoveForward();
                break;
            case Direction.Backward:
                motorService.MoveBackward();
                break;
            case Direction.Left:
            case Direction.Right:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        return Task.CompletedTask;
    }

    private static Task HandleRotate(RotateMessage message)
    {
        Console.WriteLine($"Rotate message: angle={message.Angle}");
        return Task.CompletedTask;
    }
}

public enum MessageType
{
    Move,
    Rotate
}

public abstract class MessageBase
{
    public MessageType Type { get; init; }
}

public sealed class MessageEnvelope
{
    public MessageType Type { get; init; }
}

public sealed class MoveMessage : MessageBase
{
    public Direction Direction { get; init; }
}

public sealed class RotateMessage : MessageBase
{
    public int Angle { get; init; }
}

public enum Direction
{
    Forward,
    Backward,
    Left,
    Right
}
