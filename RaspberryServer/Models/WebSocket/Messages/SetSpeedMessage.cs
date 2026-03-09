namespace RaspberryServer.Models.WebSocket.Messages;

public sealed class SetSpeedMessage : MessageBase
{
    public int Speed { get; init; }
}
