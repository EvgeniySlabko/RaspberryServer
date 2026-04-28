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
    void SetCameraTilt(int angle);
    void CenterCameraTilt();
    void MoveCameraUp();
    void MoveCameraDown();
    void Yaw(YawDirection direction);
}
