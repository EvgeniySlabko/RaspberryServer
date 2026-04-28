namespace RaspberryServer.Models.WebSocket.Messages;

public sealed class CameraTiltMessage : MessageBase
{
    public int Angle { get; init; }
}
