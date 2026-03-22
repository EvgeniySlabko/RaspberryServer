namespace RaspberryServer.Models.WebSocket.Messages;

public sealed class YawMessage : MessageBase
{
    public YawDirection Direction { get; init; }
}

public enum YawDirection
{
    Left,
    Right
}
