namespace RaspberryServer.Models.WebSocket.Messages;

public sealed class SetSteerMessage : MessageBase
{
    public int TurnSpeed { get; init; }
}
