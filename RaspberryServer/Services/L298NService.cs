namespace RaspberryServer.Services;

public sealed class L298NService(ILogger<L298NService> logger) : IL298NService
{
    public void MoveForward()
    {
        logger.LogInformation("L298N: MoveForward");
    }

    public void MoveBackward()
    {
        logger.LogInformation("L298N: MoveBackward");
    }
}
