using RaspberryServer.Models.WebSocket.Messages;

namespace RaspberryServer.Interfaces;

public interface IVehicleControlService
{
    void SetSpeed(int speed);
    void Drive(DriveDirection direction);
    void SetCameraAngle(int angle);
    void CenterCamera();
    void MoveCameraRight();
    void MoveCameraLeft();
    void Yaw(YawDirection direction);
}
