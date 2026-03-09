using RaspberryServer.Interfaces;

namespace RaspberryServer.Services.HostedServices;

public sealed class CameraServoHostedService(IVehicleControlService vehicle) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            vehicle.CenterCamera();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
