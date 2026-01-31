namespace RaspberryServer.Services;

public interface IVideoStreamService
{
    Task StreamMjpegAsync(Stream outputStream, CancellationToken cancellationToken = default);
}
