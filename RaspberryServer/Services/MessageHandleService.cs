using System.Text.Json;
using System.Text.Json.Serialization;
using RaspberryServer.Interfaces;
using RaspberryServer.Models.WebSocket;
using RaspberryServer.Models.WebSocket.Messages;

namespace RaspberryServer.Services;

public sealed class MessageHandleService(IVehicleControlService vehicle) : IMessageHandlerService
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
            MessageType.SetSpeed => HandleSetSpeed(JsonSerializer.Deserialize<SetSpeedMessage>(message, JsonOptions)!)!,
            MessageType.SetSteer => Task.CompletedTask,
            MessageType.Drive => HandleDrive(JsonSerializer.Deserialize<DriveMessage>(message, JsonOptions)!),
            MessageType.Yaw => HandleYaw(JsonSerializer.Deserialize<YawMessage>(message, JsonOptions)!),
            MessageType.Tilt => HandleTilt(JsonSerializer.Deserialize<CameraTiltMessage>(message, JsonOptions)!),
            _ => throw new ArgumentOutOfRangeException(nameof(envelope.Type))
        };
        return handle;
    }

    private Task HandleDrive(DriveMessage message)
    {
        vehicle.Drive(message.Direction);
        return Task.CompletedTask;
    }

    private Task HandleMove(MoveMessage message)
    {
        switch (message.Direction)
        {
            case Direction.Forward:
                vehicle.MoveCameraRight();
                break;
            case Direction.Backward:
                vehicle.MoveCameraLeft();
                break;
            case Direction.Left:
                vehicle.MoveCameraLeft();
                break;
            case Direction.Right:
                vehicle.MoveCameraRight();
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
        return Task.CompletedTask;
    }

    private Task HandleRotate(RotateMessage message)
    {
        vehicle.SetCameraAngle(message.Angle);
        return Task.CompletedTask;
    }

    private Task HandleSetSpeed(SetSpeedMessage message)
    {
        vehicle.SetSpeed(message.Speed);
        return Task.CompletedTask;
    }

    private Task HandleYaw(YawMessage message)
    {
        vehicle.Yaw(message.Direction);
        return Task.CompletedTask;
    }

    private Task HandleTilt(CameraTiltMessage message)
    {
        vehicle.SetCameraTilt(message.Angle);
        return Task.CompletedTask;
    }

}
