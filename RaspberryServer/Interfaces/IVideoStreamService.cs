namespace RaspberryServer.Interfaces;

public interface IVideoStreamService
{
    Task StreamMjpegAsync(Stream outputStream, CancellationToken cancellationToken = default);
}
