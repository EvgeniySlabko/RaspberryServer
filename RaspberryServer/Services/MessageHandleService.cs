using System.Text.Json;
using System.Text.Json.Serialization;
using RaspberryServer.Interfaces;
using RaspberryServer.Models.WebSocket;
using RaspberryServer.Models.WebSocket.Messages;

namespace RaspberryServer.Services;

public sealed class MessageHandleService(ICameraServoService motorService) : IMessageHandlerService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public Task HandleMessageAsync(string message, CancellationToken cancellationToken = default)
    {
        var envelope = JsonSerializer.Deserialize<MessageEnvelope>(message, JsonOptions)!;
        var handle = envelope.Type switch
        {
            MessageType.Move => HandleMove(JsonSerializer.Deserialize<MoveMessage>(message, JsonOptions)!)!,
            MessageType.Rotate => HandleRotate(JsonSerializer.Deserialize<RotateMessage>(message, JsonOptions)!)!,
            _ => throw new ArgumentOutOfRangeException(nameof(envelope.Type))
        };
        return handle;
    }

    private Task HandleMove(MoveMessage message)
    {
        Console.WriteLine($"Move message: {message.Direction}");
        switch (message.Direction)
        {
            case Direction.Forward:
                motorService.MoveRight();
                break;
            case Direction.Backward:
                motorService.MoveLeft();
                break;
            case Direction.Left:
                motorService.MoveLeft();
                break;
            case Direction.Right:
                motorService.MoveRight();
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
        return Task.CompletedTask;
    }

    private Task HandleRotate(RotateMessage message)
    {
        Console.WriteLine($"Rotate message: angle={message.Angle}");
        motorService.SetAngle(message.Angle);
        return Task.CompletedTask;
    }
}
