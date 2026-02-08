using RaspberryServer.Interfaces;

namespace RaspberryServer.Services.HostedServices;

public sealed class CameraServoHostedService(ICameraServoService servoService) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            servoService.Center();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
