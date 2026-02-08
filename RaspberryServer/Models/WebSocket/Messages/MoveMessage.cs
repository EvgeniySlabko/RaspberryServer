namespace RaspberryServer.Models.WebSocket.Messages;

public sealed class MoveMessage : MessageBase
{
    public Direction Direction { get; init; }
}