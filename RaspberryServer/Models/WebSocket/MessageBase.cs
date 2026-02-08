using RaspberryServer.Models.WebSocket.Messages;

namespace RaspberryServer.Models.WebSocket;

public abstract class MessageBase
{
    public MessageType Type { get; init; }
}