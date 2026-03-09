namespace RaspberryServer.Models.WebSocket.Messages;

public sealed class DriveMessage : MessageBase
{
    public DriveDirection Direction { get; init; }
}

public enum DriveDirection
{
    Stop,
    Forward,
    Backward,
    Left,
    Right
}
