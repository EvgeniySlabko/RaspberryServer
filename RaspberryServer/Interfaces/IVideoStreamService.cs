using System.Net.WebSockets;

namespace RaspberryServer.Interfaces;

public interface IVideoStreamService
{
    Task StreamMjpegAsync(Stream outputStream, CancellationToken cancellationToken = default);
    Task StreamWebSocketAsync(WebSocket webSocket, CancellationToken cancellationToken = default);
}
