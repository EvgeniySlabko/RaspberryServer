namespace RaspberryServer.Models.WebSocket.Messages;

public sealed class RotateMessage : MessageBase
{
    public int Angle { get; init; }
}