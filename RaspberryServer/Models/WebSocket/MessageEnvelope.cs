using RaspberryServer.Models.WebSocket.Messages;

namespace RaspberryServer.Models.WebSocket;

public sealed class MessageEnvelope
{
    public MessageType Type { get; init; }
}