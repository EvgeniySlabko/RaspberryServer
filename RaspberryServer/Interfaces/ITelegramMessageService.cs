namespace RaspberryServer.Interfaces;

public interface ITelegramMessageService
{
    Task SendAsync(string text, CancellationToken cancellationToken = default);
}
