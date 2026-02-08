namespace RaspberryServer.Interfaces;

public interface IMessageHandlerService
{
    Task HandleMessageAsync(string message, CancellationToken cancellationToken = default);
}
